using System.Diagnostics;
using System.Runtime.InteropServices;
using Timonel.Core.Processes;

namespace Timonel.Native;

/// <summary>
/// Lee todos los procesos con una sola llamada a Windows, incluidos los de otros usuarios y los del sistema, sin
/// permisos de administrador. No es seguro usarlo desde varios hilos a la vez.
/// </summary>
public sealed unsafe partial class ProcessReader : IProcessReader
{
    private const int SystemProcessInformation = 5;
    private const int SystemProcessIdInformation = 88;
    private const int StatusInfoLengthMismatch = unchecked((int)0xC0000004);

    /// <summary>Lo que no cambia en la vida de un proceso, para no volver a pedirlo en cada lectura.</summary>
    private Dictionary<(int Id, long StartTime), Identity> _identities = [];

    private readonly ProcessOwners _owners = new();
    private readonly Dictionary<string, string> _descriptions = new(StringComparer.OrdinalIgnoreCase);
    private List<(string Device, string Drive)> _drives = ReadDrives();
    private byte[] _buffer = new byte[1024 * 1024];

    private sealed record Identity(string ImageName, string? Path, string DisplayName, string Owner);

    /// <inheritdoc />
    public ProcessReading Read()
    {
        Dictionary<int, IReadOnlyList<int>> ports = ListeningPorts.Read();
        TimeSpan timestamp = Stopwatch.GetElapsedTime(0);
        var identities = new Dictionary<(int, long), Identity>(_identities.Count + 16);
        var processes = new List<ProcessSnapshot>(_identities.Count + 16);

        FillBuffer();
        fixed (byte* start = _buffer)
        {
            byte* current = start;
            while (true)
            {
                ref readonly ProcessInformation info = ref *(ProcessInformation*)current;

                // El 0 es el tiempo inactivo de la CPU, no un proceso.
                int id = (int)info.UniqueProcessId;
                if (id != 0)
                {
                    (int, long) key = (id, info.CreateTime);
                    if (!_identities.TryGetValue(key, out Identity? identity)) identity = Identify(id, info.ImageName, info.SessionId);
                    identities[key] = identity;

                    processes.Add(new ProcessSnapshot
                    {
                        Id = id,
                        StartTime = info.CreateTime,
                        ParentId = (int)info.InheritedFromUniqueProcessId,
                        ImageName = identity.ImageName,
                        Path = identity.Path,
                        DisplayName = identity.DisplayName,
                        Owner = identity.Owner,
                        Threads = (int)info.NumberOfThreads,
                        Handles = (int)info.HandleCount,
                        CpuTime = TimeSpan.FromTicks(info.UserTime + info.KernelTime),
                        MemoryBytes = (ulong)info.WorkingSetPrivateSize,
                        IoBytes = info.ReadTransferCount + info.WriteTransferCount,
                        Ports = ports.GetValueOrDefault(id, []),
                    });
                }

                if (info.NextEntryOffset == 0) break;
                current += info.NextEntryOffset;
            }
        }

        // Solo se conservan los vivos: la app puede pasar días abierta.
        _identities = identities;
        return new ProcessReading(timestamp, processes);
    }

    private void FillBuffer()
    {
        while (true)
        {
            int status;
            fixed (byte* buffer = _buffer)
            {
                status = NtQuerySystemInformation(SystemProcessInformation, buffer, (uint)_buffer.Length, out uint needed);
                if (status == StatusInfoLengthMismatch)
                {
                    // Con margen: entre esta llamada y la siguiente pueden nacer procesos.
                    _buffer = new byte[Math.Max(needed, (uint)_buffer.Length) + (256 * 1024)];
                    continue;
                }
            }

            if (status < 0) throw new System.ComponentModel.Win32Exception(RtlNtStatusToDosError(status));
            return;
        }
    }

    private Identity Identify(int id, UnicodeString imageName, uint session)
    {
        string name = imageName.Length > 0 ? new string(imageName.Buffer, 0, imageName.Length / 2) : $"PID {id}";
        string? path = ReadPath(id);
        string owner = _owners.Of(id, session);
        if (path is null) return new Identity(name, null, name, owner);

        if (!_descriptions.TryGetValue(path, out string? description))
        {
            description = ReadDescription(path) ?? name;
            _descriptions[path] = description;
        }

        return new Identity(name, path, description, owner);
    }

    private static string? ReadDescription(string path)
    {
        try
        {
            string? description = FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim();
            return string.IsNullOrEmpty(description) ? null : description;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Ruta del ejecutable sin abrir el proceso, que en los del sistema exigiría ser administrador.</summary>
    private string? ReadPath(int id)
    {
        const int MaxChars = 4096;
        char* chars = stackalloc char[MaxChars];
        var request = new ProcessIdInformation
        {
            ProcessId = id,
            ImageName = new UnicodeString { MaximumLength = MaxChars * 2, Buffer = chars },
        };
        if (NtQuerySystemInformation(SystemProcessIdInformation, &request, (uint)sizeof(ProcessIdInformation), out _) < 0
            || request.ImageName.Length == 0)
        {
            return null;
        }

        // Llega como \Device\HarddiskVolume3\...: hay que cambiar el dispositivo por su letra.
        string native = new(chars, 0, request.ImageName.Length / 2);
        string? path = ToDrivePath(native);
        if (path is null && native.StartsWith(@"\Device\", StringComparison.Ordinal))
        {
            // Quizá se conectó una unidad después de abrir la app.
            _drives = ReadDrives();
            path = ToDrivePath(native);
        }

        return path;
    }

    private string? ToDrivePath(string native)
    {
        foreach ((string device, string drive) in _drives)
        {
            if (native.StartsWith(device, StringComparison.OrdinalIgnoreCase)) return string.Concat(drive, native.AsSpan(device.Length));
        }

        return null;
    }

    private static List<(string, string)> ReadDrives()
    {
        const int MaxChars = 1024;
        char* target = stackalloc char[MaxChars];
        var drives = new List<(string, string)>();
        foreach (string root in Environment.GetLogicalDrives())
        {
            string letter = root.TrimEnd('\\');
            if (QueryDosDevice(letter, target, MaxChars) != 0) drives.Add((new string(target) + @"\", root));
        }

        return drives;
    }

    [LibraryImport("ntdll.dll")]
    private static partial int NtQuerySystemInformation(int infoClass, void* buffer, uint length, out uint needed);

    [LibraryImport("ntdll.dll")]
    private static partial int RtlNtStatusToDosError(int status);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint QueryDosDevice(string device, char* target, uint maxChars);

    [StructLayout(LayoutKind.Sequential)]
    private struct UnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public char* Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessIdInformation
    {
        public nint ProcessId;
        public UnicodeString ImageName;
    }

    /// <summary>SYSTEM_PROCESS_INFORMATION completa, sin los subprocesos que la siguen.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public uint NextEntryOffset;
        public uint NumberOfThreads;
        public long WorkingSetPrivateSize;
        public uint HardFaultCount;
        public uint NumberOfThreadsHighWatermark;
        public ulong CycleTime;
        public long CreateTime;
        public long UserTime;
        public long KernelTime;
        public UnicodeString ImageName;
        public int BasePriority;
        public nint UniqueProcessId;
        public nint InheritedFromUniqueProcessId;
        public uint HandleCount;
        public uint SessionId;
        public nuint UniqueProcessKey;
        public nuint PeakVirtualSize;
        public nuint VirtualSize;
        public uint PageFaultCount;
        public nuint PeakWorkingSetSize;
        public nuint WorkingSetSize;
        public nuint QuotaPeakPagedPoolUsage;
        public nuint QuotaPagedPoolUsage;
        public nuint QuotaPeakNonPagedPoolUsage;
        public nuint QuotaNonPagedPoolUsage;
        public nuint PagefileUsage;
        public nuint PeakPagefileUsage;
        public nuint PrivatePageCount;
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }
}
