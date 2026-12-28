using System.Net;

namespace Timonel.Core.Connections;

public enum ConnectionProtocol
{
    Tcp,
    Udp,
}

/// <summary>En qué momento está una conexión, sin entrar en los once estados de TCP.</summary>
public enum ConnectionState
{
    /// <summary>Windows no lo ha dicho.</summary>
    Unknown,
    Connecting,
    Connected,
    Closing,
}

/// <summary>Una conexión TCP con otro programa, de este equipo o de otro.</summary>
/// <param name="Local">El lado de aquí.</param>
/// <param name="Remote">El otro lado.</param>
/// <param name="State">En qué momento está.</param>
/// <param name="ProcessId">De quién es el lado de aquí.</param>
public sealed record Connection(IPEndPoint Local, IPEndPoint Remote, ConnectionState State, int ProcessId);

/// <summary>Un puerto en el que un programa espera que le hablen.</summary>
/// <param name="Protocol">TCP o UDP.</param>
/// <param name="Local">La dirección en la que atiende y el puerto.</param>
/// <param name="ProcessId">De quién es.</param>
public sealed record OpenPort(ConnectionProtocol Protocol, IPEndPoint Local, int ProcessId);

/// <summary>Lo que hay en un momento dado.</summary>
public sealed record ConnectionReading(IReadOnlyList<Connection> Connections, IReadOnlyList<OpenPort> Ports);

/// <summary>Alguien que usa este equipo por Escritorio remoto.</summary>
/// <param name="Id">El número de su sesión.</param>
/// <param name="User">Su nombre de usuario aquí.</param>
/// <param name="Computer">Cómo dice llamarse su equipo; vacío si no se sabe.</param>
/// <param name="Address">Desde dónde, o <c>null</c> si no se sabe.</param>
/// <param name="IsConnected">Si está ahora, o dejó la sesión abierta y se fue.</param>
public sealed record RemoteSession(int Id, string User, string Computer, IPAddress? Address, bool IsConnected)
{
    /// <summary>
    /// La dirección que da Windows, un WTS_CLIENT_ADDRESS: la familia y veinte bytes, donde una IPv4 empieza en el tercero. De las
    /// IPv6 no está documentado dónde empiezan, y es mejor no saberla que enseñar otra.
    /// </summary>
    public static IPAddress? ParseAddress(ReadOnlySpan<byte> value)
    {
        const int IPv4 = 2;
        return value.Length >= 10 && BitConverter.ToInt32(value) == IPv4 ? new IPAddress(value.Slice(6, 4)) : null;
    }
}

/// <summary>Lee las conexiones del equipo, sin permisos de administrador. Bloquea: no debe llamarse desde el hilo de la interfaz.</summary>
public interface IConnectionReader
{
    ConnectionReading Read();

    IReadOnlyList<RemoteSession> ReadRemoteSessions();
}
