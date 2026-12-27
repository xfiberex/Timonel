namespace Timonel.Core.Programs;

/// <summary>Cuánto cambia una actualización.</summary>
public enum VersionJump
{
    /// <summary>No se puede saber.</summary>
    Unknown,
    Patch,
    Minor,
    Major,
}

/// <summary>Las versiones que da winget, que no siempre lo son: <c>Unknown</c>, <c>&lt; 14.1</c>, <c>17.11-5</c>.</summary>
public static class ProgramVersion
{
    /// <summary>
    /// Si es la versión instalada de verdad. Con <c>Unknown</c> o una cota como <c>&lt; 14.1</c>, winget sigue ofreciendo
    /// la actualización después de instalarla.
    /// </summary>
    public static bool IsKnown(string version) =>
        version.Trim() is { Length: > 0 } text && !text.StartsWith('<') && !text.Equals("Unknown", StringComparison.OrdinalIgnoreCase);

    /// <summary>Compara la instalada con la disponible: la primera parte distinta es la que manda.</summary>
    public static VersionJump Jump(string installed, string available)
    {
        if (!IsKnown(installed) || !IsKnown(available)) return VersionJump.Unknown;

        string[] from = installed.Trim().Split('.');
        string[] to = available.Trim().Split('.');
        for (int i = 0; i < Math.Max(from.Length, to.Length); i++)
        {
            // «1.2» frente a «1.2.1»: la parte que falta es un 0.
            string a = i < from.Length ? from[i] : "0";
            string b = i < to.Length ? to[i] : "0";
            if (a.Equals(b, StringComparison.OrdinalIgnoreCase)) continue;

            bool numbers = TryNumber(a, out long before) & TryNumber(b, out long after);

            // Mismo número con otra coletilla, como «11-5» y «11-6», o texto: como mucho es una corrección.
            if (!numbers || before == after) return i == 0 ? VersionJump.Unknown : VersionJump.Patch;

            // Una «actualización» hacia atrás no se puede rotular.
            if (after < before) return VersionJump.Unknown;
            return i switch
            {
                0 => VersionJump.Major,
                1 => VersionJump.Minor,
                _ => VersionJump.Patch,
            };
        }

        return VersionJump.Unknown;
    }

    private static bool TryNumber(string part, out long number) =>
        long.TryParse(string.Concat(part.TakeWhile(char.IsAsciiDigit)), out number);
}
