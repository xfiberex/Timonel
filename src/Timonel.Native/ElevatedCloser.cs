using Timonel.Core.Processes;

namespace Timonel.Native;

/// <summary>Lleva los cierres que necesitan permiso al proceso elevado, y mira después qué pasó de verdad.</summary>
public sealed class ElevatedCloser : IElevatedCloser
{
    private readonly Func<IReadOnlyList<string>, CloseExit> _run;

    private ElevatedCloser(Func<IReadOnlyList<string>, CloseExit> run) => _run = run;

    /// <summary>El de verdad.</summary>
    /// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
    public static ElevatedCloser AsAdministrator(Func<nint> ownerWindow) => new(arguments => Run(arguments, ownerWindow(), asAdministrator: true));

    /// <summary>El mismo proceso, sin permiso ni pregunta. Para las pruebas.</summary>
    public static ElevatedCloser WithoutPermission() => new(arguments => Run(arguments, 0, asAdministrator: false));

    /// <inheritdoc />
    public IReadOnlyList<CloseResult> Close(IReadOnlyList<ProcessSnapshot> processes)
    {
        // Los que no quepan se quedan como estaban: sin permiso.
        if (CloseCommand.Create([.. processes.Take(CloseCommand.MaxProcesses).Select(p => p.Identity)]) is not { } command)
            return [.. processes.Select(_ => CloseResult.AccessDenied)];

        CloseExit exit = _run(command.ToArguments());
        if (exit == CloseExit.Cancelled) return [.. processes.Select(_ => CloseResult.Cancelled)];

        // El código solo cuenta el primer problema. Quién sigue vivo se ve en la lista.
        HashSet<(int, long)> alive = [.. new ProcessReader().Read().Processes.Select(p => p.Identity)];
        return
        [
            .. processes.Select((process, index) => !alive.Contains(process.Identity) ? CloseResult.Closed
                : index >= CloseCommand.MaxProcesses ? CloseResult.AccessDenied
                : exit switch
                {
                    CloseExit.Critical => CloseResult.Critical,
                    CloseExit.Refused => CloseResult.Refused,
                    _ => CloseResult.Failed,
                }),
        ];
    }

    private static CloseExit Run(IReadOnlyList<string> arguments, nint ownerWindow, bool asAdministrator)
    {
        int? exit = Elevation.Run(arguments, ownerWindow, out bool isCancelled, asAdministrator);
        return isCancelled ? CloseExit.Cancelled
            : exit is { } code && Enum.IsDefined((CloseExit)code) ? (CloseExit)code
            : CloseExit.Failed;
    }
}
