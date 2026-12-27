using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Text;

namespace Timonel.Core.ViewModels;

/// <summary>Una fila de la tabla: un programa o, desplegado, uno de sus procesos.</summary>
public sealed partial class ProcessRow(string key, string? parentKey, ProcessColumns columns) : ObservableObject
{
    /// <summary>Identidad de la fila entre lecturas.</summary>
    public string Key { get; } = key;

    /// <summary>La fila del programa al que pertenece, o <c>null</c> si es la del programa.</summary>
    public string? ParentKey { get; } = parentKey;

    /// <summary>Si es uno de los procesos de un programa desplegado.</summary>
    public bool IsChild => ParentKey is not null;

    public ProcessColumns Columns { get; } = columns;

    /// <summary>Los procesos que cierra esta fila.</summary>
    public IReadOnlyList<ProcessSnapshot> Processes { get; private set; } = [];

    public string ImageName { get; private set; } = "";

    /// <summary>Ruta del ejecutable, si se conoce.</summary>
    public string? Path { get; private set; }

    /// <summary>De dónde sacar el icono; vacío si no se sabe.</summary>
    public string IconPath => Path ?? "";

    /// <summary>Nombre del programa, sin el recuento de procesos.</summary>
    public string ProgramName => Processes[0].DisplayName;

    [ObservableProperty]
    public partial string Name { get; private set; } = "";

    [ObservableProperty]
    public partial string IdText { get; private set; } = "";

    [ObservableProperty]
    public partial string PortText { get; private set; } = "";

    /// <summary>Todos los puertos, para el globo de ayuda y para copiarlos.</summary>
    [ObservableProperty]
    public partial string AllPorts { get; private set; } = "";

    [ObservableProperty]
    public partial string CpuText { get; private set; } = "";

    [ObservableProperty]
    public partial string MemoryText { get; private set; } = "";

    [ObservableProperty]
    public partial string IoText { get; private set; } = "";

    [ObservableProperty]
    public partial bool CanExpand { get; private set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; internal set; }

    [ObservableProperty]
    public partial Protection Protection { get; private set; }

    /// <summary>Rellena la fila de un programa.</summary>
    internal void Update(ProcessGroup group, Protection protection, bool isExpanded, CultureInfo culture)
    {
        int count = group.Members.Count;
        CanExpand = count > 1;
        IsExpanded = isExpanded && CanExpand;
        Name = count > 1 ? $"{group.DisplayName} ({count})" : group.DisplayName;
        IdText = count > 1 ? "" : group.Members[0].Snapshot.Id.ToString(CultureInfo.InvariantCulture);
        Fill([.. group.Members.Select(m => m.Snapshot)], group.Ports, group.Cpu, group.MemoryBytes, group.IoRate, protection, culture);
    }

    /// <summary>Rellena la fila de un proceso suelto.</summary>
    internal void Update(ProcessUsage process, Protection protection, CultureInfo culture)
    {
        ProcessSnapshot snapshot = process.Snapshot;
        Name = snapshot.ImageName;
        IdText = snapshot.Id.ToString(CultureInfo.InvariantCulture);
        Fill([snapshot], snapshot.Ports, process.Cpu, snapshot.MemoryBytes, process.IoRate, protection, culture);
    }

    private void Fill(
        IReadOnlyList<ProcessSnapshot> processes, IReadOnlyList<int> ports, double cpu, ulong memory, double io,
        Protection protection, CultureInfo culture)
    {
        Processes = processes;
        ImageName = processes[0].ImageName;
        Path = processes[0].Path;
        Protection = protection;
        PortText = ports.Count > 1 ? $"{ports[0]} +{ports.Count - 1}" : ports.Count == 1 ? $"{ports[0]}" : "";
        AllPorts = string.Join(", ", ports);
        CpuText = Format.FinePercent(cpu, culture);
        MemoryText = Format.Bytes(memory, culture);
        IoText = Format.Rate(io, culture);
    }

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string state = Protection switch
        {
            Protection.Critical => ", proceso crítico de Windows",
            Protection.ByUser => ", protegido",
            _ => "",
        };
        string port = AllPorts.Length > 0 ? $", puerto {AllPorts}" : "";
        string id = IdText.Length > 0 ? $", PID {IdText}" : "";
        return $"{Name}{id}{port}, CPU {CpuText}, memoria {MemoryText}{state}";
    }
}
