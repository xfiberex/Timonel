using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using Microsoft.Win32;

namespace Timonel.UiTests;

public sealed partial class TrayTests : IDisposable
{
    private const string Kept = """{ "KeepInTray": true }""";
    private const uint CloseMessage = 0x10, IconMessage = 0x8001, KeyDown = 0x100;
    private const nint UpKey = 0x26, EnterKey = 0x0D;
    private const nint Selected = 0x10400, ContextMenu = 0x1007B;

    private const string RealTaskbar = "Hace falta una barra de tareas de mentira: ejecútalas con tools\\run-hidden.ps1.";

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

    [Fact]
    public void OpenWithWindows_IsOffAtFirst_AndIsWrittenWhenTurnedOn()
    {
        Start("{}");
        _session!.Open("settings");
        AutomationElement open = _session.Find("OpenWithWindows");
        Assert.Equal(ToggleState.Off, open.Patterns.Toggle.Pattern.ToggleState.Value);
        Assert.Null(RunEntry);

        open.Patterns.Toggle.Pattern.Toggle();
        AppSession.Until(() => RunEntry == $"\"{AppSession.AppPath}\" --background", "No se apunta para abrirse con Windows.");
        open.Patterns.Toggle.Pattern.Toggle();
        AppSession.Until(() => RunEntry is null, "No se quita.");
    }

    [Fact]
    public void OpenedByWindows_StaysInTheTray_UntilTheIconIsUsed()
    {
        Start(Kept);
        _session!.RestartInBackground();
        AppSession.Until(() => HiddenWindow() is var w && w != 0 && _taskbar.HasIcon(w), "No pone el icono.");
        nint window = HiddenWindow();
        Thread.Sleep(2000);
        Assert.False(IsWindowVisible(window), "Enseña la ventana.");

        // Así puede pasar días: mientras nadie la mira, no lee nada. Su contenido no se ve desde fuera, pero lo que gasta, sí.
        AppSession.Until(() => CpuIn(TimeSpan.FromSeconds(6)) < TimeSpan.FromMilliseconds(20), "Escondida sigue trabajando.", TimeSpan.FromSeconds(30));

        // Que Windows lo intente abrir otra vez no es razón para enseñarla.
        using (Process second = _session.LaunchAgain("--background")) Assert.True(second.WaitForExit(AppSession.Timeout), "Quedan dos abiertos.");
        Thread.Sleep(500);
        Assert.False(IsWindowVisible(window), "Enseña la ventana sin que nadie la pida.");

        Assert.True(PostMessage(window, IconMessage, 0, Selected));
        AppSession.Until(() => IsWindowVisible(window), "El icono no la enseña.");
        _session.AttachWindow();
        AppSession.Until(() => _session.Find("CpuText").Name.EndsWith('%'), "Se enseña sin contenido.");
        _session.Open("settings");
        AppSession.Until(() => _session.Find("PageTitle").Name == "Ajustes", "No se puede usar.");
    }

    [Fact]
    public void OpenedByWindows_WithoutTheTray_ShowsTheWindow()
    {
        Start("{}");
        _session!.RestartInBackground();
        _session.AttachWindow();
        AppSession.Until(() => _session.Find("CpuText").Name.EndsWith('%'), "No enseña la ventana.");
    }

    /// <summary>Al iniciar sesión, la barra de tareas puede tardar en aceptar iconos.</summary>
    [FactWhen(typeof(Taskbar), nameof(Taskbar.IsMissing), RealTaskbar)]
    public void OpenedByWindows_WaitsForTheTaskbar()
    {
        Start(Kept);
        _taskbar.IsBusy = true;
        _session!.RestartInBackground();
        AppSession.Until(() => HiddenWindow() != 0, "No se abre.");
        nint window = HiddenWindow();
        Thread.Sleep(3000);
        Assert.False(_taskbar.HasIcon(window));
        Assert.False(IsWindowVisible(window), "No espera.");

        _taskbar.IsBusy = false;
        AppSession.Until(() => _taskbar.HasIcon(window), "No lo vuelve a intentar.");
        Assert.False(IsWindowVisible(window), "Enseña la ventana aunque ya tiene icono.");
    }

    private TimeSpan CpuIn(TimeSpan stretch)
    {
        _session!.Process.Refresh();
        TimeSpan before = _session.Process.TotalProcessorTime;
        Thread.Sleep(stretch);
        _session.Process.Refresh();
        return _session.Process.TotalProcessorTime - before;
    }

    private string? RunEntry
    {
        get
        {
            using RegistryKey? run = Registry.CurrentUser.OpenSubKey($@"{_session!.UserRegistry}\Software\Microsoft\Windows\CurrentVersion\Run");
            return run?.GetValue("Timonel") as string;
        }
    }

    /// <summary>La ventana de la app aunque no se vea, que UI Automation no la enseña; 0 si todavía no existe.</summary>
    private nint HiddenWindow()
    {
        nint window = 0;
        while ((window = FindWindowEx(0, window, "WinUIDesktopWin32WindowClass", null)) != 0)
        {
            _ = GetWindowThreadProcessId(window, out int process);
            if (process == _session!.Process.Id) return window;
        }

        return 0;
    }

    /// <summary>Escondida y sin icono, no habría forma de volver a ella.</summary>
    [FactWhen(typeof(Taskbar), nameof(Taskbar.IsMissing), RealTaskbar)]
    public void WithoutAnIcon_ClosingClosesEvenWithTheSetting()
    {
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

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint after, string className, string? title);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out int process);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string name);
}
