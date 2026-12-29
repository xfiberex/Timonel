<#
.SYNOPSIS
    Ejecuta un programa en un escritorio de Windows aparte: sus ventanas no se ven ni quitan el foco a nadie.

.DESCRIPTION
    Es para los UI tests. Todo lo que abra el programa sale en ese mismo escritorio, que desaparece al terminar. Escribe su
    salida y devuelve su código. Si no acaba en los minutos de -Minutes, lo cierra con todo lo que abrió y falla. Para ver las ventanas, se ejecuta el programa sin este script.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$CommandLine, [int]$Minutes = 15)

$ErrorActionPreference = "Stop"
Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

public static class HiddenDesktop
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size; public string Reserved; public string Desktop; public string Title;
        public int X, Y, Width, Height, Columns, Rows, Fill, Flags;
        public short Show, Reserved2; public IntPtr Reserved3, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo { public IntPtr Process, Thread; public int ProcessId, ThreadId; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string app, System.Text.StringBuilder line, IntPtr a, IntPtr b, bool inherit, uint flags, IntPtr env, string folder, ref StartupInfo start, out ProcessInfo info);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(IntPtr handle, uint time);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(IntPtr process, out int code);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

    public const int TimedOut = 258;

    public static int Run(string line, string folder, int minutes)
    {
        const uint AllAccess = 0x10000000, NoWindow = 0x08000000;
        string name = "Timonel-" + Guid.NewGuid().ToString("N");
        IntPtr desktop = CreateDesktopW(name, IntPtr.Zero, IntPtr.Zero, 0, AllAccess, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw new Win32Exception();
        try
        {
            var start = new StartupInfo { Desktop = "WinSta0\\" + name };
            start.Size = Marshal.SizeOf(start);
            ProcessInfo info;
            if (!CreateProcessW(null, new System.Text.StringBuilder(line), IntPtr.Zero, IntPtr.Zero, false, NoWindow, IntPtr.Zero, folder, ref start, out info))
                throw new Win32Exception();
            int code;
            if (WaitForSingleObject(info.Process, (uint)minutes * 60000) == 0) GetExitCodeProcess(info.Process, out code);
            else
            {
                var kill = new System.Diagnostics.ProcessStartInfo("taskkill.exe", "/T /F /PID " + info.ProcessId) { UseShellExecute = false, CreateNoWindow = true };
                using (var killer = System.Diagnostics.Process.Start(kill)) killer.WaitForExit();
                WaitForSingleObject(info.Process, 10000);
                code = TimedOut;
            }
            CloseHandle(info.Thread);
            CloseHandle(info.Process);
            return code;
        }
        finally { CloseDesktop(desktop); }
    }
}
'@

# Sin consola propia, la salida solo se puede recoger en un archivo.
$log = [IO.Path]::GetTempFileName()
try {
    $code = [HiddenDesktop]::Run("cmd.exe /d /s /c `"$CommandLine > `"$log`" 2>&1`"", (Get-Location).ProviderPath, $Minutes)

    # Compartido: si algo que abrió el programa sigue vivo, aún lo tiene cogido, y es cuando más falta hace leerlo.
    $stream = [IO.File]::Open($log, "Open", "Read", "ReadWrite")
    $reader = New-Object IO.StreamReader($stream, [Text.Encoding]::UTF8)
    while ($null -ne ($line = $reader.ReadLine())) { $line }
    $reader.Dispose()
    if ($code -eq [HiddenDesktop]::TimedOut) { Write-Host "[X] No ha acabado en $Minutes minutos, y se ha cerrado: $CommandLine" -ForegroundColor Red }
} finally {
    Remove-Item $log -ErrorAction SilentlyContinue
}
exit $code
