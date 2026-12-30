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
/// <param name="filesIn">Todos los archivos de una carpeta, de uno en uno. Solo lo cambian las pruebas, para contar cuántos se leen.</param>
public sealed class Cleaner(DateTimeOffset now, IReadOnlyCollection<string> running, Func<DirectoryInfo, IEnumerable<FileInfo>>? filesIn = null)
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

    private readonly Func<DirectoryInfo, IEnumerable<FileInfo>> _filesIn = filesIn ?? (folder => folder.EnumerateFiles("*", _inside));

    /// <summary>Cuánto se podría borrar.</summary>
    /// <exception cref="OperationCanceledException">Se pidió parar.</exception>
    public CleanupAmount Measure(CleanupCategory category, CancellationToken cancellation = default)
    {
        CleanupAmount total = default;
        foreach (FileSystemInfo unit in Units(category))
        {
            total += Survey(unit, category.MinimumAge, cancellation) ?? default;
            cancellation.ThrowIfCancellationRequested();
        }

        return total;
    }

    /// <summary>Lo borra y dice cuánto. Si se pide parar, dice lo que borró hasta entonces.</summary>
    public CleanupAmount Clean(CleanupCategory category, CancellationToken cancellation = default)
    {
        bool isPicky = category.MinimumAge > TimeSpan.Zero;
        CleanupAmount total = default;
        foreach (FileSystemInfo unit in Units(category))
        {
            if (cancellation.IsCancellationRequested) break;

            // Antes de borrar el primero hay que haberlos visto todos.
            if (isPicky && Survey(unit, category.MinimumAge, cancellation) is null) continue;

            foreach (FileInfo file in FilesOf(unit))
            {
                // Lo que se quita entero o no se toca, una vez empezado se acaba. Una caché se puede dejar a medias.
                if (!isPicky && cancellation.IsCancellationRequested) return total;

                ulong size = SizeOf(file);
                total += Delete(file) ? new CleanupAmount(size, 1) : new CleanupAmount(0, 0, 1);
            }

            if (unit is DirectoryInfo folder) DeleteEmpty(folder);
        }

        return total;
    }

    /// <summary>Lo que cuelga directamente de cada carpeta.</summary>
    private static IEnumerable<FileSystemInfo> Units(CleanupCategory category) => category.Folders.SelectMany(path => Read(() =>
    {
        var folder = new DirectoryInfo(path);
        return !folder.Exists || folder.Attributes.HasFlag(FileAttributes.ReparsePoint) ? [] : folder.EnumerateFileSystemInfos("*", _here);
    }));

    /// <summary>
    /// Lo que ocupa una cosa, o <c>null</c> si no se puede quitar o se pidió parar. Cada cosa se quita entera o no se toca: una
    /// carpeta con un solo archivo reciente la está usando alguien, y al dar con él no hace falta seguir mirando.
    /// </summary>
    private CleanupAmount? Survey(FileSystemInfo unit, TimeSpan age, CancellationToken cancellation)
    {
        DateTime limit = (now - age).UtcDateTime;
        if (age > TimeSpan.Zero && (IsInUse(unit) || !IsOld(unit))) return null;

        CleanupAmount total = default;
        foreach (FileInfo file in FilesOf(unit))
        {
            if (cancellation.IsCancellationRequested || (age > TimeSpan.Zero && !IsOld(file))) return null;
            total += new CleanupAmount(SizeOf(file), 1);
        }

        return total;

        // Lo que sale de un .zip conserva su fecha antigua: hay que mirar también cuándo se creó aquí.
        bool IsOld(FileSystemInfo item) => item.LastWriteTimeUtc < limit && item.CreationTimeUtc < limit;
    }

    private bool IsInUse(FileSystemInfo unit) => unit is DirectoryInfo
        && (unit.Name.Equals(DotNetFolder, StringComparison.OrdinalIgnoreCase) || running.Any(r => r.StartsWith(unit.FullName + '\\', StringComparison.OrdinalIgnoreCase)));

    private IEnumerable<FileInfo> FilesOf(FileSystemInfo unit) => unit is FileInfo file ? [file] : Read(() => _filesIn((DirectoryInfo)unit));

    /// <summary>De uno en uno, sin guardar la lista. Si algo cambia mientras se lee, o no se puede entrar, vale lo que se llevara.</summary>
    private static IEnumerable<T> Read<T>(Func<IEnumerable<T>> open)
    {
        IEnumerator<T>? items = null;
        try
        {
            while (true)
            {
                try
                {
                    items ??= open().GetEnumerator();
                    if (!items.MoveNext()) yield break;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    yield break;
                }

                yield return items.Current;
            }
        }
        finally
        {
            items?.Dispose();
        }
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
