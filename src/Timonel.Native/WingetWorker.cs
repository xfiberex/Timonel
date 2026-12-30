using System.Globalization;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Timonel.Core.Programs;

namespace Timonel.Native;

/// <summary>Lo que el proceso elevado cuenta por la tubería: un avance o un final, en una línea de JSON.</summary>
/// <param name="Phase">En qué punto está, si es un avance.</param>
/// <param name="Percent">Cuánto se ha descargado.</param>
/// <param name="ExitCode">Cómo acabó, si es un final.</param>
/// <param name="Output">Lo que escribió winget.</param>
/// <param name="IsCancelled">Si se cortó a tiempo.</param>
internal sealed record WorkerMessage(
    UpdatePhase? Phase = null, double? Percent = null, int? ExitCode = null, string? Output = null, bool IsCancelled = false);

/// <summary>
/// El lado con permisos de administrador de un lote de winget: un proceso sin ventana que trabaja sobre los programas de su
/// línea de comandos cuando se le da la salida, y termina en cuanto Timonel suelta la tubería.
/// </summary>
/// <remarks>
/// Por la tubería solo le llegan el puesto de un programa en esa lista y la orden de parar: no se le puede pedir nada que el
/// usuario no aprobara.
/// </remarks>
public static class WingetWorker
{
    internal const string Stop = "stop";
    private const int Fine = 0, BadRequest = 10, NoWinget = 11, NobodyThere = 12;
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(15);

    /// <summary>Si la app se abrió para esto.</summary>
    public static bool IsRequested(IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] == ProgramOrder.Switch;

    /// <summary>Hace el lote y devuelve el código de salida.</summary>
    /// <param name="arguments">La línea de comandos.</param>
    /// <param name="winget">El ejecutable de winget, o <c>null</c> si no está.</param>
    public static async Task<int> RunAsync(IReadOnlyList<string> arguments, string? winget)
    {
        if (ProgramOrder.Parse(arguments) is not { } order) return BadRequest;
        if (winget is null) return NoWinget;

        // Anónimo: quien esté al otro lado no puede hacerse pasar por este proceso, que es administrador.
        await using var pipe = new NamedPipeClientStream(".", order.Pipe, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Anonymous);
        try
        {
            await pipe.ConnectAsync(_patience, CancellationToken.None);
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return NobodyThere;
        }

        var client = new WingetClient(winget);
        using var cancellation = new CancellationTokenSource();
        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        var waiting = Enumerable.Range(0, order.Ids.Count).ToHashSet();
        Task work = Task.CompletedTask;
        int busy = 0;
        while (await ReadAsync(reader) is { } line)
        {
            if (line == Stop)
            {
                await cancellation.CancelAsync();
                continue;
            }

            // Uno detrás de otro, y cada uno una sola vez.
            if (Volatile.Read(ref busy) != 0 || !int.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out int index) || !waiting.Remove(index)) break;
            await work;
            Volatile.Write(ref busy, 1);

            // Libre antes de contestar, y no al acabar la tarea: Timonel pide el siguiente en cuanto lee la respuesta.
            work = WorkAsync(client, order, order.Ids[index], pipe, () => Volatile.Write(ref busy, 0), cancellation.Token);
        }

        // Timonel se cerró o ya no quiere más. Lo que esté instalando termina.
        await cancellation.CancelAsync();
        await work;
        return Fine;
    }

    private static async Task WorkAsync(WingetClient client, ProgramOrder order, string id, Stream pipe, Action finished, CancellationToken cancellation)
    {
        var writing = new Lock();
        var progress = new Reporter(p => Send(pipe, writing, new WorkerMessage(p.Phase, p.Percent)));
        WorkerMessage answer;
        try
        {
            WingetResult result = order.Verb == ProgramVerb.Update
                ? await client.UpdateAsync(new ProgramUpdate("", id, "", "", "winget"), order.IsSilent, progress, cancellation)
                : await client.InstallAsync(new CatalogueProgram("", id, "", "winget"), order.IsSilent, progress, cancellation);
            answer = new WorkerMessage(ExitCode: result.ExitCode, Output: result.Output);
        }
        catch (OperationCanceledException)
        {
            answer = new WorkerMessage(IsCancelled: true);
        }
        catch (Exception ex)
        {
            // Sea lo que sea: sin un final, Timonel se quedaría esperándolo.
            answer = new WorkerMessage(ExitCode: -1, Output: ex.Message);
        }

        finished();
        Send(pipe, writing, answer);
    }

    /// <summary>Escribe un mensaje. Si ya no hay nadie al otro lado, se sigue igual: el instalador no se deja a medias.</summary>
    private static void Send(Stream pipe, Lock writing, WorkerMessage message)
    {
        byte[] line = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, PipeJson.Default.WorkerMessage) + "\n");
        lock (writing)
        {
            try
            {
                pipe.Write(line);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
            }
        }
    }

    internal static async Task<string?> ReadAsync(StreamReader reader)
    {
        try
        {
            return await reader.ReadLineAsync();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Avisa en el momento y en orden. <see cref="Progress{T}"/> los repartiría entre hilos y podría cruzarlos.</summary>
    private sealed class Reporter(Action<UpdateProgress> report) : IProgress<UpdateProgress>
    {
        public void Report(UpdateProgress value) => report(value);
    }
}
