using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;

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

    /// <summary>Todo lo que hay encima de una lista le quita sitio. En la ventana más pequeña tienen que verse tres filas enteras.</summary>
    [Fact]
    public void Lists_KeepThreeRows()
    {
        _session = new AppSession(prepare: folder =>
        {
            Create(folder, @"videos\boda.mp4", 120);
            Create(folder, @"videos\bautizo.mp4", 110);
        });

        AssertThreeRows("processes", "ViewDevelopment", "ProcessList");
        AssertThreeRows("connections", "ViewPorts", "ConnectionList");
        AssertThreeRows("services", "ServicesAll", "ServiceList");
        AssertThreeRows("startup", null, "StartupList");

        // Con el aviso de lo último que se hizo, que también ocupa sitio.
        Open("cleanup", "TabLarge");
        _session.Find("FindLarge").AsButton().Invoke();
        AppSession.Until(() => RowsOf("LargeList").Length == 2, "No encuentra los archivos.");
        RowsOf("LargeList")[0].Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("Recycle").IsEnabled, "No deja enviarlo a la papelera.");
        _session.Find("Recycle").AsButton().Invoke();
        _session.Press("Enviar a la papelera");
        AppSession.Until(() => _session.HasText("está en la papelera"), "No cuenta el resultado.");
        AssertThreeRows("cleanup", "TabLarge", "LargeList");
        Assert.True(_session.HasText("está en la papelera"), "Ya no está el aviso, y esta prueba no prueba lo que dice.");
    }

    /// <summary>Media frase no ayuda: si no cabe, el buscador dice «Buscar».</summary>
    [Fact]
    public void SearchHint_IsNeverCut()
    {
        _session = new AppSession();
        Open("processes", "ViewDevelopment");
        AppSession.Until(() => _session.HasText("Nombre, proyecto, PID o puerto"), "Con sitio no dice qué se puede buscar.");

        _session.Window.Patterns.Transform.Pattern.Resize(500, 400);
        AppSession.Until(() => _session.HasText("Buscar") && !_session.HasText("Nombre, proyecto"), "La ayuda se corta.");
    }

    private void AssertThreeRows(string section, string? tab, string list)
    {
        Open(section, tab);
        AppSession.Until(() => RowsOf(list).Length > 0, $"{list} no se llena.");
        _session!.Window.Patterns.Transform.Pattern.Resize(500, 400);

        // Más pequeña que la lista, la última fila se ve a medias: se mide con la primera.
        string found = "";
        bool fits = Retry.WhileFalse(
            () =>
            {
                double height = _session.Find(list).BoundingRectangle.Height, row = RowsOf(list)[0].BoundingRectangle.Height;
                found = $"{height} de alto para filas de {row}";
                return height >= 3 * row;
            },
            TimeSpan.FromSeconds(5), ignoreException: true).Result;
        Assert.True(fits, $"En {list} no caben tres filas: {found}.");
    }

    private AutomationElement[] RowsOf(string list) => _session!.Find(list).FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    private static void Create(string folder, string relative, int megabytes)
    {
        string path = Path.Combine(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using FileStream file = File.Create(path);
        file.SetLength(megabytes * 1024L * 1024);
    }

    private void Open(string section, string? tab = null)
    {
        // Estrecha, el menú está plegado y sus secciones no se encuentran.
        _session!.Window.Patterns.Transform.Pattern.Resize(1600, 900);
        _session.Open(section);
        if (tab is not null) _session.Find(tab).Patterns.SelectionItem.Pattern.Select();
    }
}
