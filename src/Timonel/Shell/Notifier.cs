using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>
/// El icono de la bandeja y los avisos que cuelgan de él. Es el de notificación clásico, que Windows convierte en un aviso
/// normal: los modernos exigen registrar un servidor COM. Si el usuario no quiere tenerlo siempre, solo está mientras dura
/// un aviso.
/// </summary>
internal sealed unsafe partial class Notifier
{
    private const uint Add = 0, Modify = 1, Delete = 2, SetVersion = 4;
    private const uint HasMessage = 0x1, HasIcon = 0x2, HasTip = 0x4, HasInfo = 0x10, ShowsTip = 0x80;
    private const uint ImageIcon = 1, LoadFromFile = 0x10;
    private const uint CurrentVersion = 4;

    private const uint IconMessage = 0x8001;
    private const uint ContextMenu = 0x7B, Selected = 0x400, KeySelected = 0x401, NoticeClicked = 0x405;

    private const uint QueryEndSession = 0x11, EndSession = 0x16;

    private const int SubclassId = 2;
    private const nuint OpenItem = 1, ExitItem = 2;
    private const uint ReturnsChoice = 0x100, OpensUpwards = 0x20, RightButton = 0x2;

    /// <summary>La función nativa que recibe los mensajes es estática, y solo hay una ventana.</summary>
    private static Notifier? _current;

    /// <summary>Lo que manda el Explorador al arrancar. Si se reinicia, los iconos de antes se pierden.</summary>
    private static readonly uint _taskbarCreated = RegisterWindowMessage("TaskbarCreated");

    private readonly DispatcherQueueTimer _removal;
    private readonly DispatcherQueue _queue;
    private readonly nint _window;
    private readonly nint _icon;
    private bool _isShown;
    private bool _isKept;

    public Notifier(nint window, string iconPath, DispatcherQueue queue)
    {
        _window = window;
        _queue = queue;
        _icon = LoadImage(0, iconPath, ImageIcon, 32, 32, LoadFromFile);
        _removal = queue.CreateTimer();
        _removal.Interval = TimeSpan.FromSeconds(30);
        _removal.IsRepeating = false;
        _removal.Tick += (_, _) => Hide();
        _current = this;
        _ = SetWindowSubclass(window, &OnMessage, SubclassId, 0);
    }

    /// <summary>Han pulsado el icono o un aviso, o han elegido abrir.</summary>
    public event Action? Opened;

    /// <summary>Han elegido salir.</summary>
    public event Action? ExitRequested;

    /// <summary>Windows o un instalador preguntan si la app se puede cerrar.</summary>
    public Func<bool>? MayEnd { get; set; }

    /// <summary>La app se tiene que cerrar ya, sin preguntar.</summary>
    public event Action? Ending;

    /// <summary>Si el icono está puesto y se va a quedar: solo entonces se puede esconder la ventana sin perderla.</summary>
    public bool IsKept => _isKept && _isShown;

    /// <summary>Deja el icono puesto siempre, o solo mientras haya un aviso.</summary>
    public void Keep(bool isKept)
    {
        _isKept = isKept;
        if (isKept) Place();
        else if (!_removal.IsRunning) Remove();
    }

    public void Show(string title, string message)
    {
        // Sin icono propio para el aviso: si no mide justo lo que Windows espera con esa escala de pantalla, rechaza el
        // aviso entero. El de la app sale igual.
        Place();
        NotifyIconData data = Create();
        data.Flags = HasInfo;
        Copy(title, data.InfoTitle, 64);
        Copy(message, data.Info, 256);
        _ = ShellNotifyIcon(Modify, &data);
        _removal.Start();
    }

    /// <summary>Quita el icono. Hay que llamarla al cerrar, o se queda uno fantasma hasta pasar el ratón por encima.</summary>
    public void Remove()
    {
        if (!_isShown) return;

        NotifyIconData data = Create();
        _ = ShellNotifyIcon(Delete, &data);
        _isShown = false;
    }

    private void Hide()
    {
        if (!_isKept) Remove();
    }

    private void Place()
    {
        if (_isShown) return;

        NotifyIconData data = Create();
        data.Flags = HasMessage | HasIcon | HasTip | ShowsTip;
        data.CallbackMessage = IconMessage;
        data.Icon = _icon;
        Copy("Timonel", data.Tip, 128);
        _isShown = ShellNotifyIcon(Add, &data) || ShellNotifyIcon(Modify, &data);

        // Con la versión actual, el teclado también llega, y con la posición del icono.
        data.Version = CurrentVersion;
        if (_isShown) _ = ShellNotifyIcon(SetVersion, &data);
    }

    private void OnIcon(uint what, int x, int y)
    {
        // Fuera del mensaje: el menú atiende otros mientras está abierto.
        if (what is Selected or KeySelected or NoticeClicked) _queue.TryEnqueue(() => Opened?.Invoke());
        else if (what == ContextMenu) _queue.TryEnqueue(() => ShowMenu(x, y));
    }

    /// <summary>Un menú de Windows y no de WinUI, que necesitaría una ventana a la vista.</summary>
    private void ShowMenu(int x, int y)
    {
        nint menu = CreatePopupMenu();
        _ = AppendMenu(menu, 0, OpenItem, T("Abrir Timonel", "Open Timonel"));
        _ = SetMenuDefaultItem(menu, (uint)OpenItem, 0);
        _ = AppendMenu(menu, 0, ExitItem, T("Salir", "Exit"));

        // Sin estar delante, el menú no se cerraría al pulsar fuera.
        _ = SetForegroundWindow(_window);
        int chosen = TrackPopupMenu(menu, ReturnsChoice | OpensUpwards | RightButton, x, y, 0, _window, 0);
        _ = DestroyMenu(menu);
        if (chosen == (int)OpenItem) Opened?.Invoke();
        else if (chosen == (int)ExitItem) ExitRequested?.Invoke();
    }

    private void OnTaskbarCreated()
    {
        if (!_isShown && !_isKept) return;

        _isShown = false;
        Place();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint OnMessage(nint window, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == IconMessage)
        {
            // La posición va en dos mitades con signo: a la izquierda del monitor principal es negativa.
            _current?.OnIcon((uint)lParam & 0xFFFF, (short)(wParam & 0xFFFF), (short)((wParam >> 16) & 0xFFFF));
            return 0;
        }

        // Lo manda Windows al apagarse, y un instalador que quiere cambiar los archivos de la app.
        if (message == QueryEndSession && _current?.MayEnd?.Invoke() == false) return 0;
        if (message == EndSession && wParam != 0) _current?._queue.TryEnqueue(() => _current?.Ending?.Invoke());

        if (message == _taskbarCreated) _current?.OnTaskbarCreated();
        return DefSubclassProc(window, message, wParam, lParam);
    }

    private NotifyIconData Create() => new() { Size = (uint)sizeof(NotifyIconData), Window = _window, Id = 1 };

    private static void Copy(string text, char* target, int capacity)
    {
        if (text.Length >= capacity) text = string.Concat(text.AsSpan(0, capacity - 2), "…");
        text.AsSpan().CopyTo(new Span<char>(target, capacity));
    }

    [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShellNotifyIcon(uint message, NotifyIconData* data);

    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterWindowMessage(string name);

    [LibraryImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowSubclass(
        nint window, delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> procedure, nuint id, nuint data);

    [LibraryImport("comctl32.dll")]
    private static partial nint DefSubclassProc(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial nint CreatePopupMenu();

    [LibraryImport("user32.dll", EntryPoint = "AppendMenuW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AppendMenu(nint menu, uint flags, nuint id, string text);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetMenuDefaultItem(nint menu, uint item, uint byPosition);

    [LibraryImport("user32.dll")]
    private static partial int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint area);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyMenu(nint menu);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [StructLayout(LayoutKind.Sequential)]
    private struct NotifyIconData
    {
        public uint Size;
        public nint Window;
        public uint Id;
        public uint Flags;
        public uint CallbackMessage;
        public nint Icon;
        public fixed char Tip[128];
        public uint State;
        public uint StateMask;
        public fixed char Info[256];
        public uint Version;
        public fixed char InfoTitle[64];
        public uint InfoFlags;
        public Guid Item;
        public nint BalloonIcon;
    }
}
