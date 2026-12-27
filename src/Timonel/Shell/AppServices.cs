using System.Globalization;
using Microsoft.UI.Dispatching;
using Timonel.Core.Monitoring;
using Timonel.Core.Processes;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Shell;

/// <summary>
/// Las piezas de la app, montadas a mano y una sola vez. Los ViewModels viven aquí y no en las páginas, para que cambiar
/// de sección no pierda la búsqueda, el orden ni la historia de las gráficas.
/// </summary>
internal sealed class AppServices
{
    private readonly JsonFile<AppSettings> _settingsFile = new(Path.Combine(DataFolder, "settings.json"));
    private readonly AppSettings _settings;

    public AppServices(DispatcherQueue queue)
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        _settings = _settingsFile.Load();
        Heartbeat = new Heartbeat(queue);

        var monitor = new SystemMonitor(new SystemReader());
        Heartbeat.Beat += () => _ = monitor.RefreshAsync();
        Heartbeat.Paused += monitor.Pause;
        Home = new HomeViewModel(monitor, culture);
        Performance = new PerformanceViewModel(monitor, SystemReader.ProcessorName, culture);

        Guard = new ProcessGuard(_settings.ProtectedPrograms);
        History = new CloseHistory(new JsonFile<List<CloseRecord>>(Path.Combine(DataFolder, "history.json")));
        var killer = new ProcessKiller(new ProcessCloser(), Guard, History, TimeProvider.System);
        Processes = new ProcessesViewModel(new ProcessReader(), Guard, killer, Environment.ProcessorCount, culture);
    }

    /// <summary>
    /// Carpeta con los datos de la app. <c>TIMONEL_DATA</c> la cambia: la usan los UI tests para no tocar el historial del
    /// usuario.
    /// </summary>
    public static string DataFolder { get; } = Environment.GetEnvironmentVariable("TIMONEL_DATA") is { Length: > 0 } folder
        ? folder
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Timonel");

    public Heartbeat Heartbeat { get; }

    public ProcessGuard Guard { get; }

    public CloseHistory History { get; }

    public HomeViewModel Home { get; }

    public PerformanceViewModel Performance { get; }

    public ProcessesViewModel Processes { get; }

    /// <summary>Protege o desprotege un programa y lo guarda. Devuelve si se pudo guardar.</summary>
    public Task<bool> SetProtectedAsync(string imageName, bool isProtected)
    {
        Guard.SetProtected(imageName, isProtected);
        Processes.RefreshProtection();
        _settings.ProtectedPrograms = [.. Guard.ProtectedPrograms];
        return Task.Run(() => _settingsFile.Save(_settings));
    }
}
