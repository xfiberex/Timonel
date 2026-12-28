using System.Net;

namespace Timonel.Core.Connections;

/// <summary>Lo que un proceso ha enviado o recibido entre dos direcciones, tal como lo cuenta Windows.</summary>
/// <param name="Protocol">TCP o UDP.</param>
/// <param name="ProcessId">De quién es, o un número que no es de nadie si Windows no lo sabe.</param>
/// <param name="IsSent">Si salió de aquí.</param>
/// <param name="Source">El origen, según Windows.</param>
/// <param name="Destination">El destino, según Windows.</param>
/// <param name="Bytes">Cuánto.</param>
public sealed record TrafficSample(ConnectionProtocol Protocol, int ProcessId, bool IsSent, IPEndPoint Source, IPEndPoint Destination, long Bytes);

/// <summary>Cómo acabó el intento de empezar a medir.</summary>
public enum MeterStart
{
    Started,

    /// <summary>El usuario no dio permiso.</summary>
    Denied,

    /// <summary>La cuenta no es de administrador: el permiso lo daría otra persona, y su proceso no podría contarlo aquí.</summary>
    NotAdministrator,

    /// <summary>Se dio, pero Windows no deja medir o el proceso no contesta.</summary>
    Failed,
}

/// <summary>Mide la red del equipo entero, con un proceso aparte que tiene permiso de administrador.</summary>
public interface ITrafficMeter
{
    /// <summary>Si sigue midiendo. Puede dejar de hacerlo sin que nadie lo pare.</summary>
    bool IsRunning { get; }

    /// <summary>Pide permiso y empieza.</summary>
    Task<MeterStart> StartAsync();

    void Stop();

    /// <summary>Lo medido desde la última vez que se preguntó.</summary>
    IReadOnlyList<TrafficSample> Take();
}

/// <summary>Bytes recibidos y enviados.</summary>
public readonly record struct Traffic(double Received, double Sent)
{
    public double Total => Received + Sent;

    public static Traffic operator +(Traffic a, Traffic b) => new(a.Received + b.Received, a.Sent + b.Sent);
}

/// <summary>Un programa, para reconocerlo aunque ya se haya cerrado.</summary>
/// <param name="Key">Lo que lo identifica: su ejecutable.</param>
/// <param name="Name">Nombre para leer.</param>
/// <param name="ImageName">Nombre del ejecutable.</param>
/// <param name="Path">Su ruta, o vacío.</param>
public readonly record struct NetworkProgram(string Key, string Name, string ImageName, string Path);

/// <summary>Lo que ha pasado entre un proceso y una dirección desde que se mide.</summary>
public sealed class TrafficFlow(ConnectionProtocol protocol, Connection connection, NetworkProgram program)
{
    public ConnectionProtocol Protocol { get; } = protocol;

    /// <summary>Los dos lados, ya sabiendo cuál es el de aquí.</summary>
    public Connection Connection { get; } = connection;

    public NetworkProgram Program { get; } = program;

    public NetworkPlace Place { get; } = NetworkPlaces.Of(connection);

    public Traffic Total { get; internal set; }

    /// <summary>Por segundo, en el último tramo.</summary>
    public Traffic Rate { get; internal set; }

    internal TimeSpan LastSeen { get; set; }
}

/// <summary>
/// La cuenta de lo medido, por conexión y por programa. El total de un programa incluye lo de sus conexiones ya cerradas, que
/// se olvidan al rato: una tarde de navegación son miles.
/// </summary>
public sealed class TrafficLedger
{
    private static readonly TimeSpan _memory = TimeSpan.FromSeconds(60);

    private readonly Dictionary<(ConnectionProtocol, int, IPEndPoint, IPEndPoint), TrafficFlow> _flows = [];
    private readonly Dictionary<(string Program, NetworkPlace Place), (Traffic Total, Traffic Rate)> _programs = [];
    private readonly Dictionary<string, NetworkProgram> _names = new(StringComparer.OrdinalIgnoreCase);
    private TimeSpan? _last;

    /// <summary>Todos los programas que han usado la red desde que se mide.</summary>
    public IReadOnlyCollection<NetworkProgram> Programs => _names.Values;

    /// <summary>Lo que ha usado la red en el último minuto.</summary>
    public IReadOnlyCollection<TrafficFlow> Flows => _flows.Values;

    /// <summary>Lo de una conexión, o <c>null</c> si no ha pasado nada por ella.</summary>
    public TrafficFlow? Of(Connection connection) =>
        _flows.GetValueOrDefault((ConnectionProtocol.Tcp, connection.ProcessId, connection.Local, connection.Remote));

    /// <summary>Lo de un programa en unos sitios.</summary>
    public (Traffic Total, Traffic Rate) Of(string program, Func<NetworkPlace, bool> passes)
    {
        (Traffic total, Traffic rate) = (default, default);
        foreach (NetworkPlace place in Enum.GetValues<NetworkPlace>().Where(passes))
        {
            (Traffic Total, Traffic Rate) part = _programs.GetValueOrDefault((program.ToUpperInvariant(), place));
            total += part.Total;
            rate += part.Rate;
        }

        return (total, rate);
    }

    /// <summary>Apunta un tramo.</summary>
    /// <param name="samples">Lo medido.</param>
    /// <param name="reading">Las conexiones y los puertos de ahora, que dicen cuál es el lado de aquí.</param>
    /// <param name="programOf">De qué programa es un proceso.</param>
    /// <param name="now">El momento, para saber cuánto ha durado el tramo.</param>
    public void Add(IReadOnlyList<TrafficSample> samples, ConnectionReading reading, Func<int, NetworkProgram> programOf, TimeSpan now)
    {
        // El primero empieza al empezar a medir, un momento antes.
        double seconds = Math.Max(1, (now - (_last ?? now)).TotalSeconds);
        _last = now;
        ClearRates();

        var sides = new Sides(reading);
        foreach (TrafficSample sample in samples)
        {
            Connection connection = sides.Orient(sample);
            var key = (sample.Protocol, connection.ProcessId, connection.Local, connection.Remote);
            if (!_flows.TryGetValue(key, out TrafficFlow? flow))
            {
                NetworkProgram program = programOf(connection.ProcessId);
                _names.TryAdd(program.Key, program);
                _flows[key] = flow = new TrafficFlow(sample.Protocol, connection, program);
            }

            Traffic amount = sample.IsSent ? new(0, sample.Bytes) : new(sample.Bytes, 0);
            Traffic rate = new(amount.Received / seconds, amount.Sent / seconds);
            flow.Total += amount;
            flow.Rate += rate;
            flow.LastSeen = now;
            var place = (flow.Program.Key.ToUpperInvariant(), flow.Place);
            (Traffic Total, Traffic Rate) sum = _programs.GetValueOrDefault(place);
            _programs[place] = (sum.Total + amount, sum.Rate + rate);
        }

        foreach (var (key, flow) in _flows.Where(f => now - f.Value.LastSeen > _memory && !sides.IsOpen(f.Value.Connection)).ToList()) _flows.Remove(key);
    }

    /// <summary>Ya no se mide: queda lo que pasó, pero ahora no pasa nada.</summary>
    public void ClearRates()
    {
        foreach (TrafficFlow flow in _flows.Values) flow.Rate = default;
        foreach (var key in _programs.Keys.ToList()) _programs[key] = (_programs[key].Total, default);
    }

    /// <summary>
    /// Cuál de los dos lados es el de aquí. Windows habla de origen y destino, y en lo recibido no está claro a qué llama cada
    /// cosa: mejor mirarlo en las conexiones y los puertos que hay.
    /// </summary>
    private sealed class Sides
    {
        private readonly Dictionary<(IPEndPoint, IPEndPoint), Connection> _connections = [];
        private readonly HashSet<(ConnectionProtocol, int, int)> _ports;
        private readonly HashSet<IPAddress> _addresses;

        public Sides(ConnectionReading reading)
        {
            foreach (Connection connection in reading.Connections) _connections[(connection.Local, connection.Remote)] = connection;
            _ports = [.. reading.Ports.Select(p => (p.Protocol, p.ProcessId, p.Local.Port))];
            _addresses = [.. reading.Connections.Select(c => c.Local.Address)];
        }

        public bool IsOpen(Connection connection) => _connections.ContainsKey((connection.Local, connection.Remote));

        public Connection Orient(TrafficSample sample)
        {
            (IPEndPoint source, IPEndPoint destination) = (sample.Source, sample.Destination);
            if (sample.Protocol == ConnectionProtocol.Tcp)
            {
                // Entre dos programas de aquí están las dos vueltas: manda la que es de ese proceso.
                Connection? there = _connections.GetValueOrDefault((source, destination)), back = _connections.GetValueOrDefault((destination, source));
                if ((there?.ProcessId == sample.ProcessId ? there : back?.ProcessId == sample.ProcessId ? back : there is null ? back : back is null ? there : null) is { } known)
                    return known;
            }

            // Lo que se envía sale de aquí. Lo que se recibe llega, salvo que se vea que el origen es el de aquí.
            bool isSource = sample.IsSent, sourceIsOurs = IsOurs(sample, source), destinationIsOurs = IsOurs(sample, destination);
            if (sourceIsOurs != destinationIsOurs) isSource = sourceIsOurs;
            return new Connection(isSource ? source : destination, isSource ? destination : source, ConnectionState.Unknown, sample.ProcessId);
        }

        private bool IsOurs(TrafficSample sample, IPEndPoint side) =>
            _ports.Contains((sample.Protocol, sample.ProcessId, side.Port)) || _addresses.Contains(side.Address);
    }
}
