namespace Timonel.Core.Monitoring;

/// <summary>Una tarjeta gráfica en un instante. Los contadores son acumulados.</summary>
/// <param name="Id">La identifica hasta el próximo arranque.</param>
/// <param name="Name">Nombre comercial.</param>
/// <param name="Engines">Tiempo ocupado de cada motor (3D, vídeo, copia…), en unidades de 100 ns.</param>
/// <param name="Dedicated">Su memoria propia.</param>
/// <param name="Shared">La memoria del equipo que puede usar.</param>
public sealed record GpuCounters(long Id, string Name, IReadOnlyList<ulong> Engines, Capacity Dedicated, Capacity Shared)
{
    /// <summary>
    /// Cuánto trabajó entre dos lecturas, de 0 a 100, o <c>null</c> si no se puede saber. Como en el Administrador de tareas, es
    /// lo que trabajó su motor más ocupado: un vídeo tiene lleno el de vídeo y casi parado el de 3D.
    /// </summary>
    public static double? UsagePercent(GpuCounters? previous, GpuCounters current, double seconds)
    {
        if (previous is null || previous.Engines.Count != current.Engines.Count || seconds <= 0) return null;

        double busiest = 0;
        for (int i = 0; i < current.Engines.Count; i++)
        {
            if (current.Engines[i] < previous.Engines[i]) return null;
            busiest = Math.Max(busiest, (current.Engines[i] - previous.Engines[i]) / (seconds * TimeSpan.TicksPerSecond) * 100);
        }

        return Math.Min(100, busiest);
    }
}
