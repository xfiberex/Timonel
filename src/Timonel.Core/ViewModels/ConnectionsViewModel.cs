using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Connections;
using Timonel.Core.Processes;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Las vistas de la página, en el orden de sus pestañas.</summary>
public enum ConnectionView
{
    Connections,
    Ports,
    RemoteDesktop,
}

/// <summary>Qué conexiones se enseñan, en el orden de la lista desplegable.</summary>
public enum ConnectionFilter
{
    /// <summary>Con otros equipos, que es a lo que se viene.</summary>
    Outside,
    Internet,
    LocalNetwork,
    ThisComputer,
}

/// <summary>
/// Estado de la página Conexiones: con quién habla cada programa, qué puertos tiene abiertos y quién usa este equipo por
/// Escritorio remoto. No pregunta el nombre de ninguna dirección: habría que enviarla fuera.
/// </summary>
public sealed partial class ConnectionsViewModel(
    IConnectionReader reader, ProcessMonitor monitor, ITrafficMeter meter, TimeProvider time, CultureInfo culture) : ObservableObject
{
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private ConnectionReading _reading = new([], []);
    private IReadOnlyList<RemoteSession> _sessions = [];
    private Dictionary<int, ProcessSnapshot> _processes = [];

    /// <summary>Los de la lectura anterior: lo medido puede ser de uno que se cerró entre las dos.</summary>
    private Dictionary<int, ProcessSnapshot> _earlier = [];
    private TrafficLedger? _ledger;
    private DateTimeOffset _since;
    private bool _hasRead;
    private Task _current = Task.CompletedTask;

    /// <summary>La lista ha cambiado, y la página tiene que volver a elegir lo que estaba elegido.</summary>
    public event Action? RowsChanged;

    public ObservableCollection<ConnectionRow> Rows { get; } = [];

    public ConnectionColumns Columns { get; } = new();

    public static string[] FilterNames =>
        [T("Con otros equipos", "With other computers"), T("Internet", "Internet"), T("Red local", "Local network"), T("En este equipo", "On this PC")];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnections))]
    [NotifyPropertyChangedFor(nameof(HasSearch))]
    public partial ConnectionView View { get; private set; }

    public bool IsConnections => View == ConnectionView.Connections;

    /// <summary>Las sesiones remotas son una o dos: no hay nada que buscar.</summary>
    public bool HasSearch => View != ConnectionView.RemoteDesktop;

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    /// <summary>El puesto de <see cref="ConnectionFilter"/> en la lista desplegable.</summary>
    [ObservableProperty]
    public partial int FilterIndex { get; set; }

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    [ObservableProperty]
    public partial bool HasError { get; private set; }

    /// <summary>Si se está midiendo el consumo.</summary>
    [ObservableProperty]
    public partial bool IsMeasuring { get; private set; }

    /// <summary>Si se espera a que el usuario conteste a Windows.</summary>
    [ObservableProperty]
    public partial bool IsStarting { get; private set; }

    /// <summary>Por qué no se mide, si se ha intentado.</summary>
    [ObservableProperty]
    public partial string MeterError { get; private set; } = "";

    /// <summary>
    /// La lista se está usando: las filas no se mueven, ni aparecen ni desaparecen. Las conexiones duran segundos, y lo que se va
    /// a pulsar saltaría de sitio. Las que se cierran entretanto lo dicen.
    /// </summary>
    public bool Hold { get; set; }

    public void Show(ConnectionView view)
    {
        if (View == view) return;

        View = view;
        Columns.Show(view, _ledger is not null);
        Rows.Clear();
        Render(hold: false);
    }

    public void SetExpanded(ConnectionRow row, bool isExpanded)
    {
        if (!row.CanExpand || row.IsExpanded == isExpanded) return;

        if (isExpanded) _expanded.Add(row.Key);
        else _expanded.Remove(row.Key);
        Render(hold: false);
    }

    /// <summary>Empieza a medir de cero. Windows pregunta al usuario.</summary>
    public async Task StartMeasuringAsync()
    {
        if (IsMeasuring || IsStarting) return;

        IsStarting = true;
        MeterError = "";
        MeterStart start = await meter.StartAsync();

        // Mientras se contestaba a Windows puede haberse salido de la página.
        bool isWanted = IsStarting;
        IsStarting = false;
        if (!isWanted)
        {
            meter.Stop();
            return;
        }

        MeterError = start switch
        {
            MeterStart.Started => "",
            MeterStart.Denied => T("No diste permiso de administrador, y sin él Windows no deja medir.", "You didn’t give administrator permission, and Windows won’t allow measuring without it."),
            MeterStart.NotAdministrator => T("Para medir el consumo, tu cuenta de Windows tiene que ser de administrador.", "To measure usage, yours must be an administrator account on this PC."),
            _ => T("Windows no dejó medir el consumo. Vuelve a intentarlo.", "Windows didn’t allow measuring the usage. Try again."),
        };
        if (start != MeterStart.Started) return;

        IsMeasuring = true;
        _since = time.GetLocalNow();
        _ledger = new TrafficLedger();
        _ledger.Add([], _reading, ProgramOf, time.GetElapsedTime(0));
        Columns.Show(View, isMeasuring: true);
        Render(hold: false);
    }

    /// <summary>Deja de medir. Lo medido se queda a la vista.</summary>
    public void StopMeasuring()
    {
        IsStarting = false;
        if (!IsMeasuring) return;

        IsMeasuring = false;
        meter.Stop();
        _ledger?.ClearRates();
        Render(hold: false);
    }

    /// <summary>Se sale de la página: deja de medir y lo olvida.</summary>
    public void Leave()
    {
        StopMeasuring();
        MeterError = "";
        Hold = false;
        if (_ledger is null) return;

        _ledger = null;
        Columns.Show(View, isMeasuring: false);
        Rows.Clear();
    }

    /// <summary>Lee y actualiza. Si ya hay una lectura en marcha, espera a esa.</summary>
    public Task RefreshAsync() => _current.IsCompleted ? _current = ReadAsync(renders: true) : _current;

    /// <summary>
    /// Apunta lo medido sin tocar las filas, para cuando la ventana está minimizada. Si nadie lo recogiera, se acumularía sin límite, y
    /// al volver ya no se sabría de quién era lo de los programas cerrados.
    /// </summary>
    public Task CollectAsync() => !IsMeasuring ? Task.CompletedTask : _current.IsCompleted ? _current = ReadAsync(renders: false) : _current;

    partial void OnSearchChanged(string value) => Render(hold: false);

    partial void OnFilterIndexChanged(int value) => Render(hold: false);

    private async Task ReadAsync(bool renders)
    {
        try
        {
            await monitor.RefreshAsync();
            _earlier = _processes;
            _processes = monitor.Processes.ToDictionary(p => p.Snapshot.Id, p => p.Snapshot);
            (_reading, _sessions) = await Task.Run(() => (reader.Read(), reader.ReadRemoteSessions()));
            _hasRead = true;
            HasError = false;
        }
        catch (Win32Exception)
        {
            HasError = true;
            return;
        }

        Measure();
        if (renders) Render(Hold);
    }

    private void Measure()
    {
        if (!IsMeasuring) return;

        // Antes de recoger: lo último que contó también vale.
        bool isRunning = meter.IsRunning;
        _ledger!.Add(meter.Take(), _reading, ProgramOf, time.GetElapsedTime(0));
        if (isRunning) return;

        StopMeasuring();
        MeterError = T("La medición se ha cortado. Lo medido hasta ahora sigue aquí.", "The measurement was cut off. What was measured so far is still here.");
    }

    private void Render(bool hold)
    {
        if (!_hasRead) return;

        string search = Search.Trim();
        List<Wanted> wanted = View switch
        {
            ConnectionView.Ports => WantPorts(search),
            ConnectionView.RemoteDesktop => WantSessions(),
            _ => WantConnections(search),
        };
        if (hold) Update(wanted);
        else Replace(wanted);
        EmptyText = Rows.Count > 0 ? "" : DescribeEmpty(search);
        RowsChanged?.Invoke();
    }

    // ── Qué filas tocan ────────────────────────────────────────────────────

    /// <summary>Una fila que debería estar, y cómo se rellena.</summary>
    private sealed record Wanted(string Key, bool IsChild, string IconPath, Action<ConnectionRow> Fill);

    /// <summary>Una conexión con lo que ha consumido, si se mide. Las de UDP solo se conocen midiendo.</summary>
    private sealed record Member(Connection Connection, NetworkPlace Place, TrafficFlow? Flow)
    {
        public bool IsUdp => Flow?.Protocol == ConnectionProtocol.Udp;
    }

    private List<Wanted> WantConnections(string search)
    {
        HashSet<(int, int)> open = [.. _reading.Ports.Where(p => p.Protocol == ConnectionProtocol.Tcp).Select(p => (p.ProcessId, p.Local.Port))];
        var filter = (ConnectionFilter)Math.Max(0, FilterIndex);
        IEnumerable<Member> members =
        [
            .. _reading.Connections.Select(c => new Member(c, NetworkPlaces.Of(c), _ledger?.Of(c))),
            .. (_ledger?.Flows ?? []).Where(f => f.Protocol == ConnectionProtocol.Udp).Select(f => new Member(f.Connection, f.Place, f)),
        ];
        Dictionary<string, (NetworkProgram Program, List<Member> Members)> programs = new(StringComparer.OrdinalIgnoreCase);
        foreach (Member member in members.Where(m => Passes(filter, m.Place)))
        {
            NetworkProgram program = member.IsUdp ? member.Flow!.Program : ProgramOf(member.Connection.ProcessId);
            if (!programs.TryGetValue(program.Key, out var entry)) programs[program.Key] = entry = (program, []);
            entry.Members.Add(member);
        }

        // Quien ya cerró sus conexiones también consumió.
        foreach (NetworkProgram program in _ledger?.Programs ?? [])
        {
            if (UsageOf(program).Total.Total > 0) programs.TryAdd(program.Key, (program, []));
        }

        int shown = 0, connections = 0, internet = 0;
        (Traffic Total, Traffic Rate) sum = default;
        var wanted = new List<Wanted>();
        foreach ((NetworkProgram program, List<Member> all) in programs.Values.OrderByDescending(p => UsageOf(p.Program).Total.Total)
            .ThenBy(p => p.Program.Name, StringComparer.Create(culture, ignoreCase: true)).ThenBy(p => p.Program.Key, StringComparer.OrdinalIgnoreCase))
        {
            // Por el programa salen todas las suyas; por la dirección o el puerto, solo esas, y ya desplegadas.
            bool byName = Matches(program, search);
            List<Member> matching =
            [
                .. all.Where(m => byName || Matches(m.Connection, search)).OrderByDescending(m => m.Flow?.Total.Total ?? 0).ThenBy(m => m.Place)
                    .ThenBy(m => m.Connection.Remote.Address.ToString(), StringComparer.Ordinal).ThenBy(m => m.Connection.Remote.Port).ThenBy(m => m.Connection.Local.Port),
            ];
            if (matching.Count == 0 && !byName) continue;

            shown++;
            connections += matching.Count;
            internet += matching.Count(m => m.Place == NetworkPlace.Internet);

            // Buscando una dirección, el consumo es el de lo que se enseña y no el del programa entero.
            (Traffic Total, Traffic Rate) usage = byName ? UsageOf(program)
                : matching.Aggregate(default((Traffic Total, Traffic Rate)), (t, m) => (t.Total + (m.Flow?.Total ?? default), t.Rate + (m.Flow?.Rate ?? default)));
            sum = (sum.Total + usage.Total, sum.Rate + usage.Rate);
            bool isExpanded = matching.Count > 1 && (!byName || _expanded.Contains(program.Key));
            wanted.Add(new Wanted(program.Key, false, program.Path, row =>
            {
                row.CanExpand = matching.Count > 1;
                row.IsExpanded = isExpanded;
                if (matching.Count == 1)
                {
                    Fill(row, matching[0], open);
                    row.Name = program.Name;
                    row.Detail = matching[0].IsUdp ? $"{row.Address} · UDP" : row.Address;
                }
                else
                {
                    row.Name = matching.Count == 0 ? program.Name : $"{program.Name} ({matching.Count})";
                    row.Detail = row.Address = row.PortText = row.DirectionText = row.StateText = "";
                    row.PlaceText = string.Join(", ", matching.Select(m => m.Place).Distinct().Order().Select(NameOf));
                }

                FillUsage(row, usage);
            }));
            if (!isExpanded) continue;

            foreach (Member member in matching)
                wanted.Add(new Wanted(KeyOf(member), true, "", row =>
                {
                    Fill(row, member, open);
                    row.Name = row.Address;
                    row.ParentName = program.Name;
                    row.Detail = member.IsUdp ? "UDP" : "";
                    FillUsage(row, (member.Flow?.Total ?? default, member.Flow?.Rate ?? default));
                }));
        }

        Summary = _ledger is not null ? DescribeUsage(sum)
            : connections == 0 ? ""
            : (connections == 1 ? T("1 conexión", "1 connection") : T($"{connections} conexiones", $"{connections} connections"))
                + (shown == 1 ? T(" de 1 programa", " from 1 program") : T($" de {shown} programas", $" from {shown} programs"))
                + (filter != ConnectionFilter.Outside ? "" : T($", {internet} con internet", $", {internet} to the internet"));
        return wanted;

        (Traffic Total, Traffic Rate) UsageOf(NetworkProgram program) => _ledger?.Of(program.Key, place => Passes(filter, place)) ?? default;
    }

    private string DescribeUsage((Traffic Total, Traffic Rate) sum)
    {
        string total = Format.Bytes((ulong)sum.Total.Total, culture), since = _since.ToString("t", culture);
        if (!IsMeasuring) return T($"{total} desde las {since}, sin medir ya", $"{total} since {since}, no longer measuring");

        (string received, string sent) = (Format.Rate(sum.Rate.Received, culture), Format.Rate(sum.Rate.Sent, culture));
        return T($"Recibe {received}, envía {sent}; {total} desde las {since}", $"Receiving {received}, sending {sent}; {total} since {since}");
    }

    private void FillUsage(ConnectionRow row, (Traffic Total, Traffic Rate) usage)
    {
        bool isShown = _ledger is not null;
        row.ReceivedText = isShown ? Format.Rate(usage.Rate.Received, culture) : "";
        row.SentText = isShown ? Format.Rate(usage.Rate.Sent, culture) : "";
        row.TotalText = isShown ? Format.Bytes((ulong)usage.Total.Total, culture) : "";
    }

    private static void Fill(ConnectionRow row, Member member, HashSet<(int, int)> open)
    {
        (Connection connection, NetworkPlace place, _) = member;
        row.Address = connection.Remote.Address.ToString();
        row.PlaceText = NameOf(place);

        // Si el puerto de aquí es uno de los que el programa tiene abiertos, fue el otro quien llamó.
        bool isInbound = open.Contains((connection.ProcessId, connection.Local.Port));
        row.PortText = Number(isInbound ? connection.Local.Port : connection.Remote.Port);
        if (member.IsUdp)
        {
            // En UDP no hay conexión que empiece alguien ni que esté abierta: solo paquetes sueltos.
            row.DirectionText = row.StateText = "—";
            return;
        }

        row.DirectionText = isInbound ? T("Entrante", "Inbound") : T("Saliente", "Outbound");
        row.StateText = connection.State switch
        {
            ConnectionState.Connecting => T("Conectando", "Connecting"),
            ConnectionState.Connected => T("Conectada", "Connected"),
            ConnectionState.Closing => T("Cerrándose", "Closing"),
            _ => "—",
        };
    }

    private List<Wanted> WantPorts(string search)
    {
        // El mismo puerto suele estar abierto en IPv4 y en IPv6: es uno solo, con el alcance del más abierto.
        var ports = _reading.Ports.GroupBy(p => (p.ProcessId, p.Protocol, p.Local.Port))
            .Select(g => (Program: ProgramOf(g.Key.ProcessId), g.Key.ProcessId, g.Key.Protocol, g.Key.Port,
                IsOutside: g.Any(p => NetworkPlaces.Of(p.Local.Address) != NetworkPlace.ThisComputer)))
            .Where(p => Matches(p.Program, search) || Number(p.Port) == search)
            .OrderBy(p => p.Port).ThenBy(p => p.Protocol).ThenBy(p => p.ProcessId).ToList();
        int outside = ports.Count(p => p.IsOutside);
        Summary = ports.Count == 0 ? ""
            : (ports.Count == 1 ? T("1 puerto", "1 port") : T($"{ports.Count} puertos", $"{ports.Count} ports"))
                + (outside == 1 ? T(", 1 abierto a la red", ", 1 open to the network") : T($", {outside} abiertos a la red", $", {outside} open to the network"));
        return
        [
            .. ports.Select(p => new Wanted($"{p.Protocol}:{p.Port}:{p.ProcessId}", false, p.Program.Path, row =>
            {
                row.Name = p.Program.Name;
                row.Detail = $"PID {Number(p.ProcessId)}";
                row.PortText = Number(p.Port);
                row.ProtocolText = p.Protocol == ConnectionProtocol.Tcp ? "TCP" : "UDP";
                row.PlaceText = p.IsOutside ? T("Abierto a la red", "Open to the network") : T("Solo este equipo", "This PC only");
            })),
        ];
    }

    private List<Wanted> WantSessions()
    {
        Summary = "";
        return
        [
            .. _sessions.OrderBy(s => s.Id).Select(s => new Wanted($"session:{s.Id}", false, "", row =>
            {
                row.Name = s.User.Length > 0 ? s.User : T("Usuario desconocido", "Unknown user");
                row.Detail = s.Computer.Length > 0 ? T($"desde {s.Computer}", $"from {s.Computer}") : "";
                row.Address = s.Address?.ToString() ?? "";
                row.PlaceText = s.Address is { } address ? $"{address} · {NameOf(NetworkPlaces.Of(address))}" : "—";
                row.StateText = s.IsConnected ? T("Conectado", "Connected") : T("Se fue sin cerrar la sesión", "Left without signing out");
            })),
        ];
    }

    // ── Llevarlo a la lista ────────────────────────────────────────────────

    /// <summary>Deja la lista igual que lo pedido, tocando solo lo que cambia: así la selección no se pierde.</summary>
    private void Replace(List<Wanted> wanted)
    {
        HashSet<string> keys = [.. wanted.Select(w => w.Key)];
        for (int i = Rows.Count - 1; i >= 0; i--)
        {
            if (!keys.Contains(Rows[i].Key)) Rows.RemoveAt(i);
        }

        for (int i = 0; i < wanted.Count; i++)
        {
            Wanted want = wanted[i];
            if (i >= Rows.Count || Rows[i].Key != want.Key)
            {
                // Si ya está más abajo, es la misma: al medir, el orden cambia con el consumo.
                int old = i;
                while (old < Rows.Count && Rows[old].Key != want.Key) old++;
                if (old < Rows.Count) Rows.Move(old, i);
                else Rows.Insert(i, new ConnectionRow(want.Key, want.IsChild, Columns) { IconPath = want.IconPath });
            }

            want.Fill(Rows[i]);
        }
    }

    private void Update(List<Wanted> wanted)
    {
        Dictionary<string, Wanted> byKey = wanted.ToDictionary(w => w.Key);
        foreach (ConnectionRow row in Rows)
        {
            if (!byKey.TryGetValue(row.Key, out Wanted? want))
            {
                row.StateText = T("Cerrada", "Closed");
                if (_ledger is not null) row.ReceivedText = row.SentText = Format.Rate(0, culture);
                continue;
            }

            // Sus conexiones no aparecen ni desaparecen ahora, así que el botón de desplegar se queda como estaba.
            (bool canExpand, bool isExpanded) = (row.CanExpand, row.IsExpanded);
            want.Fill(row);
            (row.CanExpand, row.IsExpanded) = (canExpand, isExpanded);
        }
    }

    // ── Piezas ─────────────────────────────────────────────────────────────
    private NetworkProgram ProgramOf(int processId) => (_processes.GetValueOrDefault(processId) ?? _earlier.GetValueOrDefault(processId)) is { } process
        ? new NetworkProgram(process.Path ?? process.ImageName, process.DisplayName, process.ImageName, process.Path ?? "")
        : new NetworkProgram($"pid:{processId}", $"PID {Number(processId)}", "", "");

    private static string KeyOf(Member member) =>
        $"{(member.IsUdp ? "udp" : "tcp")}|{member.Connection.ProcessId}|{member.Connection.Local}|{member.Connection.Remote}";

    private static bool Passes(ConnectionFilter filter, NetworkPlace place) => filter switch
    {
        ConnectionFilter.Internet => place == NetworkPlace.Internet,
        ConnectionFilter.LocalNetwork => place == NetworkPlace.LocalNetwork,
        ConnectionFilter.ThisComputer => place == NetworkPlace.ThisComputer,
        _ => place != NetworkPlace.ThisComputer,
    };

    private static bool Matches(NetworkProgram program, string search) => search.Length == 0
        || program.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) || program.ImageName.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static bool Matches(Connection connection, string search) =>
        connection.Remote.Address.ToString().Contains(search, StringComparison.OrdinalIgnoreCase)
        || Number(connection.Remote.Port) == search || Number(connection.Local.Port) == search;

    private static string NameOf(NetworkPlace place) => place switch
    {
        NetworkPlace.LocalNetwork => T("Red local", "Local network"),
        NetworkPlace.ThisComputer => T("Este equipo", "This PC"),
        _ => T("Internet", "Internet"),
    };

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    private string DescribeEmpty(string search) => View switch
    {
        ConnectionView.RemoteDesktop => T(
            "Nadie usa este equipo por Escritorio remoto. Otros programas de control remoto, como TeamViewer, salen en Conexiones.",
            "Nobody is using this PC through Remote Desktop. Other remote control programs, such as TeamViewer, appear in Connections."),
        ConnectionView.Ports => search.Length > 0
            ? T($"Ningún puerto abierto coincide con «{search}».", $"No open port matches “{search}”.")
            : T("Ningún programa tiene puertos abiertos.", "No program has open ports."),
        _ => search.Length > 0
            ? T($"Ninguna conexión coincide con «{search}».", $"No connection matches “{search}”.")
            : T("Ahora mismo no hay ninguna conexión de este tipo.", "There are no connections of this kind right now."),
    };
}
