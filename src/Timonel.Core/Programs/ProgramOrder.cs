using System.Text.RegularExpressions;

namespace Timonel.Core.Programs;

/// <summary>Lo que hace un lote con permiso de administrador.</summary>
public enum ProgramVerb
{
    Update,
    Install,
}

/// <summary>
/// Un lote para el proceso elevado, y su traducción a la línea de comandos. La lista va entera ahí, que es lo que el usuario
/// aprueba: después no se le puede añadir nada. Los dos lados usan esta clase, y el elevado vuelve a comprobarlo todo.
/// </summary>
public sealed partial record ProgramOrder
{
    /// <summary>El primer argumento, con el que la app sabe que se ha abierto para esto y no para enseñar su ventana.</summary>
    public const string Switch = "--programs";

    /// <summary>Windows limita el largo de la línea de comandos. Con el identificador más largo posible, caben de sobra.</summary>
    public const int MaxPrograms = 100;

    private const int MaxIdLength = 128;
    private const string SilentWord = "silent", InteractiveWord = "interactive";

    private ProgramOrder(ProgramVerb verb, bool isSilent, string pipe, IReadOnlyList<string> ids) =>
        (Verb, IsSilent, Pipe, Ids) = (verb, isSilent, pipe, ids);

    public ProgramVerb Verb { get; }

    /// <summary>Si los instaladores no enseñan sus ventanas.</summary>
    public bool IsSilent { get; }

    /// <summary>La tubería por la que se da la salida a cada programa y se cuenta cómo va.</summary>
    public string Pipe { get; }

    /// <summary>Los programas, por su identificador en el catálogo de winget.</summary>
    public IReadOnlyList<string> Ids { get; }

    /// <summary>Crea un lote, o <c>null</c> si algo no es válido.</summary>
    public static ProgramOrder? Create(ProgramVerb verb, bool isSilent, string pipe, IReadOnlyList<string> ids) =>
        ids.Count is > 0 and <= MaxPrograms && ids.All(IsCatalogueId) && PipeName().IsMatch(pipe) ? new ProgramOrder(verb, isSilent, pipe, ids) : null;

    /// <summary>
    /// Si es un identificador como los del catálogo de winget: de dos a ocho partes separadas por puntos. No puede empezar por
    /// un guion, porque winget lo tomaría por una opción.
    /// </summary>
    public static bool IsCatalogueId(string id) => id.Length <= MaxIdLength && CatalogueId().IsMatch(id);

    /// <summary>Los argumentos con los que se lanza el proceso elevado.</summary>
    public IReadOnlyList<string> ToArguments() => [Switch, $"{Verb}", IsSilent ? SilentWord : InteractiveWord, Pipe, .. Ids];

    /// <summary>Lee los argumentos en el proceso elevado. <c>null</c> si no valen.</summary>
    public static ProgramOrder? Parse(IReadOnlyList<string> arguments)
    {
        if (arguments.Count < 5 || arguments[0] != Switch || arguments[2] is not (SilentWord or InteractiveWord)) return null;

        // Por su nombre exacto: Enum.TryParse admite también números.
        ProgramVerb? verb = arguments[1] switch
        {
            nameof(ProgramVerb.Update) => ProgramVerb.Update,
            nameof(ProgramVerb.Install) => ProgramVerb.Install,
            _ => null,
        };
        return verb is null ? null : Create(verb.Value, arguments[2] == SilentWord, arguments[3], [.. arguments.Skip(4)]);
    }

    [GeneratedRegex(@"\A(?!-)[^.\s\\/:*?""<>|\p{C}]{1,32}(\.[^.\s\\/:*?""<>|\p{C}]{1,32}){1,7}\z")]
    private static partial Regex CatalogueId();

    [GeneratedRegex(@"\Atimonel-[0-9a-f]{32}\z")]
    private static partial Regex PipeName();
}
