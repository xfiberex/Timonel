using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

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

    /// <summary>Si es la fila de un usuario, con todos sus procesos dentro.</summary>
    public bool IsOwner { get; private set; }

    public ProcessColumns Columns { get; } = columns;

    /// <summary>Los procesos que cierra esta fila: los suyos, menos los protegidos. Vacío si no se puede cerrar ninguno.</summary>
    public IReadOnlyList<ProcessSnapshot> Closable { get; private set; } = [];

    /// <summary>El proceso, o el primero del programa.</summary>
    public ProcessSnapshot First { get; private set; } = null!;

    public string ImageName { get; private set; } = "";

    /// <summary>Ruta del ejecutable, si se conoce.</summary>
    public string? Path { get; private set; }

    /// <summary>De dónde sacar el icono; vacío si no se sabe.</summary>
    public string IconPath => Path ?? "";

    /// <summary>El nombre, sin el recuento de procesos.</summary>
    public string PlainName { get; private set; } = "";

    /// <summary>Lo que ayuda a distinguirlo, al lado del nombre y más apagado.</summary>
    [ObservableProperty]
    public partial string Detail { get; private set; } = "";

    /// <summary>Por qué parece olvidado; vacío si no lo parece.</summary>
    [ObservableProperty]
    public partial string IdleText { get; private set; } = "";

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

    /// <summary>Si lee o escribe algo. Con casi todos es que no, y decirlo en cada fila sería ruido.</summary>
    private bool _hasIo;

    [ObservableProperty]
    public partial bool CanExpand { get; private set; }

    [ObservableProperty]
    public partial bool IsExpanded { get; internal set; }

    /// <summary>El programa o el usuario del que cuelga, para decirlo: en pantalla solo se nota por el sangrado.</summary>
    public string ParentName { get; private set; } = "";

    [ObservableProperty]
    public partial Protection Protection { get; private set; }

    /// <summary>Rellena la fila de un programa, o la de un proceso de desarrollo suelto.</summary>
    internal void Update(ProcessGroup group, ProcessGuard guard, TimeSpan? idle, bool isExpanded, CultureInfo culture)
    {
        ProcessSnapshot first = group.Members[0].Snapshot;
        int count = group.Members.Count;
        CanExpand = count > 1;
        IsExpanded = isExpanded && CanExpand;
        PlainName = count > 1 ? first.DisplayName : first.Label;
        Name = count > 1 ? $"{PlainName} ({count})" : PlainName;
        Detail = PlainName == first.DisplayName ? "" : first.ImageName;
        IdText = count > 1 ? "" : first.Id.ToString(CultureInfo.InvariantCulture);
        Fill([.. group.Members.Select(m => m.Snapshot)], group.Ports, group.Cpu, group.MemoryBytes, group.IoRate, guard, idle, culture);
    }

    /// <summary>
    /// Rellena la fila de un usuario. No se puede cerrar: serían todos sus programas de golpe, también este.
    /// </summary>
    internal void UpdateOwner(ProcessGroup group, bool isExpanded, CultureInfo culture)
    {
        IsOwner = true;
        CanExpand = true;
        IsExpanded = isExpanded;
        First = group.Members[0].Snapshot;
        PlainName = ProcessGroup.NameOfOwner(First.Owner);
        Name = $"{PlainName} ({group.Members.Count})";
        CpuText = Format.FinePercent(group.Cpu, culture);
        MemoryText = Format.Bytes(group.MemoryBytes, culture);
        IoText = Format.Rate(group.IoRate, culture);
        _hasIo = group.IoRate >= 1;
    }

    /// <summary>Rellena la fila de un proceso suelto, o dentro de su programa o su usuario.</summary>
    /// <param name="process">El proceso.</param>
    /// <param name="guard">Lo que no se puede cerrar.</param>
    /// <param name="idle">Cuánto lleva parado, si parece olvidado.</param>
    /// <param name="isDetailed">Si se dice también qué programa es y de quién.</param>
    /// <param name="parentName">De qué fila cuelga, o vacío.</param>
    /// <param name="culture">Para los números.</param>
    internal void Update(ProcessUsage process, ProcessGuard guard, TimeSpan? idle, bool isDetailed, string parentName, CultureInfo culture)
    {
        ProcessSnapshot snapshot = process.Snapshot;
        ParentName = parentName;
        PlainName = snapshot.Label;
        Name = snapshot.ImageName;
        Detail = !isDetailed ? snapshot.Dev?.Label ?? ""
            : string.Join(" · ", new[] { snapshot.Label == snapshot.ImageName ? "" : snapshot.Label, ProcessGroup.NameOfOwner(snapshot.Owner) }.Where(t => t.Length > 0));
        IdText = snapshot.Id.ToString(CultureInfo.InvariantCulture);
        Fill([snapshot], snapshot.Ports, process.Cpu, snapshot.MemoryBytes, process.IoRate, guard, idle, culture);
    }

    private void Fill(
        IReadOnlyList<ProcessSnapshot> processes, IReadOnlyList<int> ports, double cpu, ulong memory, double io,
        ProcessGuard guard, TimeSpan? idle, CultureInfo culture)
    {
        First = processes[0];
        ImageName = First.ImageName;
        Path = First.Path;
        Closable = [.. processes.Where(p => guard.Check(p) == Protection.None)];
        Protection = Closable.Count > 0 ? Protection.None : guard.Check(First);
        IdleText = idle is { } time ? T($"Lleva {Format.Duration(time)} sin actividad y ocupa un puerto", $"Idle for {Format.Duration(time)} and holding a port") : "";
        PortText = ports.Count > 1 ? $"{ports[0]} +{ports.Count - 1}" : ports.Count == 1 ? $"{ports[0]}" : "";
        AllPorts = string.Join(", ", ports);
        CpuText = Format.FinePercent(cpu, culture);
        MemoryText = Format.Bytes(memory, culture);
        IoText = Format.Rate(io, culture);
        _hasIo = io >= 1;
    }

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string state = Protection switch
        {
            Protection.Critical => T(", proceso crítico de Windows", ", critical Windows process"),
            Protection.ByUser => T(", protegido", ", protected"),
            _ => "",
        };
        string detail = Detail.Length > 0 ? $", {Detail}" : "";
        string port = AllPorts.Length == 0 ? ""
            : AllPorts.Contains(',') ? $", {T("puertos", "ports")} {AllPorts}"
            : $", {T("puerto", "port")} {AllPorts}";
        string id = IdText.Length > 0 ? $", PID {IdText}" : "";
        string io = _hasIo ? $", {T("entrada y salida", "input and output")} {IoText}" : "";
        string idle = IdleText.Length > 0 ? $", {IdleText}" : "";
        return $"{Name}{GroupText.Of(CanExpand, IsExpanded, ParentName)}{detail}{id}{port}, CPU {CpuText}, {T("memoria", "memory")} {MemoryText}{io}{state}{idle}";
    }
}
