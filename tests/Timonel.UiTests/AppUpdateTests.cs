using System.Security.Cryptography;
using FlaUI.Core.AutomationElements;

namespace Timonel.UiTests;

/// <summary>Con una carpeta que hace de GitHub y, de instalador, un programa de Windows que no hace nada.</summary>
public sealed class AppUpdateTests : IDisposable
{
    private readonly string _releases = Directory.CreateTempSubdirectory("timonel-releases").FullName;
    private readonly AppSession _session;

    public AppUpdateTests()
    {
        const string Name = "Timonel-Setup-99.0.0.exe", Folder = "https://github.com/xfiberex/Timonel/releases/download/v99.0.0/";
        File.Copy(Path.Combine(Environment.SystemDirectory, "whoami.exe"), Path.Combine(_releases, Name));
        WriteHash(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(_releases, Name)))));
        File.WriteAllText(Path.Combine(_releases, "latest.json"), $$"""
            { "tag_name": "v99.0.0", "body": "Ahora vuela.\n\n## English\n\nNow it flies.",
              "assets": [{ "browser_download_url": "{{Folder}}{{Name}}" }, { "browser_download_url": "{{Folder}}{{Name}}.sha256" }] }
            """);
        _session = new AppSession(releases: _releases);
        _session.Open("settings");
        Assert.StartsWith("Versión ", _session.Find("AppVersion").Name);
        _session.Find("CheckAppUpdate").AsButton().Invoke();
        AppSession.Until(() => _session.HasText("Puedes actualizar a la 99.0.0."), "No encuentra la versión nueva.");
    }

    public void Dispose()
    {
        _session.Dispose();
        Directory.Delete(_releases, recursive: true);
    }

    [Fact]
    public void NewVersion_ShowsItsNotes_RunsItsSetupAndCloses()
    {
        AppSession.Until(() => _session.HasText("Hay una versión nueva de Timonel: 99.0.0"), "La ventana no avisa.");
        _session.Find("ShowUpdate").AsButton().Invoke();
        AppSession.Until(() => _session.Find("UpdateNotes").Name == "Ahora vuela.", "No enseña qué cambia.");
        PressUpdate();

        Assert.True(_session.Process.WaitForExit(AppSession.Timeout), "Timonel no se cierra para dejar paso al instalador.");
    }

    [Fact]
    public void TamperedSetup_IsNotRun_AndTheAppStaysOpen()
    {
        WriteHash(new string('0', 64));
        _session.Find("UpdateApp").AsButton().Invoke();
        AppSession.Until(() => _session.Find("UpdateNotes").Name.Length > 0, "No se abre.");
        PressUpdate();

        AppSession.Until(() => _session.HasText("no es el que se publicó"), "No explica por qué no lo instala.");
        Assert.False(_session.Process.HasExited);
        Assert.False(Directory.Exists(Path.Combine(_session.DataFolder, "update")), "El instalador rechazado sigue en el disco.");
        _session.Press("Ahora no");
    }

    /// <summary>El del diálogo: detrás, en Ajustes, hay otro que se llama igual.</summary>
    private void PressUpdate() => _session.Find("PrimaryButton").AsButton().Invoke();

    private void WriteHash(string hash) => File.WriteAllText(Path.Combine(_releases, "Timonel-Setup-99.0.0.exe.sha256"), hash);
}
