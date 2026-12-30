using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Storage;
using Timonel.Core.Updating;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Las versiones nuevas del propio Timonel.</summary>
/// <param name="updater">Quien las busca y las descarga.</param>
/// <param name="launch">Abre el instalador.</param>
/// <param name="isInstalled">Si esta copia es la que puso el instalador: a una compilada a mano no la puede actualizar.</param>
/// <param name="settings">Los ajustes.</param>
/// <param name="save">Los guarda.</param>
/// <param name="time">El reloj.</param>
public sealed partial class AppUpdateViewModel(
    AppUpdater updater, Func<string, SetupLaunch> launch, bool isInstalled, AppSettings settings, Action save, TimeProvider time) : ObservableObject
{
    /// <summary>Cada cuánto se mira, si Timonel sigue abierto.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    private long? _lastCheck;

    /// <summary>La versión que está en marcha.</summary>
    public string VersionText => T($"Versión {updater.Current}", $"Version {updater.Current}");

    /// <summary>La que se puede instalar, o <c>null</c>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BannerText))]
    public partial AppRelease? Available { get; private set; }

    /// <summary>Cómo fue la última consulta que pidió el usuario; vacío si todavía ninguna.</summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsChecking { get; private set; }

    /// <summary>El aviso de la ventana; vacío si no hay nada nuevo o el usuario ya lo cerró para esa versión.</summary>
    public string BannerText => Available is { } release && settings.DismissedVersion != $"{release.Version}"
        ? T($"Hay una versión nueva de Timonel: {release.Version}", $"There’s a new version of Timonel: {release.Version}")
        : "";

    /// <summary>Hay una versión nueva que el usuario no había pedido buscar. Lleva el texto del aviso.</summary>
    public event Action<string>? Found;

    /// <summary>Mira sin que nadie lo pida, si está encendido y toca. Si falla se calla: ya se volverá a mirar.</summary>
    public async Task CheckAutomaticallyAsync()
    {
        if (!isInstalled || !settings.CheckForNewVersion || IsChecking || Available is not null) return;
        if (_lastCheck is { } last && time.GetElapsedTime(last) < Interval) return;

        if (!await TryCheckAsync()) return;
        _lastCheck = time.GetTimestamp();
        if (BannerText.Length > 0) Found?.Invoke(BannerText);
    }

    /// <summary>Mira porque el usuario lo ha pedido, y siempre le contesta algo.</summary>
    public async Task CheckAsync()
    {
        if (IsChecking) return;

        StatusText = "";
        bool answered = await TryCheckAsync();
        StatusText = !answered ? T("No se pudo consultar GitHub. Comprueba la conexión.", "GitHub couldn’t be reached. Check your connection.")
            : Available is null ? T("Tienes la última versión.", "You have the latest version.")
            : isInstalled ? T($"Puedes actualizar a la {Available.Version}.", $"You can update to {Available.Version}.")
            : T($"Hay una {Available.Version}. Esta copia no la puso el instalador, así que descárgala de GitHub.", $"{Available.Version} is out. This copy wasn’t installed with the installer, so download it from GitHub.");
    }

    /// <summary>Si esta copia se puede actualizar a la versión que hay.</summary>
    public bool CanUpdate => isInstalled && Available is not null;

    /// <summary>No vuelve a enseñar el aviso para esta versión. En Ajustes se sigue pudiendo actualizar.</summary>
    public void DismissBanner()
    {
        if (Available is null) return;

        settings.DismissedVersion = $"{Available.Version}";
        save();
        OnPropertyChanged(nameof(BannerText));
    }

    /// <summary>Descarga la versión nueva, la comprueba y abre su instalador.</summary>
    /// <returns>Por qué no se pudo, o vacío si el instalador está en marcha y Timonel tiene que cerrarse.</returns>
    /// <exception cref="OperationCanceledException">Se canceló la descarga.</exception>
    public async Task<string> UpdateAsync(IProgress<double> progress, CancellationToken cancellation)
    {
        try
        {
            VerifiedSetup setup = await updater.DownloadAsync(Available!, progress, cancellation);

            // Cogido mientras Windows pregunta, que es cuando alguien podría cambiarlo. Una vez en marcha, Windows ya no deja.
            SetupLaunch result = await Task.Run(() => launch(setup.Path), CancellationToken.None);
            if (result == SetupLaunch.Started) return "";
            setup.Dispose();
            return result == SetupLaunch.Denied ? T("No diste permiso, así que no ha cambiado nada.", "You didn’t give permission, so nothing has changed.")
                : T(
                    "Windows no dejó abrir el instalador, así que no ha cambiado nada. Puede que lo haya parado el antivirus. También puedes descargarlo de GitHub.",
                    "Windows didn’t allow opening the installer, so nothing has changed. Your antivirus may have stopped it. You can also download it from GitHub.");
        }
        catch (TamperedSetupException)
        {
            return T(
                "El instalador descargado no es el que se publicó, así que no se ha ejecutado. Vuelve a intentarlo.",
                "The downloaded installer isn’t the one that was published, so it wasn’t run. Try again.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return T("No se pudo descargar. Comprueba la conexión y el espacio en el disco.", "It couldn’t be downloaded. Check your connection and disk space.");
        }
    }

    private async Task<bool> TryCheckAsync()
    {
        IsChecking = true;
        try
        {
            Available = await updater.CheckAsync(CancellationToken.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            IsChecking = false;
        }
    }
}
