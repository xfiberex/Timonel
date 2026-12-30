using System.Runtime.InteropServices;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>
/// Registro de fallos no controlados, en <c>%LocalAppData%\Timonel\crash.log</c>. Añade, y al pasar de 256 KB se queda con la
/// mitad más reciente.
/// </summary>
internal static partial class CrashLog
{
    private const long MaxBytes = 256 * 1024;
    private const uint IconError = 0x10;
    private const uint SetForeground = 0x10000;

    private static Exception? _last;

    internal static string FilePath { get; } = Path.Combine(AppServices.DataFolder, "crash.log");

    /// <summary>
    /// Anota también los fallos de otros hilos, que no pasan por WinUI ni por <c>Main</c>. Windows cierra el proceso igual.
    /// </summary>
    /// <param name="notifies">Si se avisa al usuario: el proceso elevado no tiene ventana, y de lo suyo ya informa la app.</param>
    internal static void WatchOtherThreads(bool notifies) => AppDomain.CurrentDomain.UnhandledException += (_, e) =>
    {
        if (e.ExceptionObject is not Exception ex || !Write("AppDomain.UnhandledException", ex)) return;
        if (notifies) Notify();
    };

    /// <summary>
    /// Anota el fallo, con la versión: el archivo sobrevive a las actualizaciones. Nunca lanza: se la llama cuando ya ha ido algo mal.
    /// </summary>
    /// <returns>Si es nuevo. El mismo puede llegar por WinUI y después por el hilo.</returns>
    internal static bool Write(string origin, Exception ex)
    {
        if (ReferenceEquals(Interlocked.Exchange(ref _last, ex), ex)) return false;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            // Se conserva la mitad más reciente: un bucle de fallos no debe llenar el disco.
            var file = new FileInfo(FilePath);
            if (file.Exists && file.Length > MaxBytes)
            {
                string[] lines = File.ReadAllLines(FilePath);
                File.WriteAllLines(FilePath, lines[(lines.Length / 2)..]);
            }

            string versions = $"Timonel {typeof(CrashLog).Assembly.GetName().Version?.ToString(3)}, Windows {Environment.OSVersion.Version}, {RuntimeInformation.ProcessArchitecture}";
            File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {versions}. {origin}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Si ni siquiera se puede anotar, no queda nada mejor que hacer.
        }

        return true;
    }

    /// <summary>Aviso con Win32 y no con WinUI: tiene que funcionar aunque la interfaz esté rota.</summary>
    internal static void Notify() => _ = MessageBox(
        0,
        T("Timonel ha tenido un fallo y se va a cerrar.\n\nEl detalle está en:", "Timonel has crashed and is about to close.\n\nThe details are in:") + $"\n{FilePath}",
        "Timonel",
        IconError | SetForeground);

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBox(nint owner, string text, string caption, uint type);
}
