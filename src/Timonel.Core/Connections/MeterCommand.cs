using System.Text.RegularExpressions;

namespace Timonel.Core.Connections;

/// <summary>
/// El encargo de medir la red, y su traducción a la línea de comandos. Lo único que dice es por qué tubería contarlo: no hay nada
/// que elegir ni que ampliar.
/// </summary>
public static partial class MeterCommand
{
    /// <summary>El primer argumento, con el que la app sabe que se ha abierto para esto y no para enseñar su ventana.</summary>
    public const string Switch = "--measure";

    /// <summary>Un nombre de tubería que nadie puede adivinar.</summary>
    public static string NewPipe() => $"timonel-{Guid.NewGuid():N}";

    public static IReadOnlyList<string> ToArguments(string pipe) => [Switch, pipe];

    /// <summary>La tubería, o <c>null</c> si los argumentos no valen.</summary>
    public static string? Parse(IReadOnlyList<string> arguments) =>
        arguments.Count == 2 && arguments[0] == Switch && PipeName().IsMatch(arguments[1]) ? arguments[1] : null;

    [GeneratedRegex(@"\Atimonel-[0-9a-f]{32}\z")]
    private static partial Regex PipeName();
}
