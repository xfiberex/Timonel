using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Monitoring;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Inicio.</summary>
public sealed partial class HomeViewModel : ObservableObject
{
    internal const string Unknown = "—";

    private readonly SystemMonitor _monitor;
    private readonly CultureInfo _culture;

    public HomeViewModel(SystemMonitor monitor, CultureInfo culture)
    {
        _monitor = monitor;
        _culture = culture;
        monitor.Updated += Update;
    }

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
    public partial string DriveTitle { get; private set; } = T("Disco", "Disk");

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

    private void Update()
    {
        HasError = _monitor.HasError;
        if (HasError || _monitor.Latest is not { } reading) return;

        // Sin dos lecturas no hay porcentaje de CPU: se deja el último conocido.
        if (_monitor.History[^1].Cpu is { } cpu)
        {
            CpuPercent = cpu;
            CpuText = Format.Percent(cpu, _culture);
        }

        MemoryPercent = reading.Memory.UsedPercent;
        MemoryText = Format.Percent(reading.Memory.UsedPercent, _culture);
        MemoryDetail = Describe(reading.Memory, _culture);

        DriveTitle = T($"Disco {reading.SystemDriveName}", $"Disk {reading.SystemDriveName}");
        DrivePercent = reading.SystemDrive?.UsedPercent ?? 0;
        DriveText = reading.SystemDrive is { } drive ? Format.Percent(drive.UsedPercent, _culture) : Unknown;
        DriveDetail = reading.SystemDrive is { } space ? Describe(space, _culture) : T("No se pudo leer", "Couldn’t read it");

        ProcessCount = reading.ProcessCount.ToString("N0", _culture);
        Uptime = Format.Duration(reading.Uptime);
    }

    internal static string Describe(Capacity capacity, CultureInfo culture) =>
        $"{Format.Bytes(capacity.Used, culture)} {T("de", "of")} {Format.Bytes(capacity.Total, culture)}, "
        + $"{Format.Bytes(capacity.Free, culture)} {T("libres", "free")}";
}
