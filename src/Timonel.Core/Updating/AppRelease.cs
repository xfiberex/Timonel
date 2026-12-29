using System.Text.Json;
using System.Text.RegularExpressions;
using Timonel.Core.Text;

namespace Timonel.Core.Updating;

/// <summary>Dónde está Timonel en internet.</summary>
public static class AppLinks
{
    public const string Repository = "https://github.com/xfiberex/Timonel";
    public const string Releases = Repository + "/releases";
    public const string LatestRelease = "https://api.github.com/repos/xfiberex/Timonel/releases/latest";

    /// <summary>Apoyar es voluntario: no desbloquea nada, y por eso solo está en Ajustes y en el repositorio.</summary>
    public const string Support = "https://www.paypal.me/RJimenez1820";
}

/// <summary>Una versión publicada de Timonel.</summary>
/// <param name="Version">Cuál es.</param>
/// <param name="Setup">Su instalador.</param>
/// <param name="Hash">El archivo con el SHA-256 del instalador.</param>
/// <param name="Notes">Qué cambia, en el idioma de la app.</param>
public sealed partial record AppRelease(Version Version, Uri Setup, Uri Hash, string Notes)
{
    /// <summary>Los títulos por los que se cortan las notas. Los escribe <c>release.ps1</c>.</summary>
    public const string EnglishHeading = "## English", DownloadHeading = "## Descarga / Download";

    /// <summary>
    /// Entiende la respuesta de GitHub. Con algo que no sea exactamente lo que publica <c>release.ps1</c> devuelve
    /// <c>null</c>: sin instalador, sin su SHA-256 o con direcciones de otro sitio no hay nada que instalar.
    /// </summary>
    public static AppRelease? Parse(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            string tag = root.GetProperty("tag_name").GetString() ?? "";
            if (!Tag().IsMatch(tag) || !Version.TryParse(tag[1..], out Version? version)) return null;

            string name = $"Timonel-Setup-{version}.exe", folder = $"{AppLinks.Releases}/download/{tag}/";
            string[] assets = [.. root.GetProperty("assets").EnumerateArray().Select(a => a.GetProperty("browser_download_url").GetString() ?? "")];
            if (!assets.Contains(folder + name) || !assets.Contains($"{folder}{name}.sha256")) return null;

            string body = root.TryGetProperty("body", out JsonElement written) && written.ValueKind == JsonValueKind.String ? written.GetString()! : "";
            return new AppRelease(version, new Uri(folder + name), new Uri($"{folder}{name}.sha256"), ReadNotes(body));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>El SHA-256 de un archivo como los de <c>sha256sum</c>: el hash y, si acaso, el nombre. <c>null</c> si no lo es.</summary>
    public static string? ParseHash(string text) => Sha256().Match(text) is { Success: true } match ? match.Groups[1].Value.ToUpperInvariant() : null;

    /// <summary>Las notas van en español, luego en inglés y al final cómo descargarlo, que aquí sobra.</summary>
    private static string ReadNotes(string body)
    {
        body = body.ReplaceLineEndings("\n");
        int download = body.IndexOf(DownloadHeading, StringComparison.Ordinal);
        if (download >= 0) body = body[..download];

        int english = body.IndexOf(EnglishHeading, StringComparison.Ordinal);
        string notes = english < 0 ? body : Texts.IsSpanish ? body[..english] : body[(english + EnglishHeading.Length)..];
        return Plain(notes);
    }

    /// <summary>Quita las marcas de Markdown que usa el registro de cambios.</summary>
    private static string Plain(string markdown)
    {
        string text = Link().Replace(markdown, "$1").Replace("**", "", StringComparison.Ordinal).Replace("`", "", StringComparison.Ordinal);
        return Heading().Replace(Bullet().Replace(text, "• "), "").Trim();
    }

    [GeneratedRegex(@"\Av\d{1,5}\.\d{1,5}\.\d{1,5}\z")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\A\s*([0-9A-Fa-f]{64})(?:\s|\z)")]
    private static partial Regex Sha256();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^\s*[-*] ", RegexOptions.Multiline)]
    private static partial Regex Bullet();

    [GeneratedRegex(@"^#+ ", RegexOptions.Multiline)]
    private static partial Regex Heading();
}
