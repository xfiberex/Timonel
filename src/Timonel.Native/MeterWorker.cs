using System.IO.Pipes;
using System.Net;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Timonel.Core.Connections;

namespace Timonel.Native;

/// <summary>Lo que ha pasado en un segundo, en una línea de JSON. La primera va vacía, y quiere decir que ya se mide.</summary>
internal sealed record MeterMessage(IReadOnlyList<MeterMessage.Flow> Flows)
{
    internal sealed record Flow(ConnectionProtocol Protocol, int ProcessId, bool IsSent, string Source, string Destination, long Bytes)
    {
        internal TrafficSample? ToSample() =>
            IPEndPoint.TryParse(Source, out IPEndPoint? source) && IPEndPoint.TryParse(Destination, out IPEndPoint? destination)
                ? new TrafficSample(Protocol, ProcessId, IsSent, source, destination, Bytes)
                : null;
    }
}

/// <summary>
/// El lado con permiso de administrador: un proceso sin ventana que mide la red y lo cuenta cada segundo, hasta que Timonel
/// suelta la tubería. No recibe nada por ella.
/// </summary>
public static class MeterWorker
{
    private const int Fine = 0, BadRequest = 10, NotAllowed = 11, NobodyThere = 12;
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(15), _pace = TimeSpan.FromSeconds(1);

    /// <summary>Si la app se abrió para esto.</summary>
    public static bool IsRequested(IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] == MeterCommand.Switch;

    /// <summary>Mide hasta que Timonel suelte la tubería, y devuelve el código de salida.</summary>
    public static async Task<int> RunAsync(IReadOnlyList<string> arguments)
    {
        if (MeterCommand.Parse(arguments) is not { } name) return BadRequest;

        // Anónimo: quien esté al otro lado no puede hacerse pasar por este proceso, que es administrador.
        await using var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Anonymous);
        try
        {
            await pipe.ConnectAsync(_patience, CancellationToken.None);
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return NobodyThere;
        }

        var tally = new TrafficTally();
        using TraceSession? trace = NetworkTrace.Start(tally.Add);
        if (trace is null) return NotAllowed;

        // Nadie escribe por aquí: solo sirve para enterarse de que Timonel se ha ido.
        Task<int> gone = pipe.ReadAsync(new byte[1]).AsTask();
        while (await SendAsync(pipe, tally.Take()))
        {
            await Task.WhenAny(gone, trace.Ended, Task.Delay(_pace));
            if (gone.IsCompleted) break;

            // Sin sesión solo habría ceros. Al terminar, Timonel se entera y dice que la medición se ha cortado.
            if (trace.Ended.IsCompleted)
            {
                _ = await SendAsync(pipe, tally.Take());
                break;
            }
        }

        return Fine;
    }

    private static async Task<bool> SendAsync(Stream pipe, IReadOnlyList<TrafficSample> samples)
    {
        var message = new MeterMessage(
            [.. samples.Select(s => new MeterMessage.Flow(s.Protocol, s.ProcessId, s.IsSent, s.Source.ToString(), s.Destination.ToString(), s.Bytes))]);
        try
        {
            await pipe.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, PipeJson.Default.MeterMessage) + "\n"));
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return false;
        }
    }
}

/// <summary>Junta los avisos iguales. Se puede usar desde varios hilos.</summary>
internal sealed class TrafficTally
{
    private readonly Lock _lock = new();
    private Dictionary<(ConnectionProtocol, int, bool, IPEndPoint, IPEndPoint), long> _bytes = [];

    public void Add(TrafficSample sample)
    {
        var key = (sample.Protocol, sample.ProcessId, sample.IsSent, sample.Source, sample.Destination);
        lock (_lock) _bytes[key] = _bytes.GetValueOrDefault(key) + sample.Bytes;
    }

    /// <summary>Lo juntado desde la última vez, y empieza de cero.</summary>
    public IReadOnlyList<TrafficSample> Take()
    {
        Dictionary<(ConnectionProtocol, int, bool, IPEndPoint, IPEndPoint), long> bytes;
        lock (_lock) (bytes, _bytes) = (_bytes, []);
        return [.. bytes.Select(b => new TrafficSample(b.Key.Item1, b.Key.Item2, b.Key.Item3, b.Key.Item4, b.Key.Item5, b.Value))];
    }
}
