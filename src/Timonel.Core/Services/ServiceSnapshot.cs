using System.Text.Json.Serialization;
using Timonel.Core.Processes;

namespace Timonel.Core.Services;

/// <summary>El estado de un servicio. Los intermedios de Windows se juntan en uno.</summary>
public enum ServiceState
{
    Stopped,
    Running,

    /// <summary>Arrancando, deteniéndose o en pausa.</summary>
    Changing,
}

/// <summary>Cuándo arranca un servicio.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<StartMode>))]
public enum StartMode
{
    /// <summary>No se pudo leer, o es de los que Timonel no toca.</summary>
    Unknown,
    Automatic,

    /// <summary>Con Windows, pero un par de minutos después, para no pelearse con el arranque.</summary>
    AutomaticDelayed,
    Manual,
    Disabled,
}

/// <summary>Un servicio tal como lo da Windows.</summary>
/// <param name="Name">El nombre interno, que es el que lo identifica.</param>
/// <param name="DisplayName">El nombre para leer.</param>
/// <param name="State">Si está en marcha.</param>
/// <param name="ProcessId">Su proceso, o 0 si está detenido.</param>
public sealed record ServiceEntry(string Name, string DisplayName, ServiceState State, int ProcessId);

/// <summary>Un servicio con lo que consume.</summary>
/// <param name="Entry">El servicio.</param>
/// <param name="Family">Su motor, o <c>null</c> si no es de desarrollo.</param>
/// <param name="StartMode">Cuándo arranca.</param>
/// <param name="MemoryBytes">Su memoria, o <c>null</c> si está detenido o comparte proceso con otros.</param>
/// <param name="Ports">Puertos TCP en los que escuchan.</param>
public sealed record ServiceSnapshot(
    ServiceEntry Entry, ServiceFamily? Family, StartMode StartMode, ulong? MemoryBytes, IReadOnlyList<int> Ports)
{
    /// <summary>Junta cada servicio de desarrollo con sus procesos, por motor y por nombre.</summary>
    /// <param name="services">Todos los servicios de Windows.</param>
    /// <param name="startModeOf">Consulta el arranque. Es una llamada por servicio, así que solo se hace con los elegidos.</param>
    /// <param name="processes">Los procesos en marcha.</param>
    public static IReadOnlyList<ServiceSnapshot> From(
        IEnumerable<ServiceEntry> services, Func<string, StartMode> startModeOf, IReadOnlyList<ProcessSnapshot> processes)
    {
        ILookup<int, ProcessSnapshot> children = processes.ToLookup(p => p.ParentId);
        var byId = processes.ToDictionary(p => p.Id);
        var found = new List<ServiceSnapshot>();
        foreach (ServiceEntry service in services)
        {
            if (DevServices.Classify(service.Name) is not { } family) continue;

            IReadOnlyList<ProcessSnapshot> tree = byId.TryGetValue(service.ProcessId, out ProcessSnapshot? root) ? Tree(root, children) : [];
            ulong memory = 0;
            foreach (ProcessSnapshot process in tree) memory += process.MemoryBytes;
            found.Add(new ServiceSnapshot(
                service, family, startModeOf(service.Name), tree.Count > 0 ? memory : null,
                [.. tree.SelectMany(p => p.Ports).Distinct().Order()]));
        }

        return [.. found.OrderBy(s => s.Family).ThenBy(s => s.Entry.DisplayName, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    /// Todos los servicios, por nombre. De cada uno se cuenta solo su proceso: de los de Windows cuelgan programas que no
    /// tienen nada que ver, porque los abren en nombre de otros.
    /// </summary>
    /// <param name="services">Todos los servicios de Windows.</param>
    /// <param name="startModeOf">Consulta el arranque.</param>
    /// <param name="processes">Los procesos en marcha.</param>
    public static IReadOnlyList<ServiceSnapshot> All(
        IReadOnlyList<ServiceEntry> services, Func<string, StartMode> startModeOf, IReadOnlyList<ProcessSnapshot> processes)
    {
        var byId = processes.ToDictionary(p => p.Id);
        ILookup<int, ServiceEntry> sharing = services.ToLookup(s => s.ProcessId);
        return
        [
            .. services.OrderBy(s => s.DisplayName, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Name, StringComparer.Ordinal).Select(s =>
            {
                ProcessSnapshot? process = byId.GetValueOrDefault(s.ProcessId);
                return new ServiceSnapshot(
                    s, DevServices.Classify(s.Name), startModeOf(s.Name),
                    process is not null && sharing[s.ProcessId].Count() == 1 ? process.MemoryBytes : null, process?.Ports ?? []);
            }),
        ];
    }

    /// <summary>
    /// El proceso y todos sus descendientes. Hace falta: el servicio de PostgreSQL es <c>pg_ctl.exe</c>, y quien escucha en
    /// el puerto es el <c>postgres.exe</c> que cuelga de él.
    /// </summary>
    private static List<ProcessSnapshot> Tree(ProcessSnapshot root, ILookup<int, ProcessSnapshot> children)
    {
        var tree = new List<ProcessSnapshot> { root };
        for (int i = 0; i < tree.Count; i++)
        {
            // Un hijo no puede ser más viejo que su padre: si lo es, el número del padre se reutilizó. También corta ciclos.
            foreach (ProcessSnapshot child in children[tree[i].Id])
            {
                if (child.StartTime >= tree[i].StartTime && !tree.Contains(child)) tree.Add(child);
            }
        }

        return tree;
    }
}
