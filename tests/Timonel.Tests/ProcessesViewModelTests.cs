using System.Globalization;
using Timonel.Core.Processes;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

public sealed class ProcessesViewModelTests : IDisposable
{
    private const ulong Mb = 1024 * 1024;

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-tests").FullName;
    private readonly FakeReader _reader = new();
    private readonly FakeCloser _closer = new();
    private readonly ProcessGuard _guard = new([]);
    private readonly AppSettings _settings = new();
    private readonly CloseHistory _history;
    private readonly ProcessesViewModel _viewModel;

    public ProcessesViewModelTests()
    {
        _history = new CloseHistory(new JsonFile<List<CloseRecord>>(Path.Combine(_folder, "history.json")));
        var killer = new ProcessKiller(_closer, _guard, _history, TimeProvider.System);
        var monitor = new ProcessMonitor(_reader, processors: 4);
        _viewModel = new ProcessesViewModel(monitor, _guard, killer, _settings, CultureInfo.GetCultureInfo("es-ES")) { IsActive = true };
        _reader.Processes =
        [
            Process(10, "chrome.exe", 300),
            Process(11, "chrome.exe", 100),
            Process(20, "node.exe", 200, 3000),
            Process(30, "svchost.exe", 50, 135),
        ];
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Rows_AreGroupedByProgramAndSortedByMemory()
    {
        await _viewModel.RefreshAsync();

        Assert.Equal(["chrome (2)", "node", "svchost"], Names);
        Assert.Equal("400,0 MB", _viewModel.Rows[0].MemoryText);
        Assert.Equal("3000", _viewModel.Rows[1].PortText);
    }

    [Fact]
    public async Task Details_ShowEachProcess_WithItsProgramAndUser()
    {
        _reader.Processes[0] = _reader.Processes[0] with { Owner = "ana" };
        await _viewModel.RefreshAsync();
        _viewModel.SetExpanded(_viewModel.Rows[0], true);
        _viewModel.Show(ProcessView.Details);

        Assert.Equal(["chrome.exe", "node.exe", "chrome.exe", "svchost.exe"], Names);
        Assert.Equal("chrome · ana", _viewModel.Rows[0].Detail);
        Assert.Contains("Windows y administrador", _viewModel.Rows[1].Detail);
        Assert.All(_viewModel.Rows, r => Assert.False(r.IsChild || r.CanExpand));

        _viewModel.Search = "ana";
        Assert.Equal("10", Assert.Single(_viewModel.Rows).IdText);
    }

    /// <summary>La columna se ve y se puede ordenar por ella; con los que no leen ni escriben, decirlo sería ruido.</summary>
    [Fact]
    public async Task Row_SaysWhatItReadsAndWrites_OnlyIfItDoes()
    {
        await _viewModel.RefreshAsync();
        _reader.Timestamp = TimeSpan.FromSeconds(1);
        _reader.Processes[2] = _reader.Processes[2] with { IoBytes = 15 * 1024 };
        await _viewModel.RefreshAsync();

        ProcessRow node = _viewModel.Rows.Single(r => r.Name == "node");
        Assert.EndsWith($", entrada y salida {node.IoText}", node.ToString());
        Assert.StartsWith("15", node.IoText);
        Assert.DoesNotContain("entrada y salida", _viewModel.Rows.Single(r => r.Name == "svchost").ToString());

        _viewModel.Show(ProcessView.Users);
        Assert.Contains("entrada y salida 15", Assert.Single(_viewModel.Rows).ToString());
    }

    /// <summary>Cerrar «un usuario» sería cerrarlo todo, también Timonel.</summary>
    [Fact]
    public async Task Users_AddUpTheirProcesses_AndCannotBeClosed()
    {
        for (int i = 0; i < 3; i++) _reader.Processes[i] = _reader.Processes[i] with { Owner = "ana" };
        await _viewModel.RefreshAsync();
        _viewModel.Show(ProcessView.Users);

        Assert.Equal(["ana (3)", "Windows y administrador (1)"], Names);
        Assert.Equal("600,0 MB", _viewModel.Rows[0].MemoryText);
        Assert.All(_viewModel.Rows, r => Assert.True(r is { IsOwner: true, Closable.Count: 0, CanExpand: true, IconPath: "" }));

        _viewModel.SetExpanded(_viewModel.Rows[0], true);
        Assert.Equal(["ana (3)", "chrome.exe", "node.exe", "chrome.exe", "Windows y administrador (1)"], Names);
        Assert.True(_viewModel.Rows[1] is { IsChild: true, Closable.Count: 1 });

        // «Finalizar tarea» hace algo distinto en cada una, así que el lector de pantalla tiene que distinguirlas.
        Assert.StartsWith("ana (3), desplegado, CPU", _viewModel.Rows[0].ToString());
        Assert.StartsWith("chrome.exe, dentro de ana, PID", _viewModel.Rows[1].ToString());
        Assert.StartsWith("Windows y administrador (1), plegado, CPU", _viewModel.Rows[4].ToString());

        _viewModel.Search = "node";
        Assert.Equal(["ana (1)", "node.exe"], Names);
    }

    [Fact]
    public async Task EachView_KeepsItsOwnOrder()
    {
        await _viewModel.RefreshAsync();
        _viewModel.Show(ProcessView.Details);
        _viewModel.SortBy(ProcessSort.Name);
        _viewModel.Show(ProcessView.Users);
        Assert.Equal((ProcessSort.Memory, true), (_viewModel.Sort, _viewModel.IsDescending));

        _viewModel.Show(ProcessView.Details);
        Assert.Equal((ProcessSort.Name, false), (_viewModel.Sort, _viewModel.IsDescending));
        Assert.Equal(["chrome.exe", "chrome.exe", "node.exe", "svchost.exe"], Names);
    }

    [Fact]
    public void Detail_TellsWhoOpenedIt_ButNotIfThatNumberIsAlreadyAnother()
    {
        long start = new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero).ToFileTime();
        ProcessSnapshot process = Process(20, "node.exe", 200, 3000) with { ParentId = 7, StartTime = start, Threads = 12, Owner = "ana", CpuTime = TimeSpan.FromSeconds(65) };
        ProcessSnapshot parent = Process(7, "code.exe", 1) with { StartTime = start - 1 };
        DateTimeOffset now = new(2026, 12, 27, 12, 15, 0, TimeSpan.Zero);
        CultureInfo culture = CultureInfo.GetCultureInfo("es-ES");
        string[] details = [.. ProcessDetail.Of(process, [parent, process], now, culture).Select(d => d.ToString())];

        Assert.Contains("Lo abrió: code.exe, PID 7", details);
        Assert.Contains("Usuario: ana", details);
        Assert.Contains("Tiempo de CPU: 00:01:05", details);
        Assert.Contains("Puerto: 3000", details);
        Assert.Contains(details, d => d.StartsWith("En marcha: 2 h 15 min, desde ", StringComparison.Ordinal));
        Assert.Contains("Lo abrió: Un proceso que ya terminó", ProcessDetail.Of(process, [parent with { StartTime = start + 1 }], now, culture).Select(d => d.ToString()));
    }

    [Fact]
    public async Task Cpu_IsAShareOfTheWholeComputer()
    {
        await _viewModel.RefreshAsync();

        // Dos segundos de CPU en dos segundos: un núcleo entero de cuatro.
        _reader.Timestamp = TimeSpan.FromSeconds(2);
        _reader.Processes[2] = _reader.Processes[2] with { CpuTime = TimeSpan.FromSeconds(2) };
        await _viewModel.RefreshAsync();

        Assert.Equal("25,0 %", _viewModel.Rows[1].CpuText);
    }

    /// <summary>
    /// La página y el Auto-Kill leen cada uno a su ritmo. Windows cuenta la CPU a saltos: comparada con una lectura de hace 20 ms, un
    /// solo salto parecería un proceso ocupado.
    /// </summary>
    [Fact]
    public async Task Cpu_IsNeverMeasuredOverAnInstant()
    {
        await _viewModel.RefreshAsync();
        _reader.Timestamp = TimeSpan.FromSeconds(2);
        await _viewModel.RefreshAsync();

        _reader.Timestamp += TimeSpan.FromMilliseconds(20);
        _reader.Processes[2] = _reader.Processes[2] with { CpuTime = TimeSpan.FromMilliseconds(16) };
        await _viewModel.RefreshAsync();
        Assert.Equal("0,2 %", _viewModel.Rows[1].CpuText);

        // La siguiente se compara con esa, y no con la de hace cuatro segundos.
        _reader.Timestamp = TimeSpan.FromSeconds(4);
        await _viewModel.RefreshAsync();
        Assert.Equal("0,0 %", _viewModel.Rows[1].CpuText);
    }

    [Fact]
    public async Task ReusedPid_DoesNotInheritTheOldProcessUsage()
    {
        _reader.Processes[2] = _reader.Processes[2] with { CpuTime = TimeSpan.Zero };
        await _viewModel.RefreshAsync();

        _reader.Timestamp = TimeSpan.FromSeconds(2);
        _reader.Processes[2] = _reader.Processes[2] with { StartTime = 999, CpuTime = TimeSpan.FromSeconds(2) };
        await _viewModel.RefreshAsync();

        Assert.Equal("0,0 %", _viewModel.Rows[1].CpuText);
    }

    [Theory]
    [InlineData("NODE", "node")]
    [InlineData("3000", "node")]
    [InlineData("11", "chrome")]
    public async Task Search_FindsByNamePortOrPid(string search, string expected)
    {
        await _viewModel.RefreshAsync();
        _viewModel.Search = search;

        Assert.Equal([expected], Names);
    }

    [Fact]
    public async Task Search_ForAFreePort_SaysNobodyUsesIt()
    {
        await _viewModel.RefreshAsync();
        _viewModel.Search = "8080";

        Assert.Empty(_viewModel.Rows);
        Assert.Contains("8080", _viewModel.EmptyText);
    }

    [Fact]
    public async Task Expanding_ShowsTheProcessesUnderTheirProgram()
    {
        await _viewModel.RefreshAsync();
        _viewModel.SetExpanded(_viewModel.Rows[0], true);

        Assert.Equal(["chrome (2)", "chrome.exe", "chrome.exe", "node", "svchost"], Names);
        Assert.Equal(["10", "11"], _viewModel.Rows.Skip(1).Take(2).Select(r => r.IdText));

        _viewModel.SetExpanded(_viewModel.Rows[0], false);
        Assert.Equal(3, _viewModel.Rows.Count);
    }

    [Fact]
    public async Task HoldOrder_KeepsEveryRowInPlaceUntilReleased()
    {
        await _viewModel.RefreshAsync();
        _viewModel.HoldOrder = true;
        _reader.Processes[3] = _reader.Processes[3] with { MemoryBytes = 900 * Mb };
        _reader.Processes.Add(Process(40, "nuevo.exe", 5000));
        await _viewModel.RefreshAsync();
        Assert.Equal(["chrome (2)", "node", "svchost", "nuevo"], Names);

        _viewModel.HoldOrder = false;
        await _viewModel.RefreshAsync();
        Assert.Equal(["nuevo", "svchost", "chrome (2)", "node"], Names);
    }

    [Fact]
    public async Task Refresh_ReusesTheRows_SoTheSelectionSurvives()
    {
        await _viewModel.RefreshAsync();
        ProcessRow node = _viewModel.Rows[1];
        _reader.Processes[2] = _reader.Processes[2] with { MemoryBytes = 900 * Mb };
        await _viewModel.RefreshAsync();

        Assert.Same(node, _viewModel.Rows[0]);
        Assert.Same(node, _viewModel.Slots[0].Row);
        Assert.Equal("900,0 MB", node.MemoryText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SortByPort_LeavesProgramsWithoutPortLast(bool descending)
    {
        await _viewModel.RefreshAsync();
        _viewModel.SortBy(ProcessSort.Port);
        if (descending) _viewModel.SortBy(ProcessSort.Port);

        Assert.Equal("chrome (2)", Names[^1]);
        Assert.Equal(descending ? "node" : "svchost", Names[0]);
    }

    [Fact]
    public async Task ClosingAProgram_ClosesAllItsProcessesAndRecordsIt()
    {
        await _viewModel.RefreshAsync();
        CloseReport report = await _viewModel.CloseAsync(_viewModel.Rows[0].Closable);

        Assert.Equal([10, 11], _closer.Asked);
        Assert.Equal(2, report.Closed);
        Assert.Equal("chrome", Assert.Single(_history.Records).Name);
    }

    /// <summary>El primero en cerrarse es el más antiguo, el 10. Da igual cuál de los dos ya no estaba.</summary>
    [Theory]
    [InlineData(10)]
    [InlineData(11)]
    public async Task ClosingAProgram_CountsTheOnesThatWereAlreadyGone(int gone)
    {
        await _viewModel.RefreshAsync();
        _closer.Results[gone] = CloseResult.AlreadyGone;
        CloseReport report = await _viewModel.CloseAsync(_viewModel.Rows[0].Closable);

        Assert.Equal((2, null), (report.Closed, report.Problem));
    }

    [Fact]
    public async Task ClosingAProgram_ThatWasAlreadyGone_SaysSo()
    {
        await _viewModel.RefreshAsync();
        _closer.Results[10] = _closer.Results[11] = CloseResult.AlreadyGone;
        CloseReport report = await _viewModel.CloseAsync(_viewModel.Rows[0].Closable);

        Assert.Equal((0, CloseResult.AlreadyGone), (report.Closed, report.Problem));
    }

    [Fact]
    public async Task Closing_ReportsTheFreedPort()
    {
        await _viewModel.RefreshAsync();
        CloseReport report = await _viewModel.CloseAsync(_viewModel.Rows[1].Closable);

        Assert.Equal("Se cerró 1 proceso. Queda libre el puerto 3000.", CloseMessages.Describe(report));
    }

    [Theory]
    [InlineData("svchost.exe", CloseResult.Critical)]
    [InlineData("SVCHOST.EXE", CloseResult.Critical)]
    [InlineData("node.exe", CloseResult.Protected)]
    public async Task CriticalAndProtectedPrograms_AreNeverSentToWindows(string imageName, CloseResult expected)
    {
        _guard.SetProtected("Node.exe", true);
        CloseReport report = await _viewModel.CloseAsync([Process(99, imageName, 1)]);

        Assert.Equal(expected, report.Problem);
        Assert.Empty(_closer.Asked);
        Assert.Empty(_history.Records);
    }

    [Fact]
    public void Protection_ComparesTheWholeName()
    {
        _guard.SetProtected("api.exe", true);

        Assert.Equal(Protection.ByUser, _guard.Check(Process(1, "API.exe", 1)));
        Assert.Equal(Protection.None, _guard.Check(Process(1, "rapid.exe", 1)));

        _guard.SetProtected("api", false);
        Assert.Equal(Protection.None, _guard.Check(Process(1, "api.exe", 1)));
    }

    [Fact]
    public void History_SurvivesARestartAndADamagedFile()
    {
        string path = Path.Combine(_folder, "other.json");
        var record = new CloseRecord(DateTimeOffset.UnixEpoch, "Aplicación", "app.exe", 1, [3000]);
        new CloseHistory(new(path)).Add([record]);

        CloseRecord loaded = Assert.Single(new CloseHistory(new(path)).Records);
        Assert.Equal((record.When, record.Name, 3000), (loaded.When, loaded.Name, loaded.Ports[0]));

        File.WriteAllText(path, "{ roto");
        Assert.Empty(new CloseHistory(new(path)).Records);
        Assert.True(File.Exists(path + ".bad"));
    }

    [Fact]
    public void History_IsBounded()
    {
        for (int i = 0; i < CloseHistory.Capacity + 3; i++)
            _history.Add([new CloseRecord(DateTimeOffset.UnixEpoch, $"{i}", "a.exe", 1, [])]);

        Assert.Equal(CloseHistory.Capacity, _history.Records.Count);
        Assert.Equal($"{CloseHistory.Capacity + 2}", _history.Records[0].Name);
    }

    [Fact]
    public async Task Development_ShowsOnlyItsProcessesOneByOne_StartingByPort()
    {
        AddDevelopment();
        await _viewModel.RefreshAsync();
        _viewModel.Show(ProcessView.Development);

        Assert.Equal(["api · server.js", "web · vite", "node"], Names);
        Assert.Equal(["node.exe", "node.exe", ""], _viewModel.Rows.Select(r => r.Detail));
        Assert.StartsWith("3 procesos usan", _viewModel.Summary);

        _viewModel.Show(ProcessView.Programs);
        Assert.Equal(ProcessSort.Memory, _viewModel.Sort);
        Assert.Contains("node (3)", Names);
    }

    [Theory]
    [InlineData("vite")]
    [InlineData("WEB")]
    [InlineData("5173")]
    public async Task Search_FindsByScriptAndProject_InBothViews(string search)
    {
        AddDevelopment();
        await _viewModel.RefreshAsync();
        _viewModel.Search = search;
        Assert.Equal(["web · vite"], Names);

        _viewModel.Show(ProcessView.Development);
        Assert.Equal(["web · vite"], Names);
    }

    [Fact]
    public async Task ProtectedProject_IsLeftOutOfItsProgram()
    {
        AddDevelopment();
        _guard.SetProtected("web", true);
        await _viewModel.RefreshAsync();

        ProcessRow node = _viewModel.Rows.Single(r => r.Name == "node (3)");
        Assert.Equal(Protection.None, node.Protection);
        Assert.DoesNotContain(node.Closable, p => p.Dev?.Project == "web");
        Assert.DoesNotContain(_viewModel.ClosableDevelopment(), p => p.Dev?.Project == "web");

        _viewModel.Show(ProcessView.Development);
        Assert.Equal(Protection.ByUser, _viewModel.Rows.Single(r => r.Name == "web · vite").Protection);
    }

    [Fact]
    public async Task ClosingMany_OnlyTouchesDevelopment()
    {
        AddDevelopment();
        await _viewModel.RefreshAsync();
        BatchReport report = await _viewModel.CloseManyAsync(_reader.Processes);

        Assert.Equal([20, 21, 22], _closer.Asked);
        Assert.Equal([3000, 5173], report.FreedPorts);
        Assert.Equal(3, report.Survivors.Count);
        Assert.All(_history.Records, r => Assert.Equal(CloseOrigin.Batch, r.Origin));
        Assert.Equal("node", _history.Records[0].Name);
    }

    [Fact]
    public async Task InactivePage_DoesNotRender()
    {
        _viewModel.IsActive = false;
        await _viewModel.RefreshAsync();
        Assert.Empty(_viewModel.Rows);

        _viewModel.IsActive = true;
        Assert.NotEmpty(_viewModel.Rows);
    }

    [Fact]
    public async Task ZombieFinder_MarksTheRow()
    {
        AddDevelopment();
        _settings.ZombieFinder = true;
        _settings.ZombieMinutes = 10;
        await _viewModel.RefreshAsync();
        _reader.Timestamp = TimeSpan.FromMinutes(12);
        await _viewModel.RefreshAsync();
        _viewModel.Show(ProcessView.Development);

        Assert.Equal("Lleva 12 min sin actividad y ocupa un puerto", _viewModel.Rows[0].IdleText);
        Assert.Equal("", _viewModel.Rows[^1].IdleText);
    }

    private void AddDevelopment()
    {
        _reader.Processes.RemoveAt(2);
        _reader.Processes.Add(Process(20, "node.exe", 200, 3000) with { Dev = new("server.js", "api") });
        _reader.Processes.Add(Process(21, "node.exe", 150, 5173) with { Dev = new("vite", "web") });
        _reader.Processes.Add(Process(22, "node.exe", 100) with { Dev = new(null, null) });
    }

    private string[] Names => [.. _viewModel.Rows.Select(r => r.Name)];

    private static ProcessSnapshot Process(int id, string imageName, ulong megabytes, params int[] ports) => new()
    {
        Id = id,
        StartTime = id,
        ImageName = imageName,
        Path = $@"C:\{imageName}",
        DisplayName = imageName[..^4],
        MemoryBytes = megabytes * Mb,
        Ports = ports,
    };

    private sealed class FakeReader : IProcessReader
    {
        public TimeSpan Timestamp { get; set; }

        public List<ProcessSnapshot> Processes { get; set; } = [];

        public ProcessReading Read() => new(Timestamp, [.. Processes]);
    }

    private sealed class FakeCloser : IProcessCloser
    {
        public List<int> Asked { get; } = [];

        public Dictionary<int, CloseResult> Results { get; } = [];

        public CloseResult Close(ProcessSnapshot process)
        {
            Asked.Add(process.Id);
            return Results.GetValueOrDefault(process.Id, CloseResult.Closed);
        }
    }
}
