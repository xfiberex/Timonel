using Timonel.Core.Processes;

namespace Timonel.Core.ViewModels;

/// <summary>Los textos de la confirmación y del resultado de un cierre.</summary>
public static class CloseMessages
{
    /// <summary>Qué se va a cerrar, para la pregunta previa.</summary>
    public static string Confirm(ProcessRow row)
    {
        string what = row.Processes.Count > 1
            ? $"Se cerrarán sus {row.Processes.Count} procesos."
            : $"Se cerrará el proceso {row.ImageName} (PID {row.Processes[0].Id}).";
        IReadOnlyList<int> ports = [.. row.Processes.SelectMany(p => p.Ports).Distinct().Order()];
        string freed = ports.Count switch
        {
            0 => "",
            1 => $" Quedará libre el puerto {ports[0]}.",
            _ => $" Quedarán libres los puertos {string.Join(", ", ports)}.",
        };
        return $"{what}{freed} Lo que no hayas guardado se perderá.";
    }

    /// <summary>Qué pasó.</summary>
    public static string Describe(CloseReport report)
    {
        string closed = report.Closed switch
        {
            0 => "",
            1 => "Se cerró 1 proceso.",
            _ => $"Se cerraron {report.Closed} procesos.",
        };
        string ports = report.FreedPorts.Count switch
        {
            0 => "",
            1 => $"Queda libre el puerto {report.FreedPorts[0]}.",
            _ => $"Quedan libres los puertos {string.Join(", ", report.FreedPorts)}.",
        };
        string problem = report.Problem switch
        {
            null => "",
            CloseResult.AlreadyGone => "Ya se había cerrado.",
            CloseResult.AccessDenied => "Windows no deja cerrarlo sin permisos de administrador.",
            CloseResult.Critical => "Es un proceso crítico: Windows depende de él.",
            CloseResult.Protected => "Está protegido. Quítale la protección para cerrarlo.",
            _ => "Windows recibió la orden, pero el proceso sigue abierto.",
        };
        if (report.Closed > 0 && problem.Length > 0) problem = $"Alguno sigue abierto. {problem}";

        return string.Join(" ", new[] { closed, ports, problem }.Where(t => t.Length > 0));
    }
}
