namespace Timonel.Core.Processes;

/// <summary>Qué ejecutables son de desarrollo: los de fábrica y los que añada el usuario.</summary>
public sealed class DevPrograms(IEnumerable<string> custom)
{
    // Se sustituye entero y nunca se modifica: la lectura de procesos lo consulta desde otro hilo.
    private volatile string[] _custom = [.. custom.Select(Stem).Where(IsAllowed).Distinct()];

    /// <summary>Los que añadió el usuario, sin <c>.exe</c> y por orden alfabético.</summary>
    public IReadOnlyList<string> Custom => _custom;

    /// <summary>Nombre exacto o, en Python, con su versión (<c>python3.12</c>): <c>nodemon</c> no es Node.</summary>
    public bool Contains(string imageName)
    {
        string name = Stem(imageName);
        return name is "node" or "nodejs" or "dotnet" or "python" or "pythonw" or "java" or "javaw" or "deno" or "bun" or "bunx"
            || (name.Length > 6 && name.StartsWith("python", StringComparison.Ordinal) && name[6..].All(c => char.IsAsciiDigit(c) || c == '.'))
            || _custom.Contains(name);
    }

    /// <summary>Añade un ejecutable. Devuelve si se añadió: no valen los vacíos, los críticos de Windows ni los que ya están.</summary>
    public bool Add(string imageName)
    {
        string name = Stem(imageName);
        if (!IsAllowed(name) || Contains(name)) return false;

        _custom = [.. _custom.Append(name).Order(StringComparer.Ordinal)];
        return true;
    }

    public void Remove(string imageName)
    {
        string name = Stem(imageName);
        _custom = [.. _custom.Where(n => n != name)];
    }

    /// <summary>En minúsculas y sin <c>.exe</c>.</summary>
    internal static string Stem(string imageName)
    {
        string name = imageName.Trim().ToLowerInvariant();
        return name.EndsWith(".exe", StringComparison.Ordinal) ? name[..^4] : name;
    }

    private static bool IsAllowed(string name) => name.Length > 0 && !ProcessGuard.IsCritical(name);
}
