namespace Timonel.Core.Monitoring;

/// <summary>
/// Tiempos acumulados de CPU desde el arranque, en unidades de 100 ns y sumados entre todos los núcleos.
/// </summary>
/// <param name="Idle">Tiempo inactivo.</param>
/// <param name="Kernel">Tiempo en modo núcleo. Windows incluye aquí el tiempo inactivo.</param>
/// <param name="User">Tiempo en modo usuario.</param>
public readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User)
{
    /// <summary>
    /// Porcentaje de CPU ocupada entre dos lecturas, de 0 a 100, o <c>null</c> si no se puede saber: sin tiempo
    /// transcurrido, o con contadores que retroceden.
    /// </summary>
    public static double? UsagePercent(CpuTimes previous, CpuTimes current)
    {
        if (current.Idle < previous.Idle || current.Kernel < previous.Kernel || current.User < previous.User)
            return null;

        ulong total = current.Kernel - previous.Kernel + (current.User - previous.User);
        if (total == 0) return null;

        ulong idle = Math.Min(current.Idle - previous.Idle, total);
        return (total - idle) * 100.0 / total;
    }
}
