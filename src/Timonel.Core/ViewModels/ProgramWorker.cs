using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Programs;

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
            UpdatePhase.Preparing => "Preparando",
            UpdatePhase.Downloading => progress.Percent is { } percent ? $"Descargando, {(int)percent} %" : "Descargando",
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
    public static WorkWords Update { get; } = new(
        "Actualizando", "Instalando", "Actualizado", "Se actualizó 1 programa.", "Se actualizaron {0} programas.", "sin actualizar");

    public static WorkWords Install { get; } = new(
        "Instalando", "Instalando", "Instalado", "Se instaló 1 programa.", "Se instalaron {0} programas.", "sin instalar");

    public static WorkWords Uninstall { get; } = new(
        "Desinstalando", "Desinstalando", "Desinstalado", "Se desinstaló 1 programa.", "Se desinstalaron {0} programas.", "sin desinstalar");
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
    public async Task<string> RunAsync<T>(
        IReadOnlyList<T> rows, WorkWords words, Func<T, IProgress<UpdateProgress>, CancellationToken, Task<WingetResult>> work,
        Action<T, string?> finished) where T : ProgramRow
    {
        rows = [.. rows.Where(r => r.IsAvailable)];
        if (IsRunning || rows.Count == 0) return "";

        IsRunning = true;
        int done = 0, restarts = 0;
        string denied = "";
        var failed = new List<string>();
        foreach (T row in rows) row.Set(ProgramStatus.Waiting, "En espera");
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            for (int i = 0; i < rows.Count && !cancellation.IsCancellationRequested; i++)
            {
                T row = rows[i];
                Summary = rows.Count == 1 ? $"{words.Doing} {row.Name}" : $"{words.Doing} {row.Name}, {i + 1} de {rows.Count}";
                row.Set(ProgramStatus.Working, "Preparando");

                WingetResult result = await work(row, new Progress<UpdateProgress>(p => row.Report(p, words.Working)), cancellation.Token);
                string? problem = result.Succeeded ? null : WingetOutput.ExplainFailure(result);
                row.Set(
                    problem is null ? ProgramStatus.Done : ProgramStatus.Failed,
                    problem ?? (result.NeedsRestart ? $"{words.Done}; falta reiniciar Windows" : words.Done));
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
            foreach (T row in rows.Where(r => r.Status is ProgramStatus.Waiting or ProgramStatus.Working)) row.Set(ProgramStatus.None);
            _cancellation = null;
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
        Summary = "Cancelando: lo que ya haya empezado va a terminar";
        cancellation.Cancel();
    }

    private static string Describe(WorkWords words, int done, List<string> failed, int left, int restarts)
    {
        var sentences = new List<string>();
        if (done > 0) sentences.Add(done == 1 ? words.One : string.Format(System.Globalization.CultureInfo.InvariantCulture, words.Many, done));
        if (failed.Count > 0) sentences.Add($"No se pudo con {string.Join(", ", failed)}: el motivo está en su fila.");
        if (left > 0) sentences.Add(left == 1 ? $"Queda 1 {words.Left}." : $"Quedan {left} {words.Left}.");
        if (restarts > 0) sentences.Add("Reinicia Windows para terminar.");
        return string.Join(" ", sentences);
    }
}
