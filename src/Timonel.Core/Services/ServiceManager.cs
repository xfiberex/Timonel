using Timonel.Core.Storage;

namespace Timonel.Core.Services;

/// <summary>Lee los servicios de Windows. No necesita permisos de administrador.</summary>
public interface IServiceReader
{
    /// <summary>Todos los servicios, con una sola llamada.</summary>
    IReadOnlyList<ServiceEntry> ReadAll();

    /// <summary>El estado de uno, o <c>null</c> si no se puede leer.</summary>
    ServiceState? ReadState(string name);

    /// <summary>Cuándo arranca.</summary>
    StartMode ReadStartMode(string name);

    /// <summary>Los que están en marcha y dependen de él, por su nombre para leer.</summary>
    IReadOnlyList<string> ReadRunningDependents(string name);
}

/// <summary>Lleva un encargo a un proceso con permisos de administrador y espera a que termine.</summary>
public interface IServiceElevator
{
    ServiceExit Run(ServiceCommand command);
}

/// <summary>Un cambio de arranque hecho desde Timonel, para poder deshacerlo.</summary>
/// <param name="Name">El nombre interno.</param>
/// <param name="DisplayName">El nombre para leer.</param>
/// <param name="Original">Cómo estaba antes de que Timonel lo tocara por primera vez.</param>
/// <param name="Current">Cómo lo dejó Timonel.</param>
/// <param name="When">Cuándo fue el último cambio.</param>
public sealed record ServiceChange(string Name, string DisplayName, StartMode Original, StartMode Current, DateTimeOffset When);

/// <summary>En qué quedó una acción, comprobado leyendo el servicio después.</summary>
public enum ServiceOutcome
{
    /// <summary>El servicio está como se pidió.</summary>
    Done,

    /// <summary>Windows lo aceptó, pero el servicio sigue cambiando.</summary>
    StillChanging,

    /// <summary>El usuario no dio permiso.</summary>
    Cancelled,

    /// <summary>Otros en marcha dependen de él.</summary>
    Blocked,

    /// <summary>Está deshabilitado y no puede arrancar.</summary>
    Disabled,

    /// <summary>Windows se negó por otro motivo.</summary>
    Refused,

    /// <summary>Se pidió reiniciarlo, se detuvo o se está deteniendo, y no ha vuelto a arrancar.</summary>
    StoppedOnly,

    /// <summary>El arranque cambió, pero no a lo que se pidió.</summary>
    Partial,
}

/// <summary>El resultado de una acción.</summary>
/// <param name="Outcome">En qué quedó.</param>
/// <param name="Dependents">Quién lo impide, si está bloqueado.</param>
/// <param name="Left">Cómo quedó el arranque, si cambió a medias.</param>
public sealed record ServiceReport(ServiceOutcome Outcome, IReadOnlyList<string> Dependents, StartMode Left = StartMode.Unknown);

/// <summary>
/// Arranca, detiene y configura servicios, y recuerda los cambios de arranque: a diferencia de cerrar un proceso, siguen
/// ahí meses después.
/// </summary>
/// <remarks>Sus métodos bloquean mientras el usuario contesta a Windows, así que no deben llamarse desde el hilo de la interfaz.</remarks>
public sealed class ServiceManager
{
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan _step = TimeSpan.FromMilliseconds(250);

    private readonly IServiceReader _reader;
    private readonly IServiceElevator _elevator;
    private readonly JsonFile<List<ServiceChange>> _file;
    private readonly TimeProvider _time;
    private readonly Lock _lock = new();
    private readonly List<ServiceChange> _changes;

    public ServiceManager(IServiceReader reader, IServiceElevator elevator, JsonFile<List<ServiceChange>> file, TimeProvider time)
    {
        _reader = reader;
        _elevator = elevator;
        _file = file;
        _time = time;
        _changes = file.Load();
    }

    /// <summary>Los cambios de arranque que siguen en pie, del más reciente al más antiguo.</summary>
    public IReadOnlyList<ServiceChange> Changes
    {
        get
        {
            lock (_lock) return [.. _changes];
        }
    }

    /// <summary>
    /// Los cambios que se pueden enseñar y deshacer. El archivo lo puede escribir cualquier programa del usuario: los
    /// nombres salen de Windows, y solo valen los servicios que existen y siguen como los dejó Timonel. Lo demás no se
    /// borra, porque puede volver a cuadrar.
    /// </summary>
    /// <param name="services">Los que hay ahora en Windows.</param>
    public IReadOnlyList<ServiceChange> Undoable(IReadOnlyList<ServiceEntry> services)
    {
        List<ServiceChange> undoable = [];
        foreach (ServiceChange change in Changes.OfType<ServiceChange>())
        {
            ServiceEntry? service = services.FirstOrDefault(s => s.Name.Equals(change.Name, StringComparison.OrdinalIgnoreCase));
            if (service is null || change.Current == StartMode.Unknown || _reader.ReadStartMode(service.Name) != change.Current) continue;

            undoable.Add(change with { Name = service.Name, DisplayName = service.DisplayName });
        }

        return undoable;
    }

    /// <summary>Arranca, detiene o reinicia un servicio.</summary>
    public ServiceReport Control(ServiceVerb verb, string name)
    {
        // Antes de pedir permiso para algo que Windows va a rechazar.
        if (verb != ServiceVerb.Start && _reader.ReadRunningDependents(name) is { Count: > 0 } dependents)
            return new ServiceReport(ServiceOutcome.Blocked, dependents);
        if (verb == ServiceVerb.Start && _reader.ReadStartMode(name) == StartMode.Disabled) return new ServiceReport(ServiceOutcome.Disabled, []);
        if (ServiceCommand.Create(verb, name) is not { } command) return new ServiceReport(ServiceOutcome.Refused, []);

        ServiceOutcome outcome = Translate(_elevator.Run(command));
        if (outcome == ServiceOutcome.Done && !WaitFor(name, verb == ServiceVerb.Stop ? ServiceState.Stopped : ServiceState.Running))
            outcome = ServiceOutcome.StillChanging;
        else if (outcome is ServiceOutcome.Refused or ServiceOutcome.Disabled) outcome = LookAgain(verb, name, outcome);
        return new ServiceReport(outcome, outcome == ServiceOutcome.Blocked ? _reader.ReadRunningDependents(name) : []);
    }

    /// <summary>Cambia cuándo arranca un servicio, y lo anota si de verdad cambió.</summary>
    public ServiceReport SetStartMode(string name, string displayName, StartMode mode)
    {
        StartMode before = _reader.ReadStartMode(name);
        if (ServiceCommand.Create(ServiceVerb.SetStartMode, name, mode) is not { } command) return new ServiceReport(ServiceOutcome.Refused, []);

        ServiceOutcome outcome = Translate(_elevator.Run(command));
        if (outcome == ServiceOutcome.Cancelled) return new ServiceReport(outcome, []);

        // Manda lo que hay y no lo que se contesta: el cambio son dos pasos, y puede fallar el segundo. Lo que haya cambiado se apunta
        // siempre, o no se podría deshacer.
        StartMode after = _reader.ReadStartMode(name);
        bool hasChanged = after != before && after != StartMode.Unknown;
        if (hasChanged || after == mode) Remember(name, displayName, before, after);
        return after == mode ? new ServiceReport(ServiceOutcome.Done, [])
            : hasChanged ? new ServiceReport(ServiceOutcome.Partial, [], after)
            : new ServiceReport(ServiceOutcome.Refused, []);
    }

    /// <summary>
    /// Un «no» del proceso elevado puede llegar con el trabajo a medias: un servicio que tarda mucho en detenerse, o que se detiene y no
    /// quiere arrancar.
    /// </summary>
    private ServiceOutcome LookAgain(ServiceVerb verb, string name, ServiceOutcome outcome) => (verb, _reader.ReadState(name)) switch
    {
        (ServiceVerb.Restart, ServiceState.Stopped or ServiceState.Changing) => ServiceOutcome.StoppedOnly,
        (ServiceVerb.Start, ServiceState.Running) or (ServiceVerb.Stop, ServiceState.Stopped) => ServiceOutcome.Done,
        (_, ServiceState.Changing) => ServiceOutcome.StillChanging,
        _ => outcome,
    };

    private void Remember(string name, string displayName, StartMode before, StartMode mode)
    {
        lock (_lock)
        {
            // Lo que se deshace es todo lo que hizo Timonel, no solo el último paso.
            // Windows no distingue mayúsculas, y el nombre llega como lo da él, no como estuviera en el archivo.
            bool IsSame(ServiceChange c) => string.Equals(c?.Name, name, StringComparison.OrdinalIgnoreCase);
            StartMode original = _changes.FirstOrDefault(IsSame)?.Original ?? before;
            _changes.RemoveAll(IsSame);
            if (original != mode && original != StartMode.Unknown)
                _changes.Insert(0, new ServiceChange(name, displayName, original, mode, _time.GetLocalNow()));
            _file.Save(_changes);
        }
    }

    /// <summary>Windows contesta al aceptar el encargo, no al terminarlo: SQL Server tarda varios segundos.</summary>
    private bool WaitFor(string name, ServiceState state)
    {
        long start = _time.GetTimestamp();
        while (_reader.ReadState(name) != state)
        {
            if (_time.GetElapsedTime(start) > _patience) return false;
            Thread.Sleep(_step);
        }

        return true;
    }

    private static ServiceOutcome Translate(ServiceExit exit) => exit switch
    {
        ServiceExit.Accepted => ServiceOutcome.Done,
        ServiceExit.Cancelled => ServiceOutcome.Cancelled,
        ServiceExit.HasDependents => ServiceOutcome.Blocked,
        ServiceExit.Disabled => ServiceOutcome.Disabled,
        _ => ServiceOutcome.Refused,
    };
}
