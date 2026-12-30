using Timonel.Core.Processes;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Los textos de las confirmaciones y los resultados de un cierre.</summary>
public static class CloseMessages
{
    private static string Unsaved => T("Lo que no hayas guardado se perderá.", "Anything you haven’t saved will be lost.");

    /// <summary>El botón que cierra. Dice cuántos: «Cerrar» a secas parecería cerrar la pregunta.</summary>
    public static string Action(int count) => count == 1 ? T("Cerrar 1 proceso", "Close 1 process") : T($"Cerrar {count} procesos", $"Close {count} processes");

    /// <summary>Qué se va a cerrar, para la pregunta previa.</summary>
    public static string Confirm(IReadOnlyList<ProcessSnapshot> processes, bool mayAskPermission = false)
    {
        string what = processes.Count > 1
            ? T($"Se cerrarán sus {processes.Count} procesos.", $"Its {processes.Count} processes will be closed.")
            : T(
                $"Se cerrará el proceso {processes[0].ImageName} (PID {processes[0].Id}).",
                $"The process {processes[0].ImageName} (PID {processes[0].Id}) will be closed.");
        string permission = mayAskPermission && processes.Any(p => !p.Owner.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase))
            ? T(
                "No es tuyo, o corre como administrador: Windows puede pedirte permiso. Si es una parte de Windows, algo podría dejar de funcionar hasta que reinicies.",
                "It isn’t yours, or it runs as administrator: Windows may ask for your permission. If it’s part of Windows, something could stop working until you restart.")
            : "";
        return Join(what, WillFree(processes), Unsaved, permission);
    }

    /// <summary>Qué se va a cerrar cuando son varios: con sus nombres, que es lo que permite darse cuenta de un error.</summary>
    public static string ConfirmMany(IReadOnlyList<ProcessSnapshot> processes) =>
        $"{T($"Se cerrarán {processes.Count} procesos:", $"{processes.Count} processes will be closed:")}\n{Lines(processes)}\n\n"
            + Join(WillFree(processes), Unsaved);

    /// <summary>Qué cerraría el Auto-Kill nada más encenderlo, o <c>null</c> si nada y no hay que preguntar.</summary>
    /// <param name="over">Los que ya pasan del límite, o <c>null</c> si no se han podido leer los procesos.</param>
    /// <param name="limit">El límite, ya escrito.</param>
    public static string? AutoKillWarning(IReadOnlyList<ProcessSnapshot>? over, string limit)
    {
        if (over is null)
        {
            return Join(
                T(
                    $"No se han podido leer los procesos, así que no se sabe cuáles pasan ya de {limit}. Los que pasen se cerrarán sin preguntar.",
                    $"The processes couldn’t be read, so there’s no way to know which are already over {limit}. Any that are will be closed without asking."),
                Unsaved);
        }

        if (over.Count == 0) return null;

        string what = over.Count == 1
            ? T($"1 proceso pasa ya de {limit} y se cerrará:", $"1 process is already over {limit} and will be closed:")
            : T($"{over.Count} procesos pasan ya de {limit} y se cerrarán:", $"{over.Count} processes are already over {limit} and will be closed:");
        return $"{what}\n{Lines(over)}\n\n{Join(WillFree(over), Unsaved)}";
    }

    /// <summary>Qué pasó con un programa.</summary>
    public static string Describe(CloseReport report)
    {
        string problem = Explain(report.Problem, isMany: false);
        if (report.Closed > 0 && problem.Length > 0) problem = $"{T("Alguno sigue abierto.", "Some are still open.")} {problem}";
        return Join(Closed(report.Closed), Freed(report.FreedPorts), problem);
    }

    /// <summary>Qué pasó con varios.</summary>
    public static string Describe(BatchReport report)
    {
        int left = report.Survivors.Count;
        string names = Name([.. report.Survivors.Select(p => p.Label)]);
        string still = left switch
        {
            0 => "",
            1 => T($"Sigue abierto {names}.", $"{names} is still open."),
            _ => T($"Siguen abiertos {names}.", $"{names} are still open."),
        };
        string problem = left > 0 ? Join(still, Explain(report.Problem, isMany: left > 1)) : "";
        return Join(Closed(report.Closed), Freed(report.FreedPorts), problem);
    }

    /// <summary>El aviso del Auto-Kill, que se lee fuera de la app y tiene que decir quién fue.</summary>
    public static string AutoKill(BatchReport report, string limit) =>
        Join(
            report.Names.Count == 1
                ? T($"Se cerró {Name(report.Names)} por pasar de {limit} de memoria.", $"{Name(report.Names)} was closed for going over {limit} of memory.")
                : T($"Se cerraron {Name(report.Names)} por pasar de {limit} de memoria.", $"{Name(report.Names)} were closed for going over {limit} of memory."),
            Freed(report.FreedPorts));

    /// <summary>El aviso de la primera pulsación del atajo.</summary>
    public static string Armed(int count, string hotkey) => count switch
    {
        0 => T("No hay ningún proceso de desarrollo que cerrar.", "There are no development processes to close."),
        1 => T($"Pulsa otra vez {hotkey} para cerrar 1 proceso de desarrollo.", $"Press {hotkey} again to close 1 development process."),
        _ => T($"Pulsa otra vez {hotkey} para cerrar {count} procesos de desarrollo.", $"Press {hotkey} again to close {count} development processes."),
    };

    /// <summary>Uno por línea: los nombres llevan espacios y puntos, y seguidos no se sabe dónde acaba cada uno.</summary>
    private static string Lines(IReadOnlyList<ProcessSnapshot> processes)
    {
        const int Shown = 8;
        string[] names = Unique(processes.Select(p => p.Label));
        IEnumerable<string> lines = names.Length > Shown + 1 ? [.. names.Take(Shown), T($"y {names.Length - Shown} más", $"and {names.Length - Shown} more")] : names;
        return string.Join("\n", lines.Select(l => $"    {l}"));
    }

    private static string Closed(int count) => count switch
    {
        0 => "",
        1 => T("Se cerró 1 proceso.", "1 process was closed."),
        _ => T($"Se cerraron {count} procesos.", $"{count} processes were closed."),
    };

    private static string Freed(IReadOnlyList<int> ports) => ports.Count switch
    {
        0 => "",
        1 => T($"Queda libre el puerto {ports[0]}.", $"Port {ports[0]} is now free."),
        _ => T($"Quedan libres los puertos {string.Join(", ", ports)}.", $"Ports {string.Join(", ", ports)} are now free."),
    };

    private static string WillFree(IReadOnlyList<ProcessSnapshot> processes)
    {
        IReadOnlyList<int> ports = [.. processes.SelectMany(p => p.Ports).Distinct().Order()];
        return ports.Count switch
        {
            0 => "",
            1 => T($"Quedará libre el puerto {ports[0]}.", $"Port {ports[0]} will be freed."),
            _ => T($"Quedarán libres los puertos {string.Join(", ", ports)}.", $"Ports {string.Join(", ", ports)} will be freed."),
        };
    }

    /// <param name="problem">Por qué no se cerró.</param>
    /// <param name="isMany">Si se habla de varios procesos.</param>
    private static string Explain(CloseResult? problem, bool isMany) => (problem, isMany) switch
    {
        (null, _) => "",
        (CloseResult.AlreadyGone, false) => T("Ya se había cerrado.", "It had already closed."),
        (CloseResult.AlreadyGone, true) => T("Ya se habían cerrado.", "They had already closed."),
        (CloseResult.AccessDenied, false) => T(
            "Hace falta permiso de administrador. Ciérralo por separado en Procesos y Windows te lo pedirá.",
            "It needs administrator permission. Close it on its own in Processes and Windows will ask you for it."),
        (CloseResult.AccessDenied, true) => T(
            "Hace falta permiso de administrador. Ciérralos de uno en uno en Procesos y Windows te lo pedirá.",
            "They need administrator permission. Close them one by one in Processes and Windows will ask you for it."),
        (CloseResult.Refused, false) => T("Windows no deja cerrarlo ni con permiso de administrador.", "Windows won’t let you close it, even with administrator permission."),
        (CloseResult.Refused, true) => T("Windows no deja cerrarlos ni con permiso de administrador.", "Windows won’t let you close them, even with administrator permission."),
        (CloseResult.Cancelled, _) => T("No diste permiso de administrador.", "You didn’t give administrator permission."),
        (CloseResult.Critical, false) => T("Es un proceso crítico: Windows depende de él.", "It’s a critical process: Windows depends on it."),
        (CloseResult.Critical, true) => T("Son procesos críticos: Windows depende de ellos.", "They’re critical processes: Windows depends on them."),
        (CloseResult.Protected, false) => T("Está protegido. Quítale la protección para cerrarlo.", "It’s protected. Remove its protection to close it."),
        (CloseResult.Protected, true) => T("Están protegidos. Quítales la protección para cerrarlos.", "They’re protected. Remove their protection to close them."),
        (_, false) => T("Windows recibió la orden, pero el proceso sigue abierto.", "Windows got the request, but the process is still open."),
        (_, true) => T("Windows recibió la orden, pero los procesos siguen abiertos.", "Windows got the request, but the processes are still open."),
    };

    /// <summary>Los primeros por su nombre y el resto contado: <c>a, b, c y 4 más</c>. Los repetidos se juntan.</summary>
    private static string Name(IReadOnlyList<string> names) => List(Unique(names), shown: 5);

    private static string[] Unique(IEnumerable<string> names) =>
        [.. names.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key} (×{g.Count()})" : g.Key)];

    private static string Join(params string[] sentences) => string.Join(" ", sentences.Where(s => s.Length > 0));
}
