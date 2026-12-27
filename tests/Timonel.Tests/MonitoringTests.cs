using Timonel.Core.Monitoring;

namespace Timonel.Tests;

public class MonitoringTests
{
    [Fact]
    public void Cpu_KernelTimeIncludesIdle_SoIdleIsNotCountedAsWork()
    {
        // 100 de núcleo (80 de ellos inactivos) + 100 de usuario = 200 en total, 120 ocupados.
        double? usage = CpuTimes.UsagePercent(new(10, 50, 20), new(90, 150, 120));

        Assert.Equal(60, usage);
    }

    [Fact]
    public void Cpu_FullyIdle_IsZero() =>
        Assert.Equal(0, CpuTimes.UsagePercent(default, new(100, 100, 0)));

    [Fact]
    public void Cpu_NoTimeElapsed_IsUnknown() =>
        Assert.Null(CpuTimes.UsagePercent(new(5, 5, 5), new(5, 5, 5)));

    [Fact]
    public void Cpu_CountersGoingBackwards_IsUnknown() =>
        Assert.Null(CpuTimes.UsagePercent(new(5, 10, 5), new(5, 9, 50)));

    [Fact]
    public void Capacity_ComputesUsedAndPercent()
    {
        var capacity = new Capacity(200, 50);

        Assert.Equal(150ul, capacity.Used);
        Assert.Equal(75, capacity.UsedPercent);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(100, 150, 0)]
    public void Capacity_IncoherentReading_StaysInRange(ulong total, ulong free, double expected) =>
        Assert.Equal(expected, new Capacity(total, free).UsedPercent);
}
