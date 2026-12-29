using System.Globalization;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Timonel.Core.Navigation;
using Timonel.Core.Text;

namespace Timonel.UiTests;

public sealed class LanguageTests : IDisposable
{
    private readonly AppSession _session = new("""{ "Language": "English" }""");

    public void Dispose()
    {
        _session.Dispose();
        Texts.Use(LanguageChoice.Spanish, CultureInfo.InvariantCulture);
    }

    /// <summary>En estas secciones todo lo escribe Timonel. En las demás hay nombres de programas y servicios, que van en el idioma de Windows.</summary>
    [Fact]
    public void English_ReachesEverySection()
    {
        Texts.Use(LanguageChoice.English, CultureInfo.InvariantCulture);
        foreach (Section section in Sections.All.Append(Sections.Settings))
        {
            _session.Open(section.Id);
            AppSession.Until(() => _session.Find("PageTitle").Name == section.Title, $"La sección {section.Title} no está en inglés.");
            if (section.Id is "processes" or "connections" or "startup" or "services") continue;

            string[] names = [];
            AppSession.Until(
                () => (names = [.. _session.Window.FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault ?? "")]).Length > 0,
                $"No se puede leer {section.Title}.");
            Assert.DoesNotContain(names, n => n != "Español" && n.IndexOfAny([.. "áéíóúñ¿¡«»"]) >= 0);
        }
    }

    /// <summary>
    /// WinUI trae textos propios, como los botones de las barras de desplazamiento o el tipo de cada control que dice un lector de
    /// pantalla, y los saca del idioma del proceso. Se mira el tipo, que está siempre.
    /// </summary>
    [Fact]
    public void TextsOfWinUI_FollowTheLanguageOfTheApp()
    {
        using var spanish = new AppSession();

        Assert.Equal("list item", _session.Find("Nav_home").Properties.LocalizedControlType.Value);
        Assert.Equal("elemento de lista", spanish.Find("Nav_home").Properties.LocalizedControlType.Value);
    }

    [Fact]
    public void Language_CanBeChanged_AndIsSaved()
    {
        _session.Open("settings");
        ComboBox box = _session.Find("Language").AsComboBox();
        Assert.Equal("English", box.SelectedItem?.Name);

        box.Select(1);
        AppSession.Until(() => File.ReadAllText(_session.SettingsPath).Contains("Spanish"), "No se guardó.");
        Assert.Equal("Settings", _session.Find("PageTitle").Name);
    }
}
