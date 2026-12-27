using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa instalado.</summary>
public sealed class InstalledRow(InstalledProgram program) : ProgramRow
{
    public InstalledProgram Program { get; } = program;

    public override string Name => Program.Name;

    public string VersionText => ProgramVersion.IsKnown(Program.Version) ? Program.Version : "";

    /// <summary>El identificador solo si dice algo: los de fuera del catálogo son claves internas de Windows.</summary>
    public string IdText => Program.Id.StartsWith(@"ARP\", StringComparison.OrdinalIgnoreCase) ? "Instalado fuera de winget"
        : Program.Id.StartsWith(@"MSIX\", StringComparison.OrdinalIgnoreCase) ? "Aplicación de Windows"
        : Program.Id;

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString() => $"{Name}{(VersionText.Length > 0 ? $", versión {VersionText}" : "")}, {IdText}{SpokenStatus}";
}

/// <summary>Estado de la pestaña Instalados.</summary>
/// <param name="winget">Quien lee y desinstala.</param>
/// <param name="worker">Quien hace los trabajos de uno en uno.</param>
/// <param name="findLeftovers">Busca restos: recibe lo desinstalado y lo que queda.</param>
/// <param name="settings">Los ajustes.</param>
/// <param name="culture">Para ordenar los nombres.</param>
public sealed partial class InstalledViewModel(
    IWinget winget, ProgramWorker worker, Func<IReadOnlyList<InstalledProgram>, IReadOnlyList<InstalledProgram>, IReadOnlyList<Leftover>> findLeftovers,
    AppSettings settings, CultureInfo culture) : ObservableObject
{
    private List<InstalledRow>? _all;
    private HashSet<string> _components = [];
    private Task? _loading;

    /// <summary>Los que coinciden con el filtro, por nombre.</summary>
    public ObservableCollection<InstalledRow> Rows { get; } = [];

    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    [ObservableProperty]
    public partial string Filter { get; set; } = "";

    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    /// <summary>Lee lo instalado, si no se ha leído ya o algo lo cambió.</summary>
    public Task EnsureLoadedAsync() => _all is null ? ReloadAsync() : Task.CompletedTask;

    /// <summary>Vuelve a leer lo instalado. Si ya se está leyendo, espera a esa lectura.</summary>
    public Task ReloadAsync() => _loading is { IsCompleted: false } ? _loading : _loading = LoadAsync();

    /// <summary>Algo se instaló: la próxima vez habrá que leer de nuevo.</summary>
    public void Invalidate() => _all = null;

    /// <summary>Si está instalado un programa del catálogo.</summary>
    public bool Contains(string id) => _components.Contains(id) || _all?.Any(r => r.Status != ProgramStatus.Done && r.Program.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) == true;

    /// <summary>Lo que se puede llevar a otro equipo, y cuántos programas no están en ningún catálogo del que instalarlos.</summary>
    public (IReadOnlyList<InstalledProgram> Programs, int Left) ToExport()
    {
        InstalledProgram[] present = [.. (_all ?? []).Where(r => r.Status != ProgramStatus.Done).Select(r => r.Program)];
        InstalledProgram[] carried = [.. present.Where(ProgramList.CanCarry)];
        return (carried, present.Length - carried.Length);
    }

    /// <summary>Desinstala unos programas.</summary>
    /// <returns>Qué contar al terminar, y las carpetas que quizá quedaron.</returns>
    public async Task<(string Summary, IReadOnlyList<Leftover> Leftovers)> UninstallAsync(IReadOnlyList<InstalledRow> rows)
    {
        Error = "";
        var removed = new List<InstalledProgram>();
        try
        {
            IReadOnlyList<InstalledProgram> before = [.. (_all ?? []).Select(r => r.Program)];
            string summary = await worker.RunAsync(
                rows, WorkWords.Uninstall,
                (row, progress, _) =>
                {
                    // No descarga nada: el desinstalador arranca enseguida.
                    progress.Report(new UpdateProgress(UpdatePhase.Installing, null));
                    return winget.UninstallAsync(row.Program, row.Program.VersionToName(before), settings.SilentUpdates);
                },
                (row, problem) =>
                {
                    if (problem is null) removed.Add(row.Program);
                });
            if (removed.Count == 0) return (summary, []);

            IReadOnlyList<InstalledProgram> remaining = [.. before.Except(removed)];
            return (summary, await Task.Run(() => findLeftovers(removed, remaining)));
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            return ("", []);
        }
    }

    partial void OnFilterChanged(string value) => Show();

    private async Task LoadAsync()
    {
        IsLoading = true;
        Error = "";
        try
        {
            IReadOnlyList<InstalledProgram> programs = await winget.GetInstalledAsync(CancellationToken.None);
            _all =
            [
                .. programs.Where(p => !p.IsComponent)
                    .OrderBy(p => p.Name, StringComparer.Create(culture, ignoreCase: true)).Select(p => new InstalledRow(p)),
            ];
            _components = programs.Where(p => p.IsComponent).Select(p => p.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Show();
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void Show()
    {
        if (_all is null) return;

        string filter = Filter.Trim();
        Rows.Clear();
        foreach (InstalledRow row in _all.Where(r => filter.Length == 0
            || r.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || r.Program.Id.Contains(filter, StringComparison.CurrentCultureIgnoreCase)))
        {
            Rows.Add(row);
        }

        EmptyText = Rows.Count > 0 ? "" : filter.Length > 0 ? $"Nada instalado coincide con «{filter}»." : "winget no encuentra nada instalado.";
        Summary = $"{_all.Count.ToString("N0", culture)} instalados"
            + (_components.Count > 0 ? $", sin contar {_components.Count.ToString("N0", culture)} componentes de Windows que no conviene quitar" : "");
    }
}
