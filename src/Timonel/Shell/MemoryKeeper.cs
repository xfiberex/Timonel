using System.Runtime;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace Timonel.Shell;

/// <summary>
/// Devuelve a Windows la memoria que Timonel ya no usa. Lo que hay en una página es casi todo memoria de WinUI, que .NET no
/// ve: como su propia parte es pequeña, el recolector no encuentra motivo para pasar y lo que se quita de las listas se acumula.
/// </summary>
/// <remarks>
/// No vacía el conjunto de trabajo, que bajaría la cifra sin liberar nada: solo suelta lo que de verdad sobra.
/// </remarks>
internal sealed partial class MemoryKeeper
{
    private const int OptimizeResources = 3;

    /// <summary>Se espera a que la página nueva esté puesta, y a que quien va saltando de sección pare.</summary>
    private static readonly TimeSpan _pause = TimeSpan.FromSeconds(2);

    private readonly DispatcherQueueTimer _timer;

    public MemoryKeeper(DispatcherQueue queue)
    {
        _timer = queue.CreateTimer();
        _timer.Interval = _pause;
        _timer.IsRepeating = false;
        _timer.Tick += (_, _) => _ = Task.Run(Release);
    }

    /// <summary>Algo grande acaba de terminar: dentro de un momento conviene recoger. Si se repite, se cuenta desde la última.</summary>
    public void ReleaseSoon()
    {
        _timer.Stop();
        _timer.Start();
    }

    private static void Release()
    {
        // Dos veces: la primera descubre qué sobra, y lo de WinUI no se suelta hasta pasar por sus finalizadores.
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);

        // Y lo que Windows guarda por si se vuelve a pedir.
        var information = new HeapOptimization { Version = 1 };
        _ = HeapSetInformation(0, OptimizeResources, ref information, (nuint)Marshal.SizeOf<HeapOptimization>());
    }

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool HeapSetInformation(nint heap, int kind, ref HeapOptimization information, nuint length);

    /// <summary>HEAP_OPTIMIZE_RESOURCES_INFORMATION.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct HeapOptimization
    {
        public uint Version;
        public uint Flags;
    }
}
