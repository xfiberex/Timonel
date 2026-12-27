using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using static Timonel.Core.Text.Texts;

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
        string version = VersionText.Length > 0 ? T($", versión {VersionText}", $", version {VersionText}") : "";
        string installed = IsInstalled ? T(", ya instalado", ", already installed") : "";
        return $"{Name}{version}, {T("de", "from")} {SourceText}{installed}{SpokenStatus}";
    }
}

/// <summary>Estado de la pestaña Instalar.</summary>
public sealed partial class CatalogueViewModel(
    IWinget winget, ProgramWorker worker, SinglePermission permission, InstalledViewModel installed, AppSettings settings) : ObservableObject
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
    public partial string EmptyText { get; private set; } = T(
        "Escribe el nombre de un programa para buscarlo en el catálogo, o abre una lista guardada.",
        "Type a program’s name to search the catalog, or open a saved list.");

    /// <summary>De dónde salen las filas, si no son de una búsqueda.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>Busca. Una búsqueda nueva deja sin efecto la anterior.</summary>
    public async Task SearchAsync(string text)
    {
        text = text.Trim();
        if (text.Length == 0 || worker.IsRunning) return;

        _search?.Cancel();
        using var search = _search = new CancellationTokenSource();
        IsSearching = true;
        Clear();
        try
        {
            foreach (CatalogueProgram program in await winget.SearchAsync(text, search.Token)) Rows.Add(new CatalogueRow(program));
            if (Rows.Count == 0) EmptyText = T($"No hay nada en el catálogo que coincida con «{text}».", $"Nothing in the catalog matches “{text}”.");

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

    /// <summary>Enseña los programas de una lista guardada, para elegir cuáles instalar.</summary>
    /// <param name="name">El nombre del archivo, para contarlo.</param>
    /// <param name="read">Lee su contenido.</param>
    /// <returns>Los que se pueden instalar, que son los que no están.</returns>
    public async Task<IReadOnlyList<CatalogueRow>> ImportAsync(string name, Func<Task<string>> read)
    {
        if (worker.IsRunning) return [];

        _search?.Cancel();
        _search = null;
        Clear();
        IsSearching = true;
        try
        {
            (IReadOnlyList<CatalogueProgram> programs, int skipped) = ProgramList.Read(await read());
            await installed.EnsureLoadedAsync();
            foreach (CatalogueProgram program in programs.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)) Rows.Add(new CatalogueRow(program));
            MarkInstalled();
            CatalogueRow[] missing = [.. Rows.Where(r => r.IsAvailable)];
            if (Rows.Count == 0) EmptyText = T($"En «{name}» no hay ningún programa que se pueda instalar.", $"“{name}” has no programs that can be installed.");
            Summary = Describe(name, missing.Length, skipped);
            return missing;
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
        {
            EmptyText = ex is FormatException
                ? T($"«{name}» no es una lista de programas de Timonel ni de winget.", $"“{name}” isn’t a list of programs from Timonel or winget.")
                : T($"No se pudo leer «{name}».", $"Couldn’t read “{name}”.");
            return [];
        }
        finally
        {
            IsSearching = false;
        }
    }

    /// <summary>Qué va a preguntar Windows al instalar unos programas.</summary>
    public string DescribePermission(IReadOnlyList<CatalogueRow> rows) => permission.Describe(rows.Select(r => (r.Program.Id, r.Program.Source)));

    /// <summary>Instala unos programas y devuelve qué contar al terminar.</summary>
    public async Task<string> InstallAsync(IReadOnlyList<CatalogueRow> rows)
    {
        Error = "";
        try
        {
            await using PermissionBatch batch = permission.Prepare(
                ProgramVerb.Install, rows.Where(r => r.IsAvailable).Select(r => (r.Program.Id, r.Program.Source)));
            string summary = await worker.RunAsync(
                rows, WorkWords.Install,
                (row, progress, cancellation) => batch.RunAsync(
                    row.Program.Id, () => winget.InstallAsync(row.Program, settings.SilentUpdates, progress, cancellation), progress, cancellation),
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

    private void Clear()
    {
        Error = "";
        EmptyText = "";
        Summary = "";
        Rows.Clear();
    }

    private string Describe(string name, int missing, int skipped)
    {
        if (Rows.Count == 0) return "";

        int present = Rows.Count - missing;
        string there = present switch
        {
            0 => "",
            1 => T(", 1 ya instalado", ", 1 already installed"),
            _ => T($", {present} ya instalados", $", {present} already installed"),
        };
        string left = skipped switch
        {
            0 => "",
            1 => T(". Se descartó 1 que no está en un catálogo conocido", ". 1 was left out because it isn’t in a known catalog"),
            _ => T($". Se descartaron {skipped} que no están en un catálogo conocido", $". {skipped} were left out because they aren’t in a known catalog"),
        };
        string count = Rows.Count == 1 ? T("1 programa", "1 program") : T($"{Rows.Count} programas", $"{Rows.Count} programs");
        return T($"De «{name}»: {count}{there}{left}", $"From “{name}”: {count}{there}{left}");
    }

    private void MarkInstalled()
    {
        foreach (CatalogueRow row in Rows) row.IsInstalled = installed.Contains(row.Program.Id);
    }
}
