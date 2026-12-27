using System.Globalization;
using Timonel.Core.Monitoring;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

public class PerformanceTests
{
    private readonly FakeSystemReader _reader = new();
    private readonly SystemMonitor _monitor;
    private readonly PerformanceViewModel _viewModel;

    public PerformanceTests()
    {
        _monitor = new SystemMonitor(_reader);
        _viewModel = new PerformanceViewModel(_monitor, "CPU de prueba", CultureInfo.GetCultureInfo("es-ES"));
        _reader.Next = _reader.Next with
        {
            Disk = new DiskCounters(0, 0, 0, 0),
            Network = new NetworkCounters("wifi", 0, 0),
        };
    }

    [Fact]
    public async Task DiskAndNetwork_AreRatesBetweenReadings()
    {
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with
        {
            Timestamp = TimeSpan.FromSeconds(2),
            Disk = new DiskCounters(4096, 2048, 75, 100),
            Network = new NetworkCounters("wifi", 1024 * 1024, 2048),
        };
        await _monitor.RefreshAsync();

        Assert.Equal("25 %", _viewModel.DiskText);
        Assert.Equal("Lee 2 KB/s, escribe 1 KB/s", _viewModel.DiskDetail);
        Assert.Equal("512 KB/s", _viewModel.ReceivedText);
        Assert.Equal("1 KB/s", _viewModel.SentText);
    }

    [Fact]
    public async Task ChangingNetwork_LeavesAGapInsteadOfASpike()
    {
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with
        {
            Timestamp = TimeSpan.FromSeconds(2),
            Network = new NetworkCounters("cable", 900_000_000, 900_000_000),
        };
        await _monitor.RefreshAsync();

        Assert.Null(_viewModel.Received[^1]);
        Assert.Equal("—", _viewModel.ReceivedText);
    }

    [Fact]
    public async Task Pause_LeavesASingleGap()
    {
        await _monitor.RefreshAsync();
        _monitor.Pause();
        _monitor.Pause();
        await _monitor.RefreshAsync();

        Assert.Equal([75, null, 75], _viewModel.Memory);
    }

    [Fact]
    public async Task History_IsBounded()
    {
        for (int i = 0; i < SystemMonitor.Capacity + 5; i++) await _monitor.RefreshAsync();

        Assert.Equal(SystemMonitor.Capacity, _viewModel.Memory.Count);
    }

    [Theory]
    [InlineData(0, 100 * 1024)]
    [InlineData(150 * 1024, 200 * 1024)]
    [InlineData(1.2 * 1024 * 1024, 2 * 1024 * 1024)]
    [InlineData(700.0 * 1024, 1000 * 1024)]
    public void NetworkScale_IsARoundNumberAboveTheData(double value, double expected) =>
        Assert.Equal(expected, PerformanceViewModel.RoundScale(value), 3);
}
