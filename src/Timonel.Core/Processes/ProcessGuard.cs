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
        "System", "Secure System", "Registry", "Memory Compression", "MemCompression", "smss", "csrss", "wininit",
        "winlogon", "services", "lsass", "lsaiso", "svchost", "fontdrvhost", "dwm", "sihost", "explorer",
    };

    private readonly HashSet<string> _byUser;

    public ProcessGuard(IEnumerable<string> protectedPrograms) =>
        _byUser = new(protectedPrograms.Select(Normalize), StringComparer.OrdinalIgnoreCase);

    /// <summary>Programas protegidos por el usuario, sin <c>.exe</c> y por orden alfabético.</summary>
    public IReadOnlyList<string> ProtectedPrograms => [.. _byUser.Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Se compara el nombre exacto del ejecutable, no una parte: proteger <c>api</c> no protege <c>rapid</c>.</summary>
    public Protection Check(string imageName)
    {
        string name = Normalize(imageName);
        return _critical.Contains(name) ? Protection.Critical
            : _byUser.Contains(name) ? Protection.ByUser
            : Protection.None;
    }

    /// <summary>Protege o desprotege un ejecutable.</summary>
    public void SetProtected(string imageName, bool isProtected)
    {
        if (isProtected) _byUser.Add(Normalize(imageName));
        else _byUser.Remove(Normalize(imageName));
    }

    private static string Normalize(string imageName) =>
        imageName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? imageName[..^4] : imageName;
}
