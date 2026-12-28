using System.Runtime.InteropServices;
using Timonel.Core.Monitoring;

namespace Timonel.Native;

/// <summary>
/// Lee las tarjetas gráficas preguntando directamente al gestor de gráficos de Windows, como el Administrador de tareas. Los
/// contadores de rendimiento dan lo mismo, pero uno por proceso y motor: leerlos cuesta segundos.
/// </summary>
internal sealed unsafe partial class GpuReader
{
    private const int RegistryInformation = 8, AdapterType = 15;
    private const int AdapterStatistics = 0, SegmentStatistics = 3, NodeStatistics = 5;
    private const uint RendersFlag = 1, SoftwareFlag = 4;

    /// <summary>Más de lo que tiene cualquier tarjeta: un número absurdo sería señal de que Windows cambió esta estructura.</summary>
    private const uint MaxParts = 128;

    /// <summary>Cada cuántas lecturas se mira si hay otra tarjeta. Un minuto basta: se enchufan pocas veces.</summary>
    private const int ReadingsPerSearch = 30;

    private List<Adapter> _adapters = [];
    private int _readings;

    private sealed record Adapter(long Id, string Name, uint Nodes, uint Segments);

    /// <summary>Las tarjetas que pueden dibujar, sin las de mentira que pone Windows. Vacío si no se puede saber.</summary>
    public IReadOnlyList<GpuCounters> Read()
    {
        if (_readings++ % ReadingsPerSearch == 0) _adapters = Find();

        var gpus = new List<GpuCounters>();
        foreach (Adapter adapter in _adapters)
        {
            if (Read(adapter) is { } gpu) gpus.Add(gpu);
        }

        // Alguna dejó de contestar: la próxima vez se buscan de nuevo.
        if (gpus.Count != _adapters.Count) _readings = 0;
        return gpus;
    }

    private static GpuCounters? Read(Adapter adapter)
    {
        ulong[] engines = new ulong[adapter.Nodes];
        for (uint node = 0; node < adapter.Nodes; node++)
        {
            Statistics statistics = Ask(adapter.Id, NodeStatistics, node);
            if (QueryStatistics(&statistics) != 0) return null;
            engines[node] = *(ulong*)statistics.Result;
        }

        ulong dedicated = 0, dedicatedUsed = 0, shared = 0, sharedUsed = 0;
        for (uint segment = 0; segment < adapter.Segments; segment++)
        {
            Statistics statistics = Ask(adapter.Id, SegmentStatistics, segment);
            if (QueryStatistics(&statistics) != 0) return null;

            var part = (Segment*)statistics.Result;
            if (part->IsShared != 0)
            {
                shared += part->Limit;
                sharedUsed += part->Resident;
            }
            else
            {
                dedicated += part->Limit;
                dedicatedUsed += part->Resident;
            }
        }

        return new GpuCounters(adapter.Id, adapter.Name, engines, Capacity(dedicated, dedicatedUsed), Capacity(shared, sharedUsed));
    }

    private static Capacity Capacity(ulong total, ulong used) => new(total, total - Math.Min(used, total));

    private static List<Adapter> Find()
    {
        const int Max = 16;

        // Cuatro textos de 260 caracteres; el primero es el nombre.
        const int TextLength = 260;
        char* texts = stackalloc char[TextLength * 4];
        AdapterInfo* infos = stackalloc AdapterInfo[Max];
        var list = new AdapterList { Count = Max, Adapters = infos };
        if (EnumAdapters(&list) != 0) return [];

        var found = new List<Adapter>();
        foreach (ref readonly AdapterInfo info in new ReadOnlySpan<AdapterInfo>(infos, (int)Math.Min(list.Count, Max)))
        {
            uint handle = info.Handle;
            try
            {
                uint type = 0;
                if (!Query(handle, AdapterType, &type, sizeof(uint)) || (type & RendersFlag) == 0 || (type & SoftwareFlag) != 0) continue;

                Statistics statistics = Ask(info.Id, AdapterStatistics, 0);
                if (QueryStatistics(&statistics) != 0) continue;

                uint segments = ((uint*)statistics.Result)[0], nodes = ((uint*)statistics.Result)[1];
                if (nodes is 0 or > MaxParts || segments > MaxParts) continue;

                string name = Query(handle, RegistryInformation, texts, sizeof(char) * TextLength * 4) ? new string(texts).Trim() : "";
                found.Add(new Adapter(info.Id, name.Length > 0 ? name : "GPU", nodes, segments));
            }
            finally
            {
                _ = CloseAdapter(&handle);
            }
        }

        return found;
    }

    private static Statistics Ask(long adapter, int what, uint part) => new() { What = what, Adapter = adapter, Part = part };

    private static bool Query(uint adapter, int what, void* data, int size)
    {
        var query = new AdapterQuery { Adapter = adapter, What = what, Data = data, Size = (uint)size };
        return QueryAdapterInfo(&query) == 0;
    }

    [LibraryImport("gdi32.dll", EntryPoint = "D3DKMTEnumAdapters2")]
    private static partial int EnumAdapters(AdapterList* list);

    [LibraryImport("gdi32.dll", EntryPoint = "D3DKMTQueryAdapterInfo")]
    private static partial int QueryAdapterInfo(AdapterQuery* query);

    [LibraryImport("gdi32.dll", EntryPoint = "D3DKMTQueryStatistics")]
    private static partial int QueryStatistics(Statistics* statistics);

    [LibraryImport("gdi32.dll", EntryPoint = "D3DKMTCloseAdapter")]
    private static partial int CloseAdapter(uint* adapter);

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterList
    {
        public uint Count;
        public AdapterInfo* Adapters;
    }

    /// <summary>D3DKMT_ADAPTERINFO. El identificador va sin alinear: son dos enteros de 32 bits.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct AdapterInfo
    {
        public uint Handle;
        public long Id;
        public uint Sources;
        public int PrefersPreciseRegions;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterQuery
    {
        public uint Adapter;
        public int What;
        public void* Data;
        public uint Size;
    }

    /// <summary>D3DKMT_QUERYSTATISTICS: qué se pregunta, la respuesta en medio y, al final, de qué parte.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 0x328)]
    private struct Statistics
    {
        [FieldOffset(0)] public int What;
        [FieldOffset(4)] public long Adapter;
        [FieldOffset(16)] public nint Process;
        [FieldOffset(24)] public fixed byte Result[0x308];
        [FieldOffset(0x320)] public uint Part;
    }

    /// <summary>El principio de D3DKMT_QUERYSTATISTICS_SEGMENT_INFORMATION.</summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct Segment
    {
        [FieldOffset(0)] public ulong Limit;
        [FieldOffset(8)] public ulong Committed;
        [FieldOffset(16)] public ulong Resident;
        [FieldOffset(40)] public uint IsShared;
    }
}
