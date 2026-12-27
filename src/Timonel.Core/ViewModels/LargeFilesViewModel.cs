using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Cleanup;
using Timonel.Core.Text;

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
    public string Note => File.IsFromProgram ? "De Windows, de un programa o de un proyecto: no se borra desde aquí" : "";

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString() => $"{Name}, {SizeText}, del {ChangedText}, en {Folder}{(Note.Length > 0 ? $", {Note}" : "")}";
}

/// <summary>Estado de la pestaña Archivos grandes.</summary>
public sealed partial class LargeFilesViewModel(LargeFileFinder finder, IRecycleBin bin, CultureInfo culture) : ObservableObject
{
    /// <summary>Cada cuánto se enseña lo nuevo mientras se busca.</summary>
    private static readonly TimeSpan _pace = TimeSpan.FromMilliseconds(250);

    private CancellationTokenSource? _cancellation;

    /// <summary>De mayor a menor.</summary>
    public ObservableCollection<LargeFileRow> Rows { get; } = [];

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Working { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "Busca los archivos de más de 100 MB en tu carpeta o en la que elijas.";

    /// <summary>La carpeta del usuario.</summary>
    public string UserFolder => finder.UserFolder;

    /// <summary>Lo que ocupan unos archivos.</summary>
    public string Total(IEnumerable<LargeFileRow> rows) => Format.Bytes(rows.Aggregate(0UL, (total, row) => total + row.File.Bytes), culture);

    /// <summary>Busca en una carpeta y todo lo que cuelga de ella.</summary>
    public async Task FindAsync(string folder)
    {
        if (Working.Length > 0) return;

        Working = $"Buscando en {folder}…";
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
            Count(folder);
        }
        catch (OperationCanceledException)
        {
            if (Rows.Count == 0) EmptyText = "Búsqueda cancelada.";
            else Summary = $"Búsqueda cancelada. Lo encontrado hasta entonces: {Total(Rows)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EmptyText = $"No se puede leer {folder}.";
        }
        finally
        {
            _cancellation = null;
            Working = "";
        }
    }

    public void Cancel() => _cancellation?.Cancel();

    /// <summary>Envía archivos a la papelera y devuelve qué contar. Los de un programa no se tocan.</summary>
    /// <returns>El texto, y si se pudo con todos.</returns>
    public async Task<(string Message, bool IsFine)> RecycleAsync(IReadOnlyList<LargeFileRow> rows)
    {
        rows = [.. rows.Where(r => !r.File.IsFromProgram)];
        if (Working.Length > 0 || rows.Count == 0) return ("", true);

        Working = "Enviando a la papelera…";
        try
        {
            bool[] gone = await Task.Run(() => rows.Select(r => bin.Send(r.File.Path)).ToArray());
            LargeFileRow[] sent = [.. rows.Where((_, i) => gone[i])];
            foreach (LargeFileRow row in sent) Rows.Remove(row);
            string done = sent.Length switch
            {
                0 => "",
                1 => $"1 archivo está en la papelera. Vacíala para recuperar {Total(sent)}.",
                _ => $"{sent.Length} archivos están en la papelera. Vacíala para recuperar {Total(sent)}.",
            };
            int left = rows.Count - sent.Length;
            string failed = left switch
            {
                0 => "",
                1 => " 1 no se pudo mover: está en uso o hace falta ser administrador.",
                _ => $" {left} no se pudieron mover: están en uso o hace falta ser administrador.",
            };
            return ((done + failed).Trim(), left == 0);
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

    private void Count(string folder)
    {
        if (Rows.Count == 0)
        {
            EmptyText = $"No hay archivos de más de 100 MB en {folder}.";
            return;
        }

        string count = Rows.Count == LargeFileFinder.Capacity ? $"Los {Rows.Count} más grandes"
            : Rows.Count == 1 ? "1 archivo"
            : $"{Rows.Count} archivos";
        Summary = $"{count} en {folder}: {Total(Rows)}";
    }
}
