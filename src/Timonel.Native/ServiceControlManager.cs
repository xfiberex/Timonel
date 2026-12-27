using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Timonel.Native;

/// <summary>El gestor de servicios de Windows. Cada función pide solo los derechos que usa.</summary>
internal static unsafe partial class ServiceControlManager
{
    internal const uint Connect = 0x1, Enumerate = 0x4;
    internal const uint QueryConfig = 0x1, ChangeConfig = 0x2, QueryStatus = 0x4, EnumerateDependents = 0x8, Start = 0x10, Stop = 0x20;

    internal const int MoreData = 234, InsufficientBuffer = 122;

    internal const uint NoChange = 0xFFFFFFFF;
    internal const uint DelayedAutoStart = 3;

    internal static ServiceHandle Open(uint access)
    {
        ServiceHandle manager = OpenSCManager(null, null, access);
        return manager.IsInvalid ? throw new Win32Exception() : manager;
    }

    [LibraryImport("advapi32.dll", EntryPoint = "OpenSCManagerW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial ServiceHandle OpenSCManager(string? machine, string? database, uint access);

    [LibraryImport("advapi32.dll", EntryPoint = "OpenServiceW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial ServiceHandle OpenService(ServiceHandle manager, string name, uint access);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CloseServiceHandle(nint handle);

    [LibraryImport("advapi32.dll", EntryPoint = "EnumServicesStatusExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumServicesStatusEx(
        ServiceHandle manager, int level, uint type, uint state, byte* buffer, uint size, out uint needed, out uint count, ref uint resume, string? group);

    [LibraryImport("advapi32.dll", EntryPoint = "EnumDependentServicesW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumDependentServices(ServiceHandle service, uint state, byte* buffer, uint size, out uint needed, out uint count);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool QueryServiceStatusEx(ServiceHandle service, int level, StatusProcess* status, uint size, out uint needed);

    [LibraryImport("advapi32.dll", EntryPoint = "QueryServiceConfigW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool QueryServiceConfig(ServiceHandle service, byte* buffer, uint size, out uint needed);

    [LibraryImport("advapi32.dll", EntryPoint = "QueryServiceConfig2W", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool QueryServiceConfig2(ServiceHandle service, uint level, int* delayed, uint size, out uint needed);

    [LibraryImport("advapi32.dll", EntryPoint = "ChangeServiceConfigW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ChangeServiceConfig(
        ServiceHandle service, uint type, uint start, uint errorControl, string? path, string? group, nint tag, string? dependencies,
        string? account, string? password, string? displayName);

    [LibraryImport("advapi32.dll", EntryPoint = "ChangeServiceConfig2W", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ChangeServiceConfig2(ServiceHandle service, uint level, int* delayed);

    [LibraryImport("advapi32.dll", EntryPoint = "StartServiceW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool StartService(ServiceHandle service, uint count, nint arguments);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ControlService(ServiceHandle service, uint control, Status* status);

    /// <summary>SERVICE_STATUS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Status
    {
        public uint Type;
        public uint State;
        public uint Accepted;
        public uint ExitCode;
        public uint SpecificExitCode;
        public uint CheckPoint;
        public uint WaitHint;
    }

    /// <summary>SERVICE_STATUS_PROCESS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct StatusProcess
    {
        public Status Status;
        public uint ProcessId;
        public uint Flags;
    }

    /// <summary>ENUM_SERVICE_STATUS_PROCESS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Entry
    {
        public char* Name;
        public char* DisplayName;
        public StatusProcess Status;
    }

    /// <summary>ENUM_SERVICE_STATUS.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Dependent
    {
        public char* Name;
        public char* DisplayName;
        public Status Status;
    }
}

/// <summary>Un identificador del gestor de servicios, que se cierra solo.</summary>
internal sealed class ServiceHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
{
    protected override bool ReleaseHandle() => ServiceControlManager.CloseServiceHandle(handle);
}
