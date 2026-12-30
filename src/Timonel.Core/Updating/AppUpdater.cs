using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace Timonel.Core.Updating;

/// <summary>De dónde salen las versiones publicadas.</summary>
public interface IReleaseSource
{
    /// <summary>Lo que dice de la última, o <c>null</c> si no hay ninguna publicada.</summary>
    /// <exception cref="IOException">No se pudo preguntar.</exception>
    Task<string?> GetLatestAsync(CancellationToken cancellation);

    /// <summary>Lee un archivo de texto pequeño.</summary>
    /// <exception cref="IOException">No se pudo leer.</exception>
    Task<string> GetTextAsync(Uri address, CancellationToken cancellation);

    /// <summary>Descarga un archivo.</summary>
    /// <exception cref="IOException">No se pudo descargar entero.</exception>
    Task DownloadAsync(Uri address, Stream target, IProgress<double> progress, CancellationToken cancellation);
}

/// <summary>El instalador descargado no es el que se publicó.</summary>
public sealed class TamperedSetupException() : Exception("El SHA-256 del instalador no coincide.");

/// <summary>
/// Un instalador comprobado, que sigue abierto para que nadie pueda cambiarlo entre la comprobación y el momento de
/// ejecutarlo: se va a ejecutar como administrador, y Windows enseñaría la pregunta de siempre.
/// </summary>
public sealed class VerifiedSetup(string path, FileStream lease) : IDisposable
{
    public string Path { get; } = path;

    public void Dispose() => lease.Dispose();
}

/// <summary>En qué quedó abrir el instalador.</summary>
public enum SetupLaunch
{
    Started,

    /// <summary>El usuario no dio permiso.</summary>
    Denied,

    /// <summary>Windows no lo dejó abrir: un antivirus, una directiva o el propio archivo.</summary>
    Failed,
}

/// <summary>Busca versiones nuevas de Timonel y deja listo su instalador.</summary>
/// <param name="source">De dónde salen.</param>
/// <param name="current">La versión que está en marcha.</param>
/// <param name="folder">Dónde se descargan. Es solo para esto: se vacía antes de cada descarga.</param>
/// <param name="locate">
/// Dónde está de verdad un archivo abierto. La ruta con la que se abrió puede pasar por un enlace que alguien cambie después de
/// comprobarlo, y entonces se ejecutaría otro. <c>null</c> si no se sabe.
/// </param>
public sealed class AppUpdater(IReleaseSource source, Version current, string folder, Func<SafeFileHandle, string?> locate)
{
    public Version Current { get; } = new(current.Major, current.Minor, Math.Max(0, current.Build));

    /// <summary>La última versión si es más nueva que esta, o <c>null</c>. Nunca ofrece una anterior.</summary>
    /// <exception cref="IOException">No se pudo preguntar.</exception>
    public async Task<AppRelease?> CheckAsync(CancellationToken cancellation) =>
        await source.GetLatestAsync(cancellation) is { } json && AppRelease.Parse(json) is { } release && release.Version > Current ? release : null;

    /// <summary>Descarga un instalador y comprueba que es el que se publicó.</summary>
    /// <exception cref="IOException">No se pudo descargar.</exception>
    /// <exception cref="TamperedSetupException">No es el que se publicó. Ya está borrado.</exception>
    public async Task<VerifiedSetup> DownloadAsync(AppRelease release, IProgress<double> progress, CancellationToken cancellation)
    {
        Clear();

        // Una carpeta nueva cada vez, con un nombre que nadie puede adivinar para dejar algo dentro.
        string target = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, Guid.NewGuid().ToString("N"))).FullName, Path.GetFileName(release.Setup.LocalPath));
        await using (var file = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await source.DownloadAsync(release.Setup, file, progress, cancellation);

        // Se abre antes de comprobarlo y no se suelta: desde aquí se puede leer y ejecutar, pero no cambiar.
        var lease = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            string? expected = AppRelease.ParseHash(await source.GetTextAsync(release.Hash, cancellation));
            string actual = Convert.ToHexString(await SHA256.HashDataAsync(lease, cancellation));
            if (expected != actual) throw new TamperedSetupException();
            return new VerifiedSetup(locate(lease.SafeFileHandle) ?? throw new IOException(target), lease);
        }
        catch
        {
            await lease.DisposeAsync();
            Clear();
            throw;
        }
    }

    /// <summary>Borra lo descargado. Lo que siga en marcha se queda para la próxima.</summary>
    private void Clear()
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
