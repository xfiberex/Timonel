namespace Timonel.Core.Processes;

/// <summary>Qué pasó al cerrar un programa.</summary>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Closed">Procesos cerrados.</param>
/// <param name="Problem">El motivo por el que quedó alguno vivo, o <c>null</c> si no quedó ninguno.</param>
/// <param name="FreedPorts">Puertos que quedaron libres, ordenados.</param>
public sealed record CloseReport(string Name, int Closed, CloseResult? Problem, IReadOnlyList<int> FreedPorts);

/// <summary>Qué pasó al cerrar varios procesos de desarrollo a la vez.</summary>
/// <param name="Names">Los cerrados, por su nombre para mostrar.</param>
/// <param name="Survivors">Los que siguen abiertos.</param>
/// <param name="Problem">El motivo del primero que quedó, o <c>null</c>.</param>
/// <param name="FreedPorts">Puertos que quedaron libres, ordenados.</param>
public sealed record BatchReport(
    IReadOnlyList<string> Names, IReadOnlyList<ProcessSnapshot> Survivors, CloseResult? Problem, IReadOnlyList<int> FreedPorts)
{
    public int Closed => Names.Count;
}

/// <summary>El único camino por el que Timonel cierra procesos: comprueba, cierra y lo anota en el historial.</summary>
/// <remarks>Sus métodos bloquean hasta unos segundos, así que no deben llamarse desde el hilo de la interfaz.</remarks>
public sealed class ProcessKiller(
    IProcessCloser closer, ProcessGuard guard, CloseHistory history, TimeProvider time, IElevatedCloser? elevated = null)
{
    /// <summary>
    /// Cierra un proceso, o todos los del mismo programa. Si Windows no deja con algunos, pide permiso una sola vez para ellos:
    /// aquí hay una persona que acaba de elegirlos, y en <see cref="CloseDevelopment"/> puede que no.
    /// </summary>
    public CloseReport Close(IReadOnlyList<ProcessSnapshot> processes)
    {
        ProcessSnapshot first = processes[0];
        string name = processes.Count == 1 ? first.Label : first.DisplayName;
        int closed = 0;
        CloseResult? problem = null;
        var ports = new SortedSet<int>();
        var denied = new List<ProcessSnapshot>();

        // Del más antiguo al más nuevo: suele ser el principal, y al caer se lleva a los demás.
        foreach (ProcessSnapshot process in processes.OrderBy(p => p.StartTime))
        {
            CloseResult result = CloseOne(process);

            // En un grupo, uno que ya no está es uno que cayó con el principal.
            if (result == CloseResult.Closed || (result == CloseResult.AlreadyGone && closed > 0))
            {
                closed++;
                ports.UnionWith(process.Ports);
            }
            else if (result == CloseResult.AccessDenied && elevated is not null)
            {
                denied.Add(process);
            }
            else
            {
                problem ??= result;
            }
        }

        if (denied.Count > 0)
        {
            foreach ((ProcessSnapshot process, CloseResult result) in denied.Zip(elevated!.Close(denied)))
            {
                if (result != CloseResult.Closed)
                {
                    problem ??= result;
                    continue;
                }

                closed++;
                ports.UnionWith(process.Ports);
            }
        }

        if (closed > 0) history.Add([new CloseRecord(time.GetLocalNow(), name, first.ImageName, closed, [.. ports])]);
        return new CloseReport(name, closed, problem, [.. ports]);
    }

    /// <summary>
    /// Cierra procesos de programas distintos. Solo actúa sobre los de desarrollo: si llega otro, se queda abierto. Nunca pide
    /// permiso de administrador.
    /// </summary>
    public BatchReport CloseDevelopment(IReadOnlyList<ProcessSnapshot> processes, CloseOrigin origin)
    {
        var records = new List<CloseRecord>();
        var survivors = new List<ProcessSnapshot>();
        CloseResult? problem = null;
        foreach (ProcessSnapshot process in processes.OrderBy(p => p.StartTime))
        {
            CloseResult result = process.Dev is null ? CloseResult.Protected : CloseOne(process);

            // Si ya no estaba, cayó con otro del lote o terminó solo: no es un fallo, y su puerto está libre igual.
            if (result is CloseResult.Closed or CloseResult.AlreadyGone)
            {
                records.Add(new CloseRecord(time.GetLocalNow(), process.Label, process.ImageName, 1, process.Ports, origin));
            }
            else
            {
                survivors.Add(process);
                problem ??= result;
            }
        }

        if (records.Count > 0) history.Add(records);
        return new BatchReport(
            [.. records.Select(r => r.Name)], survivors, problem, [.. records.SelectMany(r => r.Ports).Distinct().Order()]);
    }

    private CloseResult CloseOne(ProcessSnapshot process) => guard.Check(process) switch
    {
        Protection.Critical => CloseResult.Critical,
        Protection.ByUser => CloseResult.Protected,
        _ => closer.Close(process),
    };
}
