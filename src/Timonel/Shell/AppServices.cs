using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.Win32;
using Timonel.Core.Cleanup;
using Timonel.Core.Monitoring;
using Timonel.Core.Processes;
using Timonel.Core.Programs;
using Timonel.Core.Services;
using Timonel.Core.Startup;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using Timonel.Core.Updating;
using Timonel.Core.ViewModels;
using Timonel.Native;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>
/// Las piezas de la app, montadas a mano y una sola vez. Los ViewModels viven aquí y no en las páginas, para que cambiar
/// de sección no pierda la búsqueda, el orden ni la historia de las gráficas.
/// </summary>
internal sealed class AppServices
{
    private readonly JsonFile<AppSettings> _settingsFile;
    private readonly AppSettings _settings;

    /// <summary>Los guardados van en fila: dos a la vez se pisarían.</summary>
    private Task<bool> _saving = Task.FromResult(true);

    /// <summary>El archivo de los ajustes. El proceso elevado no lo toca.</summary>
    public static JsonFile<AppSettings> CreateSettingsFile() => new(Path.Combine(DataFolder, "settings.json"));

    /// <param name="queue">El hilo de la interfaz.</param>
    /// <param name="settingsFile">Dónde se guardan los ajustes.</param>
    /// <param name="settings">Los ajustes, ya leídos.</param>
    public AppServices(DispatcherQueue queue, JsonFile<AppSettings> settingsFile, AppSettings settings)
    {
        CultureInfo culture = CultureInfo.CurrentCulture;
        _settingsFile = settingsFile;
        _settings = settings;
        Heartbeat = new Heartbeat(queue);
        Memory = new MemoryKeeper(queue);
        Heartbeat.Paused += Memory.ReleaseSoon;
#if DEBUG
        RecycleBin = TestFolder is { } data ? new TestRecycleBin(Path.Combine(data, "papelera")) : new RecycleBin(() => MainWindowHandle);
#else
        RecycleBin = new RecycleBin(() => MainWindowHandle);
#endif

        var system = new SystemMonitor(new SystemReader());
        Heartbeat.Beat += () => _ = system.RefreshAsync();
        Heartbeat.Paused += system.Pause;
        Home = new HomeViewModel(system, culture);
        Performance = new PerformanceViewModel(system, SystemReader.ProcessorName, culture);

        Guard = new ProcessGuard(_settings.ProtectedPrograms);
        var historyFile = new JsonFile<List<CloseRecord>>(Path.Combine(DataFolder, "history.json"));
        History = new CloseHistory(historyFile);
        var programs = new DevPrograms(_settings.DevPrograms);
        var killer = new ProcessKiller(
            new ProcessCloser(), Guard, History, TimeProvider.System,
            IsWingetFake ? ElevatedCloser.WithoutPermission() : ElevatedCloser.AsAdministrator(() => MainWindowHandle));
        Monitor = new ProcessMonitor(new DevProcessReader(new ProcessReader(), new LaunchReader(), programs), Environment.ProcessorCount);
        Processes = new ProcessesViewModel(Monitor, Guard, killer, _settings, culture);
        var services = new ServiceReader();
        var servicesFile = new JsonFile<List<ServiceChange>>(Path.Combine(DataFolder, "services.json"));
        var manager = new ServiceManager(services, new ServiceElevator(() => MainWindowHandle), servicesFile, TimeProvider.System);
        Services = new ServicesViewModel(services, manager, Monitor, culture);

        Connections = new ConnectionsViewModel(new ConnectionReader(), Monitor, TrafficMeter, TimeProvider.System, culture);
        CollectWhilePaused(queue);

        Startup = new StartupViewModel(StartupList, Monitor, culture);

        TextScale.Follow(queue, factor =>
        {
            foreach (IScaledColumns columns in (IScaledColumns[])[Processes.Columns, Connections.Columns, Services.Columns, Startup.Columns]) columns.Scale = factor;
        });

        Cleanup = new CleanupViewModel(
            () => CleanupCategory.All(TestFolder is { } test ? new CleanupFolders(Path.Combine(test, "temp"), Path.Combine(test, "local")) : CleanupFolders.OfThisUser),
            RecycleBin, new ProcessReader(), TimeProvider.System, culture);
        LargeFiles = new LargeFilesViewModel(TestFolder is { } folder ? new LargeFileFinder(folder, []) : LargeFileFinder.OfThisComputer, RecycleBin, culture);

        var updatesFile = new JsonFile<List<UpdateRecord>>(Path.Combine(DataFolder, "updates.json"));
        UpdateHistory = new UpdateHistory(updatesFile);

        // Ya están leídos los cuatro.
        DataWarning = DescribeData(
            (T("los ajustes", "the settings"), settingsFile),
            (T("el historial de cierres", "the history of closed programs"), historyFile),
            (T("los cambios hechos en servicios", "the changes made to services"), servicesFile),
            (T("el historial de actualizaciones", "the update history"), updatesFile));
        var winget = new WingetClient(WingetPath);
        var permission = new SinglePermission(
            IsWingetFake ? ElevatedWinget.WithoutPermission() : ElevatedWinget.AsAdministrator(() => MainWindowHandle), _settings);
        Updates = new UpdatesViewModel(winget, ProgramWorker, permission, UpdateHistory, _settings, () => _ = SaveAsync(), TimeProvider.System, culture);
        Installed = new InstalledViewModel(winget, ProgramWorker, FindLeftovers, _settings, TimeProvider.System, culture);
        Catalogue = new CatalogueViewModel(winget, ProgramWorker, permission, Installed, _settings);
        AppUpdate = CreateAppUpdate();
        UpdateReminder = new UpdateReminder(new UpdateWatch(Updates, _settings, TimeProvider.System), AppUpdate, _settings, Heartbeat, queue);

        Watch = new DevelopmentWatch(this, _settings, killer, queue);
        Settings = new SettingsViewModel(_settings, programs, new OwnStartup(UserRegistry, Environment.ProcessPath!), () =>
        {
            Watch.Apply();
            UpdateReminder.Apply();
            ApplyTray();
            _ = SaveAsync();
        }, Monitor, Guard);
    }

    /// <summary>Minimizada, medir la red es lo único que sigue: se recoge de vez en cuando y sin pintar nada.</summary>
    private void CollectWhilePaused(DispatcherQueue queue)
    {
        DispatcherQueueTimer timer = queue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(10);
        timer.Tick += (_, _) =>
        {
            if (Heartbeat.IsRunning || !(Connections.IsMeasuring || Connections.IsStarting)) timer.Stop();
            else _ = Connections.CollectAsync();
        };
        Heartbeat.Paused += () =>
        {
            if (Connections.IsMeasuring || Connections.IsStarting) timer.Start();
        };
    }

    /// <summary>
    /// Carpeta con los datos de la app. <c>TIMONEL_DATA</c> la cambia: la usan los UI tests para no tocar el historial del
    /// usuario.
    /// </summary>
    public static string DataFolder { get; } = Environment.GetEnvironmentVariable("TIMONEL_DATA") is { Length: > 0 } folder
        ? folder
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Timonel");

    /// <summary>
    /// Lo que se abre con Windows. En los UI tests, <c>TIMONEL_REGISTRY</c> es una clave de prueba: así no cambian el
    /// arranque de quien los lanza, ni ven sus tareas programadas.
    /// </summary>
    private StartupList StartupList
    {
        get
        {
#if DEBUG
            if (Environment.GetEnvironmentVariable("TIMONEL_REGISTRY") is { Length: > 0 } key)
            {
                RegistryKey root = Registry.CurrentUser.CreateSubKey(key);
                return new StartupList(UserRegistry, root.CreateSubKey("machine"), Path.Combine(DataFolder, "inicio"), "", null, _ => StartupExit.Cancelled);
            }
#endif
            return StartupList.OfThisComputer(() => MainWindowHandle);
        }
    }

    /// <summary>El registro de este usuario, o el de prueba.</summary>
    private static RegistryKey UserRegistry =>
#if DEBUG
        Environment.GetEnvironmentVariable("TIMONEL_REGISTRY") is { Length: > 0 } key ? Registry.CurrentUser.CreateSubKey($@"{key}\user") :
#endif
        Registry.CurrentUser;

    /// <summary>
    /// Quien mide la red. En los UI tests corre sin permiso, y <c>TIMONEL_TRAFFIC</c> pone en su lugar uno de mentira.
    /// </summary>
    private TrafficMeter TrafficMeter =>
#if DEBUG
        IsWingetFake ? TrafficMeter.WithoutPermission(Environment.GetEnvironmentVariable("TIMONEL_TRAFFIC") is { Length: > 0 } fake ? fake : null) :
#endif
        TrafficMeter.AsAdministrator(() => MainWindowHandle);

    /// <summary>
    /// Las versiones nuevas de Timonel. En los UI tests, <c>TIMONEL_RELEASES</c> es una carpeta que hace de GitHub; sin ella no
    /// se pregunta a nadie.
    /// </summary>
    private AppUpdateViewModel CreateAppUpdate()
    {
        Version version = typeof(AppServices).Assembly.GetName().Version!;
        string downloads = Path.Combine(DataFolder, "update");
#if DEBUG
        if (TestFolder is not null)
        {
            string releases = Environment.GetEnvironmentVariable("TIMONEL_RELEASES") ?? DataFolder;
            return new AppUpdateViewModel(new AppUpdater(new TestReleases(releases), version, downloads, FinalPath.Of), TestReleases.Launch, true, _settings, () => _ = SaveAsync(), TimeProvider.System);
        }
#endif

        // El desinstalador solo está en la copia que puso el instalador.
        bool isInstalled = File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));
        return new AppUpdateViewModel(new AppUpdater(new GitHubReleases(), version, downloads, FinalPath.Of), GitHubReleases.Launch, isInstalled, _settings, () => _ = SaveAsync(), TimeProvider.System);
    }

    /// <summary>El winget que usa el proceso elevado.</summary>
    public static string? ElevatedWingetPath => IsWingetFake ? WingetPath : PackagedWinget.Find();

    /// <summary>
    /// El winget de Windows. Solo en las compilaciones de desarrollo se puede cambiar, para que los UI tests no actualicen
    /// de verdad los programas de quien los lanza.
    /// </summary>
    private static string WingetPath =>
#if DEBUG
        Environment.GetEnvironmentVariable("TIMONEL_WINGET") is { Length: > 0 } path ? path :
#endif
        WingetClient.DefaultPath;

    /// <summary>Con un winget de mentira no hace falta permiso para nada.</summary>
    private static bool IsWingetFake => WingetPath != WingetClient.DefaultPath;

    /// <summary>La única carpeta que tocan los UI tests: ahí guardan, limpian y buscan. Fuera de ellos, <c>null</c>.</summary>
    public static string? TestFolder => IsWingetFake ? DataFolder : null;

    /// <summary>Dónde se buscan restos. Con un winget de mentira, en carpetas de mentira.</summary>
    private static ProgramFolders LeftoverFolders =>
        IsWingetFake ? new ProgramFolders(Path.Combine(DataFolder, "restos"), "", "", "", "", "") : ProgramFolders.OfThisComputer;

    /// <summary>Lo que hay que contar de los archivos de datos, o vacío si se leyeron bien.</summary>
    public string DataWarning { get; }

    public Heartbeat Heartbeat { get; }

    public MemoryKeeper Memory { get; }

    public ProcessMonitor Monitor { get; }

    public ProcessGuard Guard { get; }

    public CloseHistory History { get; }

    public DevelopmentWatch Watch { get; }

    public UpdateReminder UpdateReminder { get; }

    /// <summary>Las versiones nuevas de Timonel.</summary>
    public AppUpdateViewModel AppUpdate { get; }

    /// <summary>Enseña la versión nueva y, si el usuario quiere, la instala. Lo pone la ventana.</summary>
    public Action? ShowAppUpdate { get; set; }

    public HomeViewModel Home { get; }

    public PerformanceViewModel Performance { get; }

    public ProcessesViewModel Processes { get; }

    public ServicesViewModel Services { get; }

    public ConnectionsViewModel Connections { get; }

    public StartupViewModel Startup { get; }

    public CleanupViewModel Cleanup { get; }

    public LargeFilesViewModel LargeFiles { get; }

    public IRecycleBin RecycleBin { get; }

    /// <summary>Quien actualiza, instala y desinstala, de uno en uno.</summary>
    public ProgramWorker ProgramWorker { get; } = new();

    public UpdatesViewModel Updates { get; }

    public CatalogueViewModel Catalogue { get; }

    public InstalledViewModel Installed { get; }

    public UpdateHistory UpdateHistory { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>El icono y los avisos. Lo pone la ventana cuando existe.</summary>
    public Notifier? Notifier { get; set; }

    /// <summary>Deja puesto el icono de la bandeja, o lo quita, según los ajustes.</summary>
    public void ApplyTray() => Notifier?.Keep(_settings.KeepInTray);

    /// <summary>La ventana de la app, o 0 si todavía no existe.</summary>
    public nint MainWindowHandle { get; set; }

    /// <summary>Protege o desprotege unos nombres y lo guarda. Devuelve si se pudo guardar.</summary>
    public Task<bool> SetProtectedAsync(string[] names, bool isProtected)
    {
        foreach (string name in names) Guard.SetProtected(name, isProtected);
        Processes.RefreshProtection();
        _settings.ProtectedPrograms = [.. Guard.ProtectedNames];
        return SaveAsync();
    }

    private static string DescribeData(params (string Name, IDataFile File)[] files)
    {
        var lines = new List<string>();
        string[] unreadable = [.. files.Where(f => f.File.IsUnreadable).Select(f => f.Name)];
        if (unreadable.Length > 0)
        {
            lines.Add(T(
                $"No se ha podido leer: {Texts.List(unreadable)}. Lo guardado sigue intacto, pero lo que cambies ahí ahora no se guardará. Para arreglarlo, cierra Timonel del todo y vuelve a abrirlo.",
                $"Couldn’t read: {Texts.List(unreadable)}. What was saved is still intact, but changes you make there now won’t be saved. To fix it, close Timonel completely and open it again."));
        }

        foreach ((string name, IDataFile file) in files)
        {
            if (file.DamagedCopy is { } copy)
                lines.Add(T($"Se ha empezado de cero con {name}: el archivo estaba dañado. El anterior quedó en {copy}", $"Starting from scratch with {name}: the file was damaged. The old one is in {copy}"));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static IReadOnlyList<Leftover> FindLeftovers(IReadOnlyList<InstalledProgram> removed, IReadOnlyList<InstalledProgram> remaining) =>
        LeftoverFinder.Find(removed, remaining, new ProcessReader().Read().Processes.Select(p => p.Path).OfType<string>(), LeftoverFolders);

    private Task<bool> SaveAsync()
    {
        // El texto se saca aquí, en el hilo de la interfaz, que es el único que cambia los ajustes.
        string text = _settingsFile.Serialize(_settings);
        return _saving = _saving.ContinueWith(_ => _settingsFile.SaveText(text), TaskScheduler.Default);
    }
}
