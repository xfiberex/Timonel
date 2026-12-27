namespace Timonel.Core.Services;

/// <summary>Lo que se le puede pedir a un servicio.</summary>
public enum ServiceVerb
{
    Start,
    Stop,
    Restart,
    SetStartMode,
}

/// <summary>En qué quedó el encargo. Los valores son el código de salida del proceso elevado.</summary>
public enum ServiceExit
{
    /// <summary>Windows lo aceptó. Que el servicio haya llegado a donde se quería hay que comprobarlo aparte.</summary>
    Accepted = 0,

    /// <summary>Los argumentos no se entienden.</summary>
    BadRequest = 10,

    /// <summary>Es de los que no se tocan.</summary>
    NotAllowed = 11,

    /// <summary>Windows se negó.</summary>
    Refused = 12,

    /// <summary>No se detiene porque otros en marcha dependen de él.</summary>
    HasDependents = 13,

    /// <summary>No arranca porque está deshabilitado.</summary>
    Disabled = 14,

    /// <summary>El usuario no dio permiso. No lo devuelve el proceso elevado, porque no llegó a existir.</summary>
    Cancelled = -1,
}

/// <summary>
/// Un encargo para el proceso elevado, y su traducción a la línea de comandos. Los dos lados usan esta clase, y el elevado
/// vuelve a comprobarlo todo: lo que le llega viene de fuera.
/// </summary>
public sealed record ServiceCommand
{
    /// <summary>El primer argumento, con el que la app sabe que se ha abierto para esto y no para enseñar su ventana.</summary>
    public const string Switch = "--service";

    private ServiceCommand(ServiceVerb verb, string name, StartMode mode) => (Verb, Name, Mode) = (verb, name, mode);

    public ServiceVerb Verb { get; }

    public string Name { get; }

    /// <summary>El arranque que se pide; solo cuenta con <see cref="ServiceVerb.SetStartMode"/>.</summary>
    public StartMode Mode { get; }

    /// <summary>Crea un encargo, o <c>null</c> si es sobre un servicio que no se toca o el arranque no es válido.</summary>
    public static ServiceCommand? Create(ServiceVerb verb, string name, StartMode mode = StartMode.Unknown) =>
        ServiceRules.IsEssential(name) || !IsPlain(name)
            || (verb == ServiceVerb.SetStartMode && (mode == StartMode.Unknown || ServiceRules.IsPerSession(name)))
            ? null
            : new ServiceCommand(verb, name, mode);

    /// <summary>Los argumentos con los que se lanza el proceso elevado.</summary>
    public IReadOnlyList<string> ToArguments() =>
        Verb == ServiceVerb.SetStartMode ? [Switch, $"{Verb}", Name, $"{Mode}"] : [Switch, $"{Verb}", Name];

    /// <summary>Lee los argumentos en el proceso elevado.</summary>
    /// <returns>El encargo, o el motivo por el que se rechaza.</returns>
    public static (ServiceCommand? Command, ServiceExit Problem) Parse(IReadOnlyList<string> arguments)
    {
        if (arguments.Count < 3 || arguments[0] != Switch || !TryName(arguments[1], out ServiceVerb verb)) return (null, ServiceExit.BadRequest);

        StartMode mode = StartMode.Unknown;
        if (verb == ServiceVerb.SetStartMode
            ? arguments.Count != 4 || !TryName(arguments[3], out mode) || mode == StartMode.Unknown
            : arguments.Count != 3)
        {
            return (null, ServiceExit.BadRequest);
        }

        return Create(verb, arguments[2], mode) is { } command ? (command, ServiceExit.Accepted) : (null, ServiceExit.NotAllowed);
    }

    /// <summary>Solo por su nombre exacto: <c>Enum.TryParse</c> admite también números y listas.</summary>
    private static bool TryName<T>(string text, out T value) where T : struct, Enum
    {
        value = default;
        return Enum.GetNames<T>().Contains(text) && Enum.TryParse(text, out value);
    }

    /// <summary>Ningún servicio lleva estos caracteres, y en una línea de comandos cambiarían dónde acaba el argumento.</summary>
    private static bool IsPlain(string name) => name.Length is > 0 and <= 255 && !name.Any(c => c is '"' or '\\' or '/' || char.IsControl(c));
}
