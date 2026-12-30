namespace Timonel.Core.Programs;

/// <summary>Una carpeta que quizá dejó un desinstalador.</summary>
/// <param name="Path">Dónde está.</param>
/// <param name="Bytes">Lo que ocupa.</param>
/// <param name="Program">El programa desinstalado.</param>
public sealed record Leftover(string Path, ulong Bytes, string Program);

/// <summary>Las carpetas donde los programas guardan sus cosas.</summary>
public sealed record ProgramFolders(string Roaming, string Local, string LocalPrograms, string ProgramData, string ProgramFiles, string ProgramFilesX86)
{
    public static ProgramFolders OfThisComputer { get; } = new(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));

    internal IEnumerable<string> All => new[] { Roaming, Local, LocalPrograms, ProgramData, ProgramFiles, ProgramFilesX86 }.Where(f => f.Length > 0);
}

/// <summary>
/// Busca las carpetas que dejó un programa desinstalado. No recorre el disco: solo mira si existen unas pocas rutas que
/// salen de su nombre y su identificador.
/// </summary>
/// <remarks>
/// El nombre lo escribe el instalador de cualquiera, y con lo que salga de aquí se borran carpetas: un programa llamado
/// <c>..\..\Windows</c> no puede llegar a ninguna parte.
/// </remarks>
public static class LeftoverFinder
{
    /// <summary>Carpetas compartidas: si un programa se llama así, no son suyas.</summary>
    private static readonly HashSet<string> _shared = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft", "Common Files", "Packages", "Package Cache", "Programs", "Temp", "Desktop", "Documents", "Templates", "Start Menu",
        "Application Data", "Local Settings", "History", "Google", "Adobe", "Intel", "AMD", "NVIDIA", "NVIDIA Corporation", "Mozilla",
        "Python", "dotnet", "Reference Assemblies", "MSBuild", "Internet Explorer", "ConnectedDevicesPlatform", "Timonel",
    };

    /// <summary>Busca los restos.</summary>
    /// <param name="removed">Los programas que se acaban de desinstalar.</param>
    /// <param name="remaining">Los que siguen instalados: lo que también podría ser suyo no se ofrece.</param>
    /// <param name="running">Rutas de los ejecutables en marcha: si alguno sale de ahí, la carpeta está en uso.</param>
    /// <param name="folders">Dónde mirar.</param>
    public static IReadOnlyList<Leftover> Find(
        IEnumerable<InstalledProgram> removed, IEnumerable<InstalledProgram> remaining, IEnumerable<string> running, ProgramFolders folders)
    {
        // También si está dentro: la carpeta «Contoso» puede tener la de «Contoso.Editor», que sigue instalado.
        var taken = remaining.SelectMany(p => Candidates(p, folders)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] inUse = [.. taken, .. running];
        var found = new List<Leftover>();
        foreach (InstalledProgram program in removed)
        {
            foreach (string path in Candidates(program, folders))
            {
                if (taken.Add(path) && IsPlainFolder(path, folders) && !inUse.Any(r => IsInside(r, path)))
                    found.Add(new Leftover(path, SizeOf(path), program.Name));
            }
        }

        return found;
    }

    /// <summary>Las rutas en las que ese programa podría haber dejado algo.</summary>
    private static IEnumerable<string> Candidates(InstalledProgram program, ProgramFolders folders)
    {
        // «7-Zip 24.08 (x64)»: el paréntesis nunca es parte de la carpeta.
        int parenthesis = program.Name.IndexOf('(');
        string name = (parenthesis > 2 ? program.Name[..parenthesis] : program.Name).Trim();
        string[] id = program.Id.Split('.', 2);
        string app = id.Length == 2 ? id[1] : "";
        foreach (string folder in folders.All)
        {
            if (Combine(folder, name) is { } byName) yield return byName;
            if (Combine(folder, app) is { } byId) yield return byId;

            // %LocalAppData%\Programs no agrupa por fabricante.
            if (app.Length > 0 && folder != folders.LocalPrograms && IsName(app) && Combine(folder, id[0], shared: true) is { } publisher)
            {
                if (Combine(publisher, app) is { } byPublisher) yield return byPublisher;
            }
        }
    }

    /// <summary>La carpeta con ese nombre dentro de otra, o <c>null</c> si el nombre no vale o se sale de ella.</summary>
    private static string? Combine(string folder, string name, bool shared = false)
    {
        if (!IsName(name) || (!shared && (_shared.Contains(name) || name.StartsWith("Windows", StringComparison.OrdinalIgnoreCase)))) return null;

        string path = Path.GetFullPath(Path.Combine(folder, name));
        return IsInside(path, folder) ? path : null;
    }

    /// <summary>Si puede ser, tal cual, el nombre de una carpeta: sin barras, sin «..» y sin ser demasiado corto.</summary>
    private static bool IsName(string text) =>
        text.Length >= 3 && text.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && text.Trim('.', ' ').Length >= 3 && text == text.TrimEnd('.', ' ');

    private static bool IsInside(string path, string folder) =>
        path.StartsWith(Path.GetFullPath(folder).TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);

    /// <summary>Un enlace a otra parte del disco no es una carpeta del programa, ni lo que hay detrás si el enlace es la de su editor.</summary>
    private static bool IsPlainFolder(string path, ProgramFolders folders)
    {
        try
        {
            for (string? part = path; part is not null && !folders.All.Any(f => IsSame(f, part)); part = Path.GetDirectoryName(part))
            {
                FileAttributes attributes = File.GetAttributes(part);
                if (!attributes.HasFlag(FileAttributes.Directory) || attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool IsSame(string folder, string path) => Path.GetFullPath(folder).TrimEnd('\\').Equals(path, StringComparison.OrdinalIgnoreCase);

    private static ulong SizeOf(string path)
    {
        ulong total = 0;
        try
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (FileInfo file in new DirectoryInfo(path).EnumerateFiles("*", options)) total += (ulong)file.Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Cambió mientras se medía: vale lo que se llevara sumado.
        }

        return total;
    }
}
