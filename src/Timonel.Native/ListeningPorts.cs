using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>
/// Puertos TCP en escucha, por PID. Se pide a Windows la tabla ya filtrada: en la compilación 26300 las demás devuelven
/// todos los estados a 0, según comprobó ProcessDevKill.
/// </summary>
internal static partial class ListeningPorts
{
    private const uint InsufficientBuffer = 122;
    private const int OwnerPidListener = 3;

    /// <summary>Si una familia falla, vale lo que diera la otra: un equipo sin IPv6 no es un error.</summary>
    internal static Dictionary<int, IReadOnlyList<int>> Read()
    {
        var ports = new Dictionary<int, SortedSet<int>>();

        // AF_INET y AF_INET6, con el tamaño de su fila y dónde llevan el puerto y el PID.
        AddTable(ports, family: 2, rowSize: 24, portOffset: 8, pidOffset: 20);
        AddTable(ports, family: 23, rowSize: 56, portOffset: 20, pidOffset: 52);
        return ports.ToDictionary(p => p.Key, p => (IReadOnlyList<int>)[.. p.Value]);
    }

    private static void AddTable(Dictionary<int, SortedSet<int>> ports, int family, int rowSize, int portOffset, int pidOffset)
    {
        ReadOnlySpan<byte> table = ReadTable(family);
        if (table.Length < sizeof(uint)) return;

        uint count = MemoryMarshal.Read<uint>(table);
        table = table[sizeof(uint)..];
        for (; count > 0 && table.Length >= rowSize; count--, table = table[rowSize..])
        {
            // El puerto va en orden de red en los dos primeros bytes.
            int port = BinaryPrimitives.ReadUInt16BigEndian(table[portOffset..]);
            int pid = MemoryMarshal.Read<int>(table[pidOffset..]);
            if (!ports.TryGetValue(pid, out SortedSet<int>? set)) ports[pid] = set = [];
            set.Add(port);
        }
    }

    private static byte[] ReadTable(int family)
    {
        uint size = 0;
        byte[] buffer = [];

        // La primera llamada pregunta el tamaño; entre una y otra pueden abrirse puertos y volver a no caber.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            uint error = GetExtendedTcpTable(buffer, ref size, false, family, OwnerPidListener, 0);
            if (error == 0) return buffer;
            if (error != InsufficientBuffer) return [];
            buffer = new byte[size];
        }

        return [];
    }

    [LibraryImport("iphlpapi.dll")]
    private static partial uint GetExtendedTcpTable(
        [Out] byte[] table, ref uint size, [MarshalAs(UnmanagedType.Bool)] bool sorted, int family, int tableClass, uint reserved);
}
