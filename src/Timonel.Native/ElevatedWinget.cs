using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Timonel.Core.Programs;
using static Timonel.Core.Text.Texts;

namespace Timonel.Native;

/// <summary>
/// Un lote de winget en un proceso aparte, con el que se habla por una tubería que solo puede abrir este usuario.
/// </summary>
/// <param name="launch">Abre el proceso con unos argumentos y devuelve cuándo termina. No vuelve hasta que está abierto.</param>
/// <param name="isAvailable">Si en esta cuenta sirve de algo.</param>
public sealed partial class ElevatedWinget(Func<IReadOnlyList<string>, Task> launch, bool isAvailable) : IElevatedWinget
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(20);

    /// <inheritdoc />
    public bool IsAvailable => isAvailable;

    /// <summary>El de verdad: abre este mismo ejecutable como administrador.</summary>
    /// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
    public static ElevatedWinget AsAdministrator(Func<nint> ownerWindow) =>
        new(arguments => Launch(arguments, asAdministrator: true, ownerWindow()), Elevation.IsLimitedAdministrator());

    /// <summary>El de los UI tests, que no pueden contestar a la pregunta de Windows: el mismo proceso, sin permisos.</summary>
    public static ElevatedWinget WithoutPermission() => new(arguments => Launch(arguments, asAdministrator: false, 0), true);

    /// <inheritdoc />
    public async Task<IElevatedBatch> OpenAsync(ProgramVerb verb, bool isSilent, IReadOnlyList<string> ids)
    {
        string name = $"timonel-{Guid.NewGuid():N}";
        ProgramOrder order = ProgramOrder.Create(verb, isSilent, name, ids) ?? throw new ArgumentException("Hay identificadores que no valen.", nameof(ids));
        var pipe = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance);
        try
        {
            // Aparte: esto no vuelve hasta que el usuario contesta a la pregunta de Windows.
            Task exited = await Task.Run<Task>(() => launch(order.ToArguments()));
            using var patience = new CancellationTokenSource(_patience);
            Task connected = pipe.WaitForConnectionAsync(patience.Token);
            await Task.WhenAny(connected, exited);
            if (!connected.IsCompletedSuccessfully)
                throw new WingetException(T("Se dio permiso, pero el proceso con permiso de administrador no contesta. Vuelve a intentarlo.", "Permission was given, but the administrator process isn’t answering. Try again."));
            return new Batch(pipe, ids);
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }

    private static Task Launch(IReadOnlyList<string> arguments, bool asAdministrator, nint ownerWindow)
    {
        try
        {
            return Elevation.Open(Environment.ProcessPath!, arguments, asAdministrator, ownerWindow);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == Elevation.CancelledByUser)
        {
            throw new PermissionDeniedException();
        }
        catch (Win32Exception ex)
        {
            throw new WingetException(T(
                $"Windows no dejó abrir el proceso con permiso de administrador: {ex.Message}",
                $"Windows didn’t allow the administrator process to open: {ex.Message}"));
        }
    }

    private sealed class Batch(NamedPipeServerStream pipe, IReadOnlyList<string> ids) : IElevatedBatch
    {
        private static WingetResult Gone => new(-1, T(
            "El proceso con permiso de administrador se cerró antes de terminar.",
            "The administrator process closed before it finished."));

        private readonly StreamReader _reader = new(pipe, Encoding.UTF8);

        public async Task<WingetResult> RunAsync(string id, IProgress<UpdateProgress> progress, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            int index = ids.Index().First(p => p.Item.Equals(id, StringComparison.OrdinalIgnoreCase)).Index;
            if (!Send($"{index}")) return Gone;

            await using CancellationTokenRegistration registration = cancellation.Register(() => Send(WingetWorker.Stop));
            while (await WingetWorker.ReadAsync(_reader) is { } line)
            {
                if (Read(line) is not { } message)
                {
                    // Lo que llegue después ya no se sabe de qué programa es. Al soltar la tubería, el otro lado termina.
                    await pipe.DisposeAsync();
                    return Gone;
                }

                if (message.IsCancelled) throw new OperationCanceledException(cancellation);
                if (message.ExitCode is { } code) return new WingetResult(code, message.Output ?? "");
                if (message.Phase is { } phase) progress.Report(new UpdateProgress(phase, message.Percent));
            }

            return Gone;
        }

        public ValueTask DisposeAsync()
        {
            _reader.Dispose();
            return pipe.DisposeAsync();
        }

        /// <summary>Entiende un mensaje, o <c>null</c> si llega cortado porque el otro lado se cerró mientras lo escribía.</summary>
        private static WorkerMessage? Read(string line)
        {
            try
            {
                return JsonSerializer.Deserialize(line, PipeJson.Default.WorkerMessage);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private bool Send(string line)
        {
            try
            {
                pipe.Write(Encoding.ASCII.GetBytes(line + "\n"));
                return true;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                return false;
            }
        }
    }
}
