namespace Timonel.Core.Processes;

/// <summary>Por qué no se deja cerrar un programa.</summary>
public enum Protection
{
    /// <summary>Se puede cerrar.</summary>
    None,

    /// <summary>Lo protegió el usuario, que puede quitarle la protección.</summary>
    ByUser,

    /// <summary>Windows depende de él.</summary>
    Critical,
}

/// <summary>Decide qué no se puede cerrar. Es la única puerta: la consultan la interfaz y <see cref="ProcessKiller"/>.</summary>
public sealed class ProcessGuard
{
    /// <summary>Sin ellos se cae Windows, la sesión o el escritorio. La lista viene de ProcessDevKill.</summary>
    private static readonly HashSet<string> _critical = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "System Idle Process", "Secure System", "Registry", "Memory Compression", "MemCompression", "smss", "csrss",
        "wininit", "winlogon", "services", "lsass", "lsaiso", "svchost", "fontdrvhost", "dwm", "sihost", "explorer",

        // La pantalla de bloqueo, la pregunta de permisos, las actualizaciones de Windows y el antivirus.
        "LogonUI", "consent", "TrustedInstaller", "TiWorker", "MsMpEng", "NisSrv", "MpDefenderCoreService", "SecurityHealthService", "MsSense",
    };

    // Se sustituye entero y nunca se modifica: los cierres lo consultan desde otro hilo.
    private volatile HashSet<string> _byUser;

    public ProcessGuard(IEnumerable<string> protectedNames) =>
        _byUser = new(protectedNames.Select(Normalize), StringComparer.OrdinalIgnoreCase);

    /// <summary>Lo que protegió el usuario, por orden alfabético: ejecutables sin <c>.exe</c>, scripts y proyectos.</summary>
    public IReadOnlyList<string> ProtectedNames => [.. _byUser.Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Si Windows depende de ese ejecutable.</summary>
    public static bool IsCritical(string imageName) => _critical.Contains(Normalize(imageName));

    /// <summary>
    /// Se comparan nombres enteros, no partes: proteger <c>api</c> no protege <c>rapid</c>. En los procesos de desarrollo
    /// valen también el script y el proyecto, porque el ejecutable es el mismo para todos.
    /// </summary>
    public Protection Check(ProcessSnapshot process) =>
        IsCritical(process.ImageName) ? Protection.Critical
            : NamesProtecting(process).Any() ? Protection.ByUser
            : Protection.None;

    /// <summary>Los nombres por los que está protegido.</summary>
    public IEnumerable<string> NamesProtecting(ProcessSnapshot process) =>
        new[] { process.ImageName, process.Dev?.Script, process.Dev?.Project }
            .OfType<string>().Select(Normalize).Distinct(StringComparer.OrdinalIgnoreCase).Where(_byUser.Contains);

    /// <summary>Protege o desprotege un nombre.</summary>
    public void SetProtected(string name, bool isProtected)
    {
        var names = new HashSet<string>(_byUser, StringComparer.OrdinalIgnoreCase);
        if (isProtected) names.Add(Normalize(name));
        else names.Remove(Normalize(name));
        _byUser = names;
    }

    private static string Normalize(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
}
