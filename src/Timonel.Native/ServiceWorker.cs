using System.Diagnostics;
using System.Runtime.InteropServices;
using Timonel.Core.Services;
using static Timonel.Native.ServiceControlManager;

namespace Timonel.Native;

/// <summary>
/// Lo único de Timonel que corre con permisos de administrador: un proceso sin ventana que hace un encargo sobre un
/// servicio de desarrollo y termina.
/// </summary>
public static unsafe class ServiceWorker
{
    private const int ServiceDisabled = 1058, AlreadyRunning = 1056, NotActive = 1062, DependentsRunning = 1051;
    private const uint StopControl = 1;
    private static readonly TimeSpan _stopPatience = TimeSpan.FromSeconds(25);

    /// <summary>Si la app se abrió para esto.</summary>
    public static bool IsRequested(IReadOnlyList<string> arguments) => arguments.Count > 0 && arguments[0] == ServiceCommand.Switch;

    /// <summary>Hace el encargo de la línea de comandos y devuelve el código de salida.</summary>
    public static ServiceExit Run(IReadOnlyList<string> arguments)
    {
        (ServiceCommand? command, ServiceExit problem) = ServiceCommand.Parse(arguments);
        if (command is null) return problem;

        uint access = command.Verb switch
        {
            ServiceVerb.Start => Start,
            ServiceVerb.Stop => Stop,
            ServiceVerb.Restart => Start | Stop | QueryStatus,
            _ => ChangeConfig,
        };
        using ServiceHandle manager = Open(Connect);
        using ServiceHandle service = OpenService(manager, command.Name, access);
        if (service.IsInvalid) return ServiceExit.Refused;

        return command.Verb switch
        {
            ServiceVerb.Start => StartIt(service),
            ServiceVerb.Stop => StopIt(service),
            ServiceVerb.Restart => RestartIt(service),
            _ => Configure(service, command.Mode),
        };
    }

    private static ServiceExit StartIt(ServiceHandle service) =>
        StartService(service, 0, 0) ? ServiceExit.Accepted : Explain(alreadyThere: AlreadyRunning);

    private static ServiceExit StopIt(ServiceHandle service)
    {
        Status status;
        return ControlService(service, StopControl, &status) ? ServiceExit.Accepted : Explain(alreadyThere: NotActive);
    }

    private static ServiceExit RestartIt(ServiceHandle service)
    {
        ServiceExit stopped = StopIt(service);
        if (stopped != ServiceExit.Accepted) return stopped;

        long start = Stopwatch.GetTimestamp();
        while (ServiceReader.ReadState(service) != ServiceState.Stopped)
        {
            if (Stopwatch.GetElapsedTime(start) > _stopPatience) return ServiceExit.Refused;
            Thread.Sleep(200);
        }

        return StartIt(service);
    }

    private static ServiceExit Configure(ServiceHandle service, StartMode mode)
    {
        uint start = mode switch
        {
            StartMode.Automatic or StartMode.AutomaticDelayed => 2,
            StartMode.Manual => 3,
            _ => 4,
        };
        if (!ChangeServiceConfig(service, NoChange, start, NoChange, null, null, 0, null, null, null, null)) return ServiceExit.Refused;
        if (start != 2) return ServiceExit.Accepted;

        // Solo tiene sentido en los automáticos, y hay que quitarlo si antes lo tenía.
        int delayed = mode == StartMode.AutomaticDelayed ? 1 : 0;
        return ChangeServiceConfig2(service, DelayedAutoStart, &delayed) ? ServiceExit.Accepted : ServiceExit.Refused;
    }

    private static ServiceExit Explain(int alreadyThere) => Marshal.GetLastPInvokeError() switch
    {
        int error when error == alreadyThere => ServiceExit.Accepted,
        DependentsRunning => ServiceExit.HasDependents,
        ServiceDisabled => ServiceExit.Disabled,
        _ => ServiceExit.Refused,
    };
}
