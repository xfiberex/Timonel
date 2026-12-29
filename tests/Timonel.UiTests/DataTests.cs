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
}
