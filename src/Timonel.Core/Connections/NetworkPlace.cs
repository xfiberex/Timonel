using System.Net;
using System.Net.Sockets;

namespace Timonel.Core.Connections;

/// <summary>Dónde está el otro lado de una conexión.</summary>
public enum NetworkPlace
{
    Internet,
    LocalNetwork,
    ThisComputer,
}

/// <summary>Clasifica direcciones sin preguntar a nadie: solo por el rango al que pertenecen.</summary>
public static class NetworkPlaces
{
    private static readonly IPNetwork[] _private =
    [
        // Las de casa y oficina, la que se pone uno mismo sin router, la que comparten operadoras y redes privadas virtuales, y
        // las que llegan a varios a la vez.
        IPNetwork.Parse("10.0.0.0/8"), IPNetwork.Parse("172.16.0.0/12"), IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("169.254.0.0/16"), IPNetwork.Parse("100.64.0.0/10"), IPNetwork.Parse("224.0.0.0/4"), IPNetwork.Parse("255.255.255.255/32"),
        IPNetwork.Parse("fe80::/10"), IPNetwork.Parse("fc00::/7"), IPNetwork.Parse("ff00::/8"),
    ];

    /// <summary>Dónde está el otro lado de una conexión.</summary>
    public static NetworkPlace Of(Connection connection)
    {
        IPAddress local = Plain(connection.Local.Address), remote = Plain(connection.Remote.Address);
        if (IPAddress.IsLoopback(remote) || remote.Equals(local)) return NetworkPlace.ThisComputer;

        return Of(remote) == NetworkPlace.LocalNetwork || AreNeighbors(local, remote) ? NetworkPlace.LocalNetwork : NetworkPlace.Internet;
    }

    /// <summary>Dónde está una dirección, sin saber desde cuál se mira.</summary>
    public static NetworkPlace Of(IPAddress address)
    {
        address = Plain(address);
        return IPAddress.IsLoopback(address) ? NetworkPlace.ThisComputer
            : _private.Any(n => n.Contains(address)) ? NetworkPlace.LocalNetwork
            : NetworkPlace.Internet;
    }

    /// <summary>Una IPv4 escrita como IPv6 es la misma dirección.</summary>
    public static IPAddress Plain(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    /// <summary>En IPv6, los equipos de una misma casa tienen direcciones de internet, pero con la primera mitad igual.</summary>
    private static bool AreNeighbors(IPAddress a, IPAddress b) =>
        a.AddressFamily == AddressFamily.InterNetworkV6 && b.AddressFamily == AddressFamily.InterNetworkV6
        && a.GetAddressBytes().AsSpan(0, 8).SequenceEqual(b.GetAddressBytes().AsSpan(0, 8));
}
