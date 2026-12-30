using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Timonel.Core.Cleanup;
using Timonel.Core.Processes;
using Timonel.Core.Text;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Una clase de archivos que se puede limpiar. La papelera es una más, con sus propias llamadas.</summary>
public sealed class CleanupRow(CleanupCategory category, CleanupAmount amount, bool isRecycleBin, bool isBlocked, CultureInfo culture)
{
    public CleanupCategory Category { get; } = category;

    public CleanupAmount Amount { get; } = amount;

    public bool IsRecycleBin { get; } = isRecycleBin;

    /// <summary>Si su programa está abierto y tiene los archivos en uso.</summary>
    public bool IsBlocked { get; } = isBlocked;

    public string Name => Category.Name;

    public string Detail => IsBlocked ? $"{T("Está abierto. Ciérralo y vuelve a analizar.", "It’s open. Close it and analyze again.")} {Category.Description}" : Category.Description;

    public string SizeText { get; } = Format.Bytes(amount.Bytes, culture);

    /// <summary>La fila leída de corrido: es lo que dice el lector de pantalla.</summary>
    public override string ToString() => $"{Name}, {SizeText}, {Detail}";
}

/// <summary>Estado de la pestaña Temporales.</summary>
public sealed partial class CleanupViewModel(
    Func<IReadOnlyList<CleanupCategory>> categories, IRecycleBin bin, IProcessReader processes, TimeProvider time, CultureInfo culture) : ObservableObject
{
    /// <summary>Menos que esto no merece una fila.</summary>
    private const ulong MinimumBytes = 1024 * 1024;

    private readonly HashSet<CleanupRow> _chosen = [];
    private CancellationTokenSource? _cancellation;

    private static CleanupCategory Bin => new(
        T("Papelera de reciclaje", "Recycle Bin"),
        T("Todo lo que has borrado, de todos los discos. Al vaciarla, ya no se puede recuperar.", "Everything you deleted, from every drive. Once emptied, you can’t get it back."),
        []);

    /// <summary>Lo que ocupa algo, en el orden del catálogo.</summary>
    public ObservableCollection<CleanupRow> Rows { get; } = [];

    /// <summary>Lo elegido para limpiar, en el orden de la lista. Vive aquí porque la página se tira al salir de ella.</summary>
    public IReadOnlyList<CleanupRow> Chosen => [.. Rows.Where(_chosen.Contains)];

    /// <summary>Qué se está haciendo; vacío si nada.</summary>
    [ObservableProperty]
    public partial string Working { get; private set; } = "";

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    /// <summary>Si ya se analizó alguna vez desde que se abrió la app, o se empezó y no se quiso seguir.</summary>
    public bool HasAnalyzed { get; private set; }

    /// <summary>Lo que ocupa lo elegido, para el botón.</summary>
    public string Total(IEnumerable<CleanupRow> rows) => Format.Bytes(rows.Aggregate(0UL, (total, row) => total + row.Amount.Bytes), culture);

    /// <summary>Lo que la persona marca y desmarca. Lo que tiene su programa abierto no se puede elegir.</summary>
    public void Choose(IEnumerable<CleanupRow> added, IEnumerable<CleanupRow> removed)
    {
        _chosen.ExceptWith(removed);
        _chosen.UnionWith(added.Where(r => !r.IsBlocked));
    }

    /// <summary>Mide cuánto se puede limpiar y deja elegido lo sugerido. No borra nada.</summary>
    public async Task AnalyzeAsync()
    {
        if (Working.Length > 0) return;

        Working = T("Calculando cuánto se puede limpiar…", "Working out how much can be cleaned up…");
        EmptyText = "";
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            await MeasureAsync(cancellation.Token);
            Choose(Rows.Where(r => r.Category.IsSuggested), []);
        }
        catch (OperationCanceledException)
        {
            // Lo del análisis anterior, si lo hay, sigue valiendo.
            HasAnalyzed = true;
            if (Rows.Count == 0) EmptyText = T("Análisis cancelado.", "Analysis canceled.");
        }
        finally
        {
            _cancellation = null;
            Working = "";
        }
    }

    /// <summary>Para el análisis o la limpieza. Lo ya borrado no vuelve.</summary>
    public void Cancel() => _cancellation?.Cancel();

    /// <summary>Borra lo elegido, vuelve a medir y devuelve qué contar.</summary>
    /// <returns>El texto, y si se pudo con todo.</returns>
    public async Task<(string Message, bool IsFine)> CleanAsync(IReadOnlyList<CleanupRow> rows)
    {
        if (Working.Length > 0 || rows.Count == 0) return ("", true);

        Working = T("Limpiando…", "Cleaning up…");
        using var cancellation = _cancellation = new CancellationTokenSource();
        try
        {
            CleanupAmount total = default;
            var failed = new List<string>();
            foreach (CleanupRow row in rows)
            {
                if (cancellation.IsCancellationRequested) break;

                Working = T($"Limpiando «{row.Name}»…", $"Cleaning up “{row.Name}”…");
                CleanupAmount? done = await Task.Run(() => Clean(row, cancellation.Token));
                if (done is { } amount) total += amount;
                else failed.Add(row.Name);
            }

            bool isCancelled = cancellation.IsCancellationRequested;
            try
            {
                await MeasureAsync(cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                // Lo que decía la lista ya no es verdad, y no se ha vuelto a medir.
                Rows.Clear();
                _chosen.Clear();
                EmptyText = T("Vuelve a analizar para ver lo que queda.", "Analyze again to see what’s left.");
            }

            return ((isCancelled ? T("Limpieza cancelada. ", "Cleanup canceled. ") : "") + Describe(total, failed), failed.Count == 0);
        }
        finally
        {
            _cancellation = null;
            Working = "";
        }
    }

    private async Task MeasureAsync(CancellationToken cancellation)
    {
        List<CleanupRow> rows = await Task.Run(() =>
        {
            IReadOnlyList<ProcessSnapshot> running = processes.Read().Processes;
            Cleaner cleaner = CreateCleaner(running);
            List<CleanupRow> found = [.. categories().Select(c => new CleanupRow(c, cleaner.Measure(c, cancellation), isRecycleBin: false, IsBlocked(c, running), culture))];
            found.Add(new CleanupRow(Bin, bin.Measure(), isRecycleBin: true, isBlocked: false, culture));

            // Medir la papelera no se puede cortar, pero sí hacer caso a quien canceló mientras.
            cancellation.ThrowIfCancellationRequested();
            return found;
        });

        // Las filas son nuevas: lo elegido era de las anteriores. Tras limpiar no queda nada marcado.
        _chosen.Clear();
        Rows.Clear();
        foreach (CleanupRow row in rows.Where(r => r.Amount.Bytes >= MinimumBytes)) Rows.Add(row);
        EmptyText = Rows.Count == 0 ? T("No hay nada que merezca la pena limpiar.", "There’s nothing worth cleaning up.") : "";
        HasAnalyzed = true;
    }

    /// <summary>Limpia una, o devuelve <c>null</c> si no se puede. Se vuelve a mirar qué está abierto: ha podido cambiar desde el análisis.</summary>
    private CleanupAmount? Clean(CleanupRow row, CancellationToken cancellation)
    {
        if (row.IsRecycleBin) return bin.Empty() ? row.Amount : null;

        IReadOnlyList<ProcessSnapshot> running = processes.Read().Processes;
        return IsBlocked(row.Category, running) ? null : CreateCleaner(running).Clean(row.Category, cancellation);
    }

    private Cleaner CreateCleaner(IReadOnlyList<ProcessSnapshot> running) => new(time.GetUtcNow(), [.. running.Select(p => p.Path).OfType<string>()]);

    private static bool IsBlocked(CleanupCategory category, IReadOnlyList<ProcessSnapshot> running) =>
        category.Blocker.Length > 0 && running.Any(p => p.ImageName.Equals(category.Blocker, StringComparison.OrdinalIgnoreCase));

    private string Describe(CleanupAmount total, List<string> failed)
    {
        string freed = total.Bytes > 0 ? T($"Se liberaron {Format.Bytes(total.Bytes, culture)}.", $"Freed {Format.Bytes(total.Bytes, culture)}.") : T("No se liberó nada.", "Nothing was freed.");
        string left = total.Left switch
        {
            0 => "",
            1 => T(" 1 archivo está en uso y sigue ahí.", " 1 file is in use and is still there."),
            _ => T($" {total.Left.ToString("N0", culture)} archivos están en uso y siguen ahí.", $" {total.Left.ToString("N0", culture)} files are in use and are still there."),
        };
        return freed + left + (failed.Count > 0 ? T(
            $" No se pudo limpiar: {string.Join(", ", failed)}. Cierra lo que lo esté usando y vuelve a intentarlo.",
            $" Couldn’t clean up: {string.Join(", ", failed)}. Close whatever is using it and try again.") : "");
    }
}
