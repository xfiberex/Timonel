using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Cleanup;

/// <summary>Las carpetas de este usuario en las que se busca qué limpiar.</summary>
/// <param name="Temp">La de archivos temporales.</param>
/// <param name="Local">La de datos locales de los programas.</param>
public sealed record CleanupFolders(string Temp, string Local)
{
    public static CleanupFolders OfThisUser { get; } = new(
        Path.TrimEndingDirectorySeparator(Path.GetTempPath()), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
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

    /// <summary>Todas las clases, de la más inofensiva a la que más se nota.</summary>
    public static IReadOnlyList<CleanupCategory> All(CleanupFolders folders)
    {
        string local = folders.Local;
        return
        [
            new(
                T("Archivos temporales", "Temporary files"),
                T(
                    "Los que llevan una semana sin cambiar. Los dejan los instaladores y los programas que se cierran mal.",
                    "The ones that haven’t changed in a week. Installers and programs that crash leave them behind."),
                [folders.Temp])
            {
                MinimumAge = TimeSpan.FromDays(7),
                IsSuggested = true,
            },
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
            name, Browser, [.. profiles.SelectMany(p => new[] { @"Cache\Cache_Data", "Code Cache", "GPUCache" }.Select(c => Path.Combine(p, c)))]) { Blocker = executable };
    }
}
