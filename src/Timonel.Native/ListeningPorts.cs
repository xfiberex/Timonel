using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>Puertos TCP en escucha, por PID.</summary>
internal static class ListeningPorts
{
    internal static Dictionary<int, IReadOnlyList<int>> Read()
    {
        var ports = new Dictionary<int, SortedSet<int>>();

        // Cada familia, con el tamaño de su fila y dónde llevan el puerto y el PID.
        AddTable(ports, NetworkTables.IPv4, rowSize: 24, portOffset: 8, pidOffset: 20);
        AddTable(ports, NetworkTables.IPv6, rowSize: 56, portOffset: 20, pidOffset: 52);
        return ports.ToDictionary(p => p.Key, p => (IReadOnlyList<int>)[.. p.Value]);
    }

    private static void AddTable(Dictionary<int, SortedSet<int>> ports, int family, int rowSize, int portOffset, int pidOffset)
    {
        foreach (ReadOnlyMemory<byte> row in NetworkTables.Rows(NetworkTables.ReadTcp(family, NetworkTables.Listeners), rowSize))
        {
            // El puerto va en orden de red en los dos primeros bytes.
            int port = BinaryPrimitives.ReadUInt16BigEndian(row.Span[portOffset..]);
            int pid = MemoryMarshal.Read<int>(row.Span[pidOffset..]);
            if (!ports.TryGetValue(pid, out SortedSet<int>? set)) ports[pid] = set = [];
            set.Add(port);
        }
    }
}
