using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;
using Timonel.Core.Programs;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>El archivo con la lista de programas: elegirlo, leerlo y escribirlo.</summary>
internal static class ListFile
{
    private const string Extension = ".json";

    private static WindowId Window => Win32Interop.GetWindowIdFromWindow(App.Services.MainWindowHandle);

    /// <summary>Pregunta cuál abrir; <c>null</c> si se cancela.</summary>
    public static async Task<string?> PickToOpenAsync()
    {
        var picker = new FileOpenPicker(Window) { SuggestedStartLocation = PickerLocationId.DocumentsLibrary };
        picker.FileTypeFilter.Add(Extension);
        if (AppServices.TestFolder is { } folder) picker.SuggestedFolder = folder;
        return (await picker.PickSingleFileAsync())?.Path;
    }

    /// <summary>Pregunta dónde guardar; <c>null</c> si se cancela.</summary>
    public static async Task<string?> PickToSaveAsync()
    {
        var picker = new FileSavePicker(Window)
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = T("Mis programas", "My programs"),
            DefaultFileExtension = Extension,
            ShowOverwritePrompt = true,
        };
        picker.FileTypeChoices.Add(T("Lista de programas", "List of programs"), [Extension]);
        if (AppServices.TestFolder is { } folder) picker.SuggestedFolder = folder;
        return (await picker.PickSaveFileAsync())?.Path;
    }

    /// <exception cref="FormatException">Es demasiado grande para ser una lista.</exception>
    /// <exception cref="IOException">No se pudo leer.</exception>
    public static async Task<string> ReadAsync(string path)
    {
        if (new FileInfo(path).Length > ProgramList.MaxBytes) throw new FormatException("Es demasiado grande.");
        return await File.ReadAllTextAsync(path);
    }

    /// <summary>Escribe la lista. Devuelve si se pudo.</summary>
    public static async Task<bool> WriteAsync(string path, string text)
    {
        try
        {
            await File.WriteAllTextAsync(path, text);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
