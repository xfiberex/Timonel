using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Monitoring;
using Timonel.Core.Text;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Inicio. No conoce WinUI: la página decide cada cuánto se refresca.</summary>
public sealed partial class HomeViewModel(ISystemReader reader, CultureInfo culture) : ObservableObject
{
    private const string Unknown = "—";

    private CpuTimes? _previousCpu;
    private bool _isReading;

    [ObservableProperty]
    public partial double CpuPercent { get; private set; }

    [ObservableProperty]
    public partial string CpuText { get; private set; } = Unknown;

    [ObservableProperty]
    public partial double MemoryPercent { get; private set; }

    [ObservableProperty]
    public partial string MemoryText { get; private set; } = Unknown;

    [ObservableProperty]
    public partial string MemoryDetail { get; private set; } = "";

    [ObservableProperty]
    public partial string DriveTitle { get; private set; } = "Disco";

    [ObservableProperty]
    public partial double DrivePercent { get; private set; }

    [ObservableProperty]
    public partial string DriveText { get; private set; } = Unknown;

    [ObservableProperty]
    public partial string DriveDetail { get; private set; } = "";

    [ObservableProperty]
    public partial string ProcessCount { get; private set; } = Unknown;

    [ObservableProperty]
    public partial string Uptime { get; private set; } = Unknown;

    /// <summary>Si la última lectura falló. Se conservan los valores anteriores.</summary>
    [ObservableProperty]
    public partial bool HasError { get; private set; }

    /// <summary>
    /// Toma una lectura en segundo plano y actualiza la página. Si la anterior sigue en marcha, no hace nada: con el
    /// disco ocupado, las peticiones se acumularían.
    /// </summary>
    public async Task RefreshAsync()
    {
        if (_isReading) return;

        _isReading = true;
        try
        {
            Apply(await Task.Run(reader.Read));
            HasError = false;
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
        {
            HasError = true;
        }
        finally
        {
            _isReading = false;
        }
    }

    /// <summary>Olvida la lectura previa de CPU, para no promediar el rato que la ventana estuvo oculta.</summary>
    public void Pause() => _previousCpu = null;

    private void Apply(SystemReading reading)
    {
        // La primera lectura no da porcentaje: hacen falta dos para saber qué pasó entre ellas.
        if (_previousCpu is { } previous && CpuTimes.UsagePercent(previous, reading.Cpu) is { } cpu)
        {
            CpuPercent = cpu;
            CpuText = Format.Percent(cpu, culture);
        }

        _previousCpu = reading.Cpu;

        MemoryPercent = reading.Memory.UsedPercent;
        MemoryText = Format.Percent(reading.Memory.UsedPercent, culture);
        MemoryDetail = Describe(reading.Memory);

        DriveTitle = $"Disco {reading.SystemDriveName}";
        DrivePercent = reading.SystemDrive?.UsedPercent ?? 0;
        DriveText = reading.SystemDrive is { } drive ? Format.Percent(drive.UsedPercent, culture) : Unknown;
        DriveDetail = reading.SystemDrive is { } space ? Describe(space) : "No se pudo leer";

        ProcessCount = reading.ProcessCount.ToString("N0", culture);
        Uptime = Format.Duration(reading.Uptime);
    }

    private string Describe(Capacity capacity) =>
        $"{Format.Bytes(capacity.Used, culture)} de {Format.Bytes(capacity.Total, culture)}, "
        + $"{Format.Bytes(capacity.Free, culture)} libres";
}
