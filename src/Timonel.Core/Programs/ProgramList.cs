using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Timonel.Core.Programs;

/// <summary>
/// La lista de programas en un archivo, para llevarla a otro equipo. Es el formato de <c>winget export</c> con el nombre
/// añadido, así que también la entiende <c>winget import</c>.
/// </summary>
public static class ProgramList
{
    /// <summary>Más grande que esto no es una lista de programas.</summary>
    public const int MaxBytes = 4 * 1024 * 1024;

    /// <summary>Ningún programa se llama así de largo, y un nombre sin fin sacaría de la vista lo que va detrás.</summary>
    private const int MaxName = 120;

    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Lo que winget necesita saber de cada origen para importar la lista.</summary>
    private static readonly (string Name, string Argument, string Identifier, string Type)[] _sources =
    [
        ("winget", "https://cdn.winget.microsoft.com/cache", "Microsoft.Winget.Source_8wekyb3d8bbwe", "Microsoft.PreIndexed.Package"),
        ("msstore", "https://storeedgefd.dsx.mp.microsoft.com/v9.0", "StoreEdgeFD", "Microsoft.Rest"),
    ];

    /// <summary>Si se puede llevar a otro equipo: tiene que estar en un catálogo del que instalarlo.</summary>
    public static bool CanCarry(InstalledProgram program) => IsValid(program.Id, program.Source);

    /// <summary>Escribe la lista. Lo que no se puede llevar se queda fuera.</summary>
    public static string Write(IEnumerable<InstalledProgram> programs, DateTimeOffset now)
    {
        InstalledProgram[] carried = [.. programs.Where(CanCarry).DistinctBy(p => p.Id, StringComparer.OrdinalIgnoreCase)];
        var sources = new JsonArray();
        foreach ((string name, string argument, string identifier, string type) in _sources)
        {
            JsonNode?[] packages = [.. carried.Where(p => p.Source == name).Select(p => new JsonObject { ["PackageIdentifier"] = p.Id, ["Name"] = p.Name })];
            if (packages.Length == 0) continue;

            sources.Add((JsonNode)new JsonObject
            {
                ["Packages"] = new JsonArray(packages),
                ["SourceDetails"] = new JsonObject { ["Argument"] = argument, ["Identifier"] = identifier, ["Name"] = name, ["Type"] = type },
            });
        }

        return new JsonObject
        {
            ["$schema"] = "https://aka.ms/winget-packages.schema.2.0.json",
            ["CreationDate"] = now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz", System.Globalization.CultureInfo.InvariantCulture),
            ["Sources"] = sources,
        }.ToJsonString(_options);
    }

    /// <summary>
    /// Lee una lista, de Timonel o de winget. El archivo puede venir de cualquiera: solo valen los dos catálogos conocidos,
    /// por su nombre y nunca por la dirección que diga el archivo, y los identificadores con la forma debida. Los nombres se limpian: se
    /// enseñan en la pregunta antes de instalar.
    /// </summary>
    /// <returns>Los programas y cuántos se descartaron.</returns>
    /// <exception cref="FormatException">No es una lista de programas.</exception>
    public static (IReadOnlyList<CatalogueProgram> Programs, int Skipped) Read(string json)
    {
        var programs = new List<CatalogueProgram>();
        int skipped = 0;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            foreach (JsonElement source in document.RootElement.GetProperty("Sources").EnumerateArray())
            {
                string origin = source.GetProperty("SourceDetails").GetProperty("Name").GetString() ?? "";
                foreach (JsonElement package in source.GetProperty("Packages").EnumerateArray())
                {
                    string id = package.GetProperty("PackageIdentifier").GetString() ?? "";
                    if (!IsValid(id, origin))
                    {
                        skipped++;
                        continue;
                    }

                    string name = Clean(package.TryGetProperty("Name", out JsonElement written) && written.ValueKind == JsonValueKind.String ? written.GetString()! : "");
                    programs.Add(new CatalogueProgram(name.Length > 0 ? name : id, id, "", origin));
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException("No es una lista de programas de Timonel ni de winget.", ex);
        }

        return ([.. programs.DistinctBy(p => p.Id, StringComparer.OrdinalIgnoreCase)], skipped);
    }

    /// <summary>En una sola línea, sin lo que no se ve o da la vuelta al texto, y con un largo razonable.</summary>
    private static string Clean(string name)
    {
        var clean = new StringBuilder();
        foreach (Rune rune in name.EnumerateRunes())
        {
            if (clean.Length >= MaxName) break;

            bool isSpace = Rune.IsWhiteSpace(rune);
            if (isSpace && clean.Length > 0 && clean[^1] != ' ') clean.Append(' ');
            else if (!isSpace && Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format)) clean.Append(rune);
        }

        return clean.ToString().TrimEnd();
    }

    private static bool IsValid(string id, string source) => source switch
    {
        "winget" => ProgramOrder.IsCatalogueId(id),
        "msstore" => id.Length is > 0 and <= 32 && id.All(char.IsAsciiLetterOrDigit),
        _ => false,
    };
}
