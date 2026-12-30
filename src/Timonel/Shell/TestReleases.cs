#if DEBUG
using System.Diagnostics;
using Timonel.Core.Updating;

namespace Timonel.Shell;

/// <summary>Versiones de mentira para los UI tests: una carpeta con <c>latest.json</c> y los archivos que nombra.</summary>
internal sealed class TestReleases(string folder) : IReleaseSource
{
    public async Task<string?> GetLatestAsync(CancellationToken cancellation)
    {
        string path = Path.Combine(folder, "latest.json");
        return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellation) : null;
    }

    public Task<string> GetTextAsync(Uri address, CancellationToken cancellation) => File.ReadAllTextAsync(PathOf(address), cancellation);

    public async Task DownloadAsync(Uri address, Stream target, IProgress<double> progress, CancellationToken cancellation)
    {
        await using FileStream file = File.OpenRead(PathOf(address));
        await file.CopyToAsync(target, cancellation);
        progress.Report(100);
    }

    /// <summary>Lo ejecuta de verdad, pero sin permisos: es un programa inofensivo que pone la prueba.</summary>
    public static SetupLaunch Launch(string setup)
    {
        using Process? process = Process.Start(new ProcessStartInfo(setup) { UseShellExecute = false, CreateNoWindow = true });
        return process is not null ? SetupLaunch.Started : SetupLaunch.Failed;
    }

    private string PathOf(Uri address) => Path.Combine(folder, Path.GetFileName(address.LocalPath));
}
#endif
