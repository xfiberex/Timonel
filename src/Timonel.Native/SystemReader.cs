using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Timonel.Core.Monitoring;
using static Timonel.Core.Text.Texts;

namespace Timonel.Native;

/// <summary>Lee el estado del equipo con llamadas directas a Windows. No necesita permisos de administrador.</summary>
public sealed partial class SystemReader : ISystemReader
{
    private const uint DiskPerformanceControl = 0x70020;

    private readonly GpuReader _gpus = new();

    /// <summary>Nombre comercial del procesador.</summary>
    public static string ProcessorName { get; } =
        (Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string)?.Trim()
        ?? T("Procesador", "Processor");

    /// <inheritdoc />
    public SystemReading Read()
    {
        string root = Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\";
        string drive = root.TrimEnd('\\');
        PerformanceInformation info = ReadPerformance();

        return new SystemReading
        {
            Timestamp = Stopwatch.GetElapsedTime(0),
            Cpu = ReadCpu(),
            Memory = ReadMemory(),
            SystemDriveName = drive,
            SystemDrive = ReadDrive(root),
            Disk = ReadDisk(drive),
            Network = ReadNetwork(),
            Gpus = _gpus.Read(),
            ProcessCount = (int)info.ProcessCount,
            ThreadCount = (int)info.ThreadCount,
            Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64),
        };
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

    private static PerformanceInformation ReadPerformance()
    {
        uint size = (uint)Marshal.SizeOf<PerformanceInformation>();
        if (!GetPerformanceInfo(out PerformanceInformation info, size)) throw new Win32Exception();
        return info;
    }

    private static DiskCounters? ReadDisk(string drive)
    {
        // Sin pedir acceso de lectura, abrir la unidad no exige ser administrador.
        using SafeFileHandle handle = CreateFile($@"\\.\{drive}", 0, FileShare.ReadWrite, 0, FileMode.Open, 0, 0);
        if (handle.IsInvalid) return null;

        uint size = (uint)Marshal.SizeOf<DiskPerformance>();
        return DeviceIoControl(handle, DiskPerformanceControl, 0, 0, out DiskPerformance p, size, out _, 0)
            ? new DiskCounters((ulong)p.BytesRead, (ulong)p.BytesWritten, (ulong)p.IdleTime, (ulong)p.QueryTime)
            : null;
    }

    /// <summary>
    /// Suma los adaptadores con puerta de enlace. Los virtuales de Hyper-V y WSL no la tienen, y contarlos duplicaría el
    /// tráfico que pasa por ellos.
    /// </summary>
    private static NetworkCounters? ReadNetwork()
    {
        try
        {
            string adapters = "";
            ulong received = 0, sent = 0;
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up || adapter.GetIPProperties().GatewayAddresses.Count == 0) continue;

                IPInterfaceStatistics statistics = adapter.GetIPStatistics();
                adapters += adapter.Id;
                received += (ulong)statistics.BytesReceived;
                sent += (ulong)statistics.BytesSent;
            }

            return adapters.Length > 0 ? new NetworkCounters(adapters, received, sent) : null;
        }
        catch (NetworkInformationException)
        {
            // Un adaptador puede desaparecer a media lectura.
            return null;
        }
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

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(
        string name, uint access, FileShare share, nint security, FileMode mode, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(
        SafeFileHandle device, uint code, nint input, uint inputSize, out DiskPerformance output, uint outputSize, out uint returned, nint overlapped);

    /// <summary>DISK_PERFORMANCE. Los 16 bytes finales son el nombre del gestor de almacenamiento.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct DiskPerformance
    {
        public long BytesRead;
        public long BytesWritten;
        public long ReadTime;
        public long WriteTime;
        public long IdleTime;
        public uint ReadCount;
        public uint WriteCount;
        public uint QueueDepth;
        public uint SplitCount;
        public long QueryTime;
        public uint StorageDeviceNumber;
        public ulong StorageManagerNameLow;
        public ulong StorageManagerNameHigh;
    }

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
