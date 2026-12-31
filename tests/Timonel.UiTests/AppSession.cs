using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;
using Microsoft.Win32;

namespace Timonel.UiTests;

/// <summary>
/// La app compilada, abierta con una carpeta de datos propia y conducida con UI Automation, sin mover el ratón. Necesita
/// una sesión de escritorio.
/// </summary>
public sealed partial class AppSession : IDisposable
{
    private const uint CloseMessage = 0x10;

    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Sin esto, Windows le cuenta al proceso de pruebas otras medidas con la pantalla a más del 100 %, y una ventana que se cree al mínimo no
    /// lo está. Hay que decirlo antes de usar ninguna ventana.
    /// </summary>
    static AppSession() => _ = SetProcessDpiAwarenessContext(-4);

    private readonly UIA3Automation _automation = new();
    private readonly ProcessStartInfo _start = new(AppPath) { UseShellExecute = false };
    private FlaUI.Core.Application _app;

    /// <summary>Se guarda aparte: si la ventana ya no existe, preguntárselo a ella lanza, y al cerrar no puede fallar nada.</summary>
    private nint _window;

    private readonly string _data = Directory.CreateTempSubdirectory("timonel-ui").FullName;

    private readonly string _registry = $@"Software\Timonel.Tests\{Guid.NewGuid():N}";

    /// <param name="settings">Contenido de <c>settings.json</c> con el que arranca la app, o <c>null</c> para los de fábrica.</param>
    /// <param name="winget">Un winget de mentira. Sin él, la página Programas preguntaría al de verdad.</param>
    /// <param name="releases">Una carpeta que hace de GitHub. Sin ella no hay ninguna versión publicada.</param>
    /// <param name="traffic">Quien mide la red de mentira. Sin él corre el de verdad, que sin permiso no puede.</param>
    /// <param name="prepare">Se llama con la carpeta de datos antes de abrir la app.</param>
    public AppSession(string? settings = null, string? winget = null, string? traffic = null, string? releases = null, Action<string>? prepare = null)
    {
        // En un escritorio aparte la ventana no puede coger el foco, y UI Automation lo espera dos segundos en cada pulsación.
        _automation.NativeAutomation2.AutoSetFocus = 0;

        // El idioma se fija: los textos que buscan las pruebas no pueden depender del Windows en el que corran.
        JsonObject json = JsonNode.Parse(settings ?? "{}")!.AsObject();
        json.TryAdd("Language", "Spanish");
        File.WriteAllText(SettingsPath, json.ToJsonString());
        _start.Environment["TIMONEL_DATA"] = _data;
        _start.Environment["TIMONEL_WINGET"] = winget ?? Path.Combine(_data, "sin-winget.exe");
        _start.Environment["TIMONEL_REGISTRY"] = _registry;
        if (releases is not null) _start.Environment["TIMONEL_RELEASES"] = releases;
        if (traffic is not null) _start.Environment["TIMONEL_TRAFFIC"] = traffic;
        prepare?.Invoke(_data);
        Prepare(Registry.CurrentUser.CreateSubKey($@"{_registry}\user\Software\Microsoft\Windows\CurrentVersion\Run"));
        _app = FlaUI.Core.Application.Launch(_start);
        Process = Process.GetProcessById(_app.ProcessId);
        Leftovers.EndWithTheTests(Process);
        try
        {
            AttachWindow();
        }
        catch
        {
            // Sin sesión no hay quien llame a Dispose.
            Process.Kill();
            throw;
        }
    }

    private Window WaitForWindow() =>
        Retry.WhileNull(FindWindow, Timeout, ignoreException: true).Result ?? throw new InvalidOperationException("La ventana no se abrió.");

    /// <summary>
    /// La ventana de la app, por su clase. En un escritorio aparte, Windows añade a cada programa una ventana suya, y pedir la
    /// principal devolvía a veces esa.
    /// </summary>
    private Window? FindWindow() => _automation.GetDesktop()
        .FindFirstChild(cf => cf.ByProcessId(_app.ProcessId).And(cf.ByClassName("WinUIDesktopWin32WindowClass")))?.AsWindow();

    /// <summary>Un programa que se abriría con Windows, en una clave de prueba: la app no ve el registro de verdad.</summary>
    private static void Prepare(RegistryKey run)
    {
        using (run) run.SetValue("Prueba", Path.Combine(Environment.SystemDirectory, "notepad.exe"));
    }

    public Window Window { get; private set; }

    /// <summary>Lo que la app avisa a los lectores de pantalla desde ahora: textos que cambian y avisos sueltos.</summary>
    public ConcurrentQueue<string> Listen()
    {
        var heard = new ConcurrentQueue<string>();
        Window.RegisterAutomationEvent(
            _automation.EventLibrary.Element.LiveRegionChangedEvent, TreeScope.Descendants, (element, _) => heard.Enqueue(element.Properties.Name.ValueOrDefault ?? ""));
        Window.RegisterNotificationEvent(TreeScope.Subtree, (_, _, _, text, _) => heard.Enqueue(text));
        return heard;
    }

    public Process Process { get; private set; }

    /// <summary>El registro de prueba que la app toma por el de este usuario.</summary>
    public string UserRegistry => $@"{_registry}\user";

    /// <summary>La cierra y la abre como lo hace Windows al iniciar sesión. Puede que no enseñe ninguna ventana.</summary>
    public void RestartInBackground() => Restart("--background");

    /// <summary>La cierra y la abre otra vez, con la misma carpeta de datos.</summary>
    public void Restart()
    {
        Restart("");
        AttachWindow();
    }

    private void Restart(string argument)
    {
        _app.Kill();
        Process.WaitForExit();
        Process.Dispose();
        _app = FlaUI.Core.Application.Launch(StartWith(argument));
        Process = Process.GetProcessById(_app.ProcessId);
        Leftovers.EndWithTheTests(Process);
    }

    /// <summary>Vuelve a coger la ventana, cuando se ve.</summary>
    [MemberNotNull(nameof(Window))]
    public void AttachWindow()
    {
        Window = WaitForWindow();
        _window = Window.Properties.NativeWindowHandle.Value;
    }

    /// <summary>El menú de Windows que tenga abierto la app, que no cuelga de su ventana.</summary>
    public AutomationElement? Menu => _automation.GetDesktop().FindFirstChild(cf => cf.ByProcessId(_app.ProcessId).And(cf.ByClassName("#32768")));

    /// <summary>La abre otra vez, con la misma carpeta de datos.</summary>
    public Process LaunchAgain(string argument = "") => Process.Start(StartWith(argument))!;

    private ProcessStartInfo StartWith(string argument)
    {
        var start = new ProcessStartInfo(AppPath, argument) { UseShellExecute = false };
        foreach (string name in _start.Environment.Keys.Where(k => k.StartsWith("TIMONEL_", StringComparison.Ordinal))) start.Environment[name] = _start.Environment[name];
        return start;
    }

    /// <summary>Pulsa la X, sin esperar a nada, y espera a que termine.</summary>
    public void PressClose()
    {
        _ = PostMessage(_window, CloseMessage, 0, 0);
        Assert.True(Process.WaitForExit(10_000), "La app no se cierra.");
    }

    public string DataFolder => _data;

    public string HistoryPath => Path.Combine(_data, "history.json");

    public string SettingsPath => Path.Combine(_data, "settings.json");

    /// <summary>
    /// La app con la que se prueba: la compilada, o la que diga <c>TIMONEL_APP</c>, que es como <c>verify.ps1</c> prueba la
    /// nativa. Siempre en Debug: en Release no existen el winget, el registro ni la papelera de mentira, y las pruebas
    /// actuarían sobre este equipo.
    /// </summary>
    public static string AppPath
    {
        get
        {
            // tests\Timonel.UiTests\bin\<config>\<tfm>
            var output = new DirectoryInfo(AppContext.BaseDirectory);
            string configuration = output.Parent!.Name;
            string? chosen = Environment.GetEnvironmentVariable("TIMONEL_APP");
            if (configuration != "Debug" || chosen?.Contains(@"\Debug\", StringComparison.OrdinalIgnoreCase) == false)
                throw new InvalidOperationException("Los UI tests solo valen con la app en Debug: en Release tocaría el winget, el registro y la papelera de verdad.");
            if (chosen is not null) return chosen;

            string repository = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
            return Directory.GetFiles(Path.Combine(repository, "src", "Timonel", "bin"), "Timonel.exe", SearchOption.AllDirectories)
                .Where(p => p.Contains($@"\{configuration}\", StringComparison.OrdinalIgnoreCase) && !p.Contains(@"\publish\") && !p.Contains(@"\native\") && !p.Contains(@"\nativa\"))
                .MaxBy(File.GetLastWriteTimeUtc)
                ?? throw new FileNotFoundException("Compila la app antes de lanzar los UI tests.");
        }
    }

    /// <summary>Si la ventana cambia mientras se busca, UI Automation puede lanzar: se vuelve a intentar.</summary>
    public AutomationElement Find(string automationId) =>
        Retry.WhileNull(() => Window.FindFirstDescendant(cf => cf.ByAutomationId(automationId)), Timeout, ignoreException: true).Result
        ?? throw new InvalidOperationException($"No se encontró {automationId}.");

    /// <summary>Dónde empieza un elemento, cuando la página ha terminado de entrar: llega deslizándose.</summary>
    public Point PlaceOf(string id)
    {
        Point last = default;
        Until(
            () =>
            {
                Point now = Find(id).BoundingRectangle.Location;
                bool isStill = now == last && !now.IsEmpty;
                last = now;
                if (!isStill) Thread.Sleep(300);
                return isStill;
            },
            $"{id} no se queda quieto.");
        return last;
    }

    public AutomationElement[] Rows => Find("ProcessList").FindAllChildren(cf => cf.ByControlType(ControlType.ListItem));

    public void SearchFor(string text)
    {
        AutomationElement box = Find("Search");
        (box.FindFirstDescendant(cf => cf.ByControlType(ControlType.Edit)) ?? box).AsTextBox().Text = text;
    }

    /// <summary>Pulsa un botón o una opción de menú por su nombre, cuando aparezca.</summary>
    public void Press(string name, ControlType type = ControlType.Button)
    {
        AutomationElement? found = null;
        Until(
            () => (found = Window.FindAllDescendants(cf => cf.ByControlType(type))
                .FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) is not null,
            $"No aparece «{name}».");
        found!.Patterns.Invoke.Pattern.Invoke();
    }

    /// <summary>
    /// Espera el cuadro de Windows para elegir un archivo. Sus controles se buscan por número, que no cambia con el idioma.
    /// </summary>
    public AutomationElement FileDialog()
    {
        AutomationElement? dialog = null;
        Until(
            () => (dialog = Window.ModalWindows.FirstOrDefault(w => w.ClassName == "#32770")) is not null && Accept(dialog).IsEnabled,
            "No se abre el cuadro de archivos.");

        // Sigue preparándose un momento después de abrirse.
        Thread.Sleep(1000);
        return dialog!;
    }

    /// <summary>El botón que acepta un cuadro de archivos.</summary>
    public static Button Accept(AutomationElement dialog) => dialog.FindFirstChild(cf => cf.ByAutomationId("1"))!.AsButton();

    /// <summary>Todo el texto a la vista. Algunos elementos de WinUI no tienen nombre, y preguntarlo sin más lanza.</summary>
    public IEnumerable<string> Texts => Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Select(t => t.Properties.Name.ValueOrDefault ?? "");

    public bool HasText(string text) => Texts.Any(t => t.Contains(text, StringComparison.Ordinal));

    public void Open(string section) => Until(
        () =>
        {
            Find($"Nav_{section}").Patterns.SelectionItem.Pattern.Select();
            return true;
        },
        $"No se puede abrir {section}.");

    /// <summary>
    /// Cambia el tamaño y espera a que la página se haya colocado. Las medidas son a escala 100 %, como las de la app: al 125 %, el mínimo de
    /// la ventana son 625 píxeles.
    /// </summary>
    public void Resize(double width, double height)
    {
        double scale = GetDpiForWindow(_window) / 96.0;
        Window.Patterns.Transform.Pattern.Resize(width * scale, height * scale);
        Until(() => Math.Abs(Window.BoundingRectangle.Width - (width * scale)) < 20, "La ventana no cambia de tamaño.");
        Thread.Sleep(700);
    }

    /// <summary>
    /// Comprueba que la cabecera de una lista empieza y acaba donde sus filas: las casillas de elegir desplazan los nombres. Con cuatro
    /// anchos seguidos, porque WinUI redondea el de las filas a un múltiplo de 4, y con uno solo se puede acertar por casualidad.
    /// </summary>
    public void AssertHeaderIsAligned(AutomationElement row, string name, string lastHeader)
    {
        for (int width = 1100; width < 1104; width++)
        {
            Resize(width, 740);
            AutomationElement[] texts = Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text));
            AutomationElement[] cells = row.FindAllDescendants(cf => cf.ByControlType(ControlType.Text));
            (int Left, int Right) header = (texts.First(t => t.Name == "Nombre").BoundingRectangle.Left, texts.First(t => t.Name == lastHeader).BoundingRectangle.Right);
            (int Left, int Right) cell = (cells.First(t => t.Name == name).BoundingRectangle.Left, cells.Max(t => t.BoundingRectangle.Right));
            Assert.True(
                Math.Abs(header.Left - cell.Left) <= 1 && Math.Abs(header.Right - cell.Right) <= 1,
                $"Con {width} de ancho, la cabecera va de {header.Left} a {header.Right}, y las filas de {cell.Left} a {cell.Right}.");
        }
    }

    /// <summary>
    /// Estrecha la ventana al mínimo y comprueba que cada uno se ve entero, igual de ancho que con sitio de sobra, y que ninguno pisa a
    /// otro.
    /// </summary>
    public void AssertFitWhenNarrow(params string[] ids)
    {
        Window.Patterns.Transform.Pattern.Resize(1600, 900);
        Rectangle[] wide = [];
        Until(() => (wide = Places()).All(r => r.Width > 0), "No están todos.");
        Window.Patterns.Transform.Pattern.Resize(500, 400);

        string problem = "";
        bool fits = Retry.WhileFalse(() => (problem = Describe(Places())).Length == 0, TimeSpan.FromSeconds(5), ignoreException: true).Result;
        Assert.True(fits, problem);

        Rectangle[] Places() => [.. ids.Select(id => Find(id).BoundingRectangle)];

        string Describe(Rectangle[] narrow)
        {
            Rectangle window = Window.BoundingRectangle;
            for (int i = 0; i < ids.Length; i++)
            {
                // Solo encogen el buscador y el resumen.
                int least = ids[i] is "Search" or "Summary" ? 100 : wide[i].Width - 1;
                if (narrow[i].Width < least || narrow[i].Right > window.Right || narrow[i].Bottom > window.Bottom) return $"{ids[i]} no se ve entero.";
                int other = Array.FindIndex(narrow, i + 1, r => r.IntersectsWith(narrow[i]));
                if (other >= 0) return $"{ids[i]} y {ids[other]} se pisan.";
            }

            return "";
        }
    }

    /// <param name="condition">Lo que tiene que llegar a cumplirse.</param>
    /// <param name="otherwise">Qué decir si no llega.</param>
    /// <param name="patience">Cuánto esperar, si no basta con <see cref="Timeout"/>.</param>
    public static void Until(Func<bool> condition, string otherwise, TimeSpan? patience = null) =>
        Assert.True(Retry.WhileFalse(condition, patience ?? Timeout, ignoreException: true).Result, otherwise);

    public void Dispose()
    {
        // Como con la X, y a la ventana de la app: FlaUI cierra la principal, que en un escritorio aparte puede ser otra. Si no
        // termina, porque tiene la bandeja encendida o una pregunta abierta, se mata.
        if (!Process.HasExited)
        {
            _ = PostMessage(_window, CloseMessage, 0, 0);
            if (!Process.WaitForExit(File.ReadAllText(SettingsPath).Contains("\"KeepInTray\"") ? 500 : 5000)) Process.Kill();
        }

        Process.WaitForExit();
        Process.Dispose();
        _app.Dispose();
        _automation.Dispose();
        Directory.Delete(_data, recursive: true);
        Registry.CurrentUser.DeleteSubKeyTree(_registry, throwOnMissingSubKey: false);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetProcessDpiAwarenessContext(nint context);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, uint message, nint wParam, nint lParam);
}
