using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>Las tablas de red de Windows, en bruto: un número de filas y las filas detrás.</summary>
internal static partial class NetworkTables
{
    internal const int IPv4 = 2, IPv6 = 23;

    /// <summary>
    /// Las que solo escuchan y las que no, por separado. En una compilación 26300 la tabla con todas llegaba con los estados a
    /// 0, según comprobó ProcessDevKill, y no se podían distinguir.
    /// </summary>
    internal const int Listeners = 3, Connections = 4;

    private const uint InsufficientBuffer = 122;
    private const int UdpByOwner = 1;

    private delegate uint Reader(byte[] table, ref uint size);

    internal static byte[] ReadTcp(int family, int kind) => Read((byte[] table, ref uint size) => GetExtendedTcpTable(table, ref size, false, family, kind, 0));

    internal static byte[] ReadUdp(int family) => Read((byte[] table, ref uint size) => GetExtendedUdpTable(table, ref size, false, family, UdpByOwner, 0));

    /// <summary>Recorre las filas de una tabla.</summary>
    internal static IEnumerable<ReadOnlyMemory<byte>> Rows(byte[] table, int rowSize)
    {
        if (table.Length < sizeof(uint)) yield break;

        uint count = MemoryMarshal.Read<uint>(table);
        for (int start = sizeof(uint); count > 0 && start + rowSize <= table.Length; count--, start += rowSize) yield return table.AsMemory(start, rowSize);
    }

    /// <summary>Vacía si falla: un equipo sin IPv6 no es un error, y vale lo que diera la otra familia.</summary>
    private static byte[] Read(Reader reader)
    {
        uint size = 0;
        byte[] buffer = [];

        // La primera llamada pregunta el tamaño; entre una y otra pueden abrirse puertos y volver a no caber.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            uint error = reader(buffer, ref size);
            if (error == 0) return buffer;
            if (error != InsufficientBuffer) return [];
            buffer = new byte[size];
        }

        return [];
    }

    [LibraryImport("iphlpapi.dll")]
    private static partial uint GetExtendedTcpTable(
        [Out] byte[] table, ref uint size, [MarshalAs(UnmanagedType.Bool)] bool sorted, int family, int kind, uint reserved);

    [LibraryImport("iphlpapi.dll")]
    private static partial uint GetExtendedUdpTable(
        [Out] byte[] table, ref uint size, [MarshalAs(UnmanagedType.Bool)] bool sorted, int family, int kind, uint reserved);
}
