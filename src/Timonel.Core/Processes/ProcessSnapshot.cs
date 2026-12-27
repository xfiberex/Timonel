namespace Timonel.Core.Processes;

/// <summary>Un proceso en un instante.</summary>
/// <remarks>
/// La identidad es <see cref="Id"/> junto con <see cref="StartTime"/>: Windows reutiliza los números, y dos procesos
/// con el mismo solo se distinguen por cuándo arrancaron.
/// </remarks>
public sealed record ProcessSnapshot
{
    /// <summary>El PID.</summary>
    public required int Id { get; init; }

    /// <summary>Cuándo arrancó, en las unidades de Windows (100 ns desde 1601).</summary>
    public required long StartTime { get; init; }

    /// <summary>El PID de quien lo lanzó. Puede haber terminado, y su número ser ya de otro.</summary>
    public int ParentId { get; init; }

    /// <summary>Nombre del ejecutable, por ejemplo <c>node.exe</c>.</summary>
    public required string ImageName { get; init; }

    /// <summary>Ruta del ejecutable, o <c>null</c> si no tiene o no se pudo leer.</summary>
    public string? Path { get; init; }

    /// <summary>Nombre para mostrar: la descripción del programa o, si no tiene, su ejecutable.</summary>
    public required string DisplayName { get; init; }

    /// <summary>De quién es: el nombre del usuario, o vacío si es de Windows o corre como administrador y no se puede saber.</summary>
    public string Owner { get; init; } = "";

    /// <summary>Sus hilos.</summary>
    public int Threads { get; init; }

    /// <summary>Los archivos, claves y demás objetos de Windows que tiene abiertos.</summary>
    public int Handles { get; init; }

    /// <summary>Script y proyecto, si es de desarrollo; si no, <c>null</c>.</summary>
    public DevInfo? Dev { get; init; }

    /// <summary>Lo que distingue a este proceso de cualquier otro, también de uno anterior con el mismo número.</summary>
    public (int Id, long StartTime) Identity => (Id, StartTime);

    /// <summary>El mejor nombre que se le puede dar: su proyecto y script o, si no se saben, el del programa.</summary>
    public string Label => Dev is { Label.Length: > 0 } dev ? dev.Label : DisplayName;

    /// <summary>CPU consumida desde que arrancó, sumada entre todos los núcleos.</summary>
    public TimeSpan CpuTime { get; init; }

    /// <summary>Memoria que solo usa este proceso; la misma cifra que el Administrador de tareas.</summary>
    public ulong MemoryBytes { get; init; }

    /// <summary>Bytes leídos y escritos desde que arrancó, en archivos, red y dispositivos.</summary>
    public ulong IoBytes { get; init; }

    /// <summary>Puertos TCP en los que escucha, ordenados.</summary>
    public IReadOnlyList<int> Ports { get; init; } = [];
}

/// <summary>Todos los procesos en un instante.</summary>
public sealed record ProcessReading(TimeSpan Timestamp, IReadOnlyList<ProcessSnapshot> Processes);

/// <summary>Lee los procesos del equipo.</summary>
public interface IProcessReader
{
    /// <summary>Toma una lectura. No debe llamarse desde el hilo de la interfaz.</summary>
    ProcessReading Read();
}

/// <summary>Cómo acabó el intento de cerrar un proceso.</summary>
public enum CloseResult
{
    /// <summary>Se cerró.</summary>
    Closed,

    /// <summary>Ya no existía, o su número es ahora de otro proceso.</summary>
    AlreadyGone,

    /// <summary>Windows no lo permite sin permisos de administrador.</summary>
    AccessDenied,

    /// <summary>Cerrarlo tumbaría Windows o la propia sesión.</summary>
    Critical,

    /// <summary>El usuario lo ha protegido.</summary>
    Protected,

    /// <summary>Windows no lo permite ni con permisos de administrador.</summary>
    Refused,

    /// <summary>El usuario no dio permiso de administrador.</summary>
    Cancelled,

    /// <summary>Se pidió, pero sigue vivo.</summary>
    Failed,
}

/// <summary>Cierra un proceso concreto. Quien decide si se puede es <see cref="ProcessGuard"/>.</summary>
public interface IProcessCloser
{
    /// <summary>Cierra el proceso si sigue siendo el mismo que se leyó.</summary>
    CloseResult Close(ProcessSnapshot process);
}
