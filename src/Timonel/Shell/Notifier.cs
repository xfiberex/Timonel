using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace Timonel.Shell;

/// <summary>
/// Avisos de Windows para lo que pasa con la app en segundo plano. Van por el icono de notificación clásico, que Windows
/// convierte en un aviso normal: los modernos exigen registrar un servidor COM. El icono solo está mientras hace falta.
/// </summary>
internal sealed unsafe partial class Notifier
{
    private const uint Add = 0, Modify = 1, Delete = 2;
    private const uint HasIcon = 0x2, HasTip = 0x4, HasInfo = 0x10;
    private const uint ImageIcon = 1, LoadFromFile = 0x10;

    private readonly DispatcherQueueTimer _removal;
    private readonly nint _window;
    private readonly nint _icon;
    private bool _isShown;

    public Notifier(nint window, string iconPath, DispatcherQueue queue)
    {
        _window = window;
        _icon = LoadImage(0, iconPath, ImageIcon, 32, 32, LoadFromFile);
        _removal = queue.CreateTimer();
        _removal.Interval = TimeSpan.FromSeconds(30);
        _removal.IsRepeating = false;
        _removal.Tick += (_, _) => Remove();
    }

    public void Show(string title, string message)
    {
        NotifyIconData data = Create();

        // Sin icono propio para el aviso: si no mide justo lo que Windows espera con esa escala de pantalla, rechaza el
        // aviso entero. El de la app sale igual.
        data.Flags = HasIcon | HasTip | HasInfo;
        data.Icon = _icon;
        Copy("Timonel", data.Tip, 128);
        Copy(title, data.InfoTitle, 64);
        Copy(message, data.Info, 256);
        _isShown = ShellNotifyIcon(_isShown ? Modify : Add, &data) || _isShown;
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
