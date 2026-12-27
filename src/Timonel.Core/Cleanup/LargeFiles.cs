using System.Collections.Concurrent;
using System.IO.Enumeration;

namespace Timonel.Core.Cleanup;

/// <summary>Un archivo grande.</summary>
/// <param name="Path">Dónde está.</param>
/// <param name="Bytes">Lo que ocupa.</param>
/// <param name="Changed">Cuándo cambió por última vez.</param>
/// <param name="IsFromProgram">Si es de Windows, de un programa o la pieza de un proyecto, y borrarlo podría estropearlo.</param>
public sealed record LargeFile(string Path, ulong Bytes, DateTimeOffset Changed, bool IsFromProgram);

/// <summary>Busca los archivos más grandes de una carpeta.</summary>
/// <param name="userFolder">La carpeta del usuario.</param>
/// <param name="systemFolders">Las de Windows y los programas.</param>
public sealed class LargeFileFinder(string userFolder, IReadOnlyList<string> systemFolders)
{
    /// <summary>Desde aquí se considera grande.</summary>
    public const long MinimumBytes = 100 * 1024 * 1024;

    /// <summary>Los que se enseñan.</summary>
    public const int Capacity = 200;

    /// <summary>Un archivo de la nube que no está en el disco: no ocupa nada, y leerlo lo descargaría.</summary>
    private const FileAttributes OnlyInTheCloud = (FileAttributes)0x400000 | FileAttributes.Offline;

    private static readonly int _workers = Math.Clamp(Environment.ProcessorCount, 2, 8);
    private static readonly EnumerationOptions _options = new() { IgnoreInaccessible = true, AttributesToSkip = 0 };
    private static readonly string[] _ignored = ["$Recycle.Bin", "System Volume Information"];

    public static LargeFileFinder OfThisComputer { get; } = new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        ]);

    /// <summary>La carpeta del usuario, que es donde se busca si no se elige otra.</summary>
    public string UserFolder => userFolder;

    /// <summary>Recorre una carpeta y devuelve los más grandes, de mayor a menor.</summary>
    /// <param name="folder">Por dónde empezar.</param>
    /// <param name="found">Recibe cada uno en cuanto aparece, sin orden y desde varios hilos: en un disco lleno, terminar lleva su tiempo.</param>
    /// <param name="cancellation">Pide parar.</param>
    /// <exception cref="OperationCanceledException">Se pidió parar.</exception>
    /// <exception cref="IOException">La carpeta no se puede leer.</exception>
    public IReadOnlyList<LargeFile> Find(string folder, Action<LargeFile>? found, CancellationToken cancellation)
    {
        if (!Directory.Exists(folder)) throw new DirectoryNotFoundException();

        // Varias carpetas a la vez: casi todo el tiempo se va en esperar al disco.
        var files = new ConcurrentBag<LargeFile>();
        var pending = new ConcurrentStack<string>([folder]);
        int unfinished = 1;
        Parallel.For(0, _workers, new ParallelOptions { MaxDegreeOfParallelism = _workers, CancellationToken = cancellation }, _ =>
        {
            var wait = new SpinWait();
            while (Volatile.Read(ref unfinished) > 0)
            {
                cancellation.ThrowIfCancellationRequested();
                if (!pending.TryPop(out string? next))
                {
                    wait.SpinOnce();
                    continue;
                }

                wait.Reset();
                try
                {
                    foreach (LargeFile file in Read(next).OfType<LargeFile>())
                    {
                        files.Add(file);
                        found?.Invoke(file);
                    }
                }
                catch (IOException)
                {
                    // Esa carpeta desapareció mientras se buscaba.
                }
                finally
                {
                    Interlocked.Decrement(ref unfinished);
                }
            }
        });
        return [.. files.OrderByDescending(f => f.Bytes).Take(Capacity)];

        // Los archivos grandes de una carpeta. Las que cuelgan de ella se apuntan para después.
        IEnumerable<LargeFile?> Read(string path) => new FileSystemEnumerable<LargeFile?>(
            path,
            (ref entry) =>
            {
                if (!entry.IsDirectory)
                {
                    string file = entry.ToFullPath();
                    return new LargeFile(file, (ulong)entry.Length, entry.LastWriteTimeUtc, IsFromProgram(file, entry.Attributes));
                }

                Interlocked.Increment(ref unfinished);
                pending.Push(entry.ToFullPath());
                return null;
            },
            _options)
        {
            ShouldIncludePredicate = (ref entry) => entry.IsDirectory
                ? !entry.Attributes.HasFlag(FileAttributes.ReparsePoint) && !IsIgnored(entry.FileName)
                : entry.Length >= MinimumBytes && (entry.Attributes & OnlyInTheCloud) == 0,
        };
    }

    /// <summary>
    /// Si es de Windows, de un programa o la pieza de un proyecto: está en sus carpetas, en AppData, en <c>node_modules</c> o
    /// dentro de una carpeta que empieza por punto, como <c>.nuget</c>, <c>.venv</c> o <c>.git</c>.
    /// </summary>
    private bool IsFromProgram(string path, FileAttributes attributes)
    {
        if (attributes.HasFlag(FileAttributes.System) || systemFolders.Any(f => IsInside(path, f))) return true;
        if (!IsInside(path, userFolder)) return false;

        string[] folders = path[(userFolder.TrimEnd('\\').Length + 1)..].Split('\\')[..^1];
        return folders.Length > 0 && (folders[0].Equals("AppData", StringComparison.OrdinalIgnoreCase)
            || folders.Any(f => f.StartsWith('.') || f.Equals("node_modules", StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsIgnored(ReadOnlySpan<char> name)
    {
        foreach (string ignored in _ignored)
        {
            if (name.Equals(ignored, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    private static bool IsInside(string path, string folder) =>
        folder.Length > 0 && path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);
}
