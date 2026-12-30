using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;
using Timonel.Core.Connections;

namespace Timonel.Native;

/// <summary>
/// El seguimiento de red de Windows: un aviso por cada envío y cada recepción, de cualquier programa. Solo un administrador
/// puede engancharse a él.
/// </summary>
public static class NetworkTrace
{
    private const string Name = "Timonel-Network";
    private const ulong IPv4AndIPv6 = 0x30;

    /// <summary>Microsoft-Windows-Kernel-Network.</summary>
    private static readonly Guid _provider = new("7dd42a49-5329-4832-8dfd-43d979153a88");

    /// <summary>Empieza a seguir, o <c>null</c> si Windows no deja.</summary>
    /// <param name="received">Recibe cada envío y cada recepción.</param>
    public static TraceSession? Start(Action<TrafficSample> received) => TraceSession.Start(Name, _provider, IPv4AndIPv6, (id, data) =>
    {
        if (Parse(id, data) is { } sample) received(sample);
    }).Session;

    /// <summary>Entiende un aviso, o <c>null</c> si no es de datos enviados o recibidos.</summary>
    /// <param name="id">El número del tipo de aviso.</param>
    /// <param name="data">Su contenido: el PID, los bytes, el destino, el origen y los dos puertos.</param>
    public static TrafficSample? Parse(int id, ReadOnlySpan<byte> data)
    {
        (ConnectionProtocol protocol, bool isSent, int length) = id switch
        {
            10 => (ConnectionProtocol.Tcp, true, 4),
            11 => (ConnectionProtocol.Tcp, false, 4),
            26 => (ConnectionProtocol.Tcp, true, 16),
            27 => (ConnectionProtocol.Tcp, false, 16),
            42 => (ConnectionProtocol.Udp, true, 4),
            43 => (ConnectionProtocol.Udp, false, 4),
            58 => (ConnectionProtocol.Udp, true, 16),
            59 => (ConnectionProtocol.Udp, false, 16),
            _ => (default, false, 0),
        };
        if (length == 0 || data.Length < 12 + (2 * length)) return null;

        ReadOnlySpan<byte> ports = data[(8 + (2 * length))..];
        return new TrafficSample(
            protocol, MemoryMarshal.Read<int>(data), isSent,
            new IPEndPoint(NetworkPlaces.Plain(new IPAddress(data.Slice(8 + length, length))), BinaryPrimitives.ReadUInt16BigEndian(ports[2..])),
            new IPEndPoint(NetworkPlaces.Plain(new IPAddress(data.Slice(8, length))), BinaryPrimitives.ReadUInt16BigEndian(ports)),
            MemoryMarshal.Read<uint>(data[4..]));
    }
}
