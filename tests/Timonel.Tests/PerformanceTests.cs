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

    /// <summary>Sin decirlo, las cifras de antes parecen las de ahora.</summary>
    [Fact]
    public async Task FailedReading_IsTold_AndKeepsTheLastValues()
    {
        await _monitor.RefreshAsync();
        string memory = _viewModel.MemoryText;

        _reader.Error = new IOException();
        await _monitor.RefreshAsync();
        Assert.Equal((true, memory), (_viewModel.HasError, _viewModel.MemoryText));

        _reader.Error = null;
        await _monitor.RefreshAsync();
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task Gpu_IsAsBusyAsItsBusiestEngine()
    {
        _reader.Next = _reader.Next with { Gpus = [Gpu(1, "Integrada", dedicated: 0, 0, 0)] };
        await _monitor.RefreshAsync();
        Assert.True(_viewModel.HasGpu);
        Assert.Equal("—", _viewModel.GpuText);

        // Un segundo de vídeo y medio de 3D en dos segundos.
        _reader.Next = _reader.Next with { Timestamp = TimeSpan.FromSeconds(2), Gpus = [Gpu(1, "Integrada", dedicated: 0, 5_000_000, 10_000_000)] };
        await _monitor.RefreshAsync();
        Assert.Equal("50 %", _viewModel.GpuText);
        Assert.Equal("Integrada, 1,0 GB de 4,0 GB", _viewModel.GpuDetail);
    }

    [Fact]
    public async Task SeveralGpus_ShowTheBusiest_AndTellThemApart()
    {
        _reader.Next = _reader.Next with { Gpus = [Gpu(1, "Integrada", 0, 0), Gpu(2, "Dedicada", 8, 0)] };
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with { Timestamp = TimeSpan.FromSeconds(1), Gpus = [Gpu(1, "Integrada", 0, 1_000_000), Gpu(2, "Dedicada", 8, 8_000_000)] };
        await _monitor.RefreshAsync();

        Assert.Equal("80 %", _viewModel.GpuText);
        Assert.Equal("Integrada: 10 %, 1,0 GB de 4,0 GB\nDedicada: 80 %, 2,0 GB de 8,0 GB", _viewModel.GpuDetail);

        // Tras una pausa no se sabe lo que pasó: ni en la gráfica ni en cada una.
        _monitor.Pause();
        _reader.Next = _reader.Next with { Timestamp = TimeSpan.FromSeconds(100) };
        await _monitor.RefreshAsync();
        Assert.StartsWith("Integrada: —", _viewModel.GpuDetail);
    }

    [Fact]
    public async Task ReplacedGpu_OrNone_LeavesAGapInsteadOfASpike()
    {
        _reader.Next = _reader.Next with { Gpus = [Gpu(1, "Vieja", 0, 0)] };
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with { Timestamp = TimeSpan.FromSeconds(1), Gpus = [Gpu(2, "Nueva", 0, 9_000_000_000)] };
        await _monitor.RefreshAsync();
        Assert.Null(_viewModel.Gpu[^1]);

        _reader.Next = _reader.Next with { Timestamp = TimeSpan.FromSeconds(2), Gpus = [] };
        await _monitor.RefreshAsync();
        Assert.False(_viewModel.HasGpu);
        Assert.Null(_viewModel.Gpu[^1]);
    }

    private static GpuCounters Gpu(long id, string name, ulong dedicated, params ulong[] engines)
    {
        const ulong Gb = 1024ul * 1024 * 1024;
        return new GpuCounters(id, name, engines, new Capacity(dedicated * Gb, dedicated == 0 ? 0 : (dedicated - 2) * Gb), new Capacity(4 * Gb, 3 * Gb));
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
