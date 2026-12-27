using System.Diagnostics;
using Timonel.Core.Monitoring;
using Timonel.Native;

namespace Timonel.Tests;

/// <summary>Contra el Windows real: comprueba que las estructuras nativas están bien declaradas.</summary>
public class SystemReaderTests
{
    private readonly SystemReading _reading = new SystemReader().Read();

    [Fact]
    public void Memory_MatchesWhatDotNetSees()
    {
        ulong expected = (ulong)GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

        Assert.Equal(expected, _reading.Memory.Total);
        Assert.InRange(_reading.Memory.UsedPercent, 1, 100);
    }

    [Fact]
    public void ProcessCount_MatchesTheProcessList()
    {
        int expected = Process.GetProcesses().Length;

        Assert.InRange(_reading.ProcessCount, expected * 0.8, expected * 1.2);
    }

    [Fact]
    public void Drive_IsTheOneWithWindows()
    {
        Assert.Equal(Environment.SystemDirectory[..2], _reading.SystemDriveName);
        Assert.NotNull(_reading.SystemDrive);
        Assert.True(_reading.SystemDrive.Value.Total > 0);
    }

    [Fact]
    public async Task Cpu_CanBeMeasuredBetweenTwoReadings()
    {
        await Task.Delay(200);
        double? usage = CpuTimes.UsagePercent(_reading.Cpu, new SystemReader().Read().Cpu);

        Assert.NotNull(usage);
        Assert.InRange(usage.Value, 0, 100);
    }

    [Fact]
    public void Disk_CountersAreAvailableWithoutAdministrator()
    {
        Assert.NotNull(_reading.Disk);
        Assert.True(_reading.Disk.Value.BytesRead > 0);
        Assert.InRange(_reading.Disk.Value.IdleTime, 1ul, _reading.Disk.Value.QueryTime);
    }

    [Fact]
    public void Processor_HasAName() => Assert.NotEqual("Procesador", SystemReader.ProcessorName);
}
