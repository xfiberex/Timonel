using System.Globalization;
using Timonel.Core.Text;

namespace Timonel.Core.Processes;

/// <summary>Un dato de un proceso, escrito para leerse.</summary>
public sealed record ProcessDetail(string Name, string Value)
{
    /// <summary>Todo lo que se sabe de un proceso. Su línea de comandos no: puede llevar claves.</summary>
    /// <param name="process">El proceso.</param>
    /// <param name="all">Los que están en marcha, para saber quién lo abrió.</param>
    /// <param name="now">La hora de ahora.</param>
    /// <param name="culture">Para los números y las fechas.</param>
    public static IReadOnlyList<ProcessDetail> Of(ProcessSnapshot process, IReadOnlyList<ProcessSnapshot> all, DateTimeOffset now, CultureInfo culture)
    {
        // Si el «padre» es más joven, su número es ya de otro proceso.
        ProcessSnapshot? parent = all.FirstOrDefault(p => p.Id == process.ParentId && p.StartTime <= process.StartTime);
        var details = new List<ProcessDetail>
        {
            new("Programa", process.DisplayName),
            new("PID", process.Id.ToString(CultureInfo.InvariantCulture)),
            new("Usuario", ProcessGroup.NameOfOwner(process.Owner)),
            new("Lo abrió", parent is null ? "Un proceso que ya terminó" : $"{parent.ImageName}, PID {parent.Id}"),
        };

        // Los del propio núcleo de Windows no tienen hora.
        if (process.StartTime > 0)
        {
            DateTimeOffset start = DateTimeOffset.FromFileTime(process.StartTime);
            details.Add(new("En marcha", $"{Format.Duration(now - start)}, desde {start.ToString("g", culture)}"));
        }

        if (process.Dev?.Project is { } project) details.Add(new("Proyecto", project));
        if (process.Dev?.Script is { } script) details.Add(new("Script", script));
        if (process.Ports.Count > 0) details.Add(new(process.Ports.Count == 1 ? "Puerto" : "Puertos", string.Join(", ", process.Ports)));
        details.Add(new("Memoria", Format.Bytes(process.MemoryBytes, culture)));
        details.Add(new("CPU usada", process.CpuTime.ToString(@"d\.hh\:mm\:ss", CultureInfo.InvariantCulture).TrimStart('0').TrimStart('.')));
        details.Add(new("Hilos", process.Threads.ToString("N0", culture)));
        details.Add(new("Objetos abiertos", process.Handles.ToString("N0", culture)));
        if (process.Path is not null) details.Add(new("Archivo", process.Path));
        return details;
    }

    public override string ToString() => $"{Name}: {Value}";
}
