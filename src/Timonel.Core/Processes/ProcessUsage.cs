using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Processes;

/// <summary>Un proceso con lo que consumió desde la lectura anterior.</summary>
/// <param name="Snapshot">El proceso.</param>
/// <param name="Cpu">CPU del equipo entero que usó, de 0 a 100.</param>
/// <param name="IoRate">Bytes leídos y escritos por segundo.</param>
public sealed record ProcessUsage(ProcessSnapshot Snapshot, double Cpu, double IoRate)
{
    /// <summary>Compara dos lecturas. Un proceso que no estaba en la anterior empieza en cero.</summary>
    /// <param name="previous">Lectura anterior, o <c>null</c> si es la primera.</param>
    /// <param name="current">Lectura actual.</param>
    /// <param name="processors">Procesadores lógicos, para que el 100 % sea el equipo entero y no un núcleo.</param>
    public static IReadOnlyList<ProcessUsage> Between(ProcessReading? previous, ProcessReading current, int processors)
    {
        double seconds = previous is null ? 0 : (current.Timestamp - previous.Timestamp).TotalSeconds;
        if (previous is null || seconds <= 0) return [.. current.Processes.Select(p => new ProcessUsage(p, 0, 0))];

        var before = previous.Processes.ToDictionary(p => (p.Id, p.StartTime));
        return
        [
            .. current.Processes.Select(p =>
            {
                if (!before.TryGetValue((p.Id, p.StartTime), out ProcessSnapshot? old)) return new ProcessUsage(p, 0, 0);

                double cpu = (p.CpuTime - old.CpuTime).TotalSeconds / seconds / processors * 100;
                double io = p.IoBytes >= old.IoBytes ? (p.IoBytes - old.IoBytes) / seconds : 0;
                return new ProcessUsage(p, Math.Clamp(cpu, 0, 100), io);
            }),
        ];
    }
}

/// <summary>Los procesos de un mismo ejecutable, con sus consumos sumados.</summary>
public sealed class ProcessGroup
{
    public ProcessGroup(string key, IReadOnlyList<ProcessUsage> members)
    {
        Key = key;
        Members = members;
        Cpu = Math.Min(100, members.Sum(m => m.Cpu));
        IoRate = members.Sum(m => m.IoRate);
        foreach (ProcessUsage member in members) MemoryBytes += member.Snapshot.MemoryBytes;
        Ports = [.. members.SelectMany(m => m.Snapshot.Ports).Distinct().Order()];
    }

    /// <summary>Ruta del ejecutable, o su nombre si no se conoce. Dos programas distintos no se mezclan por llamarse igual.</summary>
    public string Key { get; }

    /// <summary>Sus procesos; siempre hay al menos uno.</summary>
    public IReadOnlyList<ProcessUsage> Members { get; }

    /// <summary>Nombre para mostrar.</summary>
    public string DisplayName => Members[0].Snapshot.DisplayName;

    /// <summary>Nombre del ejecutable.</summary>
    public string ImageName => Members[0].Snapshot.ImageName;

    public double Cpu { get; }

    public double IoRate { get; }

    public ulong MemoryBytes { get; }

    public IReadOnlyList<int> Ports { get; }

    /// <summary>
    /// Agrupa por ejecutable y se queda con lo que coincide con la búsqueda. Por el nombre del programa entra entero; por
    /// PID o puerto exactos, script o proyecto, solo los procesos que lo cumplen.
    /// </summary>
    public static IEnumerable<ProcessGroup> ByProgram(IEnumerable<ProcessUsage> processes, string search)
    {
        foreach (IGrouping<string, ProcessUsage> group in processes.GroupBy(
            p => p.Snapshot.Path ?? p.Snapshot.ImageName, StringComparer.OrdinalIgnoreCase))
        {
            IReadOnlyList<ProcessUsage> members = [.. group];
            if (!MatchesProgram(members[0].Snapshot, search)) members = [.. members.Where(m => MatchesProcess(m.Snapshot, search))];
            if (members.Count > 0) yield return new ProcessGroup(group.Key, members);
        }
    }

    /// <summary>Cada proceso por su cuenta: en desarrollo, veinte <c>node.exe</c> juntos no dicen nada.</summary>
    public static IEnumerable<ProcessGroup> OneByOne(IEnumerable<ProcessUsage> processes, string search) => processes
        .Where(p => MatchesProgram(p.Snapshot, search) || MatchesProcess(p.Snapshot, search))
        .Select(p => new ProcessGroup(KeyOf(p.Snapshot), [p]));

    /// <summary>Junta los procesos de cada usuario. Si lo que se busca no es un usuario, deja solo los procesos que coinciden.</summary>
    public static IEnumerable<ProcessGroup> ByOwner(IEnumerable<ProcessUsage> processes, string search)
    {
        foreach (IGrouping<string, ProcessUsage> group in processes.GroupBy(p => p.Snapshot.Owner, StringComparer.OrdinalIgnoreCase))
        {
            IReadOnlyList<ProcessUsage> members = [.. group];
            if (!Contains(NameOfOwner(group.Key), search)) members = [.. members.Where(m => MatchesProgram(m.Snapshot, search) || MatchesProcess(m.Snapshot, search))];
            if (members.Count > 0) yield return new ProcessGroup($"owner:{group.Key}", members);
        }
    }

    /// <summary>Cómo se llama a un usuario. Sin nombre es Windows, o algo abierto como administrador: desde fuera no se distinguen.</summary>
    public static string NameOfOwner(string owner) => owner.Length > 0 ? owner : T("Windows y administrador", "Windows and administrator");

    /// <summary>La clave de un proceso suelto.</summary>
    public static string KeyOf(ProcessSnapshot process) => $"{process.Id}:{process.StartTime}";

    private static bool MatchesProgram(ProcessSnapshot process, string search) =>
        search.Length == 0 || Contains(process.DisplayName, search) || Contains(process.ImageName, search);

    /// <summary>Cada proceso por su cuenta, y se puede buscar también por usuario.</summary>
    public static IEnumerable<ProcessGroup> OneByOneWithOwner(IEnumerable<ProcessUsage> processes, string search) => processes
        .Where(p => MatchesProgram(p.Snapshot, search) || MatchesProcess(p.Snapshot, search) || Contains(NameOfOwner(p.Snapshot.Owner), search))
        .Select(p => new ProcessGroup(KeyOf(p.Snapshot), [p]));

    private static bool MatchesProcess(ProcessSnapshot process, string search) =>
        (int.TryParse(search, out int number) && (process.Id == number || process.Ports.Contains(number)))
        || Contains(process.Dev?.Script, search) || Contains(process.Dev?.Project, search);

    private static bool Contains(string? text, string search) =>
        text?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true;
}
