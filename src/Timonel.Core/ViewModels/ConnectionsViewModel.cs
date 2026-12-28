using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Connections;
using Timonel.Core.Processes;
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
public sealed partial class ConnectionsViewModel(IConnectionReader reader, ProcessMonitor monitor, CultureInfo culture) : ObservableObject
{
    private readonly HashSet<string> _expanded = new(StringComparer.OrdinalIgnoreCase);
    private ConnectionReading _reading = new([], []);
    private IReadOnlyList<RemoteSession> _sessions = [];
    private Dictionary<int, ProcessSnapshot> _processes = [];
    private bool _hasRead;
    private Task _current = Task.CompletedTask;

    public ObservableCollection<ConnectionRow> Rows { get; } = [];

    public ConnectionColumns Columns { get; } = new();

    public static IReadOnlyList<string> FilterNames =>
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

    /// <summary>
    /// La lista se está usando: las filas no se mueven, ni aparecen ni desaparecen. Las conexiones duran segundos, y lo que se va
    /// a pulsar saltaría de sitio. Las que se cierran entretanto lo dicen.
    /// </summary>
    public bool Hold { get; set; }

    public void Show(ConnectionView view)
    {
        if (View == view) return;

        View = view;
        Columns.Show(view);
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

    /// <summary>Lee y actualiza. Si ya hay una lectura en marcha, espera a esa.</summary>
    public Task RefreshAsync() => _current.IsCompleted ? _current = ReadAsync() : _current;

    partial void OnSearchChanged(string value) => Render(hold: false);

    partial void OnFilterIndexChanged(int value) => Render(hold: false);

    private async Task ReadAsync()
    {
        try
        {
            await monitor.RefreshAsync();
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

        Render(Hold);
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
    }

    // ── Qué filas tocan ────────────────────────────────────────────────────

    /// <summary>Una fila que debería estar, y cómo se rellena.</summary>
    private sealed record Wanted(string Key, bool IsChild, string IconPath, Action<ConnectionRow> Fill);

    private List<Wanted> WantConnections(string search)
    {
        HashSet<(int, int)> open = [.. _reading.Ports.Where(p => p.Protocol == ConnectionProtocol.Tcp).Select(p => (p.ProcessId, p.Local.Port))];
        var filter = (ConnectionFilter)Math.Max(0, FilterIndex);
        List<(Connection Connection, NetworkPlace Place)> shown =
            [.. _reading.Connections.Select(c => (Connection: c, Place: NetworkPlaces.Of(c))).Where(c => Passes(filter, c.Place))];

        int programs = 0, connections = 0, internet = 0;
        var wanted = new List<Wanted>();
        foreach (var group in shown.GroupBy(c => ProgramOf(c.Connection.ProcessId).Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Program: ProgramOf(g.First().Connection.ProcessId), Members: g.ToList()))
            .OrderBy(g => g.Program.Name, StringComparer.Create(culture, ignoreCase: true)).ThenBy(g => g.Program.Key, StringComparer.OrdinalIgnoreCase))
        {
            // Por el programa salen todas las suyas; por la dirección o el puerto, solo esas, y ya desplegadas.
            bool byName = Matches(group.Program, search);
            List<(Connection Connection, NetworkPlace Place)> members =
                [.. group.Members.Where(m => byName || Matches(m.Connection, search)).OrderBy(m => m.Place).ThenBy(m => m.Connection.Remote.Address.ToString(), StringComparer.Ordinal)
                    .ThenBy(m => m.Connection.Remote.Port).ThenBy(m => m.Connection.Local.Port)];
            if (members.Count == 0) continue;

            programs++;
            connections += members.Count;
            internet += members.Count(m => m.Place == NetworkPlace.Internet);
            bool isExpanded = members.Count > 1 && (!byName || _expanded.Contains(group.Program.Key));
            wanted.Add(new Wanted(group.Program.Key, false, group.Program.Path, row =>
            {
                row.CanExpand = members.Count > 1;
                row.IsExpanded = isExpanded;
                if (members.Count == 1)
                {
                    Fill(row, members[0], open);
                    row.Name = group.Program.Name;
                    row.Detail = row.Address;
                    return;
                }

                row.Name = $"{group.Program.Name} ({members.Count})";
                row.Detail = row.Address = row.PortText = row.DirectionText = row.StateText = "";
                row.PlaceText = string.Join(", ", members.Select(m => m.Place).Distinct().Order().Select(NameOf));
            }));
            if (!isExpanded) continue;

            foreach ((Connection Connection, NetworkPlace Place) member in members)
                wanted.Add(new Wanted(KeyOf(member.Connection), true, "", row =>
                {
                    Fill(row, member, open);
                    row.Name = row.Address;
                }));
        }

        Summary = connections == 0 ? ""
            : (connections == 1 ? T("1 conexión", "1 connection") : T($"{connections} conexiones", $"{connections} connections"))
                + (programs == 1 ? T(" de 1 programa", " from 1 program") : T($" de {programs} programas", $" from {programs} programs"))
                + (filter != ConnectionFilter.Outside ? "" : T($", {internet} con internet", $", {internet} to the internet"));
        return wanted;
    }

    private static void Fill(ConnectionRow row, (Connection Connection, NetworkPlace Place) member, HashSet<(int, int)> open)
    {
        (Connection connection, NetworkPlace place) = member;
        row.Address = connection.Remote.Address.ToString();
        row.PlaceText = NameOf(place);

        // Si el puerto de aquí es uno de los que el programa tiene abiertos, fue el otro quien llamó.
        bool isInbound = open.Contains((connection.ProcessId, connection.Local.Port));
        row.PortText = Number(isInbound ? connection.Local.Port : connection.Remote.Port);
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
                // Las dos van en el mismo orden, así que solo puede estar más adelante si cambió de nombre.
                int old = i;
                while (old < Rows.Count && Rows[old].Key != want.Key) old++;
                if (old < Rows.Count) Rows.RemoveAt(old);
                Rows.Insert(i, new ConnectionRow(want.Key, want.IsChild, Columns) { IconPath = want.IconPath });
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
                continue;
            }

            // Sus conexiones no aparecen ni desaparecen ahora, así que el botón de desplegar se queda como estaba.
            (bool canExpand, bool isExpanded) = (row.CanExpand, row.IsExpanded);
            want.Fill(row);
            (row.CanExpand, row.IsExpanded) = (canExpand, isExpanded);
        }
    }

    // ── Piezas ─────────────────────────────────────────────────────────────
    private readonly record struct Program(string Key, string Name, string ImageName, string Path);

    private Program ProgramOf(int processId) => _processes.TryGetValue(processId, out ProcessSnapshot? process)
        ? new Program(process.Path ?? process.ImageName, process.DisplayName, process.ImageName, process.Path ?? "")
        : new Program($"pid:{processId}", $"PID {Number(processId)}", "", "");

    private static string KeyOf(Connection connection) => $"{connection.ProcessId}|{connection.Local}|{connection.Remote}";

    private static bool Passes(ConnectionFilter filter, NetworkPlace place) => filter switch
    {
        ConnectionFilter.Internet => place == NetworkPlace.Internet,
        ConnectionFilter.LocalNetwork => place == NetworkPlace.LocalNetwork,
        ConnectionFilter.ThisComputer => place == NetworkPlace.ThisComputer,
        _ => place != NetworkPlace.ThisComputer,
    };

    private static bool Matches(Program program, string search) => search.Length == 0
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
