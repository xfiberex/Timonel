using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Cleanup;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Un archivo grande.</summary>
public sealed class LargeFileRow(LargeFile file, CultureInfo culture)
{
    public LargeFile File { get; } = file;

    public string Name { get; } = Path.GetFileName(file.Path);

    public string Folder { get; } = Path.GetDirectoryName(file.Path) ?? "";

    public string SizeText { get; } = Format.Bytes(file.Bytes, culture);

    public string ChangedText { get; } = file.Changed.ToLocalTime().ToString("d", culture);

    /// <summary>Por qué no se puede borrar desde aquí; vacío si se puede.</summary>
    public string Note => File.IsFromProgram ? T("De Windows, de un programa o de un proyecto: no se borra desde aquí", "Belongs to Windows, a program, or a project: it can’t be deleted from here") : "";

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString() => $"{Name}, {SizeText}, {T("modificado el", "modified on")} {ChangedText}, {T("en", "in")} {Folder}{(Note.Length > 0 ? $", {Note}" : "")}";
}

/// <summary>Estado de la pestaña Archivos grandes.</summary>
public sealed partial class LargeFilesViewModel(LargeFileFinder finder, IRecycleBin bin, CultureInfo culture) : ObservableObject
{
    /// <summary>Cada cuánto se enseña lo nuevo mientras se busca.</summary>
    private static readonly TimeSpan _pace = TimeSpan.FromMilliseconds(250);

    private CancellationTokenSource? _cancellation;

    /// <summary>La última búsqueda: dónde fue, si se canceló, y si había más de los que se enseñan.</summary>
    private (string Folder, bool IsCancelled, bool IsCapped) _search;

    /// <summary>De mayor a menor.</summary>
    public ObservableCollection<LargeFileRow> Rows { get; } = [];

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Working { get; private set; } = "";

    /// <summary>Si lo que se está haciendo es buscar, que es lo único que se puede cancelar.</summary>
    [ObservableProperty]
    public partial bool IsSearching { get; private set; }

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = T(
        "Busca los archivos de más de 100 MB en tu carpeta o en la que elijas.",
        "Find files over 100 MB in your folder or in one you choose.");

    /// <summary>La carpeta del usuario.</summary>
    public string UserFolder => finder.UserFolder;

    /// <summary>Lo que ocupan unos archivos.</summary>
    public string Total(IEnumerable<LargeFileRow> rows) => Format.Bytes(rows.Aggregate(0UL, (total, row) => total + row.File.Bytes), culture);

    /// <summary>Busca en una carpeta y todo lo que cuelga de ella.</summary>
    public async Task FindAsync(string folder)
    {
        if (Working.Length > 0) return;

        IsSearching = true;
        Working = T($"Buscando en {folder}…", $"Searching {folder}…");
        Summary = "";
        EmptyText = "";
        Rows.Clear();
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            var found = new ConcurrentQueue<LargeFile>();
            Task<IReadOnlyList<LargeFile>> search = Task.Run(() => finder.Find(folder, found.Enqueue, cancellation.Token));
            while (!search.IsCompleted)
            {
                await Task.WhenAny(search, Task.Delay(_pace));
                while (found.TryDequeue(out LargeFile? file)) Insert(file);
            }

            foreach (LargeFile file in await search) Insert(file);
            _search = (folder, false, Rows.Count == LargeFileFinder.Capacity);
            if (Rows.Count == 0) EmptyText = T($"No hay archivos de más de 100 MB en {folder}.", $"There are no files over 100 MB in {folder}.");
            Summary = Describe();
        }
        catch (OperationCanceledException)
        {
            _search = (folder, true, false);
            if (Rows.Count == 0) EmptyText = T("Búsqueda cancelada.", "Search canceled.");
            Summary = Describe();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EmptyText = T($"No se puede leer {folder}.", $"Can’t read {folder}.");
        }
        finally
        {
            _cancellation = null;
            Working = "";
            IsSearching = false;
        }
    }

    public void Cancel() => _cancellation?.Cancel();

    /// <summary>Envía archivos a la papelera y devuelve qué contar. Los de un programa no se tocan.</summary>
    /// <returns>El texto, y si se pudo con todos.</returns>
    public async Task<(string Message, bool IsFine)> RecycleAsync(IReadOnlyList<LargeFileRow> rows)
    {
        rows = [.. rows.Where(r => !r.File.IsFromProgram)];
        if (Working.Length > 0 || rows.Count == 0) return ("", true);

        Working = T("Enviando a la papelera…", "Moving to the Recycle Bin…");
        try
        {
            RecycleResult[] results = await Task.Run(() => rows.Select(r => bin.Send(r.File.Path)).ToArray());
            LargeFileRow[] sent = [.. rows.Where((_, i) => results[i] == RecycleResult.Sent)];
            foreach (LargeFileRow row in sent) Rows.Remove(row);
            Summary = Describe();
            if (Rows.Count == 0) EmptyText = T("Ya no queda ninguno de los que se encontraron.", "None of the files that were found are left.");
            string done = sent.Length switch
            {
                0 => "",
                1 => T($"1 archivo está en la papelera. Vacíala para liberar {Total(sent)}.", $"1 file is in the Recycle Bin. Empty it to free {Total(sent)}."),
                _ => T(
                    $"{sent.Length} archivos están en la papelera. Vacíala para liberar {Total(sent)}.",
                    $"{sent.Length} files are in the Recycle Bin. Empty it to free {Total(sent)}."),
            };
            string declined = results.Count(r => r == RecycleResult.Declined) switch
            {
                0 => "",
                1 => T(
                    " 1 se queda donde estaba: no cabía en la papelera y no quisiste borrarlo del todo.",
                    " 1 stays where it was: it didn’t fit in the Recycle Bin and you chose not to delete it permanently."),
                int kept => T(
                    $" {kept} se quedan donde estaban: no cabían en la papelera y no quisiste borrarlos del todo.",
                    $" {kept} stay where they were: they didn’t fit in the Recycle Bin and you chose not to delete them permanently."),
            };
            int left = results.Count(r => r == RecycleResult.Failed);
            string failed = left switch
            {
                0 => "",
                1 => T(
                    " 1 no se pudo mover: está en uso o hace falta ser administrador.",
                    " 1 couldn’t be moved: it’s in use, or you need to be an administrator."),
                _ => T(
                    $" {left} no se pudieron mover: están en uso o hace falta ser administrador.",
                    $" {left} couldn’t be moved: they’re in use, or you need to be an administrator."),
            };
            return ((done + declined + failed).Trim(), left == 0);
        }
        finally
        {
            Working = "";
        }
    }

    /// <summary>Pone un archivo en su sitio, si no estaba ya. Los demás no se mueven de fila: puede haber alguno elegido.</summary>
    private void Insert(LargeFile file)
    {
        int index = 0;
        while (index < Rows.Count && Rows[index].File.Bytes >= file.Bytes)
        {
            if (Rows[index].File.Path == file.Path) return;
            index++;
        }

        if (index >= LargeFileFinder.Capacity) return;
        Rows.Insert(index, new LargeFileRow(file, culture));
        if (Rows.Count > LargeFileFinder.Capacity) Rows.RemoveAt(LargeFileFinder.Capacity);
    }

    /// <summary>Cuántos hay en la lista y lo que ocupan; vacío si no hay ninguno.</summary>
    private string Describe()
    {
        if (Rows.Count == 0) return "";
        if (_search.IsCancelled) return T($"Búsqueda cancelada. Lo encontrado hasta entonces: {Total(Rows)}", $"Search canceled. Found until then: {Total(Rows)}");

        string count = _search.IsCapped && Rows.Count > 1 ? T($"Los {Rows.Count} más grandes", $"The {Rows.Count} largest")
            : Rows.Count == 1 ? T("1 archivo", "1 file")
            : T($"{Rows.Count} archivos", $"{Rows.Count} files");
        return $"{count} {T("en", "in")} {_search.Folder}: {Total(Rows)}";
    }
}
