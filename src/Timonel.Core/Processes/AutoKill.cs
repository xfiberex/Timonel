using Timonel.Core.Storage;

namespace Timonel.Core.Processes;

/// <summary>
/// Cierra los procesos de desarrollo que pasan de un límite de memoria. Es lo único de Timonel que cierra algo sin que
/// nadie lo pida, así que viene apagado y con un límite mínimo.
/// </summary>
public sealed class AutoKill(ProcessMonitor monitor, ProcessKiller killer, ProcessGuard guard, AppSettings settings)
{
    /// <summary>Los que no se dejaron cerrar: insistir en cada lectura no serviría de nada.</summary>
    private readonly HashSet<(int, long)> _failed = [];

    private bool _isClosing;

    /// <summary>Se cerró algo.</summary>
    public event Action<BatchReport>? Closed;

    /// <summary>Los que pasan del límite. Hay que superarlo, no basta con alcanzarlo.</summary>
    public static IReadOnlyList<ProcessSnapshot> Select(IEnumerable<ProcessUsage> processes, ProcessGuard guard, int megabytes) =>
        [.. processes.Select(p => p.Snapshot).Where(p => p.Dev is not null
            && p.MemoryBytes > (ulong)megabytes * 1024 * 1024
            && guard.Check(p) == Protection.None)];

    /// <summary>Revisa la última lectura.</summary>
    public async Task CheckAsync()
    {
        if (!settings.AutoKill || _isClosing || monitor.HasError) return;

        IReadOnlyList<ProcessSnapshot> over =
            [.. Select(monitor.Processes, guard, settings.AutoKillMegabytes).Where(p => !_failed.Contains(p.Identity))];
        if (over.Count == 0) return;

        _isClosing = true;
        try
        {
            BatchReport report = await Task.Run(() => killer.CloseDevelopment(over, CloseOrigin.AutoKill));
            foreach (ProcessSnapshot survivor in report.Survivors) _failed.Add(survivor.Identity);
            if (report.Closed > 0) Closed?.Invoke(report);
        }
        finally
        {
            _isClosing = false;
        }
    }
}
