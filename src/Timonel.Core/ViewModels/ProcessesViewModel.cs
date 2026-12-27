using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Processes;

namespace Timonel.Core.ViewModels;

/// <summary>Estado de la página Procesos.</summary>
public sealed partial class ProcessesViewModel(
    IProcessReader reader, ProcessGuard guard, ProcessKiller killer, int processors, CultureInfo culture) : ObservableObject
{
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private ProcessReading? _previous;
    private IReadOnlyList<ProcessUsage> _processes = [];
    private bool _isReading;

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

    /// <summary>Lee los procesos y actualiza la tabla. Si la lectura anterior sigue en marcha, no hace nada.</summary>
    public async Task RefreshAsync()
    {
        if (_isReading) return;

        _isReading = true;
        try
        {
            ProcessReading reading = await Task.Run(reader.Read);
            _processes = ProcessUsage.Between(_previous, reading, processors);
            _previous = reading;
            HasError = false;
            Render(keepOrder: HoldOrder);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            HasError = true;
        }
        finally
        {
            _isReading = false;
        }
    }

    /// <summary>La página dejó de verse: se olvida la lectura previa para no promediar el rato sin mirar.</summary>
    public void Pause()
    {
        _previous = null;
        HoldOrder = false;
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

    /// <summary>Cierra lo que representa la fila y vuelve a leer.</summary>
    public async Task<CloseReport> CloseAsync(IReadOnlyList<ProcessSnapshot> processes)
    {
        CloseReport report = await Task.Run(() => killer.Close(processes));
        await RefreshAsync();
        return report;
    }

    /// <summary>Vuelve a pintar las protecciones después de cambiarlas.</summary>
    public void RefreshProtection() => Render(keepOrder: true);

    partial void OnSearchChanged(string value) => Render(keepOrder: false);

    private void Render(bool keepOrder)
    {
        if (_processes.Count == 0) return;

        // El sitio que ocupa ahora cada fila. Con el orden retenido manda; lo nuevo va al final.
        Dictionary<string, int> places = keepOrder
            ? Rows.Select((row, index) => (row.Key, index)).ToDictionary(p => p.Key, p => p.index)
            : [];
        int Place(string key) => places.GetValueOrDefault(key, int.MaxValue);

        Dictionary<string, ProcessRow> existing = Rows.ToDictionary(r => r.Key);
        ProcessRow Reuse(string key, string? parent) => existing.GetValueOrDefault(key) ?? new ProcessRow(key, parent, Columns);

        var rows = new List<ProcessRow>(Rows.Count + 8);
        foreach (ProcessGroup group in ProcessGroup.From(_processes, Search).OrderBy(g => Place(g.Key)).ThenBy(g => g, GroupOrder))
        {
            Protection protection = guard.Check(group.ImageName);
            ProcessRow row = Reuse(group.Key, null);
            row.Update(group, protection, _expanded.Contains(group.Key), culture);
            rows.Add(row);
            if (!row.IsExpanded) continue;

            foreach ((string key, ProcessUsage member) in group.Members
                .Select(m => (Key: $"{m.Snapshot.Id}:{m.Snapshot.StartTime}", Member: m))
                .OrderBy(m => Place(m.Key)).ThenBy(m => m.Member, MemberOrder))
            {
                ProcessRow child = Reuse(key, group.Key);
                child.Update(member, protection, culture);
                rows.Add(child);
            }
        }

        Fill(rows);
        EmptyText = rows.Count > 0 ? ""
            : int.TryParse(Search.Trim(), out int number) ? $"Ningún proceso usa el puerto {number} ni tiene ese PID."
            : $"Ningún proceso coincide con «{Search.Trim()}».";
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
        string.Compare(a.DisplayName, b.DisplayName, culture, CompareOptions.IgnoreCase),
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
