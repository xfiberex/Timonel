using System.Globalization;
using System.Text.RegularExpressions;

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
    public const string OtherInstaller =
        "Se instaló con otro instalador que el que ofrece winget, así que winget no puede actualizarlo. Hazlo desde el propio programa; en un navegador, abre «Acerca de».";

    /// <summary>Lee la tabla de <c>winget upgrade</c>.</summary>
    public static IReadOnlyList<ProgramUpdate> ParseUpdates(string output)
    {
        var updates = new List<ProgramUpdate>();
        foreach (WingetTable.Row row in WingetTable.Parse(output))
        {
            // Si la fila no cuadra por posición (un nombre que se come el hueco), se separa por los espacios dobles.
            ProgramUpdate? update = Create(row.Cells, row.Table) ?? Create(Gap().Split(row.Line.Trim()), row.Table);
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
    /// disponible está vacía casi siempre.
    /// </summary>
    public static IReadOnlyList<InstalledProgram> ParseInstalled(string output) =>
    [
        .. WingetTable.Parse(output)
            .Where(r => r.Cells.Length >= 3 && r.Cells.Take(3).All(c => c.Length > 0))
            .Select(r => new InstalledProgram(r.Cells[0], r.Cells[1], r.Cells[2], r.Cells.Length > 4 ? r.Cells[4] : ""))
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
            0x8A15002B or 0x8A15004F => "winget no encuentra una versión más nueva que sirva para este equipo.",
            0x8A150010 or 0x8A150113 => "No hay un instalador compatible con este equipo.",
            0x8A150011 => "El instalador no coincide con el que publicó el fabricante, así que no se ha ejecutado.",
            0x8A150014 => "winget ya no lo encuentra.",
            0x8A150016 => "Hay varias instalaciones con el mismo identificador y winget no sabe cuál es.",
            0x8A150019 => "Este instalador necesita que winget se ejecute como administrador.",
            0x8A150056 => "Este instalador se niega a ejecutarse como administrador.",
            0x8A15008E => OtherInstaller,
            0x8A15003A or 0x8A15010F => "Lo impide una directiva de tu organización.",
            0x8A150101 or 0x8A150103 or 0x8A150111 => "Está abierto. Ciérralo y vuelve a intentarlo.",
            0x8A150102 => "Hay otra instalación en marcha. Espera a que termine.",
            0x8A150105 => "No queda espacio en el disco.",
            0x8A150008 or 0x8A150086 or 0x8A150107 => "No se pudo descargar. Comprueba la conexión.",
            0x8A15010A => "Hay que reiniciar Windows antes de instalarlo.",
            0x8A15010B => "Windows se va a reiniciar para terminar.",
            0x8A15010C or 0x800704C7 => "Se canceló en el instalador o en la pregunta de permisos.",
            0x8A15010D => "Ya hay otra versión instalada.",
            0x8A15010E => "Ya hay una versión más nueva instalada.",
            0x8A150114 => "Su instalador no sabe actualizar: hay que desinstalarlo y volver a instalarlo.",
            _ => null,
        };
        if (known is not null) return known;

        // 1223 es el código con el que un instalador dice que no se le dio permiso.
        if (PermissionDenied().IsMatch(result.Output)) return "Se canceló en el instalador o en la pregunta de permisos.";

        string? last = result.Output.Split('\n', '\r').Select(l => l.Trim()).LastOrDefault(l => l.Length > 5 && !l.StartsWith("--", StringComparison.Ordinal));
        return last ?? $"winget terminó con el código 0x{result.ExitCode:X8}.";
    }

    private static ProgramUpdate? Create(string[] cells, int table)
    {
        if (cells.Length < 4 || cells.Take(4).Any(c => c.Length == 0) || cells[1].Contains(' ')) return null;

        // La línea de resumen («26 actualizaciones disponibles») también se corta en celdas, pero no lleva versión.
        if (!cells[3].Any(char.IsAsciiDigit)) return null;
        return new ProgramUpdate(cells[0], cells[1], cells[2], cells[3], cells.Length > 4 ? cells[4] : "", IsPinned: table > 0);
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

    [GeneratedRegex(@"\b1223\b")]
    private static partial Regex PermissionDenied();
}
