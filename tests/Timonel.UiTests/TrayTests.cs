using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Timonel.UiTests;

public sealed partial class TrayTests : IDisposable
{
    private const string Kept = """{ "KeepInTray": true }""";
    private const uint CloseMessage = 0x10, IconMessage = 0x8001, KeyDown = 0x100;
    private const nint UpKey = 0x26, EnterKey = 0x0D;
    private const nint Selected = 0x10400, ContextMenu = 0x1007B;

    private readonly Taskbar _taskbar = new();
    private AppSession? _session;

    public void Dispose()
    {
        _session?.Dispose();
        _taskbar.Dispose();
    }

    [Fact]
    public void ClosingTheWindow_HidesIt_AndTheIconBringsItBack()
    {
        nint window = Start(Kept);
        AppSession.Until(() => _taskbar.HasIcon(window), "No pone el icono al abrir.");

        Hide(window);
        Assert.False(_session!.Process.HasExited);

        Assert.True(PostMessage(window, IconMessage, 0, Selected));
        AppSession.Until(() => IsWindowVisible(window), "El icono no enseña la ventana.");
        AppSession.Until(() => _session.Find("CpuText").Name.EndsWith('%'), "Al volver no sigue leyendo.");
    }

    [Fact]
    public void ExitInTheMenu_ClosesForGood()
    {
        nint window = Start(Kept);
        AppSession.Until(() => _taskbar.HasIcon(window), "No pone el icono al abrir.");
        Hide(window);

        Assert.True(PostMessage(window, IconMessage, 0, ContextMenu));
        AutomationElement? menu = null;
        AppSession.Until(() => (menu = _session!.Menu)?.FindAllDescendants(cf => cf.ByControlType(ControlType.MenuItem)).Length == 2, "No sale el menú.");
        Assert.Equal(["Abrir Timonel", "Salir"], menu!.FindAllDescendants(cf => cf.ByControlType(ControlType.MenuItem)).Select(i => i.Name));

        // Con las teclas: UI Automation pulsa los menús clásicos con el ratón, que en un escritorio aparte no llega. La flecha
        // hacia arriba va al último.
        nint handle = menu.Properties.NativeWindowHandle.Value;
        Assert.True(PostMessage(handle, KeyDown, UpKey, 0));
        Assert.True(PostMessage(handle, KeyDown, EnterKey, 0));

        AppSession.Until(() => _session!.Process.HasExited, "Salir no cierra.");
        AppSession.Until(() => !_taskbar.HasIcon(window), "Deja un icono fantasma.");
    }

    [Fact]
    public void WithoutTheSetting_ClosingCloses_AndTurningItOnPlacesTheIcon()
    {
        nint window = Start("{}");
        Assert.False(_taskbar.HasIcon(window));

        _session!.Open("settings");
        AutomationElement keep = _session.Find("KeepInTray");
        keep.Patterns.Toggle.Pattern.Toggle();
        AppSession.Until(() => _taskbar.HasIcon(window) && File.ReadAllText(_session.SettingsPath).Contains("\"KeepInTray\": true"), "Encenderlo no pone el icono, o no se guarda.");
        keep.Patterns.Toggle.Pattern.Toggle();
        AppSession.Until(() => !_taskbar.HasIcon(window), "Apagarlo no quita el icono.");

        Assert.True(PostMessage(window, CloseMessage, 0, 0));
        AppSession.Until(() => _session.Process.HasExited, "Apagado, la X no cierra.");
    }

    [Fact]
    public void OpeningItAgain_ShowsTheOneAlreadyRunning()
    {
        nint window = Start(Kept);
        AppSession.Until(() => _taskbar.HasIcon(window), "No pone el icono al abrir.");
        Hide(window);

        using Process second = _session!.LaunchAgain();
        Assert.True(second.WaitForExit(AppSession.Timeout), "Quedan dos abiertos.");
        Assert.Equal(0, second.ExitCode);
        AppSession.Until(() => IsWindowVisible(window), "No enseña el que ya estaba.");
    }

    [Fact]
    public void Icon_ComesBack_WhenExplorerRestarts()
    {
        nint window = Start(Kept);
        AppSession.Until(() => _taskbar.HasIcon(window), "No pone el icono al abrir.");

        _taskbar.Forget();
        Assert.True(PostMessage(window, RegisterWindowMessage("TaskbarCreated"), 0, 0));
        AppSession.Until(() => _taskbar.HasIcon(window), "No vuelve a poner el icono.");
    }

    /// <summary>Escondida y sin icono, no habría forma de volver a ella.</summary>
    [Fact]
    public void WithoutAnIcon_ClosingClosesEvenWithTheSetting()
    {
        if (_taskbar.IsReal) return;

        _taskbar.Dispose();
        nint window = Start(Kept);
        Thread.Sleep(500);

        Assert.True(PostMessage(window, CloseMessage, 0, 0));
        AppSession.Until(() => _session!.Process.HasExited, "Se queda escondida sin icono.");
    }

    private nint Start(string settings)
    {
        _session = new AppSession(settings);
        return _session.Window.Properties.NativeWindowHandle.Value;
    }

    private static void Hide(nint window)
    {
        Assert.True(PostMessage(window, CloseMessage, 0, 0));
        AppSession.Until(() => !IsWindowVisible(window), "La X no esconde la ventana.");
        Assert.True(IsWindow(window), "La X ha cerrado la ventana.");
    }

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessage(nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindow(nint window);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string name);
}
