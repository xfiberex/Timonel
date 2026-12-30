using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Las vistas de Procesos.</summary>
public enum ProcessView
{
    /// <summary>Por programa.</summary>
    Programs,

    /// <summary>Solo los de desarrollo, uno a uno.</summary>
    Development,

    /// <summary>Todos, uno a uno.</summary>
    Details,

    /// <summary>Por usuario.</summary>
    Users,
}

/// <summary>Estado de la página Procesos.</summary>
public sealed partial class ProcessesViewModel : ObservableObject
{
    private readonly ProcessMonitor _monitor;
    private readonly ProcessGuard _guard;
    private readonly ProcessKiller _killer;
    private readonly AppSettings _settings;
    private readonly CultureInfo _culture;
    private readonly ZombieFinder _zombies = new();
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyDictionary<(int, long), TimeSpan> _idle = new Dictionary<(int, long), TimeSpan>();
    private bool _isActive;

    /// <summary>El orden de cada vista, para recuperarlo al volver. A Desarrollo se viene a buscar un puerto.</summary>
    private readonly Dictionary<ProcessView, (ProcessSort Sort, bool IsDescending)> _orders = new() { [ProcessView.Development] = (ProcessSort.Port, false) };

    public ProcessesViewModel(
        ProcessMonitor monitor, ProcessGuard guard, ProcessKiller killer, AppSettings settings, CultureInfo culture)
    {
        _monitor = monitor;
        _guard = guard;
        _killer = killer;
        _settings = settings;
        _culture = culture;
        monitor.Updated += OnUpdated;
    }

    /// <summary>Las filas van a cambiar.</summary>
    public event Action? RowsChanging;

    /// <summary>Las filas ya cambiaron, y quizá de hueco: la página tiene que mover la selección con ellas.</summary>
    public event Action? RowsChanged;

    /// <summary>Las filas, en el orden en que se ven. Cada una es el mismo objeto mientras viva su proceso.</summary>
    public IReadOnlyList<ProcessRow> Rows { get; private set; } = [];

    /// <summary>
    /// Los huecos de la tabla, que es a lo que se enlaza la lista. Al reordenar cambia qué fila ocupa cada hueco, y los
    /// huecos no se mueven: solo se añaden o quitan por el final. Mover elementos le quita la selección a la lista de
    /// WinUI, y aquí pasaría en cada lectura.
    /// </summary>
    public ObservableCollection<RowSlot> Slots { get; } = [];

    public ProcessColumns Columns { get; } = new();

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    public partial ProcessSort Sort { get; private set; } = ProcessSort.Memory;

    [ObservableProperty]
    public partial bool IsDescending { get; private set; } = true;

    /// <summary>Qué se enseña.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDevelopment))]
    public partial ProcessView View { get; private set; }

    /// <summary>Si solo se enseñan los procesos de desarrollo, uno a uno.</summary>
    public bool IsDevelopment => View == ProcessView.Development;

    /// <summary>Cuánto se lleva en total lo que se está desarrollando.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    /// <summary>Qué decir cuando no hay filas; vacío si las hay o si todavía no se ha leído nada.</summary>
    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    /// <summary>
    /// Mientras sea cierto, las filas no cambian de sitio: con el ratón o el teclado en la tabla, un reordenado pondría
    /// otro programa justo donde se va a pulsar.
    /// </summary>
    public bool HoldOrder { get; set; }

    /// <summary>
    /// Si la página está a la vista. Con ella cerrada, el Auto-Kill o el Zombie Finder pueden seguir leyendo, y no hay por
    /// qué recolocar una tabla que nadie ve.
    /// </summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            _isActive = value;
            if (value) Render(keepOrder: false);
            else HoldOrder = false;
        }
    }

    /// <summary>Pide una lectura; la tabla se actualiza cuando llega.</summary>
    public Task RefreshAsync() => _monitor.RefreshAsync();

    /// <summary>Los datos de un proceso, para leerlos con calma.</summary>
    public IReadOnlyList<ProcessDetail> Describe(ProcessSnapshot process) =>
        ProcessDetail.Of(process, [.. _monitor.Processes.Select(p => p.Snapshot)], DateTimeOffset.Now, _culture);

    /// <summary>Cambia de vista.</summary>
    public void Show(ProcessView view)
    {
        if (View == view) return;

        _orders[View] = (Sort, IsDescending);
        View = view;
        (Sort, IsDescending) = _orders.GetValueOrDefault(view, (ProcessSort.Memory, true));

        // Un mismo proceso está suelto en una vista y dentro de un programa en otra: las filas no valen de una a otra.
        Rows = [];
        Render(keepOrder: false);
    }

    /// <summary>Ordena por una columna; si ya lo estaba, invierte el sentido. Los consumos empiezan por el mayor.</summary>
    public void SortBy(ProcessSort column)
    {
        IsDescending = column == Sort ? !IsDescending : column is ProcessSort.Cpu or ProcessSort.Memory or ProcessSort.Io;
        Sort = column;
        Render(keepOrder: false);
    }

    /// <summary>Despliega o pliega un programa.</summary>
    public void SetExpanded(ProcessRow row, bool isExpanded)
    {
        if (!row.CanExpand || row.IsExpanded == isExpanded) return;

        if (isExpanded) _expanded.Add(row.Key);
        else _expanded.Remove(row.Key);
        Render(keepOrder: true);
    }

    /// <summary>Cierra un proceso o un programa y vuelve a leer.</summary>
    public async Task<CloseReport> CloseAsync(IReadOnlyList<ProcessSnapshot> processes)
    {
        CloseReport report = await Task.Run(() => _killer.Close(processes));
        await _monitor.RefreshAfterChangeAsync();
        return report;
    }

    /// <summary>Cierra varios procesos de desarrollo y vuelve a leer.</summary>
    public async Task<BatchReport> CloseManyAsync(IReadOnlyList<ProcessSnapshot> processes)
    {
        BatchReport report = await Task.Run(() => _killer.CloseDevelopment(processes, CloseOrigin.Batch));
        await _monitor.RefreshAfterChangeAsync();
        return report;
    }

    /// <summary>Los procesos de desarrollo que se pueden cerrar, estén o no en la búsqueda actual.</summary>
    public IReadOnlyList<ProcessSnapshot> ClosableDevelopment() =>
        [.. _monitor.Development.Select(p => p.Snapshot).Where(p => _guard.Check(p) == Protection.None)];

    /// <summary>Vuelve a pintar las protecciones después de cambiarlas.</summary>
    public void RefreshProtection() => Render(keepOrder: true);

    partial void OnSearchChanged(string value) => Render(keepOrder: false);

    private void OnUpdated()
    {
        HasError = _monitor.HasError;
        if (HasError) return;

        _idle = _zombies.Track(_monitor.Processes, _monitor.Timestamp, _settings.ZombieThreshold);
        if (IsActive) Render(keepOrder: HoldOrder);
    }

    private void Render(bool keepOrder)
    {
        if (_monitor.Processes.Count == 0) return;

        // El sitio que ocupa ahora cada fila. Con el orden retenido manda; lo nuevo va al final.
        Dictionary<string, int> places = keepOrder
            ? Rows.Select((row, index) => (row.Key, index)).ToDictionary(p => p.Key, p => p.index)
            : [];
        int Place(string key) => places.GetValueOrDefault(key, int.MaxValue);

        Dictionary<string, ProcessRow> existing = Rows.ToDictionary(r => r.Key);
        ProcessRow Reuse(string key, string? parent) => existing.GetValueOrDefault(key) ?? new ProcessRow(key, parent, Columns);

        string search = Search.Trim();
        IEnumerable<ProcessGroup> groups = View switch
        {
            ProcessView.Development => ProcessGroup.OneByOne(_monitor.Development, search),
            ProcessView.Details => ProcessGroup.OneByOneWithOwner(_monitor.Processes, search),
            ProcessView.Users => ProcessGroup.ByOwner(_monitor.Processes, search),
            _ => ProcessGroup.ByProgram(_monitor.Processes, search),
        };

        var rows = new List<ProcessRow>(Rows.Count + 8);
        foreach (ProcessGroup group in groups.OrderBy(g => Place(g.Key)).ThenBy(g => g, GroupOrder))
        {
            ProcessRow row = Reuse(group.Key, null);
            if (View == ProcessView.Users) row.UpdateOwner(group, _expanded.Contains(group.Key), _culture);
            else if (View == ProcessView.Details) row.Update(group.Members[0], _guard, IdleOf(group.Members[0]), isDetailed: true, "", _culture);
            else row.Update(group, _guard, group.Members.Count == 1 ? IdleOf(group.Members[0]) : null, _expanded.Contains(group.Key), _culture);
            rows.Add(row);
            if (!row.IsExpanded) continue;

            foreach ((string key, ProcessUsage member) in group.Members
                .Select(m => (Key: ProcessGroup.KeyOf(m.Snapshot), Member: m))
                .OrderBy(m => Place(m.Key)).ThenBy(m => m.Member, MemberOrder))
            {
                ProcessRow child = Reuse(key, group.Key);
                child.Update(member, _guard, IdleOf(member), isDetailed: false, row.PlainName, _culture);
                rows.Add(child);
            }
        }

        Fill(rows);
        Summary = IsDevelopment ? Summarize([.. _monitor.Development]) : "";
        EmptyText = rows.Count > 0 ? ""
            : search.Length == 0 ? T("No hay ningún proceso de desarrollo en marcha.", "No development processes are running.")
            : IsDevelopment ? T($"Ningún proceso de desarrollo coincide con «{search}». Prueba en Todos.", $"No development process matches “{search}”. Try All.")
            : int.TryParse(search, out int number) ? T($"Ningún proceso usa el puerto {number} ni tiene ese PID.", $"No process uses port {number} or has that PID.")
            : T($"Ningún proceso coincide con «{search}».", $"No process matches “{search}”.");
    }

    private TimeSpan? IdleOf(ProcessUsage process) => _idle.TryGetValue(process.Snapshot.Identity, out TimeSpan idle) ? idle : null;

    private string Summarize(IReadOnlyList<ProcessUsage> processes)
    {
        if (processes.Count == 0) return "";

        ulong memory = 0;
        foreach (ProcessUsage process in processes) memory += process.Snapshot.MemoryBytes;
        string count = processes.Count == 1
            ? T("1 proceso usa", "1 process uses")
            : T($"{processes.Count} procesos usan", $"{processes.Count} processes use");
        string cpu = Format.FinePercent(processes.Sum(p => p.Cpu), _culture), bytes = Format.Bytes(memory, _culture);
        return T($"{count} {cpu} de CPU y {bytes} de memoria", $"{count} {cpu} of CPU and {bytes} of memory");
    }

    private void Fill(IReadOnlyList<ProcessRow> rows)
    {
        RowsChanging?.Invoke();
        Rows = rows;
        while (Slots.Count > rows.Count) Slots.RemoveAt(Slots.Count - 1);
        for (int i = 0; i < Slots.Count; i++) Slots[i].Row = rows[i];
        for (int i = Slots.Count; i < rows.Count; i++) Slots.Add(new RowSlot(rows[i]));
        RowsChanged?.Invoke();
    }

    private Comparer<ProcessGroup> GroupOrder => Comparer<ProcessGroup>.Create((a, b) => Compare(
        Sort switch
        {
            ProcessSort.Name => 0,
            ProcessSort.Id => a.Members.Min(m => m.Snapshot.Id).CompareTo(b.Members.Min(m => m.Snapshot.Id)),
            ProcessSort.Port => ComparePorts(a.Ports, b.Ports),
            ProcessSort.Cpu => a.Cpu.CompareTo(b.Cpu),
            ProcessSort.Io => a.IoRate.CompareTo(b.IoRate),
            _ => a.MemoryBytes.CompareTo(b.MemoryBytes),
        },
        string.Compare(NameOf(a), NameOf(b), _culture, CompareOptions.IgnoreCase),
        string.CompareOrdinal(a.Key, b.Key)));

    private Comparer<ProcessUsage> MemberOrder => Comparer<ProcessUsage>.Create((a, b) => Compare(
        Sort switch
        {
            ProcessSort.Name => 0,
            ProcessSort.Id => a.Snapshot.Id.CompareTo(b.Snapshot.Id),
            ProcessSort.Port => ComparePorts(a.Snapshot.Ports, b.Snapshot.Ports),
            ProcessSort.Cpu => a.Cpu.CompareTo(b.Cpu),
            ProcessSort.Io => a.IoRate.CompareTo(b.IoRate),
            _ => a.Snapshot.MemoryBytes.CompareTo(b.Snapshot.MemoryBytes),
        },
        0,
        a.Snapshot.Id.CompareTo(b.Snapshot.Id)));

    /// <summary>El desempate por nombre va siempre de la A a la Z, salvo cuando se ordena justo por nombre.</summary>
    private int Compare(int byColumn, int byName, int byIdentity)
    {
        if (Sort == ProcessSort.Name) byColumn = byName;
        if (byColumn != 0) return IsDescending && !IsMissingPort(byColumn) ? -byColumn : byColumn;
        return byName != 0 ? byName : byIdentity;
    }

    private string NameOf(ProcessGroup group) => View switch
    {
        ProcessView.Users => ProcessGroup.NameOfOwner(group.Members[0].Snapshot.Owner),
        ProcessView.Details => group.ImageName,
        _ => group.Members.Count == 1 ? group.Members[0].Snapshot.Label : group.DisplayName,
    };

    private const int MissingPort = 1_000_000;

    /// <summary>Quien no tiene puerto va siempre al final, sea cual sea el sentido.</summary>
    private static int ComparePorts(IReadOnlyList<int> a, IReadOnlyList<int> b) => (a.Count, b.Count) switch
    {
        (0, 0) => 0,
        (0, _) => MissingPort,
        (_, 0) => -MissingPort,
        _ => a[0].CompareTo(b[0]),
    };

    private static bool IsMissingPort(int comparison) => Math.Abs(comparison) == MissingPort;
}
