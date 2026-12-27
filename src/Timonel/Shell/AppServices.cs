using System.Globalization;
using Microsoft.UI.Dispatching;
using Timonel.Core.Monitoring;
using Timonel.Core.Processes;
using Timonel.Core.Programs;
using Timonel.Core.Services;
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

    /// <summary>Los guardados van en fila: dos a la vez se pisarían.</summary>
    private Task<bool> _saving = Task.FromResult(true);

    public AppServices(DispatcherQueue queue)
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        _settings = _settingsFile.Load();
        Heartbeat = new Heartbeat(queue);

        var system = new SystemMonitor(new SystemReader());
        Heartbeat.Beat += () => _ = system.RefreshAsync();
        Heartbeat.Paused += system.Pause;
        Home = new HomeViewModel(system, culture);
        Performance = new PerformanceViewModel(system, SystemReader.ProcessorName, culture);

        Guard = new ProcessGuard(_settings.ProtectedPrograms);
        History = new CloseHistory(new JsonFile<List<CloseRecord>>(Path.Combine(DataFolder, "history.json")));
        var programs = new DevPrograms(_settings.DevPrograms);
        var killer = new ProcessKiller(new ProcessCloser(), Guard, History, TimeProvider.System);
        Monitor = new ProcessMonitor(new DevProcessReader(new ProcessReader(), new LaunchReader(), programs), Environment.ProcessorCount);
        Processes = new ProcessesViewModel(Monitor, Guard, killer, _settings, culture);
        var services = new ServiceReader();
        var manager = new ServiceManager(
            services, new ServiceElevator(() => MainWindowHandle),
            new JsonFile<List<ServiceChange>>(Path.Combine(DataFolder, "services.json")), TimeProvider.System);
        Services = new ServicesViewModel(services, manager, Monitor, culture);
        Updates = new UpdateHistory(new JsonFile<List<UpdateRecord>>(Path.Combine(DataFolder, "updates.json")));
        Programs = new ProgramsViewModel(new WingetClient(WingetPath), Updates, _settings, () => _ = SaveAsync(), TimeProvider.System, culture);
        Watch = new DevelopmentWatch(this, _settings, killer, queue);
        Settings = new SettingsViewModel(_settings, programs, () =>
        {
            Watch.Apply();
            _ = SaveAsync();
        });
    }

    /// <summary>
    /// Carpeta con los datos de la app. <c>TIMONEL_DATA</c> la cambia: la usan los UI tests para no tocar el historial del
    /// usuario.
    /// </summary>
    public static string DataFolder { get; } = Environment.GetEnvironmentVariable("TIMONEL_DATA") is { Length: > 0 } folder
        ? folder
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Timonel");

    /// <summary>
    /// El winget de Windows. Solo en las compilaciones de desarrollo se puede cambiar, para que los UI tests no actualicen
    /// de verdad los programas de quien los lanza.
    /// </summary>
    private static string WingetPath =>
#if DEBUG
        Environment.GetEnvironmentVariable("TIMONEL_WINGET") is { Length: > 0 } path ? path :
#endif
        WingetClient.DefaultPath;

    public Heartbeat Heartbeat { get; }

    public ProcessMonitor Monitor { get; }

    public ProcessGuard Guard { get; }

    public CloseHistory History { get; }

    public DevelopmentWatch Watch { get; }

    public HomeViewModel Home { get; }

    public PerformanceViewModel Performance { get; }

    public ProcessesViewModel Processes { get; }

    public ServicesViewModel Services { get; }

    public ProgramsViewModel Programs { get; }

    public UpdateHistory Updates { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>La ventana de la app, o 0 si todavía no existe.</summary>
    public nint MainWindowHandle { get; set; }

    /// <summary>Protege o desprotege unos nombres y lo guarda. Devuelve si se pudo guardar.</summary>
    public Task<bool> SetProtectedAsync(IEnumerable<string> names, bool isProtected)
    {
        foreach (string name in names) Guard.SetProtected(name, isProtected);
        Processes.RefreshProtection();
        _settings.ProtectedPrograms = [.. Guard.ProtectedNames];
        return SaveAsync();
    }

    private Task<bool> SaveAsync()
    {
        // El texto se saca aquí, en el hilo de la interfaz, que es el único que cambia los ajustes.
        string text = _settingsFile.Serialize(_settings);
        return _saving = _saving.ContinueWith(_ => _settingsFile.SaveText(text), TaskScheduler.Default);
    }
}
