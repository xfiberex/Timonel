using System.Globalization;
using Timonel.Core.Processes;
using Timonel.Core.Services;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

public sealed class ServicesTests : IDisposable
{
    private const string Sql = "MSSQL$SQLEXPRESS";

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-services").FullName;
    private readonly FakeServices _windows = new();
    private readonly ServiceManager _manager;

    public ServicesTests() => _manager = CreateManager();

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("MSSQL$SQLEXPRESS", ServiceFamily.SqlServer)]
    [InlineData("sqlwriter", ServiceFamily.SqlServer)]
    [InlineData("postgresql-x64-17", ServiceFamily.PostgreSql)]
    [InlineData("MySQL80", ServiceFamily.MySql)]
    [InlineData("MongoDB", ServiceFamily.MongoDb)]
    [InlineData("Redis", ServiceFamily.Redis)]
    [InlineData("com.docker.service", ServiceFamily.Docker)]
    [InlineData("W3SVC", ServiceFamily.Iis)]
    public void Catalogue_KnowsTheServicesOfEachEngine(string name, ServiceFamily expected) =>
        Assert.Equal(expected, DevServices.Classify(name));

    /// <summary>El primero es real: el servicio de los mandos de juego contiene «Redis».</summary>
    [Theory]
    [InlineData("GameInputRedistService")]
    [InlineData("MySQLRouter")]
    [InlineData("MSSQL$")]
    [InlineData("Spooler")]
    [InlineData("")]
    public void Catalogue_NeverMatchesPartOfAName(string name) => Assert.Null(DevServices.Classify(name));

    [Fact]
    public void Command_SurvivesTheTripToTheElevatedProcess()
    {
        foreach (ServiceCommand command in new[]
        {
            ServiceCommand.Create(ServiceVerb.Restart, Sql)!,
            ServiceCommand.Create(ServiceVerb.SetStartMode, "postgresql-x64-17", StartMode.AutomaticDelayed)!,
        })
        {
            Assert.Equal((command, ServiceExit.Accepted), ServiceCommand.Parse(command.ToArguments()));
        }
    }

    /// <summary>Lo que recibe un proceso con permisos de administrador viene de fuera: aquí se rechaza.</summary>
    [Theory]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "rpcss")]
    [InlineData(ServiceExit.NotAllowed, "--service", "SetStartMode", "mpssvc", "Disabled")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "webthreatdefusersvc_691b0")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "webthreatdefusersvc_1A2B3")]
    [InlineData(ServiceExit.NotAllowed, "--service", "SetStartMode", "WpnUserService_691b0", "Manual")]
    [InlineData(ServiceExit.NotAllowed, "--service", "SetStartMode", "WpnUserService_691B0", "Manual")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "WinDefend")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", "MSSQL$A\" Stop \"Spooler")]
    [InlineData(ServiceExit.NotAllowed, "--service", "Stop", @"MSSQL$A\")]
    [InlineData(ServiceExit.BadRequest, "--service", "Delete", "MSSQLSERVER")]
    [InlineData(ServiceExit.BadRequest, "--service", "1", "MSSQLSERVER")]
    [InlineData(ServiceExit.BadRequest, "--service", "Stop")]
    [InlineData(ServiceExit.BadRequest, "--service", "Stop", "MSSQLSERVER", "Disabled")]
    [InlineData(ServiceExit.BadRequest, "--service", "SetStartMode", "MSSQLSERVER")]
    [InlineData(ServiceExit.BadRequest, "--service", "SetStartMode", "MSSQLSERVER", "Unknown")]
    [InlineData(ServiceExit.BadRequest, "--service", "SetStartMode", "MSSQLSERVER", "0")]
    [InlineData(ServiceExit.BadRequest, "Stop", "MSSQLSERVER", "x")]
    public void ElevatedProcess_ChecksEverythingAgain(ServiceExit expected, params string[] arguments)
    {
        (ServiceCommand? command, ServiceExit problem) = ServiceCommand.Parse(arguments);

        Assert.Null(command);
        Assert.Equal(expected, problem);
    }

    [Fact]
    public void Snapshot_AddsUpTheWholeProcessTree()
    {
        ProcessSnapshot[] processes =
        [
            Process(10, parent: 1, started: 5, megabytes: 8),
            Process(11, parent: 10, started: 6, megabytes: 100, 5432),
            Process(12, parent: 11, started: 7, megabytes: 20),

            // Más viejo que su «padre»: el 10 era antes el número de otro.
            Process(13, parent: 10, started: 2, megabytes: 999, 80),
        ];
        ServiceSnapshot service = Assert.Single(ServiceSnapshot.From(
            [new("postgresql-x64-17", "PostgreSQL", ServiceState.Running, 10), new("Spooler", "Cola", ServiceState.Running, 13)],
            _ => StartMode.Manual, processes));

        Assert.Equal(128ul * 1024 * 1024, service.MemoryBytes);
        Assert.Equal([5432], service.Ports);
    }

    [Fact]
    public void Snapshot_StoppedService_HasNoMemoryInsteadOfZero() =>
        Assert.Null(Assert.Single(ServiceSnapshot.From([new("Redis", "Redis", ServiceState.Stopped, 0)], _ => StartMode.Manual, [])).MemoryBytes);

    [Fact]
    public void Stop_IsNotEvenAskedWhenSomethingDependsOnIt()
    {
        _windows.Dependents = ["Agente SQL"];
        ServiceReport report = _manager.Control(ServiceVerb.Stop, Sql);

        Assert.Equal(ServiceOutcome.Blocked, report.Outcome);
        Assert.Contains("Agente SQL", ServiceMessages.Describe(ServiceVerb.Stop, report));
        Assert.Empty(_windows.Asked);
    }

    [Fact]
    public void Start_DisabledService_IsExplainedWithoutAskingForPermission()
    {
        _windows.Mode = StartMode.Disabled;

        Assert.Equal(ServiceOutcome.Disabled, _manager.Control(ServiceVerb.Start, Sql).Outcome);
        Assert.Empty(_windows.Asked);
    }

    [Theory]
    [InlineData(ServiceExit.Accepted, ServiceOutcome.Done)]
    [InlineData(ServiceExit.Cancelled, ServiceOutcome.Cancelled)]
    [InlineData(ServiceExit.HasDependents, ServiceOutcome.Blocked)]
    [InlineData(ServiceExit.NotAllowed, ServiceOutcome.Refused)]
    public void Control_ReportsWhatHappened(ServiceExit exit, ServiceOutcome expected)
    {
        _windows.Exit = exit;

        Assert.Equal(expected, _manager.Control(ServiceVerb.Stop, Sql).Outcome);
    }

    [Fact]
    public void StartMode_IsRememberedUntilItIsBackWhereItWas()
    {
        _windows.Mode = StartMode.Automatic;
        _manager.SetStartMode(Sql, "SQL Server", StartMode.Manual);
        _manager.SetStartMode(Sql, "SQL Server", StartMode.Disabled);

        // Lo original es lo que había antes de Timonel, no el paso intermedio, y sobrevive a cerrar la app.
        ServiceChange change = Assert.Single(CreateManager().Changes);
        Assert.Equal((StartMode.Automatic, StartMode.Disabled), (change.Original, change.Current));

        _manager.SetStartMode(Sql, "SQL Server", StartMode.Automatic);
        Assert.Empty(_manager.Changes);
    }

    [Fact]
    public void StartMode_ThatDidNotStick_IsNotRemembered()
    {
        _windows.Mode = StartMode.Automatic;
        _windows.IgnoresChanges = true;

        Assert.Equal(ServiceOutcome.Refused, _manager.SetStartMode(Sql, "SQL Server", StartMode.Manual).Outcome);
        Assert.Empty(_manager.Changes);
    }

    /// <summary>El cambio son dos pasos en Windows, y puede fallar el segundo.</summary>
    [Theory]
    [InlineData(StartMode.Automatic, ServiceOutcome.Partial, "ha quedado en «Con Windows»")]
    [InlineData(StartMode.AutomaticDelayed, ServiceOutcome.Done, "un par de minutos después")]
    public void StartMode_ThatChangedDespiteTheAnswer_IsRemembered(StartMode after, ServiceOutcome expected, string message)
    {
        _windows.Mode = StartMode.Manual;
        (_windows.Exit, _windows.Halfway) = (ServiceExit.Refused, () => _windows.Mode = after);
        ServiceReport report = _manager.SetStartMode(Sql, "SQL Server", StartMode.AutomaticDelayed);

        Assert.Equal(expected, report.Outcome);
        Assert.Contains(message, ServiceMessages.DescribeStart(StartMode.AutomaticDelayed, report));
        ServiceChange change = Assert.Single(_manager.Changes);
        Assert.Equal((StartMode.Manual, after), (change.Original, change.Current));
    }

    [Theory]
    [InlineData(ServiceVerb.Restart, ServiceExit.Refused, ServiceState.Changing, ServiceOutcome.StoppedOnly)]
    [InlineData(ServiceVerb.Restart, ServiceExit.Disabled, ServiceState.Stopped, ServiceOutcome.StoppedOnly)]
    [InlineData(ServiceVerb.Restart, ServiceExit.Refused, ServiceState.Running, ServiceOutcome.Refused)]
    [InlineData(ServiceVerb.Stop, ServiceExit.Refused, ServiceState.Stopped, ServiceOutcome.Done)]
    [InlineData(ServiceVerb.Stop, ServiceExit.Refused, ServiceState.Changing, ServiceOutcome.StillChanging)]
    [InlineData(ServiceVerb.Start, ServiceExit.Refused, ServiceState.Running, ServiceOutcome.Done)]
    [InlineData(ServiceVerb.Restart, ServiceExit.Cancelled, ServiceState.Running, ServiceOutcome.Cancelled)]
    public void Control_LooksAtTheService_BeforeSayingThatNothingHappened(ServiceVerb verb, ServiceExit exit, ServiceState after, ServiceOutcome expected)
    {
        (_windows.Exit, _windows.Halfway) = (exit, () => _windows.State = after);

        Assert.Equal(expected, _manager.Control(verb, Sql).Outcome);
    }

    [Fact]
    public async Task ViewModel_KeepsTheRowsInPlaceWhenTheirStateChanges()
    {
        var viewModel = new ServicesViewModel(_windows, _manager, new ProcessMonitor(new NoProcesses(), 4), CultureInfo.GetCultureInfo("es-ES"));
        Assert.True(viewModel.IsLoading);
        await viewModel.RefreshAsync();
        Assert.False(viewModel.IsLoading);
        ServiceRow row = viewModel.Rows[0];
        Assert.Equal(["SQL Server", "Redis"], viewModel.Rows.Select(r => r.DisplayName));
        Assert.Equal("SQL Server, En marcha, tipo de inicio Con Windows", row.ToString());

        await viewModel.ControlAsync(row, ServiceVerb.Stop);
        Assert.Same(row, viewModel.Rows[0]);
        Assert.Equal("Detenido", row.StateText);
        Assert.Equal("", viewModel.Working);
    }

    [Fact]
    public void Refusal_SaysWhereElseToTry()
    {
        var refused = new ServiceReport(ServiceOutcome.Refused, []);

        Assert.All([ServiceMessages.Describe(ServiceVerb.Stop, refused), ServiceMessages.DescribeStart(StartMode.Manual, refused)], m => Assert.Contains("services.msc", m));
    }

    /// <summary>El archivo lo puede escribir cualquiera: lo que se enseña sale de Windows.</summary>
    [Fact]
    public async Task ViewModel_OffersToUndoOnlyWhatWindowsConfirms()
    {
        WriteChanges(
            new("spooler", "SQL Server", StartMode.Disabled, StartMode.Automatic, DateTimeOffset.Now),
            new("no-existe", "SQL Server", StartMode.Disabled, StartMode.Automatic, DateTimeOffset.Now),
            new("Redis", "Redis", StartMode.Automatic, StartMode.Disabled, DateTimeOffset.Now));
        ServiceManager manager = CreateManager();
        var viewModel = new ServicesViewModel(_windows, manager, new ProcessMonitor(new NoProcesses(), 4), CultureInfo.GetCultureInfo("es-ES"));
        await viewModel.RefreshAsync();

        ServiceChange change = Assert.Single(viewModel.Changes);
        Assert.Equal(("Spooler", "Cola"), (change.Name, change.DisplayName));
        Assert.Equal(change, Assert.Single(await viewModel.ReadChangesAsync()));

        // Lo que no se enseña no se borra: puede volver a cuadrar.
        Assert.Equal(3, CreateManager().Changes.Count);

        // Y al deshacer se va la entrada, aunque en el archivo estuviera escrita con otras mayúsculas.
        await viewModel.SetStartModeAsync(change.Name, change.DisplayName, change.Original);
        Assert.DoesNotContain(manager.Changes, c => c.Name.Equals("Spooler", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ViewModel_UndoesWhatItChanged()
    {
        var viewModel = new ServicesViewModel(_windows, _manager, new ProcessMonitor(new NoProcesses(), 4), CultureInfo.GetCultureInfo("es-ES"));
        await viewModel.SetStartModeAsync(Sql, "SQL Server", StartMode.Manual);
        ServiceChange change = Assert.Single(viewModel.Changes);
        Assert.Equal((Sql, "SQL Server", StartMode.Automatic), (change.Name, change.DisplayName, change.Original));

        // Si se cambió desde fuera, ya no es lo que dejó Timonel.
        _windows.Mode = StartMode.Disabled;
        Assert.Empty(await viewModel.ReadChangesAsync());
        _windows.Mode = StartMode.Manual;
        Assert.Single(await viewModel.ReadChangesAsync());

        await viewModel.SetStartModeAsync(change.Name, change.DisplayName, change.Original);
        Assert.Equal(StartMode.Automatic, _windows.Mode);
        Assert.Empty(viewModel.Changes);
    }

    /// <summary>Contra el Windows real, comparado con lo que dice PowerShell a través de .NET: EventLog existe siempre.</summary>
    [Fact]
    public void Reader_ReadsRealServices()
    {
        var reader = new ServiceReader();
        ServiceEntry eventLog = Assert.Single(reader.ReadAll(), s => s.Name.Equals("EventLog", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(ServiceState.Running, eventLog.State);
        Assert.True(eventLog.ProcessId > 0);
        Assert.Equal(ServiceState.Running, reader.ReadState("EventLog"));
        Assert.Equal(StartMode.Automatic, reader.ReadStartMode("EventLog"));
        Assert.NotEmpty(reader.ReadRunningDependents("http"));
        Assert.Null(reader.ReadState("timonel-no-existe"));
        Assert.Equal(StartMode.Unknown, reader.ReadStartMode("timonel-no-existe"));
    }

    [Fact]
    public void Worker_RefusesWhatWindowsDependsOn() =>
        Assert.Equal(ServiceExit.NotAllowed, ServiceWorker.Run(["--service", "Stop", "RpcSs"]));

    [Theory]
    [InlineData("Spooler", false, false)]
    [InlineData("WpnUserService_691b0", false, true)]
    [InlineData("WpnUserService_691B0", false, true)]
    [InlineData("webthreatdefusersvc_691B0", true, true)]
    [InlineData("MSSQL$PRUEBAS_2019", false, false)]
    [InlineData("WinDefend", true, false)]
    public void Rules_TellApartWhatIsEssentialAndWhatIsPerSession(string name, bool isEssential, bool isPerSession)
    {
        Assert.Equal(isEssential, ServiceRules.IsEssential(name));
        Assert.Equal(isPerSession, ServiceRules.IsPerSession(name));
        Assert.Equal(!isEssential, ServiceCommand.Create(ServiceVerb.Stop, name) is not null);
    }

    /// <summary>Cada nombre de la lista tiene que ser de un servicio de verdad: uno mal escrito no protege nada.</summary>
    [Fact]
    public void Rules_CoverTheHeartOfThisWindows()
    {
        string[] essential = [.. new ServiceReader().ReadAll().Select(s => s.Name).Where(ServiceRules.IsEssential)];

        Assert.All(["RpcSs", "DcomLaunch", "LSM", "SamSs", "BFE", "mpssvc", "WinDefend", "EventLog", "PlugPlay", "Schedule"],
            name => Assert.Contains(name, essential, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>De svchost cuelgan programas que no son del servicio, y a veces lo comparten varios.</summary>
    [Fact]
    public void AllServices_CountOnlyTheirOwnProcess()
    {
        ProcessSnapshot[] processes = [Process(10, parent: 1, started: 5, megabytes: 8, 135), Process(11, parent: 10, started: 6, megabytes: 100), Process(20, parent: 1, started: 5, megabytes: 30)];
        IReadOnlyList<ServiceSnapshot> services = ServiceSnapshot.All(
            [new("b", "Beta", ServiceState.Running, 10), new("c", "Gama", ServiceState.Running, 20), new("d", "Delta", ServiceState.Running, 20), new("a", "Alfa", ServiceState.Stopped, 0)],
            _ => StartMode.Manual, processes);

        Assert.Equal(["Alfa", "Beta", "Delta", "Gama"], services.Select(s => s.Entry.DisplayName));
        Assert.Equal([null, 8ul * 1024 * 1024, null, null], services.Select(s => s.MemoryBytes));
        Assert.Equal([135], services[1].Ports);
    }

    [Fact]
    public async Task ViewModel_ShowsAllOnRequest_AndSearches()
    {
        var viewModel = new ServicesViewModel(_windows, _manager, new ProcessMonitor(new NoProcesses(), 4), CultureInfo.GetCultureInfo("es-ES"));
        await viewModel.RefreshAsync();
        viewModel.Search = "cola";
        Assert.Contains("Prueba en Todos", viewModel.EmptyText);

        Task showing = viewModel.ShowAsync(all: true);
        Assert.True(viewModel.IsLoading && viewModel.Rows.Count == 0);
        await showing;
        Assert.False(viewModel.IsLoading);
        Assert.Equal("Cola", Assert.Single(viewModel.Rows).DisplayName);
        viewModel.Search = "";
        Assert.Equal(["Cola", "Redis", "SQL Server"], viewModel.Rows.Select(r => r.DisplayName));
        Assert.Equal([false, true, true], viewModel.Rows.Select(r => r.IsDevelopment));

        // Buscar no hace filas nuevas, y las que vuelven están al día.
        ServiceRow[] rows = [.. viewModel.Rows];
        viewModel.Search = "cola";
        _windows.State = ServiceState.Stopped;
        await viewModel.RefreshAsync();
        Assert.Same(rows[0], Assert.Single(viewModel.Rows));
        viewModel.Search = "";
        Assert.All(rows.Zip(viewModel.Rows), pair => Assert.Same(pair.First, pair.Second));
        Assert.Equal("Detenido", rows[2].StateText);

        // El arranque se recuerda entre lecturas, y se vuelve a preguntar después de un cambio.
        _windows.Mode = StartMode.Manual;
        await viewModel.RefreshAsync();
        Assert.Equal(StartMode.Automatic, viewModel.Rows[0].StartMode);
        await viewModel.SetStartModeAsync("Spooler", "Cola", StartMode.Disabled);
        Assert.Equal(StartMode.Disabled, viewModel.Rows[0].StartMode);
    }

    private ServiceManager CreateManager() => new(_windows, _windows, ChangesFile(), TimeProvider.System);

    private void WriteChanges(params ServiceChange[] changes) => Assert.True(ChangesFile().Save([.. changes]));

    private JsonFile<List<ServiceChange>> ChangesFile() => new(Path.Combine(_folder, "services.json"));

    private static ProcessSnapshot Process(int id, int parent, long started, ulong megabytes, params int[] ports) => new()
    {
        Id = id,
        ParentId = parent,
        StartTime = started,
        ImageName = "x.exe",
        DisplayName = "x",
        MemoryBytes = megabytes * 1024 * 1024,
        Ports = ports,
    };

    private sealed class NoProcesses : IProcessReader
    {
        public ProcessReading Read() => new(TimeSpan.Zero, []);
    }

    /// <summary>Un Windows de mentira: lee y obedece.</summary>
    private sealed class FakeServices : IServiceReader, IServiceElevator
    {
        public ServiceState State { get; set; } = ServiceState.Running;

        /// <summary>Lo que cambia aunque se conteste que no.</summary>
        public Action? Halfway { get; set; }

        public StartMode Mode { get; set; } = StartMode.Automatic;

        public IReadOnlyList<string> Dependents { get; set; } = [];

        public ServiceExit Exit { get; set; } = ServiceExit.Accepted;

        public bool IgnoresChanges { get; set; }

        public List<ServiceCommand> Asked { get; } = [];

        public ServiceExit Run(ServiceCommand command)
        {
            Asked.Add(command);
            Halfway?.Invoke();
            if (Exit != ServiceExit.Accepted || IgnoresChanges) return Exit;

            if (command.Verb == ServiceVerb.SetStartMode) Mode = command.Mode;
            else State = command.Verb == ServiceVerb.Stop ? ServiceState.Stopped : ServiceState.Running;
            return Exit;
        }

        public IReadOnlyList<ServiceEntry> ReadAll() =>
            [new("Redis", "Redis", ServiceState.Stopped, 0), new("Spooler", "Cola", ServiceState.Running, 1), new(Sql, "SQL Server", State, 0)];

        public ServiceState? ReadState(string name) => State;

        public StartMode ReadStartMode(string name) => Mode;

        public IReadOnlyList<string> ReadRunningDependents(string name) => Dependents;
    }
}
