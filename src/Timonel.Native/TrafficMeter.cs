using System.ComponentModel;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Timonel.Core.Connections;

namespace Timonel.Native;

/// <summary>Mide la red con un proceso aparte, con el que se habla por una tubería que solo puede abrir este usuario.</summary>
/// <param name="launch">Abre ese proceso con unos argumentos y devuelve cuándo termina. No vuelve hasta que está abierto.</param>
/// <param name="isAvailable">Si en esta cuenta sirve de algo.</param>
public sealed class TrafficMeter(Func<IReadOnlyList<string>, Task> launch, bool isAvailable = true) : ITrafficMeter
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(20);

    private readonly TrafficTally _tally = new();
    private NamedPipeServerStream? _pipe;

    /// <inheritdoc />
    public bool IsRunning => _pipe is not null;

    /// <summary>El de verdad: abre este mismo ejecutable como administrador.</summary>
    /// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
    public static TrafficMeter AsAdministrator(Func<nint> ownerWindow) =>
        new(arguments => Elevation.Open(Environment.ProcessPath!, arguments, asAdministrator: true, ownerWindow()), Environment.IsPrivilegedProcess || Elevation.IsLimitedAdministrator());

    /// <summary>El de los UI tests, que no pueden contestar a la pregunta de Windows.</summary>
    /// <param name="executable">Uno de mentira que cuente lo que quiera, o <c>null</c> para el mismo proceso sin permiso.</param>
    public static TrafficMeter WithoutPermission(string? executable = null) =>
        new(arguments => Elevation.Open(executable ?? Environment.ProcessPath!, arguments, asAdministrator: false, 0));

    /// <inheritdoc />
    public async Task<MeterStart> StartAsync()
    {
        if (!isAvailable) return MeterStart.NotAdministrator;

        Stop();
        string name = MeterCommand.NewPipe();
        var pipe = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance);
        try
        {
            // Aparte: esto no vuelve hasta que el usuario contesta a la pregunta de Windows.
            Task exited = await Task.Run<Task>(() => launch(MeterCommand.ToArguments(name)));
            using var patience = new CancellationTokenSource(_patience);
            var reader = new StreamReader(pipe, Encoding.UTF8);

            // Conectar no basta: hasta la primera línea no se sabe si Windows le deja medir.
            Task<string?> first = ConnectAsync(pipe, reader, patience.Token);
            await Task.WhenAny(first, exited);
            if (!first.IsCompletedSuccessfully || first.Result is null)
            {
                await pipe.DisposeAsync();
                return MeterStart.Failed;
            }

            _ = _tally.Take();
            _pipe = pipe;

            // Aparte: quien llama es la interfaz, y cada segundo puede traer cientos de conexiones.
            _ = Task.Run(() => ListenAsync(pipe, reader));
            return MeterStart.Started;
        }
        catch (Win32Exception ex)
        {
            await pipe.DisposeAsync();
            return ex.NativeErrorCode == Elevation.CancelledByUser ? MeterStart.Denied : MeterStart.Failed;
        }
    }

    /// <inheritdoc />
    public void Stop() => Interlocked.Exchange(ref _pipe, null)?.Dispose();

    /// <inheritdoc />
    public IReadOnlyList<TrafficSample> Take() => _tally.Take();

    private static async Task<string?> ConnectAsync(NamedPipeServerStream pipe, StreamReader reader, CancellationToken cancellation)
    {
        try
        {
            await pipe.WaitForConnectionAsync(cancellation);
            return await reader.ReadLineAsync(cancellation);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException)
        {
            return null;
        }
    }

    private async Task ListenAsync(NamedPipeServerStream pipe, StreamReader reader)
    {
        try
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                foreach (MeterMessage.Flow flow in JsonSerializer.Deserialize(line, PipeJson.Default.MeterMessage)?.Flows ?? [])
                {
                    if (flow.ToSample() is { } sample) _tally.Add(sample);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or JsonException)
        {
            // Se cortó, o lo cortó Stop.
        }

        // Solo si sigue siendo el suyo: puede haberse empezado otro.
        if (Interlocked.CompareExchange(ref _pipe, null, pipe) == pipe) await pipe.DisposeAsync();
    }
}
