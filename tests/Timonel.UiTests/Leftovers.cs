using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Timonel.UiTests;

/// <summary>
/// Que ninguna copia de la app sobreviva a las pruebas. Si falla el constructor de una clase, xunit no llama a su <c>Dispose</c>, y la app se
/// quedaba abierta en un escritorio que ya no se ve: <c>release.ps1</c> se negaba después a empezar.
/// </summary>
internal static partial class Leftovers
{
    private const int ExtendedLimits = 9;
    private const uint KillOnClose = 0x2000;

    /// <summary>No se cierra a propósito: lo hace Windows cuando acaba este proceso, aunque sea de golpe, y con él va lo que quede dentro.</summary>
    private static readonly nint _job = Create();

    /// <summary>Cierra el proceso, y los que él abra desde ahora, cuando terminen las pruebas.</summary>
    public static void EndWithTheTests(Process process)
    {
        if (!AssignProcessToJobObject(_job, process.Handle) && !process.HasExited) throw new Win32Exception();
    }

    private static nint Create()
    {
        nint job = CreateJobObject(0, null);
        var limits = new Limits { Flags = KillOnClose };
        if (job == 0 || !SetInformationJobObject(job, ExtendedLimits, limits, Marshal.SizeOf<Limits>())) throw new Win32Exception();
        return job;
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateJobObjectW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateJobObject(nint security, string? name);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(nint job, int kind, in Limits limits, int size);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);

    /// <summary><c>JOBOBJECT_EXTENDED_LIMIT_INFORMATION</c>. Solo se usa <see cref="Flags"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct Limits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public nuint MinimumWorkingSet, MaximumWorkingSet;
        public uint ActiveProcesses;
        public nuint Affinity;
        public uint Priority, Scheduling;
        public ulong Reads, Writes, Others, ReadBytes, WrittenBytes, OtherBytes;
        public nuint ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
    }
}
