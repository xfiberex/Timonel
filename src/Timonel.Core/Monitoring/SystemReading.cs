namespace Timonel.Core.Monitoring;

/// <summary>Una foto del equipo en un instante. Los contadores son acumulados: el uso sale de comparar dos lecturas.</summary>
public sealed record SystemReading
{
    /// <summary>Momento de la lectura, en un reloj que no retrocede.</summary>
    public required TimeSpan Timestamp { get; init; }

    /// <summary>Contadores de CPU.</summary>
    public required CpuTimes Cpu { get; init; }

    /// <summary>Memoria física.</summary>
    public required Capacity Memory { get; init; }

    /// <summary>Letra de la unidad donde está Windows, por ejemplo <c>C:</c>.</summary>
    public required string SystemDriveName { get; init; }

    /// <summary>Espacio de esa unidad, o <c>null</c> si no se pudo leer.</summary>
    public Capacity? SystemDrive { get; init; }

    /// <summary>Actividad de esa unidad, o <c>null</c> si Windows no la da.</summary>
    public DiskCounters? Disk { get; init; }

    /// <summary>Tráfico de red, o <c>null</c> sin conexión.</summary>
    public NetworkCounters? Network { get; init; }

    /// <summary>Las tarjetas gráficas; vacío si Windows no las da.</summary>
    public IReadOnlyList<GpuCounters> Gpus { get; init; } = [];

    /// <summary>Procesos en ejecución.</summary>
    public int ProcessCount { get; init; }

    /// <summary>Subprocesos en ejecución.</summary>
    public int ThreadCount { get; init; }

    /// <summary>Tiempo desde el último arranque.</summary>
    public TimeSpan Uptime { get; init; }
}

/// <summary>Contadores acumulados de un disco. Los tiempos van en unidades de 100 ns.</summary>
public readonly record struct DiskCounters(ulong BytesRead, ulong BytesWritten, ulong IdleTime, ulong QueryTime);

/// <summary>Bytes acumulados de las conexiones con salida a la red.</summary>
/// <param name="Adapters">Qué adaptadores se sumaron. Si cambia entre lecturas, no se pueden comparar.</param>
/// <param name="Received">Bytes recibidos.</param>
/// <param name="Sent">Bytes enviados.</param>
public readonly record struct NetworkCounters(string Adapters, ulong Received, ulong Sent);

/// <summary>Lee el estado del equipo. La implementación real vive en <c>Timonel.Native</c>.</summary>
public interface ISystemReader
{
    /// <summary>Toma una lectura. Puede tocar el disco, así que no debe llamarse desde el hilo de la interfaz.</summary>
    SystemReading Read();
}
