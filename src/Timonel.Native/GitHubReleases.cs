using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using Timonel.Core.Updating;

namespace Timonel.Native;

/// <summary>Las versiones publicadas en GitHub. Solo se le pide la última: no se envía nada del equipo ni de quien lo usa.</summary>
public sealed class GitHubReleases : IReleaseSource
{
    /// <summary>Más de lo que ocupará nunca el instalador. Sin tope, una respuesta sin fin llenaría el disco.</summary>
    private const long MaxBytes = 500 * 1024 * 1024;

    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(20);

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
            async token =>
            {
                using HttpResponseMessage response = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;
                await using Stream content = await response.Content.ReadAsStreamAsync(token);
                byte[] buffer = new byte[128 * 1024];
                long done = 0;
                int read;
                while ((read = await content.ReadAsync(buffer, token)) > 0)
                {
                    done += read;
                    if (done > MaxBytes) throw new IOException("Es demasiado grande.");
                    await target.WriteAsync(buffer.AsMemory(0, read), token);
                    if (total > 0) progress.Report(done * 100.0 / total.Value);
                }

                return true;
            },
            cancellation);
    }

    /// <summary>Abre el instalador. Windows pide permiso, y el instalador vuelve a abrir Timonel al terminar.</summary>
    /// <returns><c>false</c> si el usuario no dio permiso o Windows no lo dejó abrir.</returns>
    public static bool Launch(string setup)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(setup, "/SILENT /NORESTART /update=1") { UseShellExecute = true });
            return process is not null;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    private static HttpClient Create()
    {
        // Uno por consulta y no uno para siempre: se usa una vez al día, y así no deja nada abierto el resto del tiempo.
        var client = new HttpClient { Timeout = _patience, MaxResponseContentBufferSize = 4 * 1024 * 1024 };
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
