using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Timonel.Core.Storage;

namespace Timonel.Shell;

/// <summary>Un atajo de teclado que funciona con cualquier ventana delante, mientras Timonel esté abierto.</summary>
internal sealed unsafe partial class GlobalHotkey
{
    private const int Id = 1;
    private const uint HotkeyMessage = 0x0312;
    private const uint Alt = 1, Control = 2, Shift = 4, NoRepeat = 0x4000;

    /// <summary>La función nativa que recibe los mensajes es estática, y solo hay una ventana.</summary>
    private static Action? _pressed;

    private readonly nint _window;
    private bool _isRegistered;

    public GlobalHotkey(nint window, Action pressed)
    {
        _window = window;
        _pressed = pressed;
        _ = SetWindowSubclass(window, &OnMessage, Id, 0);
    }

    /// <summary>Activa una combinación y quita la anterior; con <c>null</c>, solo la quita. Devuelve si quedó como se pidió.</summary>
    public bool Set(HotkeyChoice? choice)
    {
        if (_isRegistered) _ = UnregisterHotKey(_window, Id);
        _isRegistered = false;
        if (choice is null) return true;

        (uint modifiers, uint key) = choice switch
        {
            HotkeyChoice.CtrlAltShiftK => (Control | Alt | Shift, 0x4Bu),
            HotkeyChoice.CtrlAltF12 => (Control | Alt, 0x7Bu),
            _ => (Control | Alt, 0x4Bu),
        };
        return _isRegistered = RegisterHotKey(_window, Id, modifiers | NoRepeat, key);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint OnMessage(nint window, uint message, nuint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == HotkeyMessage && wParam == Id)
        {
            _pressed?.Invoke();
            return 0;
        }

        return DefSubclassProc(window, message, wParam, lParam);
    }

    [LibraryImport("comctl32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowSubclass(
        nint window, delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> procedure, nuint id, nuint data);

    [LibraryImport("comctl32.dll")]
    private static partial nint DefSubclassProc(nint window, uint message, nuint wParam, nint lParam);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(nint window, int id);
}
