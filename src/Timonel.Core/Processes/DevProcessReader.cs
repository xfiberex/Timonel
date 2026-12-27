namespace Timonel.Core.Processes;

/// <summary>Lo que distingue a un proceso de desarrollo de otro igual.</summary>
/// <param name="Script">Qué ejecuta, si se sabe.</param>
/// <param name="Project">La carpeta desde la que se lanzó, si se sabe.</param>
public sealed record DevInfo(string? Script, string? Project)
{
    /// <summary>Para leerse: <c>mi-web · vite</c>. Vacío si no se sabe nada.</summary>
    public string Label { get; } = string.Join(" · ", new[] { Project, Script }.Where(t => t is not null));
}

/// <summary>Cómo se lanzó un proceso.</summary>
/// <param name="Arguments">La línea de comandos separada; vacía si no se pudo leer.</param>
/// <param name="Folder">La carpeta de trabajo, o <c>null</c> si no se pudo leer.</param>
public sealed record LaunchDetails(IReadOnlyList<string> Arguments, string? Folder);

/// <summary>Lee cómo se lanzó un proceso.</summary>
public interface ILaunchReader
{
    LaunchDetails Read(int processId);
}

/// <summary>
/// Añade el script y el proyecto a los procesos de desarrollo. Los demás no se tocan: ni hace falta ni hay por qué leer su
/// línea de comandos.
/// </summary>
public sealed class DevProcessReader(IProcessReader reader, ILaunchReader launches, DevPrograms programs) : IProcessReader
{
    /// <summary>No cambian en la vida del proceso, así que se leen una vez.</summary>
    private Dictionary<(int Id, long StartTime), DevInfo> _known = [];

    /// <inheritdoc />
    public ProcessReading Read()
    {
        ProcessReading reading = reader.Read();
        var known = new Dictionary<(int, long), DevInfo>();
        var processes = new List<ProcessSnapshot>(reading.Processes.Count);
        foreach (ProcessSnapshot process in reading.Processes)
        {
            if (!programs.Contains(process.ImageName))
            {
                processes.Add(process);
                continue;
            }

            if (!_known.TryGetValue(process.Identity, out DevInfo? info))
            {
                LaunchDetails launch = launches.Read(process.Id);
                info = new DevInfo(LaunchSummary.Script(launch.Arguments), LaunchSummary.Project(launch.Folder));
            }

            known[process.Identity] = info;
            processes.Add(process with { Dev = info });
        }

        _known = known;
        return reading with { Processes = processes };
    }
}
