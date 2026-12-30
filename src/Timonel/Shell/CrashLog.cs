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

    internal static string FilePath { get; } = Path.Combine(AppServices.DataFolder, "crash.log");

    /// <summary>Anota el fallo. Nunca lanza: se la llama cuando ya ha ido algo mal.</summary>
    internal static void Write(string origin, Exception ex)
    {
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

            File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {origin}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Si ni siquiera se puede anotar, no queda nada mejor que hacer.
        }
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
