using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Monitoring;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Rendimiento: las gráficas de los dos últimos minutos.</summary>
public sealed partial class PerformanceViewModel : ObservableObject
{
    private readonly SystemMonitor _monitor;
    private readonly CultureInfo _culture;

    /// <summary>La lectura anterior, para el porcentaje de cada tarjeta gráfica por separado.</summary>
    private SystemReading? _previous;

    public PerformanceViewModel(SystemMonitor monitor, string processorName, CultureInfo culture)
    {
        _monitor = monitor;
        _culture = culture;
        ProcessorName = processorName;
        monitor.Updated += Update;
    }

    /// <summary>Nombre comercial del procesador.</summary>
    public string ProcessorName { get; }

    [ObservableProperty]
    public partial IReadOnlyList<double?> Cpu { get; private set; } = [];

    [ObservableProperty]
    public partial string CpuText { get; private set; } = HomeViewModel.Unknown;

    [ObservableProperty]
    public partial string CpuDetail { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<double?> Memory { get; private set; } = [];

    [ObservableProperty]
    public partial string MemoryText { get; private set; } = HomeViewModel.Unknown;

    [ObservableProperty]
    public partial string MemoryDetail { get; private set; } = "";

    [ObservableProperty]
    public partial string DiskTitle { get; private set; } = T("Disco", "Disk");

    [ObservableProperty]
    public partial IReadOnlyList<double?> Disk { get; private set; } = [];

    [ObservableProperty]
    public partial string DiskText { get; private set; } = HomeViewModel.Unknown;

    [ObservableProperty]
    public partial string DiskDetail { get; private set; } = "";

    /// <summary>Si hay alguna tarjeta gráfica que enseñar.</summary>
    [ObservableProperty]
    public partial bool HasGpu { get; private set; }

    /// <summary>La más ocupada en cada momento.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<double?> Gpu { get; private set; } = [];

    [ObservableProperty]
    public partial string GpuText { get; private set; } = HomeViewModel.Unknown;

    /// <summary>Cuál es y su memoria. Con varias, una por línea y con su porcentaje.</summary>
    [ObservableProperty]
    public partial string GpuDetail { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<double?> Received { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<double?> Sent { get; private set; } = [];

    [ObservableProperty]
    public partial string ReceivedText { get; private set; } = HomeViewModel.Unknown;

    [ObservableProperty]
    public partial string SentText { get; private set; } = HomeViewModel.Unknown;

    /// <summary>Tope del eje de la red, que no tiene un máximo natural.</summary>
    [ObservableProperty]
    public partial double NetworkMaximum { get; private set; } = MinimumNetworkScale;

    /// <summary>Por debajo de esto no se amplía el eje: el ruido de fondo parecería una descarga.</summary>
    private const double MinimumNetworkScale = 100 * 1024;

    /// <summary>Redondea hacia arriba a 1, 2 o 5 por una potencia de diez de KB, MB o GB, para que el tope se lea bien.</summary>
    public static double RoundScale(double value)
    {
        if (value <= MinimumNetworkScale) return MinimumNetworkScale;

        double unit = 1;
        while (value / unit >= 1024) unit *= 1024;

        double power = Math.Pow(10, Math.Floor(Math.Log10(value / unit)));
        double leading = value / unit / power;
        double nice = leading <= 1 ? 1 : leading <= 2 ? 2 : leading <= 5 ? 5 : 10;
        return nice * power * unit;
    }

    /// <summary>Si la última lectura falló. Se conservan los valores anteriores.</summary>
    [ObservableProperty]
    public partial bool HasError { get; private set; }

    private void Update()
    {
        HasError = _monitor.HasError;
        if (HasError || _monitor.Latest is not { } reading) return;

        IReadOnlyList<SystemSample> history = _monitor.History;
        SystemSample last = history[^1];

        Cpu = [.. history.Select(s => s.Cpu)];
        CpuText = Percent(last.Cpu);
        CpuDetail = $"{reading.ProcessCount.ToString("N0", _culture)} {T("procesos", "processes")}, "
            + $"{reading.ThreadCount.ToString("N0", _culture)} {T("subprocesos", "threads")}";

        Memory = [.. history.Select(s => s.Memory)];
        MemoryText = Percent(last.Memory);
        MemoryDetail = HomeViewModel.Describe(reading.Memory, _culture);

        DiskTitle = T($"Disco {reading.SystemDriveName}", $"Disk {reading.SystemDriveName}");
        Disk = [.. history.Select(s => s.DiskActive)];
        DiskText = Percent(last.DiskActive);
        DiskDetail = T($"Lee {Rate(last.DiskRead)}, escribe {Rate(last.DiskWrite)}", $"Reads {Rate(last.DiskRead)}, writes {Rate(last.DiskWrite)}");

        HasGpu = reading.Gpus.Count > 0;
        Gpu = [.. history.Select(s => s.Gpu)];
        GpuText = Percent(last.Gpu);

        // Sin dato en la gráfica tampoco lo hay para cada una: la lectura anterior es de antes de una pausa.
        double seconds = last.Gpu is null || _previous is null ? 0 : (reading.Timestamp - _previous.Timestamp).TotalSeconds;
        GpuDetail = string.Join("\n", reading.Gpus.Select(g => Describe(g, seconds, isAlone: reading.Gpus.Count == 1)));
        _previous = reading;

        Received = [.. history.Select(s => s.Received)];
        Sent = [.. history.Select(s => s.Sent)];
        ReceivedText = Rate(last.Received);
        SentText = Rate(last.Sent);
        NetworkMaximum = RoundScale(history.Max(s => Math.Max(s.Received ?? 0, s.Sent ?? 0)));
    }

    private string Describe(GpuCounters gpu, double seconds, bool isAlone)
    {
        // Las integradas usan la memoria del equipo, y su memoria propia puede ser nada.
        Capacity memory = gpu.Dedicated.Total > 0 ? gpu.Dedicated : gpu.Shared;
        string used = $"{Format.Bytes(memory.Used, _culture)} {T("de", "of")} {Format.Bytes(memory.Total, _culture)}";
        if (isAlone) return $"{gpu.Name}, {used}";

        double? usage = GpuCounters.UsagePercent(_previous?.Gpus.FirstOrDefault(p => p.Id == gpu.Id), gpu, seconds);
        return $"{gpu.Name}: {Percent(usage)}, {used}";
    }

    private string Percent(double? value) => value is { } v ? Format.Percent(v, _culture) : HomeViewModel.Unknown;

    private string Rate(double? value) => value is { } v ? Format.Rate(v, _culture) : HomeViewModel.Unknown;
}
