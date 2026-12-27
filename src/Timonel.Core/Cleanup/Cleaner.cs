namespace Timonel.Core.Cleanup;

/// <summary>Cuánto hay, o cuánto se borró.</summary>
/// <param name="Bytes">El tamaño.</param>
/// <param name="Files">Los archivos.</param>
/// <param name="Left">Los que no se pudieron borrar, porque estaban en uso o faltaba permiso.</param>
public readonly record struct CleanupAmount(ulong Bytes, int Files, int Left = 0)
{
    public static CleanupAmount operator +(CleanupAmount a, CleanupAmount b) => new(a.Bytes + b.Bytes, a.Files + b.Files, a.Left + b.Left);
}

/// <summary>Mide y borra archivos que sobran. Lo que borra no va a la papelera.</summary>
/// <remarks>
/// No sigue enlaces: al otro lado de uno puede haber cualquier cosa. Y nunca borra las carpetas de partida, porque los
/// programas dan por hecho que están.
/// </remarks>
/// <param name="now">La hora de ahora, para saber qué es viejo.</param>
/// <param name="running">Las rutas de los ejecutables en marcha.</param>
public sealed class Cleaner(DateTimeOffset now, IReadOnlyCollection<string> running)
{
    /// <summary>Aquí guardan los programas de .NET las piezas con las que están funcionando.</summary>
    private const string DotNetFolder = ".net";

    private static readonly EnumerationOptions _here = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
    private static readonly EnumerationOptions _inside = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        RecurseSubdirectories = true,
    };

    /// <summary>Cuánto se podría borrar.</summary>
    public CleanupAmount Measure(CleanupCategory category)
    {
        CleanupAmount total = default;
        foreach (FileInfo file in Units(category).SelectMany(FilesOf)) total += new CleanupAmount(SizeOf(file), 1);
        return total;
    }

    /// <summary>Lo borra y dice cuánto.</summary>
    public CleanupAmount Clean(CleanupCategory category)
    {
        CleanupAmount total = default;
        foreach (FileSystemInfo unit in Units(category))
        {
            foreach (FileInfo file in FilesOf(unit))
            {
                ulong size = SizeOf(file);
                total += Delete(file) ? new CleanupAmount(size, 1) : new CleanupAmount(0, 0, 1);
            }

            if (unit is DirectoryInfo folder) DeleteEmpty(folder);
        }

        return total;
    }

    /// <summary>
    /// Lo que cuelga directamente de cada carpeta y se puede quitar. Cada cosa se quita entera o no se toca: una carpeta con
    /// un solo archivo reciente la está usando alguien.
    /// </summary>
    private List<FileSystemInfo> Units(CleanupCategory category)
    {
        var units = new List<FileSystemInfo>();
        foreach (string path in category.Folders)
        {
            try
            {
                var folder = new DirectoryInfo(path);
                if (!folder.Exists || folder.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;

                units.AddRange(folder.EnumerateFileSystemInfos("*", _here).Where(u => category.MinimumAge == TimeSpan.Zero || IsAbandoned(u, category.MinimumAge)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Cambió mientras se leía o no se puede entrar.
            }
        }

        return units;
    }

    private bool IsAbandoned(FileSystemInfo unit, TimeSpan age)
    {
        if (unit is DirectoryInfo && (unit.Name.Equals(DotNetFolder, StringComparison.OrdinalIgnoreCase)
            || running.Any(r => r.StartsWith(unit.FullName + '\\', StringComparison.OrdinalIgnoreCase))))
        {
            return false;
        }

        DateTime limit = (now - age).UtcDateTime;
        return IsOld(unit) && FilesOf(unit).All(IsOld);

        // Lo que sale de un .zip conserva su fecha antigua: hay que mirar también cuándo se creó aquí.
        bool IsOld(FileSystemInfo item) => item.LastWriteTimeUtc < limit && item.CreationTimeUtc < limit;
    }

    private static List<FileInfo> FilesOf(FileSystemInfo unit)
    {
        if (unit is FileInfo file) return [file];

        var files = new List<FileInfo>();
        try
        {
            files.AddRange(((DirectoryInfo)unit).EnumerateFiles("*", _inside));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Cambió mientras se leía: vale lo que se llevara.
        }

        return files;
    }

    private static ulong SizeOf(FileInfo file)
    {
        try
        {
            return (ulong)file.Length;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    private static bool Delete(FileInfo file)
    {
        try
        {
            if (file.IsReadOnly) file.IsReadOnly = false;
            file.Delete();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Quita las carpetas que se quedaron vacías, de dentro afuera. Las que tengan algo, Windows no las borra.</summary>
    private static void DeleteEmpty(DirectoryInfo folder)
    {
        try
        {
            foreach (DirectoryInfo child in folder.EnumerateDirectories("*", _here)) DeleteEmpty(child);
            folder.Delete(recursive: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
