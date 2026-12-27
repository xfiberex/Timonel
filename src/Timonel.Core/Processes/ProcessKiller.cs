namespace Timonel.Core.Processes;

/// <summary>Qué pasó al cerrar un programa.</summary>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Closed">Procesos cerrados.</param>
/// <param name="Problem">El motivo por el que quedó alguno vivo, o <c>null</c> si no quedó ninguno.</param>
/// <param name="FreedPorts">Puertos que quedaron libres, ordenados.</param>
public sealed record CloseReport(string Name, int Closed, CloseResult? Problem, IReadOnlyList<int> FreedPorts);

/// <summary>El único camino por el que Timonel cierra procesos: comprueba, cierra y lo anota en el historial.</summary>
public sealed class ProcessKiller(IProcessCloser closer, ProcessGuard guard, CloseHistory history, TimeProvider time)
{
    /// <summary>
    /// Cierra los procesos de un programa. Bloquea hasta unos segundos, así que no debe llamarse desde el hilo de la
    /// interfaz.
    /// </summary>
    /// <param name="processes">Un proceso, o todos los del mismo programa.</param>
    public CloseReport Close(IReadOnlyList<ProcessSnapshot> processes)
    {
        ProcessSnapshot first = processes[0];
        int closed = 0;
        CloseResult? problem = null;
        var ports = new SortedSet<int>();

        // Del más antiguo al más nuevo: suele ser el principal, y al caer se lleva a los demás.
        foreach (ProcessSnapshot process in processes.OrderBy(p => p.StartTime))
        {
            CloseResult result = guard.Check(process.ImageName) switch
            {
                Protection.Critical => CloseResult.Critical,
                Protection.ByUser => CloseResult.Protected,
                _ => closer.Close(process),
            };

            // En un grupo, uno que ya no está es uno que cayó con el principal.
            if (result == CloseResult.Closed || (result == CloseResult.AlreadyGone && closed > 0))
            {
                closed++;
                ports.UnionWith(process.Ports);
            }
            else
            {
                problem ??= result;
            }
        }

        if (closed > 0) history.Add(new CloseRecord(time.GetLocalNow(), first.DisplayName, first.ImageName, closed, [.. ports]));
        return new CloseReport(first.DisplayName, closed, problem, [.. ports]);
    }
}
