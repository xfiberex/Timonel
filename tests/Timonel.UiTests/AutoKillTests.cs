using System.Diagnostics;
using System.Text.Json;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>
/// Encender el Auto-Kill, que cierra sin preguntar: como en <see cref="DevelopmentTests"/>, lo de fábrica va protegido, y
/// aquí ninguna prueba acepta la pregunta.
/// </summary>
public sealed class AutoKillTests
{
    private const string VictimName = "timonel-glotona";

    [Fact]
    public void Limit_CanBeSetWithTheSwitchOff()
    {
        using var session = new AppSession();
        session.Open("settings");
        var box = session.Find("AutoKillMegabytes");
        Assert.True(box.IsEnabled);

        session.Find("AutoKillMegabytes").FindFirstDescendant(cf => cf.ByAutomationId("DownSpinButton"))!.Patterns.Invoke.Pattern.Invoke();

        AppSession.Until(() => File.ReadAllText(session.SettingsPath).Contains("\"AutoKillMegabytes\": 1792"), "No se guardó el límite.");
        Assert.DoesNotContain("\"AutoKill\": true", File.ReadAllText(session.SettingsPath));
    }

    [Fact]
    public void TurningItOn_SaysWhatItWouldClose_AndCancelLeavesItOff()
    {
        // Una copia de PowerShell que ocupa unos 300 MB. La carpeta de trabajo es lo que la nombra en la pregunta.
        string folder = Directory.CreateTempSubdirectory("timonel-glotona").FullName;
        string project = Directory.CreateDirectory(Path.Combine(folder, "proyecto-glotona")).FullName;
        string path = Path.Combine(folder, VictimName + ".exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"), path);
        using Process victim = Process.Start(new ProcessStartInfo(
            path, "-NoProfile -NonInteractive -c \"$b = New-Object byte[] 300MB; for ($i = 0; $i -lt $b.Length; $i += 4096) { $b[$i] = 1 }; Start-Sleep 120\"")
        {
            WorkingDirectory = project,
            CreateNoWindow = true,
            UseShellExecute = false,
        })!;
        try
        {
            AppSession.Until(
                () =>
                {
                    victim.Refresh();
                    return victim.WorkingSet64 > 300L * 1024 * 1024;
                },
                "La víctima no llega a ocupar la memoria.");
            using var session = new AppSession(JsonSerializer.Serialize(new
            {
                DevPrograms = new[] { VictimName },
                ProtectedPrograms = DevelopmentTests.FactoryPrograms(),
                AutoKillMegabytes = 256,
            }));
            session.Open("settings");
            var toggle = session.Find("AutoKill").Patterns.Toggle.Pattern;

            toggle.Toggle();
            AppSession.Until(() => session.HasText("proyecto-glotona"), "La pregunta no dice qué se cerraría.");
            Assert.DoesNotContain("\"AutoKill\": true", File.ReadAllText(session.SettingsPath));
            session.Press("Cancelar");

            AppSession.Until(() => toggle.ToggleState.Value == ToggleState.Off, "El interruptor no vuelve a apagado.");

            // Más que el intervalo de la vigilancia, por si hubiera arrancado.
            Thread.Sleep(TimeSpan.FromSeconds(7));
            Assert.DoesNotContain("\"AutoKill\": true", File.ReadAllText(session.SettingsPath));
            Assert.False(victim.HasExited, "Se cerró.");
        }
        finally
        {
            if (!victim.HasExited) victim.Kill();
            victim.WaitForExit();
            Directory.Delete(folder, recursive: true);
        }
    }
}
