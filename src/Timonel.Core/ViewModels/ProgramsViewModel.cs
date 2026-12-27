using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Storage;

namespace Timonel.Core.ViewModels;

/// <summary>Cómo va la actualización de un programa.</summary>
public enum ProgramStatus
{
    None,
    Waiting,
    Working,
    Done,
    Failed,
}

/// <summary>Una fila de la lista de actualizaciones.</summary>
public sealed partial class ProgramRow(ProgramUpdate update) : ObservableObject
{
    public ProgramUpdate Update { get; } = update;

    /// <summary>La versión instalada, o por qué no se sabe.</summary>
    public string InstalledText { get; } =
        ProgramVersion.IsKnown(update.Installed) ? update.Installed
        : update.Installed.TrimStart().StartsWith('<') ? $"anterior a {update.Installed.TrimStart(' ', '<')}"
        : "desconocida";

    public string VersionText => $"{InstalledText} → {Update.Available}";

    public string JumpText { get; } = ProgramVersion.Jump(update.Installed, update.Available) switch
    {
        VersionJump.Major => "Mayor",
        VersionJump.Minor => "Menor",
        VersionJump.Patch => "Parche",
        _ => "",
    };

    [ObservableProperty]
    public partial ProgramStatus Status { get; private set; }

    [ObservableProperty]
    public partial string StatusText { get; private set; } = "";

    /// <summary>Cuánto se ha descargado, de 0 a 100.</summary>
    [ObservableProperty]
    public partial double Percent { get; private set; }

    /// <summary>Si trabaja pero no se sabe cuánto le queda.</summary>
    [ObservableProperty]
    public partial bool IsIndeterminate { get; private set; }

    /// <summary>Si se puede pedir que se actualice.</summary>
    public bool CanUpdate => Status is ProgramStatus.None or ProgramStatus.Failed;

    internal void Set(ProgramStatus status, string text = "")
    {
        Status = status;
        StatusText = text;
        Percent = 0;
        IsIndeterminate = status == ProgramStatus.Working;
    }

    internal void Report(UpdateProgress progress)
    {
        // Un aviso rezagado puede llegar cuando ya terminó.
        if (Status != ProgramStatus.Working) return;

        IsIndeterminate = progress.Percent is null;
        Percent = progress.Percent ?? 0;
        StatusText = progress.Phase switch
        {
            UpdatePhase.Preparing => "Preparando",
            UpdatePhase.Downloading => progress.Percent is { } percent ? $"Descargando, {(int)percent} %" : "Descargando",
            _ => "Instalando",
        };
    }

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString()
    {
        string jump = JumpText.Length > 0 ? $", cambio {JumpText.ToLowerInvariant()}" : "";
        string status = StatusText.Length > 0 ? $", {StatusText}" : "";
        return $"{Update.Name}, versión {InstalledText}, disponible {Update.Available}{jump}{status}";
    }
}

/// <summary>Estado de la página Programas.</summary>
public sealed partial class ProgramsViewModel(
    IWinget winget, UpdateHistory history, AppSettings settings, Action save, TimeProvider time, CultureInfo culture) : ObservableObject
{
    private IReadOnlyList<ProgramUpdate> _all = [];
    private CancellationTokenSource? _cancellation;

    /// <summary>Los programas con versión nueva, por nombre y sin los ocultos.</summary>
    public ObservableCollection<ProgramRow> Rows { get; } = [];

    /// <summary>Si está preguntando a winget.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    public partial bool IsChecking { get; private set; }

    /// <summary>Si está actualizando.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    public partial bool IsUpdating { get; private set; }

    /// <summary>Si ya se pidió cancelar y queda algo por terminar.</summary>
    [ObservableProperty]
    public partial bool IsCancelling { get; private set; }

    /// <summary>Qué está pasando o cuándo se consultó.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>Por qué falló la última consulta; vacío si no falló.</summary>
    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    /// <summary>Qué decir cuando no hay filas; vacío si las hay.</summary>
    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    public bool IsBusy => IsChecking || IsUpdating;

    /// <summary>Si ya se consultó alguna vez desde que se abrió la app.</summary>
    public bool HasChecked { get; private set; }

    /// <summary>Lo que el usuario no quiere ver, por orden alfabético: el identificador y, si es solo una versión, cuál.</summary>
    public IReadOnlyList<(string Id, string? Version)> Hidden =>
    [
        .. settings.ExcludedUpdates.Select(id => (Id: id, Version: (string?)null))
            .Concat(settings.SkippedUpdates.Select(s => (Id: s.Key, Version: (string?)s.Value)))
            .OrderBy(h => h.Id, StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>Pregunta a winget qué tiene versión nueva.</summary>
    public async Task CheckAsync()
    {
        if (IsBusy) return;

        IsChecking = true;
        Error = "";
        EmptyText = "";
        Summary = "Consultando a winget…";
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            _all = await winget.GetUpdatesAsync(cancellation.Token);
            HasChecked = true;
            ForgetOldSkips();
            Rows.Clear();
            Show();
            Summary = $"Consultado a las {time.GetLocalNow().ToString("t", culture)}";
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
            Summary = "";
        }
        catch (OperationCanceledException)
        {
            Summary = "Consulta cancelada";
        }
        finally
        {
            _cancellation = null;
            IsChecking = false;
        }
    }

    /// <summary>Los que entran en «Actualizar todo».</summary>
    public IReadOnlyList<ProgramRow> ForAll() => [.. Rows.Where(r => r.CanUpdate && r.Update.IsForAll)];

    /// <summary>Actualiza unos programas, de uno en uno: Windows no admite dos instalaciones a la vez.</summary>
    /// <returns>Qué contar al terminar.</returns>
    public async Task<string> UpdateAsync(IReadOnlyList<ProgramRow> rows)
    {
        rows = [.. rows.Where(r => r.CanUpdate)];
        if (IsBusy || rows.Count == 0) return "";

        IsUpdating = true;
        int done = 0, restarts = 0;
        var failed = new List<string>();
        foreach (ProgramRow row in rows) row.Set(ProgramStatus.Waiting, "En espera");
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            for (int i = 0; i < rows.Count && !cancellation.IsCancellationRequested; i++)
            {
                ProgramRow row = rows[i];
                Summary = rows.Count == 1 ? $"Actualizando {row.Update.Name}" : $"Actualizando {row.Update.Name}, {i + 1} de {rows.Count}";
                row.Set(ProgramStatus.Working, "Preparando");

                WingetResult result = await winget.UpdateAsync(
                    row.Update, settings.SilentUpdates, new Progress<UpdateProgress>(row.Report), cancellation.Token);
                string? problem = result.Succeeded ? null : WingetOutput.ExplainFailure(result);
                row.Set(
                    problem is null ? ProgramStatus.Done : ProgramStatus.Failed,
                    problem ?? (result.NeedsRestart ? "Actualizado; falta reiniciar Windows" : "Actualizado"));
                history.Add(new UpdateRecord(time.GetLocalNow(), row.Update.Name, row.InstalledText, row.Update.Available, problem));

                if (problem is not null) failed.Add(row.Update.Name);
                else done++;
                if (result.NeedsRestart) restarts++;
            }
        }
        catch (OperationCanceledException)
        {
            // Se cortó mientras descargaba: ese programa sigue como estaba.
        }
        catch (WingetException ex)
        {
            Error = ex.Message;
        }
        finally
        {
            foreach (ProgramRow row in rows.Where(r => r.Status is ProgramStatus.Waiting or ProgramStatus.Working)) row.Set(ProgramStatus.None);
            _cancellation = null;
            IsCancelling = false;
            IsUpdating = false;
            Summary = "";
        }

        return Describe(done, failed, rows.Count - done - failed.Count, restarts);
    }

    /// <summary>Pide parar. Lo que ya se está instalando termina; lo demás no llega a empezar.</summary>
    public void Cancel()
    {
        if (_cancellation is not { } cancellation) return;

        if (IsUpdating)
        {
            IsCancelling = true;
            Summary = "Cancelando: lo que ya se esté instalando va a terminar";
        }

        cancellation.Cancel();
    }

    /// <summary>Quita un programa de la lista.</summary>
    /// <param name="row">El programa.</param>
    /// <param name="onlyThisVersion">Si vuelve a salir cuando haya otra versión, o no sale nunca más.</param>
    public void Hide(ProgramRow row, bool onlyThisVersion)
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

    /// <summary>Una versión omitida caduca sola en cuanto sale otra.</summary>
    private void ForgetOldSkips()
    {
        var stale = settings.SkippedUpdates.Where(s => !_all.Any(u => u.Id == s.Key && u.Available == s.Value)).Select(s => s.Key).ToList();
        foreach (string id in stale) settings.SkippedUpdates.Remove(id);
        if (stale.Count > 0) save();
    }

    /// <summary>Añade las filas que falten, sin tocar las que ya están: pueden estar elegidas o a medias.</summary>
    private void Show()
    {
        IEnumerable<ProgramUpdate> visible = _all
            .Where(u => !settings.ExcludedUpdates.Contains(u.Id, StringComparer.OrdinalIgnoreCase)
                && !(settings.SkippedUpdates.TryGetValue(u.Id, out string? skipped) && skipped == u.Available))
            .OrderBy(u => u.Name, StringComparer.Create(culture, ignoreCase: true));
        int index = 0;
        foreach (ProgramUpdate update in visible)
        {
            if (index >= Rows.Count || Rows[index].Update != update) Rows.Insert(index, new ProgramRow(update));
            index++;
        }

        ShowEmptyText();
    }

    private void ShowEmptyText() => EmptyText = Rows.Count > 0 || !HasChecked ? ""
        : _all.Count > 0 ? "Las únicas actualizaciones que hay están ocultas."
        : "Todo está al día.";

    private static string Describe(int done, List<string> failed, int left, int restarts)
    {
        var sentences = new List<string>();
        if (done > 0) sentences.Add(done == 1 ? "Se actualizó 1 programa." : $"Se actualizaron {done} programas.");
        if (failed.Count > 0) sentences.Add($"No se pudo con {string.Join(", ", failed)}: el motivo está en su fila.");
        if (left > 0) sentences.Add(left == 1 ? "Queda 1 sin actualizar." : $"Quedan {left} sin actualizar.");
        if (restarts > 0) sentences.Add("Reinicia Windows para terminar.");
        return string.Join(" ", sentences);
    }
}
