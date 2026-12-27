using System.ComponentModel;
using System.Diagnostics;

namespace Timonel.Native;

/// <summary>Vuelve a abrir este mismo ejecutable como administrador para un encargo corto. Windows pregunta al usuario.</summary>
internal static class Elevation
{
    private const int CancelledByUser = 1223;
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
}
