namespace Timonel.Core.Monitoring;

/// <summary>Una foto del equipo en un instante.</summary>
/// <param name="Cpu">Contadores acumulados de CPU; el porcentaje sale de comparar dos lecturas.</param>
/// <param name="Memory">Memoria física.</param>
/// <param name="SystemDrive">Unidad donde está Windows, o <c>null</c> si no se pudo leer.</param>
/// <param name="SystemDriveName">Letra de esa unidad, por ejemplo <c>C:</c>.</param>
/// <param name="ProcessCount">Procesos en ejecución.</param>
/// <param name="Uptime">Tiempo desde el último arranque.</param>
public sealed record SystemReading(
    CpuTimes Cpu,
    Capacity Memory,
    Capacity? SystemDrive,
    string SystemDriveName,
    int ProcessCount,
    TimeSpan Uptime);

/// <summary>Lee el estado del equipo. La implementación real vive en <c>Timonel.Native</c>.</summary>
public interface ISystemReader
{
    /// <summary>Toma una lectura. Puede tocar el disco, así que no debe llamarse desde el hilo de la interfaz.</summary>
    SystemReading Read();
}
