using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Timonel.Core.Processes;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Contra el Windows real. Lo único que cierran son procesos que lanzan ellas mismas.</summary>
public class NativeProcessTests
{
    private readonly ProcessReader _reader = new();

    [Fact]
    public void Owner_IsKnownForMyOwn_AndEmptyForWindows()
    {
        IReadOnlyList<ProcessSnapshot> processes = new ProcessReader().Read().Processes;
        ProcessSnapshot me = processes.Single(p => p.Id == Environment.ProcessId);

        Assert.Equal(Environment.UserName, me.Owner, StringComparer.OrdinalIgnoreCase);
        Assert.True(me.Threads > 0 && me.Handles > 0);
        Assert.All(processes.Where(p => p.ImageName is "services.exe" or "lsass.exe" or "dwm.exe" or "csrss.exe"), p => Assert.Equal("", p.Owner));
    }

    [Fact]
    public void Reader_SeesThisProcessAsDotNetDoes()
    {
        using Process current = Process.GetCurrentProcess();
        ProcessSnapshot own = Find(Environment.ProcessId);

        Assert.Equal(Environment.ProcessPath, own.Path, ignoreCase: true);
        Assert.Equal(current.StartTime.ToFileTime(), own.StartTime);
        Assert.InRange(own.CpuTime.TotalSeconds, 0.01, current.TotalProcessorTime.TotalSeconds + 5);
        Assert.InRange(own.MemoryBytes, 1024ul * 1024, (ulong)current.WorkingSet64 * 2);
    }

    [Fact]
    public void Reader_KnowsThePathOfSystemProcesses()
    {
        IReadOnlyList<ProcessSnapshot> hosts = [.. _reader.Read().Processes.Where(p => p.ImageName == "svchost.exe")];

        Assert.NotEmpty(hosts);
        Assert.All(hosts, h => Assert.EndsWith(@"\System32\svchost.exe", h.Path, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public void Reader_KnowsWhichPortsAreListening(string address)
    {
        using var listener = new TcpListener(IPAddress.Parse(address), 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;

        Assert.Contains(port, Find(Environment.ProcessId).Ports);
    }

    [Fact]
    public void Closer_ClosesTheProcess()
    {
        using Process victim = StartVictim();

        Assert.Equal(CloseResult.Closed, new ProcessCloser().Close(Find(victim.Id)));
        Assert.True(victim.HasExited);
    }

    [Fact]
    public void Closer_DoesNotTouchAnotherProcessWithTheSamePid()
    {
        using Process victim = StartVictim();
        try
        {
            ProcessSnapshot stale = Find(victim.Id) with { StartTime = 1 };

            Assert.Equal(CloseResult.AlreadyGone, new ProcessCloser().Close(stale));
            Assert.False(victim.HasExited);
        }
        finally
        {
            victim.Kill();
        }
    }

    [Fact]
    public void Closer_ProcessThatAlreadyExited_IsGone()
    {
        using Process victim = StartVictim();
        ProcessSnapshot snapshot = Find(victim.Id);
        victim.Kill();
        victim.WaitForExit();

        Assert.Equal(CloseResult.AlreadyGone, new ProcessCloser().Close(snapshot));
    }

    private ProcessSnapshot Find(int id) => _reader.Read().Processes.Single(p => p.Id == id);

    private static Process StartVictim() =>
        Process.Start(new ProcessStartInfo("ping.exe", "-n 60 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;
}
