using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

namespace Timonel.UiTests;

/// <summary>
/// La app compilada, abierta con una carpeta de datos propia y conducida con UI Automation, sin mover el ratón. Necesita
/// una sesión de escritorio.
/// </summary>
public sealed class AppSession : IDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly UIA3Automation _automation = new();
    private readonly FlaUI.Core.Application _app;
    private readonly string _data = Directory.CreateTempSubdirectory("timonel-ui").FullName;

    public AppSession()
    {
        var start = new ProcessStartInfo(AppPath) { UseShellExecute = false };
        start.Environment["TIMONEL_DATA"] = _data;
        _app = FlaUI.Core.Application.Launch(start);
        Window = _app.GetMainWindow(_automation, Timeout) ?? throw new InvalidOperationException("La ventana no se abrió.");
    }

    public Window Window { get; }

    public string HistoryPath => Path.Combine(_data, "history.json");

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

    public AutomationElement Find(string automationId) =>
        Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)), Timeout).Result
        ?? throw new InvalidOperationException($"No se encontró {automationId}.");

    public void Open(string section) => Find($"Nav_{section}").Patterns.SelectionItem.Pattern.Select();

    public static void Until(Func<bool> condition, string otherwise) =>
        Assert.True(Retry.WhileFalse(condition, Timeout, ignoreException: true).Result, otherwise);

    public void Dispose()
    {
        // Espera a que termine y, si no lo hace, lo mata.
        _app.Close();
        _app.Dispose();
        _automation.Dispose();
        Directory.Delete(_data, recursive: true);
    }
}
