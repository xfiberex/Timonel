using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using Timonel.Core.Navigation;

namespace Timonel.UiTests;

/// <summary>
/// Abre la app compilada y la recorre con UI Automation, sin mover el ratón. Necesita una sesión de escritorio.
/// </summary>
public sealed class NavigationTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    private readonly UIA3Automation _automation = new();
    private readonly FlaUI.Core.Application _app;
    private readonly Window _window;

    public NavigationTests()
    {
        _app = FlaUI.Core.Application.Launch(new ProcessStartInfo(AppPath) { UseShellExecute = false });
        _window = _app.GetMainWindow(_automation, _timeout) ?? throw new InvalidOperationException("La ventana no se abrió.");
    }

    // tests\Timonel.UiTests\bin\<config>\<tfm> → la app con la misma configuración.
    private static string AppPath
    {
        get
        {
            var output = new DirectoryInfo(AppContext.BaseDirectory);
            string configuration = output.Parent!.Name;
            string repository = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
            return Directory.GetFiles(Path.Combine(repository, "src", "Timonel", "bin"), "Timonel.exe", SearchOption.AllDirectories)
                .Where(p => p.Contains($@"\{configuration}\", StringComparison.OrdinalIgnoreCase) && !p.Contains(@"\publish\"))
                .MaxBy(File.GetLastWriteTimeUtc)
                ?? throw new FileNotFoundException("Compila la app antes de lanzar los UI tests.");
        }
    }

    [Fact]
    public void EverySection_OpensItsPage()
    {
        foreach (Section section in Sections.All.Skip(1).Append(Sections.Home))
        {
            Find($"Nav_{section.Id}").Patterns.SelectionItem.Pattern.Select();

            bool opened = Retry.WhileFalse(
                () => _window.FindFirstDescendant(cf => cf.ByAutomationId("PageTitle"))?.Name == section.Title,
                _timeout, ignoreException: true).Result;
            Assert.True(opened, $"La sección {section.Title} no se abrió.");
        }
    }

    [Fact]
    public void Home_ShowsRealReadings()
    {
        foreach (string id in new[] { "CpuText", "MemoryText", "DriveText" })
        {
            bool hasValue = Retry.WhileFalse(() => Find(id).Name.EndsWith('%'), _timeout, ignoreException: true).Result;
            Assert.True(hasValue, $"{id} sigue sin valor.");
        }
    }

    public void Dispose()
    {
        _app.Close();
        _app.Dispose();
        _automation.Dispose();
    }

    private AutomationElement Find(string automationId) =>
        Retry.WhileNull(() => _window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)), _timeout).Result
        ?? throw new InvalidOperationException($"No se encontró {automationId}.");
}
