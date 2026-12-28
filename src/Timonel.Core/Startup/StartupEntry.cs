namespace Timonel.Core.Startup;

/// <summary>De dónde sale algo que se abre con Windows.</summary>
public enum StartupSource
{
    /// <summary>El registro de este usuario.</summary>
    UserRun,

    /// <summary>El registro de todos los usuarios.</summary>
    MachineRun,

    /// <summary>El registro de todos los usuarios, donde escriben los programas de 32 bits.</summary>
    MachineRun32,

    /// <summary>La carpeta Inicio de este usuario.</summary>
    UserFolder,

    /// <summary>La carpeta Inicio de todos los usuarios.</summary>
    MachineFolder,

    /// <summary>Una aplicación de Microsoft Store.</summary>
    StoreApp,

    /// <summary>Una tarea programada que se ejecuta al iniciar sesión.</summary>
    Task,
}

/// <summary>Algo que se abre al iniciar sesión, o que se abriría si no estuviera desactivado.</summary>
/// <param name="Source">De dónde sale.</param>
/// <param name="Key">Lo que lo identifica en ese sitio.</param>
/// <param name="Name">Nombre para leer.</param>
/// <param name="Publisher">Quién lo hace; vacío si no lo dice.</param>
/// <param name="Path">El ejecutable, o vacío si no se sabe.</param>
/// <param name="IsEnabled">Si se abre.</param>
public sealed record StartupEntry(StartupSource Source, string Key, string Name, string Publisher, string Path, bool IsEnabled)
{
    /// <summary>La carpeta del programa, si todo lo que corre desde ella es suyo; si no, vacío y solo cuenta el ejecutable.</summary>
    public string Folder { get; init; } = "";

    /// <summary>Si el ejecutable ya no está: Windows intenta abrirlo y no puede.</summary>
    public bool IsMissing { get; init; }

    /// <summary>Si lo decide una directiva y no se puede cambiar desde aquí.</summary>
    public bool IsLocked { get; init; }

    /// <summary>El nombre de la tarea, si es una; si no, vacío.</summary>
    public string TaskName { get; init; } = "";

    /// <summary>Si la tarea se ejecuta también en otros momentos, y al desactivarla deja de hacerlo en todos.</summary>
    public bool RunsAtOtherTimes { get; init; }

    /// <summary>Si el ejecutable es una herramienta de Windows, como PowerShell: lo que ocupen las que haya abiertas no es de este.</summary>
    public bool IsSharedTool { get; init; }

    /// <summary>
    /// Si es de todos los usuarios, y por eso hace falta permiso. Con una tarea no se sabe hasta que Windows dice que no.
    /// </summary>
    public bool NeedsAdministrator => StartupCommand.IsForEveryone(Source);

    /// <summary>Si un ejecutable en marcha es de este programa.</summary>
    public bool Owns(string? path) => path is not null && !IsSharedTool && (Folder.Length > 0
        ? path.StartsWith(Folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase)
        : Path.Length > 0 && path.Equals(Path, StringComparison.OrdinalIgnoreCase));
}

/// <summary>En qué quedó un cambio. Los valores son el código de salida del proceso elevado.</summary>
public enum StartupExit
{
    Done = 0,

    /// <summary>Los argumentos no se entienden.</summary>
    BadRequest = 10,

    /// <summary>Ya no está en la lista.</summary>
    NotFound = 11,

    /// <summary>Windows se negó.</summary>
    Refused = 12,

    /// <summary>El usuario no dio permiso. No lo devuelve el proceso elevado, porque no llegó a existir.</summary>
    Cancelled = -1,
}

/// <summary>Lee y cambia lo que se abre con Windows.</summary>
public interface IStartupList
{
    /// <summary>Todo, activado o no.</summary>
    IReadOnlyList<StartupEntry> Read();

    /// <summary>
    /// Activa o desactiva uno. No borra nada: usa la misma marca que el Administrador de tareas o, si es una tarea, la del
    /// Programador. Bloquea mientras el usuario contesta a Windows.
    /// </summary>
    StartupExit Set(StartupEntry entry, bool isEnabled);
}

/// <summary>
/// Un encargo para el proceso elevado, y su traducción a la línea de comandos. Solo sirve para activar o desactivar algo que
/// ya esté en la lista de todos los usuarios, o una tarea que se ejecute al iniciar sesión y no sea de Windows.
/// </summary>
public sealed record StartupCommand
{
    /// <summary>El primer argumento, con el que la app sabe que se ha abierto para esto y no para enseñar su ventana.</summary>
    public const string Switch = "--startup";

    private const string Enable = "enable", Disable = "disable";

    private StartupCommand(StartupSource source, string key, bool isEnabled) => (Source, Key, IsEnabled) = (source, key, isEnabled);

    public StartupSource Source { get; }

    public string Key { get; }

    public bool IsEnabled { get; }

    /// <summary>Si es de un sitio común a todos los usuarios.</summary>
    public static bool IsForEveryone(StartupSource source) =>
        source is StartupSource.MachineRun or StartupSource.MachineRun32 or StartupSource.MachineFolder;

    /// <summary>Crea un encargo, o <c>null</c> si no hace falta permiso o el nombre no vale.</summary>
    public static StartupCommand? Create(StartupSource source, string key, bool isEnabled) =>
        (source == StartupSource.Task ? key.StartsWith('\\') && !LogonTask.IsOfWindows(key) : IsForEveryone(source))
            && key.Length is > 0 and <= 255 && !key.Any(c => c == '"' || char.IsControl(c)) ? new StartupCommand(source, key, isEnabled) : null;

    /// <summary>Los argumentos con los que se lanza el proceso elevado.</summary>
    public IReadOnlyList<string> ToArguments() => [Switch, IsEnabled ? Enable : Disable, $"{Source}", Key];

    /// <summary>Lee los argumentos en el proceso elevado. <c>null</c> si no valen.</summary>
    public static StartupCommand? Parse(IReadOnlyList<string> arguments)
    {
        if (arguments.Count != 4 || arguments[0] != Switch || arguments[1] is not (Enable or Disable)) return null;

        // Por su nombre exacto: Enum.TryParse admite también números.
        return Enum.GetNames<StartupSource>().Contains(arguments[2])
            ? Create(Enum.Parse<StartupSource>(arguments[2]), arguments[3], arguments[1] == Enable)
            : null;
    }
}
