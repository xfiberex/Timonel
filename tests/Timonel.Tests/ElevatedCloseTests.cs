using System.Diagnostics;
using Timonel.Core.Processes;
using Timonel.Core.Services;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Cerrar con permiso. Aquí el proceso elevado corre sin él, y solo cierra lo que lanzan las pruebas.</summary>
public sealed class ElevatedCloseTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-close").FullName;
    private readonly ProcessGuard _guard = new([]);
    private readonly CloseHistory _history;
    private readonly FakeCloser _closer = new();
    private readonly FakeElevated _elevated = new();
    private readonly ProcessKiller _killer;

    public ElevatedCloseTests()
    {
        _history = new CloseHistory(new JsonFile<List<CloseRecord>>(Path.Combine(_folder, "history.json")));
        _killer = new ProcessKiller(_closer, _guard, _history, TimeProvider.System, _elevated);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void OnlyTheDeniedOnes_AreAskedFor_AndAllAtOnce()
    {
        _closer.Denied.UnionWith([2, 3]);
        CloseReport report = _killer.Close([Process(1), Process(2, 3000), Process(3)]);

        Assert.Equal([2, 3], Assert.Single(_elevated.Asked));
        Assert.Equal((3, null), (report.Closed, report.Problem));
        Assert.Equal([3000], report.FreedPorts);
        Assert.Equal(3, Assert.Single(_history.Records).Count);
    }

    [Fact]
    public void NothingDenied_AsksForNothing()
    {
        Assert.Equal(1, _killer.Close([Process(1)]).Closed);
        Assert.Empty(_elevated.Asked);
    }

    [Theory]
    [InlineData(CloseResult.Cancelled, "No diste permiso")]
    [InlineData(CloseResult.Refused, "ni con permiso de administrador")]
    public void WithoutPermission_ItSaysSo_AndNothingIsRecorded(CloseResult result, string expected)
    {
        _closer.Denied.Add(1);
        _elevated.Result = result;
        CloseReport report = _killer.Close([Process(1)]);

        Assert.Equal((0, result), (report.Closed, report.Problem));
        Assert.Contains(expected, CloseMessages.Describe(report));
        Assert.Empty(_history.Records);
    }

    [Fact]
    public void ProtectedAndCriticalOnes_NeverReachIt()
    {
        _guard.SetProtected("p1", true);
        _closer.Denied.UnionWith([1, 2]);
        _ = _killer.Close([Process(1)]);
        _ = _killer.Close([Process(2) with { ImageName = "TrustedInstaller.exe" }]);

        Assert.Empty(_elevated.Asked);
    }

    [Theory]
    [InlineData(CloseOrigin.Batch)]
    [InlineData(CloseOrigin.Hotkey)]
    [InlineData(CloseOrigin.AutoKill)]
    public void ClosingDevelopment_NeverAsksForPermission(CloseOrigin origin)
    {
        _closer.Denied.Add(1);
        BatchReport report = _killer.CloseDevelopment([Process(1) with { Dev = new("api", "web") }], origin);

        Assert.Equal(CloseResult.AccessDenied, report.Problem);
        Assert.Empty(_elevated.Asked);
    }

    [Fact]
    public void Question_WarnsAboutOtherOwners_OnlyWhenItMayAsk()
    {
        ProcessSnapshot mine = Process(1) with { Owner = Environment.UserName }, other = Process(2);

        Assert.DoesNotContain("permiso", CloseMessages.Confirm([mine], mayAskPermission: true));
        Assert.Contains("Windows puede pedirte permiso", CloseMessages.Confirm([other], mayAskPermission: true));
        Assert.DoesNotContain("permiso", CloseMessages.Confirm([other]));
    }

    [Fact]
    public void Command_SurvivesTheTrip()
    {
        CloseCommand command = CloseCommand.Create([(4321, 133_000_000_000_000_000), (8, 1)])!;

        Assert.Equal(["--close", "4321:133000000000000000", "8:1"], command.ToArguments());
        Assert.Equal(command.Targets, CloseCommand.Parse(command.ToArguments())!.Targets);
        Assert.Null(CloseCommand.Create([.. Enumerable.Range(1, CloseCommand.MaxProcesses + 1).Select(i => (i, 1L))]));
    }

    [Theory]
    [InlineData]
    [InlineData("12")]
    [InlineData("12:")]
    [InlineData("0:5")]
    [InlineData("12:0")]
    [InlineData("-12:5")]
    [InlineData("+12:5")]
    [InlineData(" 12:5")]
    [InlineData("12:5:7")]
    [InlineData("99999999999:5")]
    [InlineData("notepad.exe")]
    [InlineData("12:5", "12:5")]
    [InlineData("12:5", "x")]
    public void Command_RejectsAnythingElse(params string[] arguments)
    {
        Assert.Null(CloseCommand.Parse([CloseCommand.Switch, .. arguments]));
        Assert.Equal(CloseExit.BadRequest, CloseWorker.Run([CloseCommand.Switch, .. arguments]));
    }

    [Fact]
    public void Worker_ClosesTheOnesItIsTold()
    {
        using Process a = StartVictim(), b = StartVictim();

        Assert.Equal(CloseExit.Done, CloseWorker.Run(CloseCommand.Create([Find(a.Id).Identity, Find(b.Id).Identity])!.ToArguments()));
        Assert.True(a.HasExited && b.HasExited);
    }

    /// <summary>Su ejecutable no es de los críticos, pero dentro corre un servicio que no se toca.</summary>
    [Fact]
    public void Worker_RefusesTheOneThatHostsAnEssentialService()
    {
        using Process victim = StartVictim();
        try
        {
            IReadOnlyList<string> arguments = CloseCommand.Create([Find(victim.Id).Identity])!.ToArguments();

            Assert.Equal(CloseExit.Critical, CloseWorker.Run(arguments, () => [new("RpcSs", "RPC", ServiceState.Running, victim.Id)]));
            Assert.False(victim.HasExited);
        }
        finally
        {
            victim.Kill();
        }
    }

    [Fact]
    public void Worker_WithACriticalOneAmongThem_TouchesNone()
    {
        using Process victim = StartVictim();
        try
        {
            ProcessSnapshot critical = new ProcessReader().Read().Processes.First(p => p.ImageName == "svchost.exe");

            Assert.Equal(CloseExit.Critical, CloseWorker.Run(CloseCommand.Create([Find(victim.Id).Identity, critical.Identity])!.ToArguments()));
            Assert.False(victim.HasExited);
        }
        finally
        {
            victim.Kill();
        }
    }

    [Fact]
    public void Worker_DoesNotTouchAnotherProcessWithTheSamePid()
    {
        using Process victim = StartVictim();
        try
        {
            Assert.Equal(CloseExit.Done, CloseWorker.Run([CloseCommand.Switch, $"{victim.Id}:1"]));
            Assert.False(victim.HasExited);
        }
        finally
        {
            victim.Kill();
        }
    }

    [Fact]
    public void EssentialServices_CannotBeStoppedByClosingTheirProcess()
    {
        ServiceEntry[] services = [new("TrustedInstaller", "", ServiceState.Running, 50), new("Spooler", "", ServiceState.Running, 60), new("BFE", "", ServiceState.Stopped, 0)];

        Assert.True(ServiceRules.HostsEssential(50, services));
        Assert.False(ServiceRules.HostsEssential(60, services));
        Assert.False(ServiceRules.HostsEssential(70, services));
    }

    private static ProcessSnapshot Find(int id) => new ProcessReader().Read().Processes.Single(p => p.Id == id);

    private static Process StartVictim() =>
        System.Diagnostics.Process.Start(new ProcessStartInfo("ping.exe", "-n 60 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;

    private static ProcessSnapshot Process(int id, params int[] ports) => new() { Id = id, StartTime = id, ImageName = $"p{id}.exe", DisplayName = $"p{id}", Ports = ports };

    private sealed class FakeCloser : IProcessCloser
    {
        public HashSet<int> Denied { get; } = [];

        public CloseResult Close(ProcessSnapshot process) => Denied.Contains(process.Id) ? CloseResult.AccessDenied : CloseResult.Closed;
    }

    private sealed class FakeElevated : IElevatedCloser
    {
        public List<int[]> Asked { get; } = [];

        public CloseResult Result { get; set; } = CloseResult.Closed;

        public IReadOnlyList<CloseResult> Close(IReadOnlyList<ProcessSnapshot> processes)
        {
            Asked.Add([.. processes.Select(p => p.Id)]);
            return [.. processes.Select(_ => Result)];
        }
    }
}
