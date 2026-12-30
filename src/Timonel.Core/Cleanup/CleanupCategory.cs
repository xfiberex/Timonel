using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Cleanup;

/// <summary>Las carpetas propias de un usuario y la de Windows: con ellas se juzga si una ruta vale como temporal.</summary>
/// <param name="Profile">El perfil.</param>
/// <param name="Local">La de datos locales de los programas.</param>
/// <param name="Roaming">La de datos de los programas que viajan con la cuenta.</param>
/// <param name="Windows">La de Windows.</param>
/// <param name="Personal">Las de sus cosas: documentos, escritorio, descargas, imágenes, música y vídeos.</param>
public sealed record KnownFolders(string Profile, string Local, string Roaming, string Windows, IReadOnlyList<string> Personal)
{
    public static KnownFolders OfThisUser
    {
        get
        {
            string profile = Of(Environment.SpecialFolder.UserProfile);
            return new(
                profile,
                Of(Environment.SpecialFolder.LocalApplicationData),
                Of(Environment.SpecialFolder.ApplicationData),
                Of(Environment.SpecialFolder.Windows),
                [
                    Of(Environment.SpecialFolder.MyDocuments),
                    Of(Environment.SpecialFolder.DesktopDirectory),
                    // Descargas no está entre las de SpecialFolder.
                    Path.Combine(profile, "Downloads"),
                    Of(Environment.SpecialFolder.MyPictures),
                    Of(Environment.SpecialFolder.MyMusic),
                    Of(Environment.SpecialFolder.MyVideos),
                ]);

            static string Of(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);
        }
    }
}

/// <summary>Las carpetas de este usuario en las que se busca qué limpiar.</summary>
/// <param name="Temp">La de archivos temporales, o vacía si no hay ninguna que valga.</param>
/// <param name="Local">La de datos locales de los programas, o vacía si no se sabe cuál es.</param>
public sealed record CleanupFolders(string Temp, string Local)
{
    public static CleanupFolders OfThisUser { get; } = Choose(Path.GetTempPath(), KnownFolders.OfThisUser);

    /// <summary>
    /// La temporal que dice Windows sale de las variables de entorno, y puede ser el perfil o una carpeta con cosas propias:
    /// si no vale, se usa la de siempre.
    /// </summary>
    public static CleanupFolders Choose(string temp, KnownFolders known)
    {
        string local = Path.IsPathFullyQualified(known.Local) ? known.Local : "";
        if (IsTemporary(temp, known)) return new(Path.TrimEndingDirectorySeparator(Path.GetFullPath(temp)), local);

        return new(local.Length > 0 ? Path.Combine(local, "Temp") : "", local);
    }

    /// <summary>Si se puede vaciar como carpeta temporal. Sin saber cuál es el perfil no se puede juzgar, y no vale.</summary>
    public static bool IsTemporary(string path, KnownFolders known)
    {
        if (known.Profile.Length == 0 || !Path.IsPathFullyQualified(path)) return false;

        string full = Path.GetFullPath(path);

        // Con \\?\ o \\.\ delante, la misma carpeta no se parecería a ninguna de las conocidas.
        if (full.StartsWith(@"\\?\", StringComparison.Ordinal) || full.StartsWith(@"\\.\", StringComparison.Ordinal)) return false;

        // La raíz de una unidad o de un recurso compartido.
        if (Contains(full, Path.GetPathRoot(full)!)) return false;

        // Entre los perfiles, solo la de siempre: al lado puede haber un proyecto, unas claves o las cosas de otra persona.
        string profile = Path.GetFullPath(known.Profile), users = Path.GetDirectoryName(profile) ?? profile;
        if (users == Path.GetPathRoot(profile)) users = profile;
        if (Contains(users, full)) return known.Local.Length > 0 && Contains(Path.Combine(known.Local, "Temp"), full);

        if (new[] { known.Profile, known.Local, known.Roaming, known.Windows }.Any(f => f.Length > 0 && Contains(full, Path.GetFullPath(f)))) return false;

        return !known.Personal.Any(f => f.Length > 0 && (Contains(full, Path.GetFullPath(f)) || Contains(Path.GetFullPath(f), full)));
    }

    /// <summary>Si <paramref name="inner"/> es <paramref name="outer"/> o está dentro. Por tramos: «Ana» no contiene a «Anabel».</summary>
    private static bool Contains(string outer, string inner)
    {
        return Closed(inner).StartsWith(Closed(outer), StringComparison.OrdinalIgnoreCase);

        static string Closed(string path) => Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;
    }
}

/// <summary>Una clase de archivos que se pueden borrar sin perder nada propio.</summary>
/// <param name="Name">Nombre para leer.</param>
/// <param name="Description">Qué son y qué pasa al borrarlos.</param>
/// <param name="Folders">Las carpetas que se vacían.</param>
public sealed record CleanupCategory(string Name, string Description, IReadOnlyList<string> Folders)
{
    private static string Redownload => T(
        "Copias de paquetes ya descargados. Se vuelven a descargar cuando hacen falta.",
        "Copies of packages you already downloaded. They are downloaded again when needed.");

    private static string Browser => T(
        "Copias de páginas ya visitadas. No borra contraseñas, historial ni sesiones, pero las primeras visitas irán más lentas.",
        "Copies of pages you already visited. It doesn’t delete passwords, history, or sessions, but your first visits will be slower.");

    /// <summary>Lo que tienen que llevar sin cambiar, o cero si no importa.</summary>
    public TimeSpan MinimumAge { get; init; }

    /// <summary>Si viene marcada: solo lo que nadie va a echar de menos.</summary>
    public bool IsSuggested { get; init; }

    /// <summary>El ejecutable que no puede estar abierto, o vacío si da igual.</summary>
    public string Blocker { get; init; } = "";

    /// <summary>La carpeta que se enseña antes de borrar, o vacía si decirla no ayuda.</summary>
    public string ShownFolder { get; init; } = "";

    /// <summary>Todas las clases, de la más inofensiva a la que más se nota.</summary>
    public static IReadOnlyList<CleanupCategory> All(CleanupFolders folders)
    {
        CleanupCategory[] temporary = folders.Temp.Length == 0
            ? []
            :
            [
                new(
                    T("Archivos temporales", "Temporary files"),
                    T(
                        $"Los que llevan una semana sin cambiar. Los dejan los instaladores y los programas que se cierran mal. Carpeta: {folders.Temp}",
                        $"The ones that haven’t changed in a week. Installers and programs that crash leave them behind. Folder: {folders.Temp}"),
                    [folders.Temp])
                {
                    MinimumAge = TimeSpan.FromDays(7),
                    IsSuggested = true,
                    ShownFolder = folders.Temp,
                },
            ];

        // Sin esa carpeta, lo que cuelga de ella serían rutas relativas a donde se haya abierto la app.
        string local = folders.Local;
        if (local.Length == 0) return temporary;

        return
        [
            .. temporary,
            new(
                T("Informes de error", "Error reports"),
                T(
                    "Copias que Windows guarda cuando un programa falla. Solo sirven para investigar el fallo.",
                    "Copies Windows keeps when a program crashes. They are only useful for investigating the crash."),
                [Path.Combine(local, "CrashDumps"), Path.Combine(local, @"Microsoft\Windows\WER\ReportArchive"), Path.Combine(local, @"Microsoft\Windows\WER\ReportQueue")])
            {
                IsSuggested = true,
            },
            new(
                T("Caché gráfica", "Graphics cache"),
                T(
                    "La rehacen los juegos y los programas. La primera vez pueden tardar más en abrirse.",
                    "Games and programs rebuild it. They may take longer to open the first time."),
                [.. new[] { "D3DSCache", @"AMD\DxCache", @"AMD\DxcCache", @"AMD\VkCache", @"NVIDIA\DXCache", @"NVIDIA\GLCache" }.Select(f => Path.Combine(local, f))]),
            Chromium(CacheOf("Microsoft Edge"), Path.Combine(local, @"Microsoft\Edge\User Data"), "msedge.exe"),
            Chromium(CacheOf("Google Chrome"), Path.Combine(local, @"Google\Chrome\User Data"), "chrome.exe"),
            Chromium(CacheOf("Brave"), Path.Combine(local, @"BraveSoftware\Brave-Browser\User Data"), "brave.exe"),
            new(CacheOf("npm"), Redownload, [Path.Combine(local, "npm-cache")]),
            new(CacheOf("pnpm"), Redownload, [Path.Combine(local, "pnpm-cache")]),
            new(CacheOf("Yarn"), Redownload, [Path.Combine(local, @"Yarn\Cache")]),
            new(CacheOf("NuGet"), Redownload, [Path.Combine(local, @"NuGet\v3-cache")]),
            new(CacheOf("pip"), Redownload, [Path.Combine(local, @"pip\Cache")]),
        ];
    }

    private static string CacheOf(string program) => T($"Caché de {program}", $"{program} cache");

    /// <summary>Solo las cachés de cada perfil: al lado, en la misma carpeta, están las contraseñas y los marcadores.</summary>
    private static CleanupCategory Chromium(string name, string data, string executable)
    {
        string[] profiles = [];
        try
        {
            if (Directory.Exists(data)) profiles = [.. Directory.GetDirectories(data).Where(d => Path.GetFileName(d) is "Default" || Path.GetFileName(d).StartsWith("Profile ", StringComparison.Ordinal))];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sin permiso para leerla, tampoco hay nada que limpiar.
        }

        return new CleanupCategory(
            name, Browser, [.. profiles.SelectMany(p => new[] { @"Cache\Cache_Data", "Code Cache", "GPUCache" }.Select(c => Path.Combine(p, c)))])
        { Blocker = executable };
    }
}
