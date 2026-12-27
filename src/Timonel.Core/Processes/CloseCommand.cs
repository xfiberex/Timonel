using System.Globalization;

namespace Timonel.Core.Processes;

/// <summary>En qué quedó un cierre con permiso. Los valores son el código de salida del proceso elevado.</summary>
public enum CloseExit
{
    /// <summary>No queda ninguno.</summary>
    Done = 0,

    /// <summary>Los argumentos no se entienden.</summary>
    BadRequest = 10,

    /// <summary>Alguno sostiene Windows o lo protege, y no se ha tocado.</summary>
    Critical = 11,

    /// <summary>Windows no deja cerrar alguno ni siendo administrador.</summary>
    Refused = 12,

    /// <summary>Alguno recibió la orden y sigue vivo.</summary>
    Failed = 13,

    /// <summary>El usuario no dio permiso. No lo devuelve el proceso elevado, porque no llegó a existir.</summary>
    Cancelled = -1,
}

/// <summary>Cierra con permiso de administrador lo que Windows no deja cerrar sin él.</summary>
public interface IElevatedCloser
{
    /// <summary>Pide permiso una vez para todos, y dice cómo acabó cada uno, en el mismo orden. Bloquea mientras el usuario contesta.</summary>
    IReadOnlyList<CloseResult> Close(IReadOnlyList<ProcessSnapshot> processes);
}

/// <summary>
/// Un encargo para el proceso elevado, y su traducción a la línea de comandos. Cada proceso va con su hora de arranque: entre
/// la pregunta de Windows y la respuesta, su número puede haber pasado a otro.
/// </summary>
public sealed record CloseCommand
{
    /// <summary>El primer argumento, con el que la app sabe que se ha abierto para esto y no para enseñar su ventana.</summary>
    public const string Switch = "--close";

    /// <summary>Más que los de cualquier programa corriente, y caben de sobra en una línea de comandos.</summary>
    public const int MaxProcesses = 64;

    private CloseCommand(IReadOnlyList<(int Id, long StartTime)> targets) => Targets = targets;

    public IReadOnlyList<(int Id, long StartTime)> Targets { get; }

    /// <summary>Crea un encargo, o <c>null</c> si no hay ninguno, hay demasiados, se repiten o no son de verdad.</summary>
    public static CloseCommand? Create(IReadOnlyList<(int Id, long StartTime)> targets) =>
        targets.Count is > 0 and <= MaxProcesses && targets.All(t => t is { Id: > 0, StartTime: > 0 }) && targets.Distinct().Count() == targets.Count
            ? new CloseCommand(targets)
            : null;

    /// <summary>Los argumentos con los que se lanza el proceso elevado.</summary>
    public IReadOnlyList<string> ToArguments() =>
        [Switch, .. Targets.Select(t => string.Create(CultureInfo.InvariantCulture, $"{t.Id}:{t.StartTime}"))];

    /// <summary>Lee los argumentos en el proceso elevado. <c>null</c> si no valen.</summary>
    public static CloseCommand? Parse(IReadOnlyList<string> arguments)
    {
        if (arguments.Count is < 2 or > MaxProcesses + 1 || arguments[0] != Switch) return null;

        var targets = new List<(int, long)>();
        foreach (string argument in arguments.Skip(1))
        {
            if (argument.Split(':') is not [var id, var start]
                || !int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
                || !long.TryParse(start, NumberStyles.None, CultureInfo.InvariantCulture, out long time))
            {
                return null;
            }

            targets.Add((number, time));
        }

        return Create(targets);
    }
}
