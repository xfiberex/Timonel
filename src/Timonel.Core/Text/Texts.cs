using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Timonel.Core.Text;

/// <summary>En qué idioma habla la app.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LanguageChoice>))]
public enum LanguageChoice
{
    /// <summary>El de Windows: español si lo es, y si no, inglés.</summary>
    System,
    Spanish,
    English,
}

/// <summary>
/// Los textos de la app, en español y en inglés. Cada uno se escribe con sus dos versiones juntas, así que no se puede
/// olvidar una. El idioma se elige al arrancar y no cambia hasta la próxima vez.
/// </summary>
public static partial class Texts
{
    public static bool IsSpanish { get; private set; } = true;

    /// <summary>Elige el idioma. Hay que llamarlo antes de crear nada que se vea.</summary>
    /// <param name="choice">Lo que pide el usuario.</param>
    /// <param name="windows">El idioma en el que está Windows.</param>
    public static void Use(LanguageChoice choice, CultureInfo windows) => IsSpanish = choice switch
    {
        LanguageChoice.Spanish => true,
        LanguageChoice.English => false,
        _ => windows.TwoLetterISOLanguageName == "es",
    };

    /// <summary>El texto en el idioma de la app.</summary>
    public static string T(string spanish, string english) => IsSpanish ? spanish : english;

    /// <summary>Una enumeración para leerse: <c>a, b y c</c>, o <c>a, b, and c</c> en inglés.</summary>
    public static string List(IReadOnlyList<string> items)
    {
        if (items.Count < 2) return items.Count == 0 ? "" : items[0];

        string first = string.Join(", ", items.Take(items.Count - 1)), last = items[^1];
        return IsSpanish ? $"{first} {(SoundsLikeI().IsMatch(last) ? "e" : "y")} {last}"
            : items.Count == 2 ? $"{first} and {last}"
            : $"{first}, and {last}";
    }

    /// <summary>Como <see cref="List(IReadOnlyList{string})"/>, pero a partir de unos cuantos dice solo cuántos faltan.</summary>
    /// <param name="items">Los nombres.</param>
    /// <param name="shown">Cuántos se dicen como mucho cuando no caben todos.</param>
    public static string List(IReadOnlyList<string> items, int shown) =>
        items.Count <= shown + 1 ? List(items) : List([.. items.Take(shown), T($"{items.Count - shown} más", $"{items.Count - shown} more")]);

    // Delante del sonido «i», la «y» se escribe «e»: «Git e IntelliJ». No en un diptongo («y hierro») ni en las marcas que
    // se leen «ai» («y iTunes»).
    [GeneratedRegex(@"\A(?!i\p{Lu})[Hh]?[IiÍí](?![AaEeOoUu])")]
    private static partial Regex SoundsLikeI();
}
