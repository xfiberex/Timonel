using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Timonel.Core.Processes;

namespace Timonel.Native;

/// <summary>Cierra procesos con los permisos del usuario actual.</summary>
public sealed partial class ProcessCloser : IProcessCloser
{
    private const uint Terminate = 0x0001;
    private const uint QueryLimitedInformation = 0x1000;
    private const uint Synchronize = 0x100000;
    private const int AccessDeniedError = 5;
    private const int InvalidParameterError = 87;
    private const uint WaitMilliseconds = 3000;

    /// <inheritdoc />
    public CloseResult Close(ProcessSnapshot process)
    {
        using SafeProcessHandle handle = OpenProcess(Terminate | QueryLimitedInformation | Synchronize, false, process.Id);
        if (handle.IsInvalid)
        {
            return Marshal.GetLastPInvokeError() switch
            {
                InvalidParameterError => CloseResult.AlreadyGone,
                AccessDeniedError => CloseResult.AccessDenied,
                _ => CloseResult.Failed,
            };
        }

        // Con el proceso ya abierto, su número no puede pasar a otro: lo que se comprueba es lo que se cierra.
        if (!GetProcessTimes(handle, out long created, out _, out _, out _)) return CloseResult.Failed;
        if (created != process.StartTime || HasExited(handle, 0)) return CloseResult.AlreadyGone;

        // Segunda red: si Windows lo tiene marcado como crítico, cerrarlo sería un pantallazo azul.
        if (!IsProcessCritical(handle, out bool critical)) return CloseResult.Failed;
        if (critical) return CloseResult.Critical;

        if (!TerminateProcess(handle, 1))
            return HasExited(handle, 0) ? CloseResult.AlreadyGone : CloseResult.AccessDenied;

        return HasExited(handle, WaitMilliseconds) ? CloseResult.Closed : CloseResult.Failed;
    }

    private static bool HasExited(SafeProcessHandle handle, uint milliseconds) => WaitForSingleObject(handle, milliseconds) == 0;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int id);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetProcessTimes(SafeProcessHandle process, out long created, out long exited, out long kernel, out long user);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsProcessCritical(SafeProcessHandle process, [MarshalAs(UnmanagedType.Bool)] out bool critical);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateProcess(SafeProcessHandle process, uint exitCode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);
}
