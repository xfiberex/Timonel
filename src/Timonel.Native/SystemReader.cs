using System.ComponentModel;
using System.Runtime.InteropServices;
using Timonel.Core.Monitoring;

namespace Timonel.Native;

/// <summary>Lee el estado del equipo con llamadas directas a Windows. No necesita permisos de administrador.</summary>
public sealed partial class SystemReader : ISystemReader
{
    /// <inheritdoc />
    public SystemReading Read()
    {
        string root = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";

        return new SystemReading(
            ReadCpu(),
            ReadMemory(),
            ReadDrive(root),
            root.TrimEnd('\\'),
            ReadProcessCount(),
            TimeSpan.FromMilliseconds(Environment.TickCount64));
    }

    private static CpuTimes ReadCpu()
    {
        if (!GetSystemTimes(out ulong idle, out ulong kernel, out ulong user)) throw new Win32Exception();
        return new CpuTimes(idle, kernel, user);
    }

    private static Capacity ReadMemory()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status)) throw new Win32Exception();
        return new Capacity(status.TotalPhysical, status.AvailablePhysical);
    }

    private static Capacity? ReadDrive(string root)
    {
        try
        {
            var drive = new DriveInfo(root);
            return new Capacity((ulong)drive.TotalSize, (ulong)drive.TotalFreeSpace);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sin el disco, el resto de la lectura sigue sirviendo.
            return null;
        }
    }

    private static int ReadProcessCount()
    {
        uint size = (uint)Marshal.SizeOf<PerformanceInformation>();
        if (!GetPerformanceInfo(out PerformanceInformation info, size)) throw new Win32Exception();
        return (int)info.ProcessCount;
    }

    // FILETIME son dos DWORD, el bajo primero: en memoria equivale a un ulong.
    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalMemoryStatusEx(ref MemoryStatusEx status);

    [LibraryImport("kernel32.dll", EntryPoint = "K32GetPerformanceInfo", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetPerformanceInfo(out PerformanceInformation info, uint size);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PerformanceInformation
    {
        public uint Size;
        public nuint CommitTotal;
        public nuint CommitLimit;
        public nuint CommitPeak;
        public nuint PhysicalTotal;
        public nuint PhysicalAvailable;
        public nuint SystemCache;
        public nuint KernelTotal;
        public nuint KernelPaged;
        public nuint KernelNonpaged;
        public nuint PageSize;
        public uint HandleCount;
        public uint ProcessCount;
        public uint ThreadCount;
    }
}
