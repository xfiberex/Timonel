using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;
using Timonel.Core.Connections;

namespace Timonel.Native;

/// <summary>Las conexiones TCP, los puertos abiertos y las sesiones de Escritorio remoto, con los permisos del usuario.</summary>
public sealed class ConnectionReader : IConnectionReader
{
    /// <inheritdoc />
    public ConnectionReading Read()
    {
        var connections = new List<Connection>();
        foreach (ReadOnlyMemory<byte> memory in NetworkTables.Rows(NetworkTables.ReadTcp(NetworkTables.IPv4, NetworkTables.Connections), 24))
        {
            ReadOnlySpan<byte> row = memory.Span;
            Add(connections, EndPoint(row.Slice(4, 4), row[8..]), EndPoint(row.Slice(12, 4), row[16..]), Int(row), Int(row[20..]));
        }

        foreach (ReadOnlyMemory<byte> memory in NetworkTables.Rows(NetworkTables.ReadTcp(NetworkTables.IPv6, NetworkTables.Connections), 56))
        {
            ReadOnlySpan<byte> row = memory.Span;
            Add(connections, EndPoint(row[..16], row[20..]), EndPoint(row.Slice(24, 16), row[44..]), Int(row[48..]), Int(row[52..]));
        }

        List<OpenPort> ports =
        [
            .. Ports(ConnectionProtocol.Tcp, NetworkTables.ReadTcp(NetworkTables.IPv4, NetworkTables.Listeners), 24, address: 4, length: 4, port: 8, pid: 20),
            .. Ports(ConnectionProtocol.Tcp, NetworkTables.ReadTcp(NetworkTables.IPv6, NetworkTables.Listeners), 56, address: 0, length: 16, port: 20, pid: 52),
            .. Ports(ConnectionProtocol.Udp, NetworkTables.ReadUdp(NetworkTables.IPv4), 12, address: 0, length: 4, port: 4, pid: 8),
            .. Ports(ConnectionProtocol.Udp, NetworkTables.ReadUdp(NetworkTables.IPv6), 28, address: 0, length: 16, port: 20, pid: 24),
        ];
        return new ConnectionReading(connections, ports);
    }

    /// <inheritdoc />
    public IReadOnlyList<RemoteSession> ReadRemoteSessions() => RemoteSessions.Read();

    private static void Add(List<Connection> connections, IPEndPoint local, IPEndPoint remote, int state, int processId)
    {
        // Las que ya se cerraron y Windows guarda un rato por si llega algo tarde no son de ningún proceso.
        if (processId != 0) connections.Add(new Connection(local, remote, Translate(state), processId));
    }

    private static IEnumerable<OpenPort> Ports(ConnectionProtocol protocol, byte[] table, int rowSize, int address, int length, int port, int pid) =>
        NetworkTables.Rows(table, rowSize).Select(r => new OpenPort(protocol, EndPoint(r.Span.Slice(address, length), r.Span[port..]), Int(r.Span[pid..])));

    private static IPEndPoint EndPoint(ReadOnlySpan<byte> address, ReadOnlySpan<byte> port) =>
        new(NetworkPlaces.Plain(new IPAddress(address)), BinaryPrimitives.ReadUInt16BigEndian(port));

    private static int Int(ReadOnlySpan<byte> bytes) => MemoryMarshal.Read<int>(bytes);

    /// <param name="state">MIB_TCP_STATE.</param>
    private static ConnectionState Translate(int state) => state switch
    {
        3 or 4 => ConnectionState.Connecting,
        5 => ConnectionState.Connected,
        1 or (>= 6 and <= 12) => ConnectionState.Closing,
        _ => ConnectionState.Unknown,
    };
}
