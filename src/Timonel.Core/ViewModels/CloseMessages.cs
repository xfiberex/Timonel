using Timonel.Core.Processes;

namespace Timonel.Core.ViewModels;

/// <summary>Los textos de las confirmaciones y los resultados de un cierre.</summary>
public static class CloseMessages
{
    private const string Unsaved = "Lo que no hayas guardado se perderá.";

    /// <summary>Qué se va a cerrar, para la pregunta previa.</summary>
    public static string Confirm(IReadOnlyList<ProcessSnapshot> processes)
    {
        string what = processes.Count > 1
            ? $"Se cerrarán sus {processes.Count} procesos."
            : $"Se cerrará el proceso {processes[0].ImageName} (PID {processes[0].Id}).";
        return Join(what, WillFree(processes), Unsaved);
    }

    /// <summary>Qué se va a cerrar cuando son varios: con sus nombres, que es lo que permite darse cuenta de un error.</summary>
    public static string ConfirmMany(IReadOnlyList<ProcessSnapshot> processes)
    {
        const int Shown = 8;
        string[] names = Unique(processes.Select(p => p.Label));

        // Uno por línea: los nombres llevan espacios y puntos, y seguidos no se sabe dónde acaba cada uno.
        IEnumerable<string> lines = names.Length > Shown + 1 ? [.. names.Take(Shown), $"y {names.Length - Shown} más"] : names;
        return $"Se cerrarán {processes.Count} procesos:\n{string.Join("\n", lines.Select(l => $"    {l}"))}\n\n"
            + Join(WillFree(processes), Unsaved);
    }

    /// <summary>Qué pasó con un programa.</summary>
    public static string Describe(CloseReport report)
    {
        string problem = Explain(report.Problem);
        if (report.Closed > 0 && problem.Length > 0) problem = $"Alguno sigue abierto. {problem}";
        return Join(Closed(report.Closed), Freed(report.FreedPorts), problem);
    }

    /// <summary>Qué pasó con varios.</summary>
    public static string Describe(BatchReport report)
    {
        string problem = report.Survivors.Count > 0
            ? $"Sigue abierto {List([.. report.Survivors.Select(p => p.Label)])}. {Explain(report.Problem)}"
            : "";
        return Join(Closed(report.Closed), Freed(report.FreedPorts), problem);
    }

    /// <summary>El aviso del Auto-Kill, que se lee fuera de la app y tiene que decir quién fue.</summary>
    public static string AutoKill(BatchReport report, string limit) =>
        Join($"Se cerró {List(report.Names)} por pasar de {limit} de memoria.", Freed(report.FreedPorts));

    /// <summary>El aviso de la primera pulsación del atajo.</summary>
    public static string Armed(int count, string hotkey) => count switch
    {
        0 => "No hay ningún proceso de desarrollo que cerrar.",
        1 => $"Pulsa otra vez {hotkey} para cerrar 1 proceso de desarrollo.",
        _ => $"Pulsa otra vez {hotkey} para cerrar {count} procesos de desarrollo.",
    };

    private static string Closed(int count) => count switch
    {
        0 => "",
        1 => "Se cerró 1 proceso.",
        _ => $"Se cerraron {count} procesos.",
    };

    private static string Freed(IReadOnlyList<int> ports) => ports.Count switch
    {
        0 => "",
        1 => $"Queda libre el puerto {ports[0]}.",
        _ => $"Quedan libres los puertos {string.Join(", ", ports)}.",
    };

    private static string WillFree(IReadOnlyList<ProcessSnapshot> processes)
    {
        IReadOnlyList<int> ports = [.. processes.SelectMany(p => p.Ports).Distinct().Order()];
        return ports.Count switch
        {
            0 => "",
            1 => $"Quedará libre el puerto {ports[0]}.",
            _ => $"Quedarán libres los puertos {string.Join(", ", ports)}.",
        };
    }

    private static string Explain(CloseResult? problem) => problem switch
    {
        null => "",
        CloseResult.AlreadyGone => "Ya se había cerrado.",
        CloseResult.AccessDenied => "Windows no deja cerrarlo sin permisos de administrador.",
        CloseResult.Critical => "Es un proceso crítico: Windows depende de él.",
        CloseResult.Protected => "Está protegido. Quítale la protección para cerrarlo.",
        _ => "Windows recibió la orden, pero el proceso sigue abierto.",
    };

    /// <summary>Los primeros por su nombre y el resto contado: <c>a, b, c y 4 más</c>. Los repetidos se juntan.</summary>
    private static string List(IReadOnlyList<string> names)
    {
        const int Shown = 5;
        string[] unique = Unique(names);
        if (unique.Length == 1) return unique[0];

        int shown = unique.Length > Shown + 1 ? Shown : unique.Length - 1;
        string last = unique.Length - shown == 1 ? unique[^1] : $"{unique.Length - shown} más";
        return $"{string.Join(", ", unique.Take(shown))} y {last}";
    }

    private static string[] Unique(IEnumerable<string> names) =>
        [.. names.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key} (×{g.Count()})" : g.Key)];

    private static string Join(params string[] sentences) => string.Join(" ", sentences.Where(s => s.Length > 0));
}
