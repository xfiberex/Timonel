using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace Timonel.Controls;

/// <summary>Iconos de los programas, uno por ejecutable. Solo se usa desde el hilo de la interfaz.</summary>
public static class IconCache
{
    private const uint Size = 32;
    private const int Attempts = 3;

    // De uno en uno: con decenas de peticiones a la vez, Windows falla alguna al azar y esa fila se quedaba sin icono.
    private static readonly SemaphoreSlim _turn = new(1);

    private static readonly Dictionary<string, BitmapImage> _icons = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// El icono de un ejecutable. Se devuelve vacío al momento y se rellena en cuanto se lee. La ruta puede ir vacía, pero
    /// no ser <c>null</c>: <c>x:Bind</c> no llama a la función con un <c>null</c>, y se quedaría el icono anterior.
    /// </summary>
    public static ImageSource? Get(string path)
    {
        if (path.Length == 0) return null;
        if (_icons.TryGetValue(path, out BitmapImage? icon)) return icon;

        icon = new BitmapImage { DecodePixelWidth = (int)Size };
        _icons[path] = icon;
        _ = LoadAsync(icon, path);
        return icon;
    }

    private static async Task LoadAsync(BitmapImage icon, string path)
    {
        try
        {
            // Fuera del hilo de la interfaz, y no solo por velocidad: esto se llama mientras WinUI coloca las filas, y una
            // llamada COM ahí deja entrar otros mensajes a mitad del trabajo. Eso cerraba la app de vez en cuando.
            byte[]? bytes = await Task.Run(() => ReadAsync(path));
            if (bytes is null) return;

            using var stream = new MemoryStream(bytes);
            await icon.SetSourceAsync(stream.AsRandomAccessStream());
        }
        catch (Exception)
        {
            // Sin permiso, borrado o sin icono: WinRT lanza tipos muy distintos, y la fila se entiende igual sin él.
        }
    }

    private static async Task<byte[]?> ReadAsync(string path)
    {
        await _turn.WaitAsync();
        try
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return await ReadOnceAsync(path);
                }
                catch (COMException) when (attempt < Attempts)
                {
                    await Task.Delay(100);
                }
            }
        }
        finally
        {
            _turn.Release();
        }
    }

    private static async Task<byte[]?> ReadOnceAsync(string path)
    {
        StorageFile file = await StorageFile.GetFileFromPathAsync(path);
        using StorageItemThumbnail thumbnail = await file.GetThumbnailAsync(ThumbnailMode.ListView, Size);
        if (thumbnail is null) return null;

        using var copy = new MemoryStream();
        await thumbnail.AsStreamForRead().CopyToAsync(copy);
        return copy.ToArray();
    }
}
