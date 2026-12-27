using System.Globalization;
using Timonel.Core.Monitoring;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

public class HomeViewModelTests
{
    private readonly FakeSystemReader _reader = new();
    private readonly SystemMonitor _monitor;
    private readonly HomeViewModel _viewModel;

    public HomeViewModelTests()
    {
        _monitor = new SystemMonitor(_reader);
        _viewModel = new HomeViewModel(_monitor, CultureInfo.GetCultureInfo("es-ES"));
    }

    [Fact]
    public async Task FirstReading_ShowsMemoryAndDrive_ButNotCpu()
    {
        await _monitor.RefreshAsync();

        Assert.Equal("—", _viewModel.CpuText);
        Assert.Equal("75 %", _viewModel.MemoryText);
        Assert.Equal("6,0 GB de 8,0 GB, 2,0 GB libres", _viewModel.MemoryDetail);
        Assert.Equal("Disco C:", _viewModel.DriveTitle);
        Assert.Equal("90 %", _viewModel.DriveText);
    }

    [Fact]
    public async Task SecondReading_ShowsCpu()
    {
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 100, 0) };
        await _monitor.RefreshAsync();

        Assert.Equal("25 %", _viewModel.CpuText);
        Assert.Equal(25, _viewModel.CpuPercent);
    }

    [Fact]
    public async Task AfterPause_CpuKeepsItsValueUntilThereAreTwoNewReadings()
    {
        await _monitor.RefreshAsync();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 100, 0) };
        await _monitor.RefreshAsync();

        _monitor.Pause();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 1000, 0) };
        await _monitor.RefreshAsync();

        Assert.Equal("25 %", _viewModel.CpuText);
    }

    [Fact]
    public async Task FailedReading_KeepsTheLastValuesAndRecovers()
    {
        await _monitor.RefreshAsync();

        _reader.Error = new IOException();
        await _monitor.RefreshAsync();
        Assert.True(_viewModel.HasError);
        Assert.Equal("75 %", _viewModel.MemoryText);

        _reader.Error = null;
        await _monitor.RefreshAsync();
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task UnreadableDrive_SaysSoInsteadOfShowingZero()
    {
        _reader.Next = _reader.Next with { SystemDrive = null };
        await _monitor.RefreshAsync();

        Assert.Equal("—", _viewModel.DriveText);
        Assert.Equal("No se pudo leer", _viewModel.DriveDetail);
    }
}
