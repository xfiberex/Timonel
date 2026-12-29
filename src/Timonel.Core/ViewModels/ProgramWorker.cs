using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Cómo va el trabajo sobre un programa.</summary>
public enum ProgramStatus
{
    None,
    Waiting,
    Working,
    Done,
    Failed,
}

/// <summary>Una fila sobre la que se puede trabajar: actualizar, instalar o desinstalar.</summary>
public abstract partial class ProgramRow : ObservableObject
{
    /// <summary>El nombre del programa.</summary>
    public abstract string Name { get; }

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

    /// <summary>Si se puede pedir. Lo que falló se puede repetir; lo que ya se hizo, no.</summary>
    public virtual bool IsAvailable => Status is ProgramStatus.None or ProgramStatus.Failed;

    internal void Set(ProgramStatus status, string text = "")
    {
        Status = status;
        StatusText = text;
        Percent = 0;
        IsIndeterminate = status == ProgramStatus.Working;
    }

    internal void Report(UpdateProgress progress, string installing)
    {
        // Un aviso rezagado puede llegar cuando ya terminó.
        if (Status != ProgramStatus.Working) return;

        IsIndeterminate = progress.Percent is null;
        Percent = progress.Percent ?? 0;
        StatusText = progress.Phase switch
        {
            UpdatePhase.Preparing => T("Preparando", "Preparing"),
            UpdatePhase.Downloading => T("Descargando", "Downloading") + (progress.Percent is { } percent ? $", {(int)percent}{Format.PercentSign}" : ""),
            _ => installing,
        };
    }

    /// <summary>El estado, para añadirlo a lo que dice el lector de pantalla.</summary>
    protected string SpokenStatus => StatusText.Length > 0 ? $", {StatusText}" : "";
}

/// <summary>Las palabras de cada trabajo.</summary>
/// <param name="Doing">«Actualizando».</param>
/// <param name="Working">Lo que dice la fila con el instalador en marcha: «Instalando».</param>
/// <param name="Done">«Actualizado».</param>
/// <param name="One">«Se actualizó 1 programa.».</param>
/// <param name="Many">«Se actualizaron {0} programas.».</param>
/// <param name="Left">«sin actualizar».</param>
public sealed record WorkWords(string Doing, string Working, string Done, string One, string Many, string Left)
{
    public static WorkWords Update => new(
        T("Actualizando", "Updating"), T("Instalando", "Installing"), T("Actualizado", "Updated"),
        T("Se actualizó 1 programa.", "1 program was updated."), T("Se actualizaron {0} programas.", "{0} programs were updated."),
        T("sin actualizar", "not updated"));

    public static WorkWords Install => new(
        T("Instalando", "Installing"), T("Instalando", "Installing"), T("Instalado", "Installed"),
        T("Se instaló 1 programa.", "1 program was installed."), T("Se instalaron {0} programas.", "{0} programs were installed."),
        T("sin instalar", "not installed"));

    public static WorkWords Uninstall => new(
        T("Desinstalando", "Uninstalling"), T("Desinstalando", "Uninstalling"), T("Desinstalado", "Uninstalled"),
        T("Se desinstaló 1 programa.", "1 program was uninstalled."), T("Se desinstalaron {0} programas.", "{0} programs were uninstalled."),
        T("sin desinstalar", "not uninstalled"));
}

/// <summary>
/// Hace un trabajo detrás de otro. Lo comparten las tres pestañas de Programas, porque Windows no admite dos instalaciones
/// a la vez.
/// </summary>
public sealed partial class ProgramWorker : ObservableObject
{
    private CancellationTokenSource? _cancellation;

    [ObservableProperty]
    public partial bool IsRunning { get; private set; }

    /// <summary>Cuántas veces ha terminado de trabajar. Si cambia, lo instalado ya puede ser otra cosa.</summary>
    public int Finished { get; private set; }

    /// <summary>Si ya se pidió parar y queda algo por terminar.</summary>
    [ObservableProperty]
    public partial bool IsCancelling { get; private set; }

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>Trabaja sobre unas filas, de una en una. Un fallo no detiene las demás.</summary>
    /// <param name="rows">Las filas.</param>
    /// <param name="words">Cómo contarlo.</param>
    /// <param name="work">El trabajo sobre una.</param>
    /// <param name="finished">Recibe cada una al terminar, con el motivo del fallo o <c>null</c>.</param>
    /// <returns>Qué contar al final; vacío si no había nada que hacer.</returns>
    /// <exception cref="WingetException">winget no está.</exception>
    public async Task<string> RunAsync<TRow>(
        IReadOnlyList<TRow> rows, WorkWords words, Func<TRow, IProgress<UpdateProgress>, CancellationToken, Task<WingetResult>> work,
        Action<TRow, string?> finished) where TRow : ProgramRow
    {
        rows = [.. rows.Where(r => r.IsAvailable)];
        if (IsRunning || rows.Count == 0) return "";

        IsRunning = true;
        int done = 0, restarts = 0;
        string denied = "";
        var failed = new List<string>();
        foreach (TRow row in rows) row.Set(ProgramStatus.Waiting, T("En espera", "Waiting"));
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            for (int i = 0; i < rows.Count && !cancellation.IsCancellationRequested; i++)
            {
                TRow row = rows[i];
                Summary = rows.Count == 1 ? $"{words.Doing} {row.Name}" : $"{words.Doing} {row.Name}, {i + 1} {T("de", "of")} {rows.Count}";
                row.Set(ProgramStatus.Working, T("Preparando", "Preparing"));

                WingetResult result = await work(row, new Progress<UpdateProgress>(p => row.Report(p, words.Working)), cancellation.Token);
                string? problem = result.Succeeded ? null : WingetOutput.ExplainFailure(result);
                row.Set(
                    problem is null ? ProgramStatus.Done : ProgramStatus.Failed,
                    problem ?? (result.NeedsRestart ? $"{words.Done}; {T("falta reiniciar Windows", "Windows still has to restart")}" : words.Done));
                if (problem is null) done++;
                else failed.Add(row.Name);
                if (result.NeedsRestart) restarts++;
                finished(row, problem);
            }
        }
        catch (PermissionDeniedException ex)
        {
            denied = ex.Message + " ";
        }
        catch (OperationCanceledException)
        {
            // Se cortó mientras descargaba: ese programa sigue como estaba.
        }
        finally
        {
            foreach (TRow row in rows.Where(r => r.Status is ProgramStatus.Waiting or ProgramStatus.Working)) row.Set(ProgramStatus.None);
            _cancellation = null;
            Finished++;
            IsCancelling = false;
            IsRunning = false;
            Summary = "";
        }

        return denied + Describe(words, done, failed, rows.Count - done - failed.Count, restarts);
    }

    /// <summary>Pide parar. Lo que ya se está instalando termina; lo demás no llega a empezar.</summary>
    public void Cancel()
    {
        if (_cancellation is not { } cancellation) return;

        IsCancelling = true;
        Summary = T("Cancelando: lo que ya haya empezado va a terminar", "Canceling: whatever has already started will finish");
        cancellation.Cancel();
    }

    private static string Describe(WorkWords words, int done, List<string> failed, int left, int restarts)
    {
        var sentences = new List<string>();
        if (done > 0) sentences.Add(done == 1 ? words.One : string.Format(System.Globalization.CultureInfo.InvariantCulture, words.Many, done));
        if (failed.Count > 0) sentences.Add(failed.Count == 1
            ? T($"No se pudo con {failed[0]}: el motivo está en su fila.", $"{failed[0]} failed: its row says why.")
            : T($"No se pudo con {List(failed)}: el motivo de cada uno está en su fila.", $"{List(failed)} failed: each row says why."));
        if (left > 0) sentences.Add(left == 1
            ? T($"Queda 1 {words.Left}.", $"1 was {words.Left}.")
            : T($"Quedan {left} {words.Left}.", $"{left} were {words.Left}."));
        if (restarts > 0) sentences.Add(T("Reinicia Windows para terminar.", "Restart Windows to finish."));
        return string.Join(" ", sentences);
    }
}
