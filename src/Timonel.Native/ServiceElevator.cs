using System.ComponentModel;
using System.Diagnostics;
using Timonel.Core.Services;

namespace Timonel.Native;

/// <summary>Vuelve a abrir este mismo ejecutable como administrador, solo para un encargo. Windows pregunta al usuario.</summary>
/// <param name="ownerWindow">La ventana de la app, para que la pregunta de Windows salga delante de ella.</param>
public sealed class ServiceElevator(Func<nint> ownerWindow) : IServiceElevator
{
    private const int CancelledByUser = 1223;
    private static readonly TimeSpan _patience = TimeSpan.FromSeconds(60);

    /// <inheritdoc />
    public ServiceExit Run(ServiceCommand command)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
            ErrorDialogParentHandle = ownerWindow(),
        };
        foreach (string argument in command.ToArguments()) start.ArgumentList.Add(argument);

        try
        {
            using Process? process = Process.Start(start);
            if (process is null || !process.WaitForExit(_patience)) return ServiceExit.Refused;
            return Enum.IsDefined((ServiceExit)process.ExitCode) ? (ServiceExit)process.ExitCode : ServiceExit.Refused;
        }
        catch (Win32Exception ex)
        {
            return ex.NativeErrorCode == CancelledByUser ? ServiceExit.Cancelled : ServiceExit.Refused;
        }
    }
}
