using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using Timonel.Core.Updating;

namespace Timonel.Native;

/// <summary>Las versiones publicadas en GitHub. Solo se le pide la última: no se envía nada del equipo ni de quien lo usa.</summary>
/// <param name="network">La red, si no es la de verdad. Solo la cambian las pruebas, igual que lo demás.</param>
/// <param name="silence">Cuánto puede estar una descarga sin recibir nada.</param>
/// <param name="maxBytes">Más de lo que ocupará nunca el instalador. Sin tope, una respuesta sin fin llenaría el disco.</param>
public sealed class GitHubReleases(HttpMessageHandler? network = null, TimeSpan? silence = null, long maxBytes = 500 * 1024 * 1024) : IReleaseSource
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(20), _silence = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public async Task<string?> GetLatestAsync(CancellationToken cancellation)
    {
        using HttpClient client = Create();
        return await TranslateAsync(
            async token =>
            {
                using HttpResponseMessage response = await client.GetAsync(AppLinks.LatestRelease, token);
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(token);
            },
            cancellation);
    }

    /// <inheritdoc />
    public async Task<string> GetTextAsync(Uri address, CancellationToken cancellation)
    {
        using HttpClient client = Create();
        return await TranslateAsync(token => client.GetStringAsync(address, token), cancellation);
    }

    /// <inheritdoc />
    public async Task DownloadAsync(Uri address, Stream target, IProgress<double> progress, CancellationToken cancellation)
    {
        using HttpClient client = Create();
        client.Timeout = Timeout.InfiniteTimeSpan;
        await TranslateAsync(
            async cancelled =>
            {
                // Sin límite para la descarga entera, que con mala conexión tarda, pero sí para cada trozo.
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancelled);
                CancellationToken token = limit.Token;
                limit.CancelAfter(silence ?? _silence);
                using HttpResponseMessage response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;
                await using Stream content = await response.Content.ReadAsStreamAsync(token);
                byte[] buffer = new byte[128 * 1024];
                long done = 0;
                int read;
                while ((read = await content.ReadAsync(buffer, token)) > 0)
                {
                    limit.CancelAfter(silence ?? _silence);
                    done += read;
                    if (done > maxBytes) throw new IOException("Es demasiado grande.");
                    await target.WriteAsync(buffer.AsMemory(0, read), token);
                    if (total > 0) progress.Report(done * 100.0 / total.Value);
                }

                return true;
            },
            cancellation);
    }

    /// <summary>Abre el instalador. Windows pide permiso, y el instalador vuelve a abrir Timonel al terminar.</summary>
    public static SetupLaunch Launch(string setup)
    {
        try
        {
            using Process? process = Process.Start(SetupCommand(setup));
            return process is not null ? SetupLaunch.Started : SetupLaunch.Failed;
        }
        catch (Win32Exception ex)
        {
            return ex.NativeErrorCode == Elevation.CancelledByUser ? SetupLaunch.Denied : SetupLaunch.Failed;
        }
    }

    /// <summary>Cómo se abre el instalador: sin preguntas, y diciéndole que es Timonel quien se actualiza.</summary>
    public static ProcessStartInfo SetupCommand(string setup) => new(setup, "/SILENT /NORESTART /update=1") { UseShellExecute = true };

    private HttpClient Create()
    {
        // Uno por consulta y no uno para siempre: se usa una vez al día, y así no deja nada abierto el resto del tiempo.
        var client = new HttpClient(network ?? new SocketsHttpHandler(), disposeHandler: network is null) { Timeout = _patience, MaxResponseContentBufferSize = 4 * 1024 * 1024 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Timonel");
        return client;
    }

    /// <summary>Todo lo que puede salir mal en la red acaba siendo un <see cref="IOException"/>.</summary>
    private static async Task<T> TranslateAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellation)
    {
        try
        {
            return await action(cancellation);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellation.IsCancellationRequested))
        {
            throw new IOException(ex.Message, ex);
        }
    }
}
