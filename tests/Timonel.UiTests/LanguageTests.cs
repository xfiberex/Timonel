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
    /// Las barras de desplazamiento sacan sus nombres de Windows y no de la app. Sus botones solo existen un momento al abrir una
    /// página, así que se mira desde otro hilo mientras se cambia de una a otra. Cazarla
    /// es cuestión de suerte: en un equipo lento, con otros grupos a la vez, puede tardar bastante.
    /// </summary>
    [Fact]
    public async Task ScrollBars_FollowTheLanguageOfTheApp()
    {
        Window window = _session.Window;
        string[] names = [];
        Task watch = Task.Run(() => AppSession.Until(
            () => (names = [.. window.FindAllDescendants(cf => cf.ByControlType(ControlType.ScrollBar))
                .SelectMany(b => b.FindAllChildren()).Select(b => b.Properties.Name.ValueOrDefault ?? "").Where(n => n.Length > 0)]).Length > 0,
            "No aparece la barra de desplazamiento.",
            TimeSpan.FromSeconds(90)));
        while (!watch.IsCompleted)
        {
            _session.Open("settings");
            _session.Open("home");
        }

        await watch;
        Assert.All(names, n => Assert.Matches("(?i)increase|decrease|position", n));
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
