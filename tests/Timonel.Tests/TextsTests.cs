using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Timonel.Core.Cleanup;
using Timonel.Core.Navigation;
using Timonel.Core.Processes;
using Timonel.Core.Programs;
using Timonel.Core.Services;
using Timonel.Core.Text;
using Timonel.Core.ViewModels;

namespace Timonel.Tests;

/// <summary>El idioma es uno para toda la app, así que lo que lo cambia no puede correr a la vez que las demás pruebas.</summary>
[CollectionDefinition("Idioma", DisableParallelization = true)]
public sealed class LanguageGroup;

[Collection("Idioma")]
public sealed partial class TextsTests : IDisposable
{
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => Texts.Use(LanguageChoice.Spanish, _culture);

    [Theory]
    [InlineData(LanguageChoice.System, "es-MX", true)]
    [InlineData(LanguageChoice.System, "en-GB", false)]
    [InlineData(LanguageChoice.System, "fr-FR", false)]
    [InlineData(LanguageChoice.Spanish, "en-US", true)]
    [InlineData(LanguageChoice.English, "es-ES", false)]
    public void Language_IsTheChosenOne_OrElseThatOfWindows(LanguageChoice choice, string windows, bool isSpanish)
    {
        Texts.Use(choice, CultureInfo.GetCultureInfo(windows));

        Assert.Equal(isSpanish, Texts.IsSpanish);
    }

    [Theory]
    [InlineData("a", "a")]
    [InlineData("a|b", "a y b")]
    [InlineData("a|b|c", "a, b y c")]
    [InlineData("Git|IntelliJ", "Git e IntelliJ")]
    [InlineData("Git|IIS", "Git e IIS")]
    [InlineData("Git|Híbrido", "Git e Híbrido")]
    [InlineData("Git|Hielo", "Git y Hielo")]
    [InlineData("Git|iTunes", "Git y iTunes")]
    public void List_InSpanish(string names, string expected) => Assert.Equal(expected, Texts.List(names.Split('|')));

    [Fact]
    public void List_InEnglish()
    {
        Texts.Use(LanguageChoice.English, _culture);

        Assert.Equal("a and b", Texts.List(["a", "b"]));
        Assert.Equal("a, b, and c", Texts.List(["a", "b", "c"]));
        Assert.Equal("a, b, and 2 more", Texts.List(["a", "b", "c", "d"], shown: 2));
    }

    [Fact]
    public void Messages_AgreeInNumber()
    {
        static ProcessSnapshot Named(string name) => new() { Id = 1, StartTime = 1, ImageName = name, DisplayName = name };
        BatchReport one = new([], [Named("node")], CloseResult.Refused, []);
        BatchReport two = new([], [Named("node"), Named("bun")], CloseResult.Refused, []);

        Assert.Equal("Sigue abierto node. Windows no deja cerrarlo ni con permiso de administrador.", CloseMessages.Describe(one));
        Assert.Equal("Siguen abiertos node y bun. Windows no deja cerrarlos ni con permiso de administrador.", CloseMessages.Describe(two));

        ProcessSnapshot[] single = [Named("node")];
        ProcessSnapshot[] pair = [Named("node"), Named("bun")];
        Assert.Null(CloseMessages.AutoKillWarning([], "2 GB"));
        Assert.Equal("1 proceso pasa ya de 2 GB y se cerrará:\n    node\n\nLo que no hayas guardado se perderá.", CloseMessages.AutoKillWarning(single, "2 GB"));
        Assert.StartsWith("2 procesos pasan ya de 2 GB y se cerrarán:\n    node\n    bun\n", CloseMessages.AutoKillWarning(pair, "2 GB"));

        Texts.Use(LanguageChoice.English, _culture);
        Assert.StartsWith("1 process is already over 2 GB and will be closed:\n", CloseMessages.AutoKillWarning(single, "2 GB"));
        Assert.StartsWith("2 processes are already over 2 GB and will be closed:\n", CloseMessages.AutoKillWarning(pair, "2 GB"));
        Assert.Equal("node is still open. Windows won’t let you close it, even with administrator permission.", CloseMessages.Describe(one));
        Assert.Equal("node and bun are still open. Windows won’t let you close them, even with administrator permission.", CloseMessages.Describe(two));
    }

    [Fact]
    public void EverythingFixed_ChangesWithTheLanguage()
    {
        Texts.Use(LanguageChoice.English, _culture);

        Assert.Equal(["Home", "Processes", "Performance", "Connections", "Programs", "Cleanup", "Startup", "Services"], Sections.All.Select(s => s.Title));
        Assert.Equal("Settings", Sections.Find("settings").Title);
        Assert.Equal("Ctrl+Alt+Shift+K", SettingsViewModel.HotkeyNames[1]);
        Assert.Equal("81%", Format.Percent(81, _culture));
        Assert.Equal("With Windows", ServiceMessages.NameOf(StartMode.Automatic));
        Assert.Equal("1 program was installed.", WorkWords.Install.One);
        Assert.Contains("“About”", WingetOutput.OtherInstaller);
        Assert.Contains(CleanupCategory.All(new("temp", "local")), c => c.Name == "npm cache");
    }

    /// <summary>
    /// Un texto nuevo sin su otro idioma no falla solo: se vería en español con la app en inglés. Se busca en el código, donde
    /// un texto en español se reconoce por sus letras.
    /// </summary>
    [Fact]
    public void Code_HasNoTextInASingleLanguage()
    {
        var loose = new List<string>();
        foreach (string file in Sources("*.cs"))
        {
            string code = Pair().Replace(CodeOnly(File.ReadAllText(file)), "");
            foreach (Match match in Quoted().Matches(code).Where(m => SpanishLetter().IsMatch(m.Value))) loose.Add($"{Path.GetFileName(file)}: {match.Value}");
        }

        // El nombre de cada idioma va siempre en ese idioma.
        Assert.Equal(["SettingsViewModel.cs: \"Español\""], loose);
    }

    [Fact]
    public void Xaml_HasNoTextInASingleLanguage()
    {
        string[] names = ["Timonel", "CPU", "GPU", "Auto-Kill", "Zombie Finder"];

        Assert.Empty(Sources("*.xaml").SelectMany(f => LooseAttribute().Matches(File.ReadAllText(f))
            .Where(m => !names.Contains(m.Groups[1].Value)).Select(m => $"{Path.GetFileName(f)}: {m.Value}")));
    }

    [Fact]
    public void Pairs_MatchInPunctuationAndValues()
    {
        (string Spanish, string English)[] pairs =
        [
            .. Sources("*.cs").SelectMany(f => Pair().Matches(CodeOnly(File.ReadAllText(f)))).Concat(Sources("*.xaml").SelectMany(f => XamlPair().Matches(File.ReadAllText(f))))
                .Select(m => (m.Groups["es"].Value, m.Groups["en"].Value)),
        ];

        Assert.True(pairs.Length > 400, $"Solo se encuentran {pairs.Length}.");
        Assert.All(pairs, p =>
        {
            Assert.Equal(End(p.Spanish), End(p.English));
            Assert.Equal(Values(p.Spanish), Values(p.English));
            Assert.Equal(p.Spanish.Contains('?'), p.Spanish.Contains('¿'));
            Assert.DoesNotMatch(@"[«»¿¡áéíóúñ]|\w'\w", p.English);
            Assert.DoesNotMatch("[“”’]", p.Spanish);
            Assert.DoesNotMatch(@"\S  +\S", p.Spanish + "\n" + p.English);
        });

        static string End(string text) => text.Length > 0 && ".:…,?".Contains(text[^1]) ? text[^1..] : "";
        static string[] Values(string text) => [.. Hole().Matches(text).Select(m => m.Value).Distinct().Order(StringComparer.Ordinal)];
    }

    private static IEnumerable<string> Sources(string pattern, [CallerFilePath] string here = "") =>
        Directory.EnumerateFiles(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src"), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains(@"\obj\") && !f.Contains(@"\bin\"));

    private static string CodeOnly(string text) => Comment().Replace(text, "");

    // El interior de un literal, con sus huecos entre llaves, que pueden llevar otros literales dentro.
    private const string Body = @"(?:[^""\\{]|\\.|\{[^{}]*\})*";

    [GeneratedRegex(@"(?<![\w.])T\(\s*\$?""(?<es>" + Body + @")"",\s*\$?""(?<en>" + Body + @")""\s*\)")]
    private static partial Regex Pair();

    // Sin los que empiezan por @, que son rutas y expresiones regulares.
    [GeneratedRegex(@"(?<!@)\$?""" + Body + @"""")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\{controls:T Es='(?<es>[^']*)', En='(?<en>[^']*)'\}")]
    private static partial Regex XamlPair();

    [GeneratedRegex("""(?<![\w.:])(?:Text|Content|Header|PlaceholderText|Title|Message|OnContent|OffContent|\w+ButtonText|PrimaryName|SecondaryName|ToolTipService\.ToolTip|AutomationProperties\.Name)="([^"{]+)"|(?<=(?:On|Off)Content" Value=")Sí""")]
    private static partial Regex LooseAttribute();

    [GeneratedRegex("[áéíóúñÁÉÍÓÚÑ¿¡«»]")]
    private static partial Regex SpanishLetter();

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex Hole();

    [GeneratedRegex(@"^\s*//.*$", RegexOptions.Multiline)]
    private static partial Regex Comment();
}
