using System.Globalization;
using System.Text.RegularExpressions;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Programs;

/// <summary>Un programa con una versión nueva.</summary>
/// <param name="Name">Nombre para leer.</param>
/// <param name="Id">Identificador en winget.</param>
/// <param name="Installed">Versión instalada, tal como la da winget.</param>
/// <param name="Available">Versión disponible.</param>
/// <param name="Source">Origen: <c>winget</c> o <c>msstore</c>.</param>
/// <param name="IsPinned">Si winget pide nombrarlo expresamente para actualizarlo.</param>
public sealed record ProgramUpdate(string Name, string Id, string Installed, string Available, string Source, bool IsPinned = false)
{
    /// <summary>
    /// Si entra en «Actualizar todo». Se quedan fuera los que winget no sabe qué versión tienen, porque volvería a
    /// instalarlos cada vez, y los que pide nombrar uno a uno.
    /// </summary>
    public bool IsForAll => !IsPinned && ProgramVersion.IsKnown(Installed);
}

/// <summary>En qué punto está una actualización.</summary>
public enum UpdatePhase
{
    /// <summary>Buscando el instalador.</summary>
    Preparing,
    Downloading,

    /// <summary>El instalador ya está en marcha. Cortarlo aquí podría dejar el programa a medias.</summary>
    Installing,
}

/// <summary>El avance de una actualización.</summary>
/// <param name="Phase">En qué punto está.</param>
/// <param name="Percent">Cuánto se ha descargado, de 0 a 100, o <c>null</c> si no se sabe.</param>
public readonly record struct UpdateProgress(UpdatePhase Phase, double? Percent);

/// <summary>Cómo terminó winget.</summary>
/// <param name="ExitCode">Su código de salida.</param>
/// <param name="Output">Todo lo que escribió.</param>
public sealed record WingetResult(int ExitCode, string Output)
{
    private const int RestartToFinish = unchecked((int)0x8A150109), ProhibitsElevation = unchecked((int)0x8A150056),
        TechnologyMismatch = unchecked((int)0x8A15008E);

    /// <summary>Se actualizó. Que falte reiniciar no es un fallo.</summary>
    public bool Succeeded => ExitCode is 0 or RestartToFinish;

    public bool NeedsRestart => ExitCode == RestartToFinish;

    /// <summary>El instalador solo funciona sin permisos de administrador.</summary>
    public bool RefusesAdministrator => ExitCode == ProhibitsElevation;

    /// <summary>
    /// El programa se instaló con otro tipo de instalador que el que ofrece winget, como Edge: volver a intentarlo no sirve.
    /// </summary>
    public bool HasOtherInstaller => ExitCode == TechnologyMismatch;
}

/// <summary>Habla con winget.</summary>
public interface IWinget
{
    /// <summary>Los programas con versión nueva.</summary>
    /// <exception cref="WingetException">winget no está o falló.</exception>
    Task<IReadOnlyList<ProgramUpdate>> GetUpdatesAsync(CancellationToken cancellation);

    /// <summary>
    /// Actualiza uno. Cancelar lo corta solo mientras descarga: con el instalador ya en marcha, se le deja terminar.
    /// </summary>
    /// <exception cref="OperationCanceledException">Se cortó a tiempo y el programa sigue como estaba.</exception>
    /// <exception cref="WingetException">winget no está.</exception>
    Task<WingetResult> UpdateAsync(ProgramUpdate program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation);

    /// <summary>Busca en el catálogo. Sin coincidencias, la lista sale vacía.</summary>
    /// <exception cref="WingetException">winget no está o falló.</exception>
    Task<IReadOnlyList<CatalogueProgram>> SearchAsync(string text, CancellationToken cancellation);

    /// <summary>Instala uno, con las mismas reglas para cancelar que <see cref="UpdateAsync"/>.</summary>
    /// <exception cref="OperationCanceledException">Se cortó a tiempo.</exception>
    /// <exception cref="WingetException">winget no está.</exception>
    Task<WingetResult> InstallAsync(CatalogueProgram program, bool silent, IProgress<UpdateProgress> progress, CancellationToken cancellation);

    /// <summary>Todo lo instalado, también lo que no se instaló con winget.</summary>
    /// <exception cref="WingetException">winget no está o falló.</exception>
    Task<IReadOnlyList<InstalledProgram>> GetInstalledAsync(CancellationToken cancellation);

    /// <summary>Desinstala uno. Una vez empezado no se corta.</summary>
    /// <param name="program">El programa.</param>
    /// <param name="version">La versión, si hay varias con el mismo identificador.</param>
    /// <param name="silent">Si el desinstalador no enseña sus ventanas.</param>
    /// <exception cref="WingetException">winget no está.</exception>
    Task<WingetResult> UninstallAsync(InstalledProgram program, string? version, bool silent);
}

/// <summary>Un fallo de winget, con un mensaje para el usuario.</summary>
public sealed class WingetException(string message) : Exception(message);

/// <summary>Entiende lo que escribe winget.</summary>
public static partial class WingetOutput
{
    /// <summary>
    /// Lo que se dice con <see cref="WingetResult.HasOtherInstaller"/>. winget aconseja desinstalar, y eso se lleva por delante
    /// datos o ni siquiera se puede, como con Edge.
    /// </summary>
    public static string OtherInstaller => T(
        "Se instaló con un instalador distinto del que ofrece winget, así que winget no puede actualizarlo. Hazlo desde el propio programa; en un navegador, abre «Acerca de».",
        "It was installed with a different installer from the one winget offers, so winget can’t update it. Do it from the program itself; in a browser, open “About”.");

    /// <summary>Lee la tabla de <c>winget upgrade</c>.</summary>
    public static IReadOnlyList<ProgramUpdate> ParseUpdates(string output)
    {
        var updates = new List<ProgramUpdate>();
        foreach (WingetTable.Row row in WingetTable.Parse(output))
        {
            // Si la fila no cuadra por posición (un nombre que se come el hueco), se separa por los espacios dobles.
            ProgramUpdate? update = Create(row.Cells, IsPinned(row)) ?? Create(Gap().Split(row.Line.Trim()), IsPinned(row));
            if (update is not null && updates.All(u => u.Id != update.Id)) updates.Add(update);
        }

        return updates;
    }

    /// <summary>
    /// Lee la tabla de <c>winget search</c>. Entre la versión y el origen aparece a veces una columna con el motivo de la
    /// coincidencia, así que el origen es siempre la última.
    /// </summary>
    public static IReadOnlyList<CatalogueProgram> ParseSearch(string output) =>
    [
        .. WingetTable.Parse(output)
            .Where(r => r.Cells.Length >= 4 && r.Cells[0].Length > 0 && r.Cells[1].Length > 0 && !r.Cells[1].Contains(' ') && r.Cells[^1].Length > 0)
            .Select(r => new CatalogueProgram(r.Cells[0], r.Cells[1], r.Cells[2], r.Cells[^1]))
            .DistinctBy(p => (p.Id, p.Source)),
    ];

    /// <summary>
    /// Lee la tabla de <c>winget list</c>. Aquí el identificador sí puede llevar espacios, y la columna de la versión
    /// disponible está vacía casi siempre. Si lo está para todos, winget no la escribe, y la cuarta es el origen.
    /// </summary>
    public static IReadOnlyList<InstalledProgram> ParseInstalled(string output) =>
    [
        .. WingetTable.Parse(output)
            .Where(r => r.Cells.Length >= 3 && r.Cells.Take(3).All(c => c.Length > 0))
            .Select(r => new InstalledProgram(r.Cells[0], r.Cells[1], r.Cells[2], SourceOf(r.Cells)))
            .Distinct(),
    ];

    /// <summary>El porcentaje de una línea de progreso (<c>45,3 MB / 200 MB</c>), o <c>null</c> si no lo es.</summary>
    public static double? ParsePercent(string line)
    {
        Match match = Sizes().Match(line);
        if (!match.Success) return null;

        double done = ToBytes(match.Groups[1].Value, match.Groups[2].Value);
        double total = ToBytes(match.Groups[3].Value, match.Groups[4].Value);
        return total > 0 ? Math.Clamp(done * 100 / total, 0, 100) : null;
    }

    /// <summary>Por qué falló, para el usuario. Se mira el código, que no depende del idioma de Windows.</summary>
    public static string ExplainFailure(WingetResult result)
    {
        string? known = unchecked((uint)result.ExitCode) switch
        {
            0x8A15002B or 0x8A15004F => T("winget no encuentra una versión más nueva que sirva para este equipo.", "winget can’t find a newer version that works on this PC."),
            0x8A150010 or 0x8A150113 => T("No hay un instalador compatible con este equipo.", "There is no installer that works on this PC."),
            0x8A150011 => T("El instalador no coincide con el que publicó el fabricante, así que no se ha ejecutado.", "The installer doesn’t match the one its publisher released, so it wasn’t run."),
            0x8A150014 => T("winget ya no lo encuentra.", "winget can’t find it anymore."),
            0x8A150016 => T("Hay varias instalaciones con el mismo identificador y winget no sabe cuál es.", "Several installations share the same identifier, and winget can’t tell which one it is."),
            0x8A150019 => T("Este instalador necesita que winget se ejecute como administrador.", "This installer needs winget to run as administrator."),
            0x8A150056 => T("Este instalador se niega a ejecutarse como administrador.", "This installer refuses to run as administrator."),
            0x8A15008E => OtherInstaller,
            0x8A15003A or 0x8A15010F => T("Lo impide una directiva de tu organización.", "A policy from your organization prevents it."),
            0x8A150101 or 0x8A150103 or 0x8A150111 => T("Está abierto. Ciérralo y vuelve a intentarlo.", "It’s open. Close it and try again."),
            0x8A150102 => T("Hay otra instalación en marcha. Espera a que termine.", "Another installation is in progress. Wait for it to finish."),
            0x8A150105 => T("No queda espacio en el disco.", "There is no space left on the disk."),
            0x8A150008 or 0x8A150086 or 0x8A150107 => T("No se pudo descargar. Comprueba la conexión.", "Couldn’t download it. Check your connection."),
            0x8A15010A => T("Hay que reiniciar Windows antes de instalarlo.", "Windows has to restart before it can be installed."),
            0x8A15010B => T("Windows se va a reiniciar para terminar.", "Windows is about to restart to finish."),
            0x8A15010C or 0x800704C7 => T("Se canceló en el instalador o en la pregunta de permisos.", "It was canceled in the installer or at the permission prompt."),
            0x8A15010D => T("Ya hay otra versión instalada.", "Another version is already installed."),
            0x8A15010E => T("Ya hay una versión más nueva instalada.", "A newer version is already installed."),
            0x8A150114 => T("Su instalador no sabe actualizar: hay que desinstalarlo y volver a instalarlo.", "Its installer can’t update it: uninstall it and install it again."),
            _ => null,
        };
        if (known is not null) return known;

        // 1223 es el código con el que un instalador dice que no se le dio permiso.
        if (PermissionDenied().IsMatch(result.Output)) return T("Se canceló en el instalador o en la pregunta de permisos.", "It was canceled in the installer or at the permission prompt.");

        string? last = result.Output.Split('\n', '\r').Select(l => l.Trim()).LastOrDefault(l => l.Length > 5 && !l.StartsWith("--", StringComparison.Ordinal));
        return last ?? T(
            $"winget terminó con el código 0x{result.ExitCode:X8}. Vuelve a intentarlo; si se repite, hazlo con winget en una terminal, que da más detalles.",
            $"winget ended with code 0x{result.ExitCode:X8}. Try again; if it keeps happening, use winget in a terminal, which gives more details.");
    }

    private static string SourceOf(string[] cells) => cells switch
    {
        [_, _, _, _, string source, ..] => source,
        [_, _, _, "winget" or "msstore"] => cells[3],
        _ => "",
    };

    /// <summary>Los que winget pide nombrar van en la última tabla, detrás de una frase; si no hay más, en la única.</summary>
    private static bool IsPinned(WingetTable.Row row) => row.Table > 0 || row.IsAnnounced;

    private static ProgramUpdate? Create(string[] cells, bool isPinned)
    {
        if (cells.Length < 4 || cells.Take(4).Any(c => c.Length == 0) || cells[1].Contains(' ')) return null;

        // La línea de resumen («26 actualizaciones disponibles») también se corta en celdas, pero no lleva versión.
        if (!cells[3].Any(char.IsAsciiDigit)) return null;
        return new ProgramUpdate(cells[0], cells[1], cells[2], cells[3], cells.Length > 4 ? cells[4] : "", isPinned);
    }

    private static double ToBytes(string number, string unit) =>
        double.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture) * unit.ToUpperInvariant() switch
        {
            "KB" => 1024,
            "MB" => 1024 * 1024,
            "GB" => 1024 * 1024 * 1024,
            _ => 1,
        };

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Gap();

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*(B|KB|MB|GB)\s*/\s*(\d+(?:[.,]\d+)?)\s*(B|KB|MB|GB)", RegexOptions.IgnoreCase)]
    private static partial Regex Sizes();

    // Suelto: dentro de una versión, de una ruta o de una dirección es otra cosa.
    [GeneratedRegex(@"(?<![\w./\\-])1223(?![\w/\\-]|\.\w)")]
    private static partial Regex PermissionDenied();
}
