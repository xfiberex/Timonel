using Timonel.Core.Services;

namespace Timonel.Native;

/// <summary>Lleva los encargos sobre servicios al proceso elevado.</summary>
/// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
public sealed class ServiceElevator(Func<nint> ownerWindow) : IServiceElevator
{
    /// <inheritdoc />
    public ServiceExit Run(ServiceCommand command)
    {
        int? exit = Elevation.Run(command.ToArguments(), ownerWindow(), out bool isCancelled);
        return isCancelled ? ServiceExit.Cancelled
            : exit is { } code && Enum.IsDefined((ServiceExit)code) ? (ServiceExit)code
            : ServiceExit.Refused;
    }
}
