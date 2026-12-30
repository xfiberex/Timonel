using System.Collections.Concurrent;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

/// <summary>Lo que recibe un lector de pantalla y a lo que se llega con el teclado.</summary>
public sealed class AccessibilityTests : IDisposable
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

    /// <summary>Sin nada que coja el foco, lo que queda bajo el borde solo se vería con el ratón.</summary>
    [Theory]
    [InlineData("home")]
    [InlineData("performance")]
    public void Page_CanBeReached_OnlyWhenItDoesNotFit(string section)
    {
        _session.Open(section);
        AutomationElement page = _session.Find("PageScroll");
        _session.Window.Patterns.Transform.Pattern.Resize(500, 400);
        AppSession.Until(() => page.Patterns.Scroll.Pattern.VerticallyScrollable.Value && page.Properties.IsKeyboardFocusable.Value, "Con la ventana pequeña no se llega con el teclado.");
        if (section != "home") return;

        _session.Window.Patterns.Transform.Pattern.Resize(1100, 1000);
        AppSession.Until(() => !page.Patterns.Scroll.Pattern.VerticallyScrollable.Value && !page.Properties.IsKeyboardFocusable.Value, "Se para en ella sin nada que desplazar.");
    }
}
