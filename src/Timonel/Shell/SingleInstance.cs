using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Timonel.Shell;

/// <summary>
/// Un solo Timonel por carpeta de datos: dos se pisarían los ajustes. Abrirlo otra vez enseña el que ya está en marcha, que
/// puede estar escondido en la bandeja.
/// </summary>
internal static partial class SingleInstance
{
    private const int AnyProcess = -1;

    /// <summary>Con un nombre fijo, para que el desinstalador sepa que hay un Timonel abierto.</summary>
    private static Mutex? _presence;

    private static EventWaitHandle? _call;
    private static RegisteredWaitHandle? _wait;

    /// <summary>Se queda el puesto, o devuelve <c>false</c> si ya es de otro.</summary>
    /// <param name="showsOther">Si le pide al otro que se enseñe: no, cuando quien abre es Windows y no el usuario.</param>
    public static bool TryClaim(bool showsOther)
    {
        string folder = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(AppServices.DataFolder.ToUpperInvariant())));
        try
        {
            _call = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\Timonel-{folder}", out bool isFirst);
            if (isFirst) return true;
        }
        catch (UnauthorizedAccessException)
        {
            // El otro corre como administrador y no se le puede avisar: mejor dos que ninguno.
            return true;
        }

        // Windows solo deja ponerse delante a quien el usuario acaba de abrir, y ese es este proceso.
        if (showsOther)
        {
            _ = AllowSetForegroundWindow(AnyProcess);
            _call.Set();
        }

        _call.Dispose();
        return false;
    }

    /// <summary>Atiende a los que vengan después. Avisa desde otro hilo.</summary>
    public static void Listen(Action show)
    {
        _presence = new Mutex(false, @"Local\Timonel");
        if (_call is not null) _wait = ThreadPool.RegisterWaitForSingleObject(_call, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);
    }

    /// <summary>Deja el puesto libre al empezar a cerrar: quien se abra ahora no puede contar con esta ventana.</summary>
    public static void Release()
    {
        _wait?.Unregister(null);
        _call?.Dispose();
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(int process);
}
