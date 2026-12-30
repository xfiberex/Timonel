using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>Lo que recibe un lector de pantalla y a lo que se llega con el teclado.</summary>
public sealed partial class AccessibilityTests : IDisposable
{
    private readonly AppSession _session = new();

    public void Dispose() => _session.Dispose();

    /// <summary>Un error escrito en la página no se oye si nadie avisa: habría que ir a buscarlo.</summary>
    [Fact]
    public void Errors_AreAnnounced_WithoutMovingTheFocus()
    {
        _session.Open("settings");
        ConcurrentQueue<string> heard = _session.Listen();
        _session.Find("ProgramBox").AsTextBox().Text = "svchost.exe";
        _session.Find("AddProgram").AsButton().Invoke();
        AppSession.Until(() => heard.Any(t => t.Contains("Windows", StringComparison.Ordinal)), "No avisa de que ese programa no vale.");

        // Aquí no hay winget, y lo dice la barra de error.
        _session.Open("programs");
        AppSession.Until(() => heard.Any(t => t.Contains("winget", StringComparison.Ordinal) && t.Contains("Microsoft Store", StringComparison.Ordinal)), "No avisa de que falta winget.");
    }

    [Fact]
    public void Groups_SayWhetherTheyAreOpen()
    {
        _session.Open("processes");
        _session.Find("ViewUsers").Patterns.SelectionItem.Pattern.Select();
        AppSession.Until(() => _session.Rows.Any(r => r.Name.Contains("), plegado, ", StringComparison.Ordinal)), "Los usuarios no dicen que están plegados.");

        ConcurrentQueue<string> heard = _session.Listen();
        _session.Press("Desplegar");
        AppSession.Until(() => heard.Any(t => t.EndsWith("), desplegado", StringComparison.Ordinal)), "No avisa al desplegar.");
        AppSession.Until(() => _session.Rows.Any(r => r.Name.Contains(", dentro de ", StringComparison.Ordinal)), "Los de dentro no dicen de quién son.");
    }

    [Fact]
    public void Charts_TellTheirValues_AndTakeTheFocus()
    {
        _session.Open("performance");
        AutomationElement cpu = _session.Find("ChartCpu"), network = _session.Find("ChartNetwork");
        AppSession.Until(() => cpu.Name.StartsWith("Gráfica de CPU, últimos dos minutos: ahora ", StringComparison.Ordinal) && cpu.Name.Contains(", máximo ", StringComparison.Ordinal), "La de CPU no dice sus valores.");
        Assert.Matches("Recibe: ahora .*/s\\. Envía: ahora .*/s", network.Name);
        Assert.True(cpu.Properties.IsKeyboardFocusable.Value);
    }

    [Theory]
    [InlineData("home", 3)]
    [InlineData("performance", 4)]
    public void Cards_CanBeReachedByHeadings(string section, int least)
    {
        _session.Open(section);
        AppSession.Until(
            () => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Count(t => t.Properties.HeadingLevel.ValueOrDefault == HeadingLevel.Level2) >= least,
            "Las tarjetas no tienen encabezado.");
    }

    [Fact]
    public void Settings_ExplainThemselves_AndTellTheirErrors()
    {
        _session.Open("settings");
        string[] ids = ["Language", "KeepInTray", "OpenWithWindows", "ProgramBox", "ZombieFinder", "AutoKill", "Hotkey", "SilentUpdates", "SinglePermission", "NotifyUpdates", "CheckForNewVersion"];
        string[] help = [.. ids.Select(Help)];
        Assert.All(help, h => Assert.True(h.Length > 30, "Algún ajuste no dice para qué es."));
        Assert.Equal(help.Length, help.Distinct().Count());
        Assert.StartsWith("Cierra sin preguntar", Help("AutoKill"));

        _session.Find("ProgramBox").AsTextBox().Text = "svchost.exe";
        _session.Find("AddProgram").AsButton().Invoke();
        AppSession.Until(() => Help("ProgramBox").StartsWith("Windows depende de él", StringComparison.Ordinal) && Help("ProgramBox").EndsWith(help[3], StringComparison.Ordinal), "El campo no dice su error.");

        // WinUI escribe el máximo en el nombre del cuadro, y con siete cifras lo hacía en notación científica.
        string[] limit = [.. _session.Find("AutoKillMegabytes").FindAllDescendants().Select(e => e.Properties.Name.ValueOrDefault ?? "")];
        Assert.Contains(limit, n => n.Contains("262144", StringComparison.Ordinal));
        Assert.DoesNotContain(limit, n => n.Contains("e+", StringComparison.Ordinal));

        string Help(string id) => _session.Find(id).Properties.HelpText.ValueOrDefault ?? "";
    }

    [Fact]
    public void RepeatedButtons_SayWhatTheyActOn()
    {
        _session.Open("settings");
        foreach (string program in new[] { "miapi", "otra" })
        {
            _session.Find("ProgramBox").AsTextBox().Text = program + ".exe";
            _session.Find("AddProgram").AsButton().Invoke();
            AppSession.Until(() => _session.Texts.Contains(program), "No se añade.");
        }

        _session.Press("Quitar miapi", ControlType.Hyperlink);
        AppSession.Until(() => !_session.Texts.Contains("miapi") && _session.Texts.Contains("otra"), "No quita el que dice.");
    }

    /// <summary>Sin nada que coja el foco, lo que queda bajo el borde solo se vería con el ratón.</summary>
    [Fact]
    public void Page_CanBeReached_OnlyWhenItDoesNotFit()
    {
        _session.Open("performance");
        Resize(500, 480);
        AppSession.Until(() => IsScrollable && IsFocusable, "Con la ventana pequeña no se llega con el teclado.");

        // Estrecha, el menú se pliega y sus secciones no se encuentran: se cambia con sitio. Inicio cabe entero también en la más pequeña.
        Resize(1100, 740);
        _session.Open("home");
        AppSession.Until(() => _session.Find("PageTitle").Name == "Inicio", "No se abre Inicio.");
        Resize(500, 480);
        AppSession.Until(() => !IsScrollable && !IsFocusable, "Se para en ella sin nada que desplazar.");
    }

    /// <summary>
    /// Cambia el tamaño y espera a que la página se haya colocado. Las medidas son a escala 100 %, como el mínimo de la ventana: al 125 %,
    /// Windows no la deja bajar de 625 píxeles.
    /// </summary>
    private void Resize(int width, int height)
    {
        double scale = GetDpiForWindow(_session.Window.Properties.NativeWindowHandle.Value) / 96.0;
        _session.Window.Patterns.Transform.Pattern.Resize(width * scale, height * scale);
        AppSession.Until(() => Math.Abs(_session.Window.BoundingRectangle.Width - width * scale) < 20, "La ventana no cambia de tamaño.");
        Thread.Sleep(700);
    }

    private bool IsScrollable => _session.Find("PageScroll").Patterns.Scroll.Pattern.VerticallyScrollable.Value;

    private bool IsFocusable => _session.Find("PageScroll").Properties.IsKeyboardFocusable.Value;

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint window);
}
