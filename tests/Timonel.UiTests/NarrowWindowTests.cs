using FlaUI.Core.AutomationElements;

namespace Timonel.UiTests;

/// <summary>En la ventana más estrecha todo tiene que verse entero: nada avisa de que falta un botón.</summary>
public sealed class NarrowWindowTests : IDisposable
{
    private AppSession? _session;

    public void Dispose() => _session?.Dispose();

    [Theory]
    [InlineData("Spanish")]
    [InlineData("English")]
    public void Buttons_AndTabs_AllFit(string language)
    {
        // El botón de deshacer solo sale si un servicio sigue como lo dejó Timonel. De estos cambios de mentira cuadra uno, sea cual sea
        // el arranque de la cola de impresión en este equipo, y nadie lo pulsa.
        string[] modes = ["Automatic", "AutomaticDelayed", "Manual", "Disabled"];
        _session = new AppSession($$"""{ "Language": "{{language}}" }""", prepare: folder => File.WriteAllText(
            Path.Combine(folder, "services.json"),
            $"[{string.Join(",", modes.Select(m => $$"""{ "Name": "Spooler", "DisplayName": "", "Original": "Unknown", "Current": "{{m}}", "When": "2026-12-29T00:00:00Z" }"""))}]"));

        Open("processes", "ViewDevelopment");
        _session.AssertFitWhenNarrow("ViewAll", "ViewDevelopment", "ViewDetails", "ViewUsers", "Summary", "Search", "CloseProcess", "CloseAll", "More");
        Open("connections", "ViewConnections");
        _session.AssertFitWhenNarrow("ViewConnections", "ViewPorts", "ViewRemote", "Search", "Filter", "Measure");
        Open("cleanup", "TabLarge");
        _session.AssertFitWhenNarrow("FindLarge", "ChooseFolder", "OpenFolder", "Recycle");
        Open("startup");
        _session.AssertFitWhenNarrow("EnableStartup", "DisableStartup");
        Open("services", "ServicesAll");
        _session.AssertFitWhenNarrow("StartService", "StopService", "RestartService", "StartMode", "ServiceChanges");
    }

    private void Open(string section, string? tab = null)
    {
        // Estrecha, el menú está plegado y sus secciones no se encuentran.
        _session!.Window.Patterns.Transform.Pattern.Resize(1600, 900);
        _session.Open(section);
        if (tab is not null) _session.Find(tab).Patterns.SelectionItem.Pattern.Select();
    }
}
