using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Un programa con una versión nueva.</summary>
public sealed class UpdateRow(ProgramUpdate update) : ProgramRow
{
    public ProgramUpdate Update { get; } = update;

    public override string Name => Update.Name;

    /// <summary>La versión instalada, o por qué no se sabe.</summary>
    public string InstalledText { get; } =
        ProgramVersion.IsKnown(update.Installed) ? update.Installed
        : update.Installed.TrimStart().StartsWith('<') ? T("anterior a", "earlier than") + $" {update.Installed.TrimStart(' ', '<')}"
        : T("desconocida", "unknown");

    public string VersionText => $"{InstalledText} → {Update.Available}";

    public string JumpText { get; } = ProgramVersion.Jump(update.Installed, update.Available) switch
    {
        VersionJump.Major => T("Mayor", "Major"),
        VersionJump.Minor => T("Menor", "Minor"),
        VersionJump.Patch => T("Parche", "Patch"),
        _ => "",
    };

    /// <summary>Qué quiere decir el cambio, para quien no sabe cómo se numeran las versiones; <c>null</c> si no se sabe cuál es.</summary>
    public string? JumpTip { get; } = ProgramVersion.Jump(update.Installed, update.Available) switch
    {
        VersionJump.Major => T("Una versión nueva de las grandes: algo puede funcionar de otra manera", "A big new version: some things may work differently"),
        VersionJump.Minor => T("Suele traer mejoras, sin cambiar lo que ya usas", "It usually brings improvements, without changing what you already use"),
        VersionJump.Patch => T("Suele traer solo arreglos", "It usually brings only fixes"),
        _ => null,
    };

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string kind = JumpText.ToLowerInvariant();
        string jump = kind.Length == 0 ? ""
            : ProgramVersion.Jump(Update.Installed, Update.Available) == VersionJump.Patch ? T(", cambio de parche", ", patch change")
            : T($", cambio {kind}", $", {kind} change");
        return $"{Name}, {Update.Id}, {T("versión", "version")} {InstalledText}, {T("disponible", "available")} {Update.Available}{jump}{SpokenStatus}";
    }
}

/// <summary>Estado de la pestaña Actualizaciones.</summary>
public sealed partial class UpdatesViewModel(
    IWinget winget, ProgramWorker worker, SinglePermission permission, UpdateHistory history, AppSettings settings, Action save, TimeProvider time, CultureInfo culture)
    : ObservableObject
{
    private IReadOnlyList<ProgramUpdate> _all = [];

    /// <summary>Los programas con versión nueva, por nombre y sin los ocultos.</summary>
    public ObservableCollection<UpdateRow> Rows { get; } = [];

    /// <summary>Si está preguntando a winget.</summary>
    [ObservableProperty]
    public partial bool IsChecking { get; private set; }

    /// <summary>Cuándo se consultó.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>Por qué falló winget; vacío si no falló.</summary>
    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    /// <summary>Qué decir cuando no hay filas; vacío si las hay.</summary>
    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    /// <summary>Si ya se consultó alguna vez desde que se abrió la app.</summary>
    public bool HasChecked { get; private set; }

    /// <summary>Lo que el usuario no quiere ver, por orden alfabético: el identificador y, si es solo una versión, cuál.</summary>
    public IReadOnlyList<(string Id, string? Version)> Hidden =>
    [
        .. settings.ExcludedUpdates.Select(id => (Id: id, Version: (string?)null))
            .Concat(settings.SkippedUpdates.Select(s => (Id: s.Key, Version: (string?)s.Value)))
            .OrderBy(h => h.Id, StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>Cuántas hay sin instalar, para la insignia del menú.</summary>
    [ObservableProperty]
    public partial int PendingCount { get; private set; }

    /// <summary>Pregunta a winget qué tiene versión nueva.</summary>
    /// <returns>Las que no estaban en la consulta anterior, sin los programas ocultos.</returns>
    public async Task<IReadOnlyList<ProgramUpdate>> CheckAsync()
    {
        if (IsChecking || worker.IsRunning) return [];

        IsChecking = true;
        Error = "";
        EmptyText = "";
        Summary = T("Consultando a winget…", "Asking winget…");
        try
        {
            _all = await winget.GetUpdatesAsync(CancellationToken.None);
            HasChecked = true;
            ForgetOldSkips();

            // Lo que se dio por actualizado y winget sigue ofreciendo no se actualizó: vuelve como nuevo, para poder pedirlo otra vez.
            foreach (UpdateRow done in Rows.Where(r => r.Status == ProgramStatus.Done).ToList()) Rows.Remove(done);
            Show();

            // Con el día siempre: en la bandeja pueden pasar varios sin volver a consultar, y este texto no se reescribe.
            Summary = T("Última consulta:", "Last checked:") + $" {time.GetLocalNow().ToString("g", culture)}";

            IReadOnlyList<ProgramUpdate> news = [.. Rows.Select(r => r.Update).Where(u => settings.KnownUpdates.GetValueOrDefault(u.Id) != u.Available)];
            settings.KnownUpdates = Rows.ToDictionary(r => r.Update.Id, r => r.Update.Available);
            settings.LastUpdateCheck = time.GetUtcNow();
            save();
            return news;
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            Summary = "";
            return [];
        }
        finally
        {
            IsChecking = false;
        }
    }

    /// <summary>Los que entran en «Actualizar todo».</summary>
    public IReadOnlyList<UpdateRow> ForAll() => [.. Rows.Where(r => r.IsAvailable && r.Update.IsForAll && !HasOtherInstaller(r.Update.Id))];

    /// <summary>Qué va a preguntar Windows al actualizar unos programas.</summary>
    public string DescribePermission(IReadOnlyList<UpdateRow> rows) => permission.Describe(rows.Select(r => (r.Update.Id, r.Update.Source)));

    /// <summary>Actualiza unos programas y devuelve qué contar al terminar.</summary>
    public async Task<string> UpdateAsync(IReadOnlyList<UpdateRow> rows)
    {
        Error = "";
        try
        {
            await using PermissionBatch batch = permission.Prepare(
                ProgramVerb.Update, rows.Where(r => r.IsAvailable).Select(r => (r.Update.Id, r.Update.Source)));
            return await worker.RunAsync(
                rows, WorkWords.Update,
                async (row, progress, cancellation) =>
                {
                    WingetResult result = await batch.RunAsync(
                        row.Update.Id, () => winget.UpdateAsync(row.Update, settings.SilentUpdates, progress, cancellation), progress, cancellation);
                    if (result.HasOtherInstaller || result.Succeeded) RememberOtherInstaller(row.Update.Id, result.HasOtherInstaller);
                    return result;
                },
                (row, problem) => history.Add(new UpdateRecord(time.GetLocalNow(), row.Name, row.InstalledText, row.Update.Available, problem)));
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            return "";
        }
        finally
        {
            CountPending();
        }
    }

    /// <summary>Quita un programa de la lista.</summary>
    /// <param name="row">El programa.</param>
    /// <param name="onlyThisVersion">Si vuelve a salir cuando haya otra versión, o no sale nunca más.</param>
    public void Hide(UpdateRow row, bool onlyThisVersion)
    {
        Unhide(row.Update.Id, refresh: false);
        if (onlyThisVersion) settings.SkippedUpdates[row.Update.Id] = row.Update.Available;
        else settings.ExcludedUpdates.Add(row.Update.Id);
        Rows.Remove(row);
        ShowEmptyText();
        save();
    }

    /// <summary>Vuelve a enseñar un programa oculto.</summary>
    public void Unhide(string id) => Unhide(id, refresh: true);

    private void Unhide(string id, bool refresh)
    {
        settings.ExcludedUpdates.RemoveAll(e => e.Equals(id, StringComparison.OrdinalIgnoreCase));
        settings.SkippedUpdates.Remove(id);
        if (!refresh) return;

        Show();
        save();
    }

    private bool HasOtherInstaller(string id) => settings.OtherInstallerUpdates.Contains(id, StringComparer.OrdinalIgnoreCase);

    /// <summary>Anota si winget puede con un programa. Si a mano acaba pudiendo, vuelve a entrar en «Actualizar todo».</summary>
    private void RememberOtherInstaller(string id, bool isOther)
    {
        if (HasOtherInstaller(id) == isOther) return;

        if (isOther) settings.OtherInstallerUpdates.Add(id);
        else settings.OtherInstallerUpdates.RemoveAll(e => e.Equals(id, StringComparison.OrdinalIgnoreCase));
        save();
    }

    /// <summary>Una versión omitida caduca sola en cuanto sale otra.</summary>
    private void ForgetOldSkips()
    {
        var stale = settings.SkippedUpdates.Where(s => !_all.Any(u => u.Id == s.Key && u.Available == s.Value)).Select(s => s.Key).ToList();
        foreach (string id in stale) settings.SkippedUpdates.Remove(id);
        if (stale.Count > 0) save();
    }

    /// <summary>Quita las filas que sobren y añade las que falten, sin tocar las demás: pueden estar elegidas, a medias o decir por qué fallaron.</summary>
    private void Show()
    {
        IEnumerable<ProgramUpdate> visible = _all
            .Where(u => !settings.ExcludedUpdates.Contains(u.Id, StringComparer.OrdinalIgnoreCase)
                && !(settings.SkippedUpdates.TryGetValue(u.Id, out string? skipped) && skipped == u.Available))
            .OrderBy(u => u.Name, StringComparer.Create(culture, ignoreCase: true));
        Rows.Show([.. visible.Select(u => Rows.FirstOrDefault(r => r.Update == u) ?? CreateRow(u))]);
        ShowEmptyText();
    }

    private UpdateRow CreateRow(ProgramUpdate update)
    {
        var row = new UpdateRow(update);
        if (HasOtherInstaller(update.Id)) row.Set(ProgramStatus.Failed, WingetOutput.OtherInstaller);
        return row;
    }

    private void ShowEmptyText()
    {
        CountPending();
        EmptyText = Rows.Count > 0 || !HasChecked ? ""
            : _all.Count > 0 ? T("Las únicas actualizaciones que hay están ocultas.", "The only updates available are hidden.")
            : T("Todo está al día.", "Everything is up to date.");
    }

    private void CountPending() => PendingCount = Rows.Count(r => r.Status != ProgramStatus.Done);
}
