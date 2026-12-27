using System.Globalization;
using Timonel.Core.Monitoring;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

public class HomeViewModelTests
{
    private const ulong Gb = 1024ul * 1024 * 1024;

    private readonly FakeReader _reader = new();
    private readonly HomeViewModel _viewModel;

    public HomeViewModelTests() => _viewModel = new(_reader, CultureInfo.GetCultureInfo("es-ES"));

    [Fact]
    public async Task FirstReading_ShowsMemoryAndDrive_ButNotCpu()
    {
        await _viewModel.RefreshAsync();

        Assert.Equal("—", _viewModel.CpuText);
        Assert.Equal("75 %", _viewModel.MemoryText);
        Assert.Equal("6,0 GB de 8,0 GB, 2,0 GB libres", _viewModel.MemoryDetail);
        Assert.Equal("Disco C:", _viewModel.DriveTitle);
        Assert.Equal("90 %", _viewModel.DriveText);
    }

    [Fact]
    public async Task SecondReading_ShowsCpu()
    {
        await _viewModel.RefreshAsync();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 100, 0) };
        await _viewModel.RefreshAsync();

        Assert.Equal("25 %", _viewModel.CpuText);
        Assert.Equal(25, _viewModel.CpuPercent);
    }

    [Fact]
    public async Task AfterPause_CpuKeepsItsValueUntilThereAreTwoNewReadings()
    {
        await _viewModel.RefreshAsync();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 100, 0) };
        await _viewModel.RefreshAsync();

        _viewModel.Pause();
        _reader.Next = _reader.Next with { Cpu = new CpuTimes(75, 1000, 0) };
        await _viewModel.RefreshAsync();

        Assert.Equal("25 %", _viewModel.CpuText);
    }

    [Fact]
    public async Task FailedReading_KeepsTheLastValuesAndRecovers()
    {
        await _viewModel.RefreshAsync();

        _reader.Error = new IOException();
        await _viewModel.RefreshAsync();
        Assert.True(_viewModel.HasError);
        Assert.Equal("75 %", _viewModel.MemoryText);

        _reader.Error = null;
        await _viewModel.RefreshAsync();
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task UnreadableDrive_SaysSoInsteadOfShowingZero()
    {
        _reader.Next = _reader.Next with { SystemDrive = null };
        await _viewModel.RefreshAsync();

        Assert.Equal("—", _viewModel.DriveText);
        Assert.Equal("No se pudo leer", _viewModel.DriveDetail);
    }

    private sealed class FakeReader : ISystemReader
    {
        public SystemReading Next { get; set; } = new(
            default, new Capacity(8 * Gb, 2 * Gb), new Capacity(100 * Gb, 10 * Gb), "C:", 200, TimeSpan.FromHours(1));

        public Exception? Error { get; set; }

        public SystemReading Read() => Error is null ? Next : throw Error;
    }
}
