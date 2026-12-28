using System.Text.Json.Serialization;
using Timonel.Core.Text;

namespace Timonel.Core.Storage;

/// <summary>Las combinaciones que puede tener el atajo global.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HotkeyChoice>))]
public enum HotkeyChoice
{
    CtrlAltK,
    CtrlAltShiftK,
    CtrlAltF12,
}

/// <summary>
/// Los ajustes del usuario, en <c>settings.json</c>. Lo que cierra procesos sin preguntar viene apagado, y sus límites
/// tienen un mínimo que se aplica también a un archivo editado a mano.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Con menos, el Auto-Kill se llevaría el entorno entero en la primera lectura.</summary>
    public const int MinimumAutoKillMegabytes = 256;

    public const int MinimumZombieMinutes = 1;

    /// <summary>En qué idioma habla. Se aplica al volver a abrir la app.</summary>
    public LanguageChoice Language { get; set; }

    /// <summary>Si la X esconde la ventana y Timonel sigue en la bandeja del sistema.</summary>
    public bool KeepInTray { get; set; }

    /// <summary>Si pregunta a GitHub, al abrirse y una vez al día, si hay una versión nueva de Timonel.</summary>
    public bool CheckForNewVersion { get; set; } = true;

    /// <summary>La versión de Timonel cuyo aviso cerró el usuario, para no repetirlo.</summary>
    public string DismissedVersion { get; set; } = "";

    /// <summary>Lo que Timonel no deja cerrar: ejecutables, scripts o proyectos.</summary>
    public List<string> ProtectedPrograms { get; set; } = [];

    /// <summary>Ejecutables que el usuario considera de desarrollo, además de los de fábrica.</summary>
    public List<string> DevPrograms { get; set; } = [];

    public bool AutoKill { get; set; }

    public int AutoKillMegabytes
    {
        get;
        set => field = Math.Max(MinimumAutoKillMegabytes, value);
    } = 2048;

    public bool ZombieFinder { get; set; }

    public int ZombieMinutes
    {
        get;
        set => field = Math.Max(MinimumZombieMinutes, value);
    } = 10;

    public bool Hotkey { get; set; }

    public HotkeyChoice HotkeyChoice { get; set; }

    /// <summary>Si los instaladores no enseñan sus ventanas.</summary>
    public bool SilentUpdates { get; set; } = true;

    /// <summary>Programas que nunca salen en Actualizaciones, por su identificador en winget.</summary>
    public List<string> ExcludedUpdates { get; set; } = [];

    /// <summary>Versiones que se omiten: el identificador y la versión. Cuando sale otra, el programa vuelve a la lista.</summary>
    public Dictionary<string, string> SkippedUpdates { get; set; } = [];

    /// <summary>Programas que winget no sabe actualizar, porque se instalaron de otra forma. No entran en «Actualizar todo».</summary>
    public List<string> OtherInstallerUpdates { get; set; } = [];

    /// <summary>Si los lotes de winget piden permiso de administrador una sola vez. Apagado, lo pide cada instalador que lo necesite.</summary>
    public bool SinglePermission { get; set; }

    /// <summary>Si se consulta winget una vez al día para avisar de lo nuevo.</summary>
    public bool NotifyUpdates { get; set; }

    /// <summary>Cuándo se consultó winget por última vez, lo pidiera quien lo pidiera.</summary>
    public DateTimeOffset? LastUpdateCheck { get; set; }

    /// <summary>Las actualizaciones que el usuario ya ha visto: el identificador y la versión. De esas no se avisa.</summary>
    public Dictionary<string, string> KnownUpdates { get; set; } = [];

    /// <summary>Cuánto tiene que llevar parado un proceso para señalarlo, o <c>null</c> con la función apagada.</summary>
    [JsonIgnore]
    public TimeSpan? ZombieThreshold => ZombieFinder ? TimeSpan.FromMinutes(ZombieMinutes) : null;
}
