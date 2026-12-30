using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa instalado.</summary>
public sealed class InstalledRow(InstalledProgram program) : ProgramRow
{
    public InstalledProgram Program { get; } = program;

    public override string Name => Program.Name;

    public string VersionText => ProgramVersion.IsKnown(Program.Version) ? Program.Version : "";

    /// <summary>El identificador solo si dice algo: los de fuera del catálogo son claves internas de Windows.</summary>
    public string IdText => Program.Id.StartsWith(@"ARP\", StringComparison.OrdinalIgnoreCase) ? T("Instalado fuera de winget", "Installed outside winget")
        : Program.Id.StartsWith(@"MSIX\", StringComparison.OrdinalIgnoreCase) ? T("Aplicación de Windows", "Windows app")
        : Program.Id;

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString() => $"{Name}{(VersionText.Length > 0 ? $", {T("versión", "version")} {VersionText}" : "")}, {IdText}{SpokenStatus}";
}

/// <summary>Estado de la pestaña Instalados.</summary>
/// <param name="winget">Quien lee y desinstala.</param>
/// <param name="worker">Quien hace los trabajos de uno en uno.</param>
/// <param name="findLeftovers">Busca restos: recibe lo desinstalado y lo que queda.</param>
/// <param name="settings">Los ajustes.</param>
/// <param name="time">El reloj.</param>
/// <param name="culture">Para ordenar los nombres.</param>
public sealed partial class InstalledViewModel(
    IWinget winget, ProgramWorker worker, Func<IReadOnlyList<InstalledProgram>, IReadOnlyList<InstalledProgram>, IReadOnlyList<Leftover>> findLeftovers,
    AppSettings settings, TimeProvider time, CultureInfo culture) : ObservableObject
{
    /// <summary>Pasado este tiempo, algo se puede haber instalado o quitado por fuera.</summary>
    private static readonly TimeSpan _freshness = TimeSpan.FromMinutes(10);

    private List<InstalledRow>? _all;
    private HashSet<string> _components = [];
    private Task? _loading;

    /// <summary>Lo desinstalado de lo que todavía no se han ofrecido los restos.</summary>
    private readonly List<InstalledProgram> _removed = [];

    /// <summary>Cuándo empezó la última lectura buena, y cuántos trabajos habían terminado entonces.</summary>
    private (long Time, int Finished) _readAt;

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

    /// <summary>
    /// Lee lo instalado, si no se ha leído, si Timonel ha cambiado algo desde entonces o si hace mucho. Con un trabajo en marcha no se
    /// vuelve a leer: sus filas enseñan cómo va.
    /// </summary>
    public Task EnsureLoadedAsync() => _all is null || (IsStale && !worker.IsRunning) ? ReloadAsync() : Task.CompletedTask;

    /// <summary>Vuelve a leer lo instalado. Si ya se está leyendo, espera a esa lectura.</summary>
    public Task ReloadAsync() => _loading is { IsCompleted: false } ? _loading : _loading = LoadAsync();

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
    /// <returns>Qué contar al terminar.</returns>
    public async Task<string> UninstallAsync(IReadOnlyList<InstalledRow> rows)
    {
        Error = "";
        try
        {
            IReadOnlyList<InstalledProgram> before = [.. (_all ?? []).Select(r => r.Program)];
            return await worker.RunAsync(
                rows, WorkWords.Uninstall,
                (row, progress, _) =>
                {
                    // No descarga nada: el desinstalador arranca enseguida.
                    progress.Report(new UpdateProgress(UpdatePhase.Installing, null));
                    return winget.UninstallAsync(row.Program, row.Program.VersionToName(before), settings.SilentUpdates);
                },
                (row, problem) =>
                {
                    if (problem is null) _removed.Add(row.Program);
                });
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            return "";
        }
    }

    /// <summary>
    /// Las carpetas que quizá dejó lo desinstalado desde la última vez. Se buscan al ir a ofrecerlas: entretanto se puede haber vuelto a
    /// instalar, y entonces ya no son restos.
    /// </summary>
    public async Task<IReadOnlyList<Leftover>> TakeLeftoversAsync()
    {
        if (_removed.Count == 0) return [];

        InstalledProgram[] removed = [.. _removed], remaining = [.. (_all ?? []).Where(r => r.Status != ProgramStatus.Done).Select(r => r.Program)];
        _removed.Clear();
        return await Task.Run(() => findLeftovers(removed, remaining));
    }

    private bool IsStale => _readAt.Finished != worker.Finished || time.GetElapsedTime(_readAt.Time) > _freshness;

    partial void OnFilterChanged(string value) => Show();

    private async Task LoadAsync()
    {
        IsLoading = true;
        Error = "";

        // De antes de preguntar: si algo cambia mientras winget contesta, esta lectura ya nace vieja.
        (long, int) now = (time.GetTimestamp(), worker.Finished);
        try
        {
            IReadOnlyList<InstalledProgram> programs = await winget.GetInstalledAsync(CancellationToken.None);
            _readAt = now;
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

        EmptyText = Rows.Count > 0 ? "" : filter.Length > 0 ? T($"Nada instalado coincide con «{filter}».", $"Nothing installed matches “{filter}”.") : T("winget no encuentra nada instalado.", "winget can’t find anything installed.");
        string count = _all.Count.ToString("N0", culture), parts = _components.Count.ToString("N0", culture);
        Summary = (_all.Count == 1 ? T("1 instalado", "1 installed") : T($"{count} instalados", $"{count} installed")) + _components.Count switch
        {
            0 => "",
            1 => T(", sin contar 1 componente de Windows que no conviene quitar", ", not counting 1 Windows component best left alone"),
            _ => T($", sin contar {parts} componentes de Windows que no conviene quitar", $", not counting {parts} Windows components best left alone"),
        };
    }
}
