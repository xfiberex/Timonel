using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Timonel.Native;

/// <summary>Vuelve a abrir este mismo ejecutable como administrador para un encargo corto. Windows pregunta al usuario.</summary>
internal static partial class Elevation
{
    /// <summary>El error de Windows cuando el usuario contesta que no.</summary>
    internal const int CancelledByUser = 1223;

    private const int ElevationType = 18, Limited = 3;
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(60);

    /// <summary>Lo abre y espera a que termine.</summary>
    /// <param name="arguments">El encargo.</param>
    /// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
    /// <param name="isCancelled">Si el usuario no dio permiso.</param>
    /// <param name="asAdministrator">Si se pide permiso. Solo las pruebas dicen que no.</param>
    /// <returns>Su código de salida, o <c>null</c> si no llegó a terminar.</returns>
    public static int? Run(IReadOnlyList<string> arguments, nint ownerWindow, out bool isCancelled, bool asAdministrator = true)
    {
        isCancelled = false;
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = true,
            Verb = asAdministrator ? "runas" : "",
            WindowStyle = ProcessWindowStyle.Hidden,
            ErrorDialogParentHandle = ownerWindow,
        };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);

        try
        {
            using Process? process = Process.Start(start);
            return process is null || !process.WaitForExit(_patience) ? null : process.ExitCode;
        }
        catch (Win32Exception ex)
        {
            isCancelled = ex.NativeErrorCode == CancelledByUser;
            return null;
        }
    }

    /// <summary>Abre un proceso que va a durar, y no espera a que termine.</summary>
    /// <returns>Cuándo termina.</returns>
    /// <exception cref="Win32Exception">No se abrió; con <see cref="CancelledByUser"/>, porque el usuario no quiso.</exception>
    public static Task Open(string executable, IReadOnlyList<string> arguments, bool asAdministrator, nint ownerWindow)
    {
        var start = new ProcessStartInfo(executable) { UseShellExecute = asAdministrator, CreateNoWindow = true };
        if (asAdministrator)
        {
            start.Verb = "runas";
            start.WindowStyle = ProcessWindowStyle.Hidden;
            start.ErrorDialogParentHandle = ownerWindow;
        }

        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        return WaitAsync(Process.Start(start)!);
    }

    private static async Task WaitAsync(Process process)
    {
        using (process) await process.WaitForExitAsync();
    }

    /// <summary>
    /// Si esta cuenta es de administrador y corre sin sus permisos, que es lo normal: entonces el proceso elevado es del
    /// mismo usuario.
    /// </summary>
    public static bool IsLimitedAdministrator() =>
        GetTokenInformation(-4, ElevationType, out int type, sizeof(int), out _) && type == Limited;

    /// <param name="token">-4 es el de este proceso, sin tener que abrirlo ni cerrarlo.</param>
    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(nint token, int kind, out int information, int length, out int returned);
}
