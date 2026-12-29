using System.Diagnostics;
using System.Globalization;
using Timonel.Core.Processes;
using Timonel.Core.Startup;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using Timonel.Core.ViewModels;
using Timonel.Native;

namespace Timonel.Tests;

public sealed class DevelopmentTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-dev").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("node.exe", true)]
    [InlineData("NODE.EXE", true)]
    [InlineData("python3.12.exe", true)]
    [InlineData("javaw.exe", true)]
    [InlineData("nodemon.exe", false)]
    [InlineData("pythonista.exe", false)]
    [InlineData("chrome.exe", false)]
    public void Programs_AreRecognisedByTheirWholeName(string imageName, bool expected) =>
        Assert.Equal(expected, new DevPrograms([]).Contains(imageName));

    [Fact]
    public void CustomPrograms_CanBeAddedAndRemoved_ButNotCriticalOnes()
    {
        var programs = new DevPrograms(["explorer.exe"]);

        Assert.True(programs.Add(" MiApi.exe "));
        Assert.False(programs.Add("miapi"));
        Assert.False(programs.Add("svchost"));
        Assert.False(programs.Add("node"));
        Assert.False(programs.Add("  "));
        Assert.Equal(["miapi"], programs.Custom);
        Assert.True(programs.Contains("MIAPI.exe"));

        programs.Remove("MiApi.exe");
        Assert.Empty(programs.Custom);
    }

    [Fact]
    public void Protection_AlsoComparesScriptAndProject()
    {
        var guard = new ProcessGuard(["vite"]);
        ProcessSnapshot vite = Dev(1, 100) with { Dev = new("vite", "web") };

        Assert.Equal(Protection.ByUser, guard.Check(vite));
        Assert.Equal(["vite"], guard.NamesProtecting(vite));
        Assert.Equal(Protection.None, guard.Check(vite with { Dev = new("vitest", "web") }));
    }

    [Fact]
    public void Zombie_NeedsTimeWithoutCpuAndAPort()
    {
        var finder = new ZombieFinder();
        TimeSpan limit = TimeSpan.FromMinutes(10);
        ProcessUsage[] list = [Usage(1, cpu: 0.2, 3000), Usage(2, cpu: 0), Usage(3, cpu: 5, 4000)];

        Assert.Empty(finder.Track(list, TimeSpan.Zero, limit));
        Assert.Empty(finder.Track(list, TimeSpan.FromMinutes(9), limit));
        KeyValuePair<(int Id, long StartTime), TimeSpan> only = Assert.Single(finder.Track(list, TimeSpan.FromMinutes(11), limit));
        Assert.Equal((1, TimeSpan.FromMinutes(11)), (only.Key.Id, only.Value));
    }

    [Fact]
    public void Zombie_ActivityOrTurningItOff_StartsOver()
    {
        var finder = new ZombieFinder();
        TimeSpan limit = TimeSpan.FromMinutes(10);
        finder.Track([Usage(1, 0, 3000)], TimeSpan.Zero, limit);
        finder.Track([Usage(1, 20, 3000)], TimeSpan.FromMinutes(5), limit);
        Assert.Empty(finder.Track([Usage(1, 0, 3000)], TimeSpan.FromMinutes(11), limit));

        finder.Track([Usage(1, 0, 3000)], TimeSpan.FromMinutes(12), threshold: null);
        Assert.Empty(finder.Track([Usage(1, 0, 3000)], TimeSpan.FromMinutes(30), limit));
    }

    [Fact]
    public void AutoKill_PicksOnlyUnprotectedDevelopmentOverTheLimit()
    {
        var guard = new ProcessGuard(["protegido"]);
        ProcessUsage[] list =
        [
            new(Dev(1, 512), 0, 0),
            new(Dev(2, 513), 0, 0),
            new(Dev(3, 900) with { Dev = new(null, "protegido") }, 0, 0),
            new(Dev(4, 5000) with { ImageName = "chrome.exe", Dev = null }, 0, 0),
        ];

        Assert.Equal([2], AutoKill.Select(list, guard, 512).Select(p => p.Id));
    }

    [Fact]
    public async Task AutoKill_IsOffByDefault_AndDoesNotInsistWithWhatItCannotClose()
    {
        var settings = new AppSettings { AutoKillMegabytes = 256 };
        var closer = new RefusingCloser();
        var guard = new ProcessGuard([]);
        var history = new CloseHistory(new JsonFile<List<CloseRecord>>(Path.Combine(_folder, "h.json")));
        var monitor = new ProcessMonitor(new FixedReader(Dev(1, 900)), processors: 4);
        var autoKill = new AutoKill(monitor, new ProcessKiller(closer, guard, history, TimeProvider.System), guard, settings);
        await monitor.RefreshAsync();

        await autoKill.CheckAsync();
        Assert.Equal(0, closer.Calls);

        settings.AutoKill = true;
        await autoKill.CheckAsync();
        await autoKill.CheckAsync();
        Assert.Equal(1, closer.Calls);
    }

    [Fact]
    public async Task AutoKill_TurningItOnAsksOnlyIfSomethingIsAlreadyOverTheLimit()
    {
        var asked = new List<string>();
        Task<bool> No(string warning) => Answer(warning, false);
        Task<bool> Yes(string warning) => Answer(warning, true);
        Task<bool> Answer(string warning, bool answer)
        {
            asked.Add(warning);
            return Task.FromResult(answer);
        }

        var settings = new AppSettings { AutoKillMegabytes = 2048 };
        int saved = 0;
        SettingsViewModel viewModel = Settings(settings, new FixedReader(Dev(1, 900)), () => saved++);

        await viewModel.SetAutoKillAsync(true, No);
        Assert.Empty(asked);
        Assert.True(settings.AutoKill);

        await viewModel.SetAutoKillAsync(false, No);
        viewModel.AutoKillMegabytes = 512;
        saved = 0;
        await viewModel.SetAutoKillAsync(true, No);
        Assert.Equal((false, 0), (settings.AutoKill, saved));
        string limit = Format.Bytes(512 * 1024 * 1024, CultureInfo.CurrentCulture);
        Assert.StartsWith($"1 proceso pasa ya de {limit} y se cerrará:\n    node\n", Assert.Single(asked));

        await viewModel.SetAutoKillAsync(true, Yes);
        Assert.Equal((true, 1), (settings.AutoKill, saved));
    }

    [Fact]
    public async Task AutoKill_AsksToo_WhenTheProcessesCannotBeRead()
    {
        var settings = new AppSettings();
        SettingsViewModel viewModel = Settings(settings, new FailingReader(), () => { });
        string asked = "";

        await viewModel.SetAutoKillAsync(true, warning =>
        {
            asked = warning;
            return Task.FromResult(false);
        });

        Assert.StartsWith("No se han podido leer los procesos", asked);
        Assert.False(settings.AutoKill);
    }

    [Fact]
    public async Task AutoKill_StaysOff_WhenTurnedOffBeforeTheReadingEnds()
    {
        var settings = new AppSettings { AutoKillMegabytes = 256 };
        using var reader = new SlowReader(Dev(1, 900));
        SettingsViewModel viewModel = Settings(settings, reader, () => { });
        int asked = 0;
        Task<bool> Yes(string warning)
        {
            asked++;
            return Task.FromResult(true);
        }

        Task turningOn = viewModel.SetAutoKillAsync(true, Yes);
        await viewModel.SetAutoKillAsync(false, Yes);
        reader.Finish.Set();
        await turningOn;

        Assert.Equal((false, 0), (settings.AutoKill, asked));
    }

    [Fact]
    public void Limits_HaveAMinimum_EvenInAnEditedFile()
    {
        string path = Path.Combine(_folder, "settings.json");
        File.WriteAllText(path, """{ "AutoKill": true, "AutoKillMegabytes": 1, "ZombieMinutes": 0 }""");
        AppSettings settings = new JsonFile<AppSettings>(path).Load();

        Assert.Equal((256, 1), (settings.AutoKillMegabytes, settings.ZombieMinutes));
        Assert.Null(settings.ZombieThreshold);
    }

    [Fact]
    public void Hotkey_NeedsTwoPressesInTime()
    {
        var time = new ManualTime();
        var press = new DoublePress(time);

        Assert.False(press.Press());
        time.Advance(TimeSpan.FromSeconds(2));
        Assert.True(press.Press());

        Assert.False(press.Press());
        time.Advance(TimeSpan.FromSeconds(4));
        Assert.False(press.Press());
    }

    [Fact]
    public void Messages_GroupRepeatedNamesAndCountTheRest()
    {
        ProcessSnapshot[] same = [Dev(1, 1, 3000), Dev(2, 1)];
        Assert.StartsWith("Se cerrarán 2 procesos:\n    node (×2)\n\nQuedará libre el puerto 3000.", CloseMessages.ConfirmMany(same));

        ProcessSnapshot[] many = [.. Enumerable.Range(1, 12).Select(i => Dev(i, 1) with { Dev = new($"s{i}", null) })];
        Assert.Contains("    s8\n    y 4 más\n", CloseMessages.ConfirmMany(many));

        Assert.StartsWith("Se cerraron s1, s2 y s3 por pasar de 2 GB", CloseMessages.AutoKill(new(["s1", "s2", "s3"], [], null, []), "2 GB"));
        Assert.StartsWith("Se cerraron a, b, c, d, e y 2 más por", CloseMessages.AutoKill(new([.. "abcdefg".Select(c => $"{c}")], [], null, []), "2 GB"));
    }

    /// <summary>Contra un proceso real, con espacios y comillas, que es donde se rompe separar la línea a mano.</summary>
    [Fact]
    public void LaunchReader_ReadsArgumentsAndFolderOfAnotherProcess()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, "mi proyecto")).FullName;
        var start = new ProcessStartInfo("cmd.exe") { WorkingDirectory = folder, CreateNoWindow = true, UseShellExecute = false };
        foreach (string argument in new[] { "/k", "rem", "con espacios" }) start.ArgumentList.Add(argument);
        using Process process = Process.Start(start)!;
        try
        {
            LaunchDetails launch = new LaunchReader().Read(process.Id);

            Assert.Equal(["/k", "rem", "con espacios"], launch.Arguments.Skip(1));
            Assert.Equal("mi proyecto", LaunchSummary.Project(launch.Folder));
        }
        finally
        {
            process.Kill();
            process.WaitForExit();
        }
    }

    [Fact]
    public void DevReader_LooksOnlyAtDevelopment_AndOnlyOnce()
    {
        var launches = new CountingLaunches();
        var reader = new DevProcessReader(
            new FixedReader(Dev(1, 1) with { Dev = null }, Dev(2, 1) with { ImageName = "chrome.exe", Dev = null }), launches, new DevPrograms([]));

        reader.Read();
        ProcessReading reading = reader.Read();

        Assert.Equal([1], launches.Asked);
        Assert.Equal("web · vite", reading.Processes[0].Dev?.Label);
        Assert.Null(reading.Processes[1].Dev);
    }

    private static SettingsViewModel Settings(AppSettings settings, IProcessReader reader, Action apply) =>
        new(settings, new DevPrograms([]), new NoStartup(), apply, new ProcessMonitor(reader, processors: 4), new ProcessGuard([]));

    private static ProcessSnapshot Dev(int id, ulong megabytes, params int[] ports) => new()
    {
        Id = id,
        StartTime = id,
        ImageName = "node.exe",
        DisplayName = "node",
        Dev = new DevInfo(null, null),
        MemoryBytes = megabytes * 1024 * 1024,
        Ports = ports,
    };

    private static ProcessUsage Usage(int id, double cpu, params int[] ports) => new(Dev(id, 1, ports), cpu, 0);

    private sealed class FixedReader(params ProcessSnapshot[] processes) : IProcessReader
    {
        public ProcessReading Read() => new(TimeSpan.Zero, processes);
    }

    private sealed class FailingReader : IProcessReader
    {
        public ProcessReading Read() => throw new System.ComponentModel.Win32Exception();
    }

    /// <summary>No termina de leer hasta que se le dice.</summary>
    private sealed class SlowReader(params ProcessSnapshot[] processes) : IProcessReader, IDisposable
    {
        public ManualResetEventSlim Finish { get; } = new();

        public ProcessReading Read()
        {
            Finish.Wait();
            return new(TimeSpan.Zero, processes);
        }

        public void Dispose() => Finish.Dispose();
    }

    private sealed class NoStartup : IOwnStartup
    {
        public bool IsOn => false;

        public bool Set(bool isOn) => false;
    }

    private sealed class RefusingCloser : IProcessCloser
    {
        public int Calls { get; private set; }

        public CloseResult Close(ProcessSnapshot process)
        {
            Calls++;
            return CloseResult.AccessDenied;
        }
    }

    private sealed class CountingLaunches : ILaunchReader
    {
        public List<int> Asked { get; } = [];

        public LaunchDetails Read(int processId)
        {
            Asked.Add(processId);
            return new LaunchDetails(["node", "node_modules/vite/bin/vite.js"], @"C:\web");
        }
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _now;

        public void Advance(TimeSpan time) => _now += time.Ticks;
    }
}
