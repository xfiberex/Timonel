using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa del catálogo.</summary>
public sealed partial class CatalogueRow(CatalogueProgram program) : ProgramRow
{
    public CatalogueProgram Program { get; } = program;

    public override string Name => Program.Name;

    /// <summary>La versión, si se sabe: los de Microsoft Store no la dicen.</summary>
    public string VersionText => ProgramVersion.IsKnown(Program.Version) ? Program.Version : "";

    public string SourceText => Program.Source == "msstore" ? "Microsoft Store" : Program.Source;

    [ObservableProperty]
    public partial bool IsInstalled { get; internal set; }

    public override bool IsAvailable => base.IsAvailable && !IsInstalled;

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string version = VersionText.Length > 0 ? $", versión {VersionText}" : "";
        string installed = IsInstalled ? ", ya instalado" : "";
        return $"{Name}{version}, de {SourceText}{installed}{SpokenStatus}";
    }
}

/// <summary>Estado de la pestaña Instalar.</summary>
public sealed partial class CatalogueViewModel(IWinget winget, ProgramWorker worker, InstalledViewModel installed, AppSettings settings) : ObservableObject
{
    private CancellationTokenSource? _search;

    /// <summary>Los resultados, en el orden de winget, que pone delante los que más se parecen.</summary>
    public ObservableCollection<CatalogueRow> Rows { get; } = [];

    [ObservableProperty]
    public partial bool IsSearching { get; private set; }

    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    /// <summary>Qué decir cuando no hay filas; vacío si las hay.</summary>
    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "Escribe el nombre de un programa para buscarlo en el catálogo.";

    /// <summary>Busca. Una búsqueda nueva deja sin efecto la anterior.</summary>
    public async Task SearchAsync(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || worker.IsRunning) return;

        _search?.Cancel();
        using var search = _search = new CancellationTokenSource();
        IsSearching = true;
        Error = "";
        EmptyText = "";
        Rows.Clear();
        try
        {
            foreach (CatalogueProgram program in await winget.SearchAsync(text, search.Token)) Rows.Add(new CatalogueRow(program));
            if (Rows.Count == 0) EmptyText = $"No hay nada en el catálogo que coincida con «{text}».";

            // Los resultados ya se ven: lo instalado se marca después, porque la primera vez tarda.
            IsSearching = false;
            await installed.EnsureLoadedAsync();
            MarkInstalled();
        }
        catch (OperationCanceledException)
        {
            // La sustituyó otra, que ya cuenta lo suyo.
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
        }
        finally
        {
            if (_search == search)
            {
                _search = null;
                IsSearching = false;
            }
        }
    }

    /// <summary>Instala unos programas y devuelve qué contar al terminar.</summary>
    public async Task<string> InstallAsync(IReadOnlyList<CatalogueRow> rows)
    {
        Error = "";
        try
        {
            string summary = await worker.RunAsync(
                rows, WorkWords.Install,
                (row, progress, cancellation) => winget.InstallAsync(row.Program, settings.SilentUpdates, progress, cancellation),
                (_, _) => { });
            if (summary.Length > 0) installed.Invalidate();
            return summary;
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            return "";
        }
    }

    private void MarkInstalled()
    {
        foreach (CatalogueRow row in Rows) row.IsInstalled = installed.Contains(row.Program.Id);
    }
}
