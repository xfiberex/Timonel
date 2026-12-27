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
    /// Agrupa por ejecutable y se queda con lo que coincide con la búsqueda: por nombre entra el programa entero; por PID
    /// o puerto exactos, solo los procesos que lo cumplen.
    /// </summary>
    public static IEnumerable<ProcessGroup> From(IEnumerable<ProcessUsage> processes, string search)
    {
        search = search.Trim();
        int? number = int.TryParse(search, out int n) ? n : null;

        foreach (IGrouping<string, ProcessUsage> group in processes.GroupBy(
            p => p.Snapshot.Path ?? p.Snapshot.ImageName, StringComparer.OrdinalIgnoreCase))
        {
            IReadOnlyList<ProcessUsage> members = [.. group];
            ProcessSnapshot first = members[0].Snapshot;
            bool byName = search.Length == 0
                || first.DisplayName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || first.ImageName.Contains(search, StringComparison.CurrentCultureIgnoreCase);

            if (!byName) members = [.. members.Where(m => number is { } x && (m.Snapshot.Id == x || m.Snapshot.Ports.Contains(x)))];
            if (members.Count > 0) yield return new ProcessGroup(group.Key, members);
        }
    }
}
