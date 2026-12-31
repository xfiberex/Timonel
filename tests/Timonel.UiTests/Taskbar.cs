using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Timonel.UiTests;

/// <summary>
/// La barra de tareas del escritorio en el que corren las pruebas. En uno aparte no hay, así que se pone una de mentira: una
/// ventana con el nombre de la de verdad, que es a quien Windows entrega los iconos y los avisos.
/// </summary>
public sealed unsafe partial class Taskbar : IDisposable
{
    private const string ClassName = "Shell_TrayWnd";
    private const uint CopyData = 0x4A, Quit = 0x12;
    private const int Add = 0, Modify = 1, Delete = 2, HasInfo = 0x10;

    /// <summary>La función nativa que recibe los mensajes es estática, y solo hay una barra.</summary>
    private static readonly ConcurrentDictionary<uint, string> _icons = new();

    private static volatile bool _isBusy;

    private readonly Thread? _thread;
    private uint _threadId;

    public Taskbar()
    {
        if (FindWindow(ClassName, null) != 0) return;

        _icons.Clear();
        _isBusy = false;
        using var ready = new ManualResetEventSlim();
        _thread = new Thread(() => Run(ready));
        _thread.Start();
        ready.Wait();
    }

    /// <summary>Si en este escritorio no hay ninguna, y se puede poner la de mentira.</summary>
    public static bool IsMissing => FindWindow(ClassName, null) == 0;

    /// <summary>Si es la de Windows, porque las pruebas corren a la vista.</summary>
    public bool IsReal => _thread is null;

    /// <summary>Si rechaza los iconos nuevos, como la de Windows cuando va cargado.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        set => _isBusy = value;
    }

    /// <summary>Si esa ventana tiene su icono puesto.</summary>
    public bool HasIcon(nint window)
    {
        if (!IsReal) return _icons.ContainsKey((uint)window);

        var icon = new NotifyIconId { Size = (uint)sizeof(NotifyIconId), Window = window, Id = 1 };
        return NotifyIconGetRect(in icon, out _) == 0;
    }

    /// <summary>El último aviso de esa ventana. Con la barra de Windows no se puede saber.</summary>
    public string? NoticeOf(nint window) => _icons.GetValueOrDefault((uint)window);

    /// <summary>Pierde los iconos, como cuando se reinicia el Explorador.</summary>
    public void Forget() => _icons.Clear();

    public void Dispose()
    {
        if (_thread is null) return;

        _ = PostThreadMessage(_threadId, Quit, 0, 0);
        _thread.Join();
    }

    private void Run(ManualResetEventSlim ready)
    {
        _threadId = GetCurrentThreadId();
        fixed (char* name = ClassName)
        {
            var definition = new WindowClass { Size = (uint)sizeof(WindowClass), Procedure = &OnMessage, Name = name };
            _ = RegisterClassEx(&definition);
            nint window = CreateWindowEx(0, name, null, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            ready.Set();
            while (GetMessage(out Message message, 0, 0, 0) > 0) _ = DispatchMessage(in message);
            _ = DestroyWindow(window);
            _ = UnregisterClass(name, 0);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvStdcall)])]
    private static nint OnMessage(nint window, uint message, nint wParam, nint lParam)
    {
        if (message != CopyData) return DefWindowProc(window, message, wParam, lParam);

        // Una firma, la orden y el NOTIFYICONDATA de 32 bits, que es el que viaja también desde un programa de 64.
        var data = (CopiedData*)lParam;
        if (data->Kind != 1) return 0;
        byte* content = data->Content;
        uint owner = *(uint*)(content + 12);
        switch (*(int*)(content + 4))
        {
            case Add:
                return !_isBusy && _icons.TryAdd(owner, "") ? 1 : 0;
            case Modify when _icons.ContainsKey(owner):
                if ((*(int*)(content + 20) & HasInfo) != 0) _icons[owner] = $"{new string((char*)(content + 812))}: {new string((char*)(content + 296))}";
                return 1;
            case Modify:
                return 0;
            case Delete:
                return _icons.TryRemove(owner, out _) ? 1 : 0;
            default:
                return 1;
        }
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string className, string? title);

    [LibraryImport("user32.dll", EntryPoint = "RegisterClassExW")]
    private static partial ushort RegisterClassEx(WindowClass* definition);

    [LibraryImport("user32.dll", EntryPoint = "UnregisterClassW")]
    private static partial int UnregisterClass(char* name, nint instance);

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW")]
    private static partial nint CreateWindowEx(
        uint extended, char* className, char* title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [LibraryImport("user32.dll")]
    private static partial int DestroyWindow(nint window);

    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static partial nint DefWindowProc(nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll", EntryPoint = "GetMessageW")]
    private static partial int GetMessage(out Message message, nint window, uint first, uint last);

    [LibraryImport("user32.dll", EntryPoint = "DispatchMessageW")]
    private static partial nint DispatchMessage(in Message message);

    [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    private static partial int PostThreadMessage(uint thread, uint message, nint wParam, nint lParam);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconGetRect")]
    private static partial int NotifyIconGetRect(in NotifyIconId icon, out Rectangle rectangle);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowClass
    {
        public uint Size, Style;
        public delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> Procedure;
        public int ClassExtra, WindowExtra;
        public nint Instance, Icon, Cursor, Background;
        public char* Menu, Name;
        public nint SmallIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CopiedData
    {
        public nint Kind;
        public uint Length;
        public byte* Content;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public nint Window;
        public uint Kind;
        public nint WParam, LParam;
        public uint Time;
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NotifyIconId
    {
        public uint Size;
        public nint Window;
        public uint Id;
        public Guid Item;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle
    {
        public int Left, Top, Right, Bottom;
    }
}
