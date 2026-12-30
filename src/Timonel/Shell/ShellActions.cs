using System.Diagnostics;
using Windows.ApplicationModel.DataTransfer;

namespace Timonel.Shell;

/// <summary>Lo que se le pide a Windows desde varias páginas.</summary>
internal static class ShellActions
{
    /// <summary>
    /// Con la ruta entera: por el nombre solo, Windows lo buscaría antes en la carpeta de Timonel y en la de trabajo, donde alguien podría
    /// haber dejado otro.
    /// </summary>
    private static readonly string _explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    /// <summary>Abre el Explorador con el archivo ya elegido.</summary>
    /// <remarks>Un nombre de archivo no puede llevar comillas. El Explorador no entiende la forma normal de separar argumentos.</remarks>
    public static void Reveal(string path) => Process.Start(new ProcessStartInfo(_explorer, $"/select,\"{path}\""))?.Dispose();

    /// <summary>Lo deja en el portapapeles.</summary>
    public static void Copy(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
    }
}
