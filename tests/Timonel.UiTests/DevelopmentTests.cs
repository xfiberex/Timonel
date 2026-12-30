using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Timonel.Core.Processes;

namespace Timonel.UiTests;

/// <summary>
/// Cierres en lote y atajo, contra procesos propios. «Cerrar todos» y el atajo cierran de verdad todo lo de desarrollo, y
/// quien lanza estas pruebas tiene el suyo abierto: la app arranca con todos los ejecutables de fábrica protegidos, y el
/// único que queda es una copia de <c>ping.exe</c> con un nombre que nadie más usa.
/// </summary>
public sealed partial class DevelopmentTests : IDisposable
{
    private const string VictimName = "timonel-victima";
    private const uint HotkeyMessage = 0x0312, CloseMessage = 0x10;

    private readonly string _folder = Directory.CreateTempSubdirectory("timonel-victimas").FullName;
    private readonly List<Process> _victims = [];
    private readonly Taskbar _taskbar = new();
    private readonly AppSession _session;

    public DevelopmentTests()
    {
        string victim = Path.Combine(_folder, VictimName + ".exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), victim);
        for (int i = 0; i < 2; i++)
        {
            string project = Directory.CreateDirectory(Path.Combine(_folder, $"proyecto-{i}")).FullName;
            _victims.Add(Process.Start(new ProcessStartInfo(victim, "-n 120 127.0.0.1")
            {
                WorkingDirectory = project,
                CreateNoWindow = true,
                UseShellExecute = false,
            })!);
        }

        _session = new AppSession(JsonSerializer.Serialize(new
        {
            DevPrograms = new[] { VictimName },
            ProtectedPrograms = FactoryPrograms(),
            Hotkey = true,
            KeepInTray = true,
        }));
        _session.Open("processes");
        _session.Find("ViewDevelopment").Patterns.SelectionItem.Pattern.Select();

        // La lista solo crea las filas que caben: con muchos procesos de desarrollo abiertos, estas quedarían fuera.
        _session.SearchFor(VictimName);
    }

    /// <summary>Todos los de fábrica, con las versiones de Python que haya abiertas: lo que hay que proteger para no cerrar nada ajeno.</summary>
    internal static string[] FactoryPrograms() =>
        [.. DevPrograms.BuiltIn
            .Union(Process.GetProcesses().Select(p => p.ProcessName).Where(n => n.StartsWith("python", StringComparison.OrdinalIgnoreCase)))];

    private AutomationElement[] VictimRows => [.. _session.Rows.Where(r => r.Name.Contains(VictimName))];

    public void Dispose()
    {
        _session.Dispose();
        _taskbar.Dispose();
        foreach (Process victim in _victims)
        {
            if (!victim.HasExited) victim.Kill();
            victim.WaitForExit();
            victim.Dispose();
        }

        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void SelectedProcesses_AreToldApartByProject_AndClosedTogether()
    {
        AppSession.Until(() => VictimRows.Length == 2, "No salen los dos procesos.");
        Assert.All(VictimRows, r => Assert.StartsWith("proyecto-", r.Name));

        foreach (AutomationElement row in VictimRows) row.Patterns.SelectionItem.Pattern.AddToSelection();
        AppSession.Until(() => _session.Find("CloseProcess").Name == "Finalizar 2", "El botón no cuenta los elegidos.");

        // La selección múltiple tiene que aguantar los refrescos.
        Thread.Sleep(TimeSpan.FromSeconds(5));
        Assert.Equal("Finalizar 2", _session.Find("CloseProcess").Name);

        _session.Find("CloseProcess").AsButton().Invoke();
        AssertEnterCancels();
        _session.Press("Cerrar 2 procesos");
        AppSession.Until(() => _victims.All(v => v.HasExited), "No se cerraron los dos.");
        AppSession.Until(() => File.ReadAllText(_session.HistoryPath).Contains("\"Batch\""), "El historial no dice que fue en lote.");
    }

    [Fact]
    public void CloseAll_AsksFirst_AndLeavesProtectedOnesAlone()
    {
        AppSession.Until(() => VictimRows.Length == 2, "No salen los dos procesos.");
        _session.Find("CloseAll").AsButton().Invoke();
        AssertEnterCancels();
        _session.Press("Cancelar");
        Thread.Sleep(500);
        Assert.All(_victims, v => Assert.False(v.HasExited));

        _session.Find("CloseAll").AsButton().Invoke();
        AppSession.Until(
            () => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)).Any(t => t.Name.StartsWith("Se cerrarán 2 procesos", StringComparison.Ordinal)),
            "La pregunta no dice que son solo los dos sin proteger.");
        _session.Press("Cerrar 2 procesos");
        AppSession.Until(() => _victims.All(v => v.HasExited), "No se cerraron los dos.");
        AppSession.Until(() => File.ReadAllText(_session.HistoryPath).Contains("\"Batch\""), "No quedó en el historial.");
        Assert.DoesNotContain("node.exe", File.ReadAllText(_session.HistoryPath));
    }

    /// <summary>El foco nace en el botón por defecto, que es el que pulsa Intro. En un escritorio aparte no llegan las teclas de verdad.</summary>
    private void AssertEnterCancels() => AppSession.Until(
        () => _session.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Button)).Single(b => b.Name == "Cancelar").Properties.HasKeyboardFocus.Value,
        "Intro cerraría los procesos nada más abrirse la pregunta.");

    /// <summary>Para eso está la bandeja: el atajo sigue funcionando con la ventana cerrada.</summary>
    [Fact]
    public void Hotkey_WarnsFirst_AndClosesOnTheSecondPress()
    {
        AppSession.Until(() => VictimRows.Length == 2, "No salen los dos procesos.");
        nint window = _session.Window.Properties.NativeWindowHandle.Value;

        AppSession.Until(() => _taskbar.HasIcon(window), "No pone el icono.");
        Assert.True(PostMessage(window, CloseMessage, 0, 0));
        AppSession.Until(() => !IsWindowVisible(window), "La X no la esconde.");

        // Directamente a la ventana: pulsar las teclas de verdad iría a parar a lo que tenga delante el usuario.
        Assert.True(PostMessage(window, HotkeyMessage, 1, 0));
        Thread.Sleep(1500);
        Assert.All(_victims, v => Assert.False(v.HasExited, "Se cerró con una sola pulsación."));

        // El aviso cuelga del icono de la bandeja, que Windows rechaza entero si algo de la petición no le gusta.
        Assert.True(_taskbar.HasIcon(window));
        if (!_taskbar.IsReal) Assert.Matches("^Cerrar todo lo de desarrollo: Pulsa otra vez .* para cerrar 2 procesos", _taskbar.NoticeOf(window));

        Assert.True(PostMessage(window, HotkeyMessage, 1, 0));
        AppSession.Until(() => _victims.All(v => v.HasExited), "No se cerraron con la segunda.");
        AppSession.Until(() => File.ReadAllText(_session.HistoryPath).Contains("\"Hotkey\""), "El historial no dice que fue el atajo.");
    }

    [Fact]
    public void Settings_RejectCriticalPrograms_AndSaveTheOthers()
    {
        _session.Open("settings");
        _session.Find("ProgramBox").AsTextBox().Text = "svchost.exe";
        _session.Find("AddProgram").AsButton().Invoke();
        AppSession.Until(() => _session.Texts.Any(t => t.StartsWith("Windows depende de él", StringComparison.Ordinal)), "No explica por qué no se añade.");

        _session.Find("ProgramBox").AsTextBox().Text = "MiApi.exe";
        _session.Find("AddProgram").AsButton().Invoke();
        AppSession.Until(() => File.ReadAllText(_session.SettingsPath).Contains("\"miapi\""), "No se guardó.");
        AppSession.Until(() => _session.Texts.Contains("miapi"), "No sale en la lista.");
    }

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);
}

/// <summary>El atajo ya ocupado por otro programa, que aquí es la propia prueba.</summary>
public sealed partial class HotkeyConflictTests
{
    [Fact]
    public void TakenHotkey_IsExplainedInSettings()
    {
        // Ctrl+Alt+F12. Si ya lo tiene alguien, sirve igual: lo que se prueba es que esté ocupado.
        bool mine = RegisterHotKey(0, 1, 3, 0x7B);
        try
        {
            using var session = new AppSession("""{ "Hotkey": true, "HotkeyChoice": "CtrlAltF12" }""");
            session.Open("settings");
            AppSession.Until(() => session.Find("HotkeyError").Name.Contains("Ctrl+Alt+F12"), "No avisa de que está ocupado.");
        }
        finally
        {
            if (mine) UnregisterHotKey(0, 1);
        }
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint window, int id);
}
