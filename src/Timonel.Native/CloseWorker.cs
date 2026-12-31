using System.ComponentModel;
using System.Diagnostics;
using Timonel.Core.Processes;
using Timonel.Core.Services;

namespace Timonel.Native;

/// <summary>
/// El lado elevado de un cierre: un proceso sin ventana que cierra lo que dice su línea de comandos y termina. No se fía de
/// quien lo llama: vuelve a mirar quién es cada uno.
/// </summary>
public static class CloseWorker
{
    /// <summary>Si la app se abrió para esto.</summary>
    public static bool IsRequested(IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] == CloseCommand.Switch;

    /// <summary>Hace el encargo de la línea de comandos y devuelve el código de salida.</summary>
    /// <param name="arguments">La línea de comandos.</param>
    /// <param name="readServices">Los servicios que hay. Solo lo cambian las pruebas.</param>
    public static CloseExit Run(IReadOnlyList<string> arguments, Func<IReadOnlyList<ServiceEntry>>? readServices = null)
    {
        if (CloseCommand.Parse(arguments) is not { } command) return CloseExit.BadRequest;

        Dictionary<(int, long), ProcessSnapshot> running;
        IReadOnlyList<ServiceEntry> services;
        try
        {
            running = new ProcessReader().Read().Processes.ToDictionary(p => p.Identity);
            services = (readServices ?? new ServiceReader().ReadAll)();
        }
        catch (Win32Exception)
        {
            // Sin poder comprobar qué son, no se cierra nada.
            return CloseExit.Refused;
        }

        ProcessSnapshot[] targets = [.. command.Targets.Where(running.ContainsKey).Select(t => running[t])];
        if (targets.Any(t => ProcessGuard.IsCritical(t.ImageName) || ServiceRules.HostsEssential(t.Id, services))) return CloseExit.Critical;

        ReachOtherUsers();
        var closer = new ProcessCloser();
        CloseExit exit = CloseExit.Done;
        foreach (ProcessSnapshot target in targets)
        {
            CloseExit result = closer.Close(target) switch
            {
                CloseResult.Closed or CloseResult.AlreadyGone => CloseExit.Done,
                CloseResult.Critical => CloseExit.Critical,
                CloseResult.AccessDenied => CloseExit.Refused,
                _ => CloseExit.Failed,
            };
            if (exit == CloseExit.Done) exit = result;
        }

        return exit;
    }

    /// <summary>Un administrador puede abrir procesos ajenos, pero Windows exige que lo pida antes.</summary>
    private static void ReachOtherUsers()
    {
        try
        {
            Process.EnterDebugMode();
        }
        catch (Win32Exception)
        {
            // Una directiva puede habérselo quitado. Los suyos los puede cerrar igual.
        }
    }
}
