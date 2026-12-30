using FlaUI.Core.AutomationElements;

namespace Timonel.UiTests;

public sealed class DataTests
{
    /// <summary>Otro programa tiene cogidos los ajustes justo al abrir: se avisa, y lo que se cambie no los pisa.</summary>
    [Fact]
    public void SettingsThatCannotBeRead_AreAnnounced_AndKept()
    {
        FileStream? held = null;
        using var session = new AppSession(prepare: data => held = new FileStream(Path.Combine(data, "settings.json"), FileMode.Open, FileAccess.Read, FileShare.None));
        string before;
        using (held!)
        {
            session.Find("DataBar");
            AppSession.Until(() => session.HasText("los ajustes") || session.HasText("the settings"), "El aviso no dice qué no se leyó.");
            Assert.True(session.HasText("habías protegido") || session.HasText("you had protected"), "El aviso no dice que no hay nada protegido.");
            using var reader = new StreamReader(held!, leaveOpen: true);
            before = reader.ReadToEnd();
        }

        // Sin ajustes, el idioma es el de Windows: se busca por identificador y por posición.
        session.Open("settings");
        ComboBox language = session.Find("Language").AsComboBox();
        language.Select(2);
        AppSession.Until(() => language.SelectedItem?.Name == "English", "No se cambió el ajuste.");

        // El guardado va por otro hilo y no tiene nada que enseñar: se le da tiempo.
        Thread.Sleep(2000);
        Assert.Equal(before, File.ReadAllText(session.SettingsPath));
    }

    [Fact]
    public void SettingsThatCannotBeSaved_AreAnnounced_UntilTheyAre()
    {
        using var session = new AppSession();
        session.Open("settings");
        ComboBox language = session.Find("Language").AsComboBox();
        using (new FileStream(session.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            language.Select(2);
            AppSession.Until(() => session.HasText("No se ha podido guardar: los ajustes"), "No avisa de que no se guarda.");
        }

        language.Select(0);
        AppSession.Until(() => !session.HasText("No se ha podido guardar"), "El aviso sigue después de guardarse.");
    }

    /// <summary>El guardado va por otro hilo, y al salir nadie lo esperaba.</summary>
    [Fact]
    public void SettingChangedJustBeforeClosing_IsKept()
    {
        using var session = new AppSession();
        session.Open("settings");
        session.Find("Language").AsComboBox().Select(2);
        session.PressClose();

        Assert.Contains("\"English\"", File.ReadAllText(session.SettingsPath));
    }

    /// <summary>Con esto en los archivos, la app no volvía a abrirse, o fallaba al abrir el historial.</summary>
    [Fact]
    public void NullsInTheFiles_DoNotStopTheApp()
    {
        using var session = new AppSession("""{ "ProtectedPrograms": null, "DevPrograms": [null], "ExcludedUpdates": null }""", prepare: data =>
        {
            foreach (string name in new[] { "history", "updates", "services" }) File.WriteAllText(Path.Combine(data, name + ".json"), "[null]");
        });
        session.Open("processes");
        session.Find("More").AsButton().Invoke();
        session.Press("Historial de cierres", FlaUI.Core.Definitions.ControlType.MenuItem);
        AppSession.Until(() => session.HasText("Todavía no has cerrado"), "No abre el historial.");
    }
}
