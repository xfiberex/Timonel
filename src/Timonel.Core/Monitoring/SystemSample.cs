namespace Timonel.Core.Monitoring;

/// <summary>
/// Lo que pasó entre dos lecturas. Un valor <c>null</c> es «no se sabe», y en una gráfica deja un hueco; nunca es cero.
/// </summary>
/// <param name="Cpu">CPU ocupada, de 0 a 100.</param>
/// <param name="Memory">Memoria ocupada, de 0 a 100.</param>
/// <param name="DiskActive">Parte del tiempo que el disco estuvo ocupado, de 0 a 100.</param>
/// <param name="DiskRead">Bytes leídos por segundo.</param>
/// <param name="DiskWrite">Bytes escritos por segundo.</param>
/// <param name="Received">Bytes recibidos de la red por segundo.</param>
/// <param name="Sent">Bytes enviados a la red por segundo.</param>
/// <param name="Gpu">Lo que trabajó la tarjeta gráfica más ocupada, de 0 a 100.</param>
public readonly record struct SystemSample(
    double? Cpu, double? Memory, double? DiskActive, double? DiskRead, double? DiskWrite, double? Received, double? Sent, double? Gpu)
{
    /// <summary>Compara dos lecturas; sin una anterior solo se conoce la memoria.</summary>
    public static SystemSample Between(SystemReading? previous, SystemReading current)
    {
        var sample = new SystemSample { Memory = current.Memory.UsedPercent };
        if (previous is null) return sample;

        double seconds = (current.Timestamp - previous.Timestamp).TotalSeconds;
        sample = sample with { Cpu = CpuTimes.UsagePercent(previous.Cpu, current.Cpu) };

        if (previous.Disk is { } diskBefore && current.Disk is { } disk)
        {
            sample = sample with
            {
                DiskActive = ActivePercent(diskBefore, disk),
                DiskRead = Rate(diskBefore.BytesRead, disk.BytesRead, seconds),
                DiskWrite = Rate(diskBefore.BytesWritten, disk.BytesWritten, seconds),
            };
        }

        if (previous.Network is { } networkBefore && current.Network is { } network && networkBefore.Adapters == network.Adapters)
        {
            sample = sample with
            {
                Received = Rate(networkBefore.Received, network.Received, seconds),
                Sent = Rate(networkBefore.Sent, network.Sent, seconds),
            };
        }

        return sample with { Gpu = current.Gpus.Max(g => GpuCounters.UsagePercent(previous.Gpus.FirstOrDefault(p => p.Id == g.Id), g, seconds)) };
    }

    /// <summary>Aumento por segundo de un contador, o <c>null</c> si retrocedió o no pasó el tiempo.</summary>
    public static double? Rate(ulong previous, ulong current, double seconds) =>
        seconds > 0 && current >= previous ? (current - previous) / seconds : null;

    private static double? ActivePercent(DiskCounters previous, DiskCounters current)
    {
        if (current.QueryTime <= previous.QueryTime || current.IdleTime < previous.IdleTime) return null;

        double idle = (current.IdleTime - previous.IdleTime) * 100.0 / (current.QueryTime - previous.QueryTime);
        return Math.Clamp(100 - idle, 0, 100);
    }
}
