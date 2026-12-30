using Timonel.Core.Services;
using static Timonel.Core.Text.Texts;

namespace Timonel.Core.ViewModels;

/// <summary>Los textos de los servicios.</summary>
public static class ServiceMessages
{
    /// <summary>Los tipos de arranque que se pueden elegir, en el orden del menú.</summary>
    public static IReadOnlyList<StartMode> Choices { get; } =
        [StartMode.Automatic, StartMode.AutomaticDelayed, StartMode.Manual, StartMode.Disabled];

    private static string Refused => T(
        "Windows no lo permitió. Prueba en la app Servicios de Windows (services.msc). Si allí tampoco deja, lo impide el propio servicio o una directiva de tu organización.",
        "Windows didn’t allow it. Try the Windows Services app (services.msc). If that doesn’t work either, the service itself or a policy from your organization prevents it.");

    public static string NameOf(StartMode mode) => mode switch
    {
        StartMode.Automatic => T("Con Windows", "With Windows"),
        StartMode.AutomaticDelayed => T("Con Windows, retrasado", "With Windows, delayed"),
        StartMode.Manual => T("Manual", "Manual"),
        StartMode.Disabled => T("Deshabilitado", "Disabled"),
        _ => T("Desconocido", "Unknown"),
    };

    /// <summary>Qué pasó al arrancar, detener o reiniciar.</summary>
    public static string Describe(ServiceVerb verb, ServiceReport report) => report.Outcome switch
    {
        ServiceOutcome.Done => verb switch
        {
            ServiceVerb.Start => T("Está en marcha.", "It’s running."),
            ServiceVerb.Stop => T("Está detenido.", "It’s stopped."),
            _ => T("Se reinició y está en marcha.", "It restarted and is running."),
        },
        ServiceOutcome.StillChanging => T(
            "Windows aceptó la orden, pero el servicio sigue cambiando. Puede tardar un poco más.",
            "Windows accepted the request, but the service is still changing. It may take a little longer."),
        ServiceOutcome.StoppedOnly => T(
            "Se pidió detenerlo, pero no ha vuelto a arrancar. Cuando salga como detenido, pulsa Arrancar.",
            "It was asked to stop, but it hasn’t started again. When it shows as stopped, press Start."),
        ServiceOutcome.Blocked => Blocked(report.Dependents),
        ServiceOutcome.Disabled => T(
            "Está deshabilitado, y así no puede arrancar. Cambia antes su tipo de inicio a Manual.",
            "It’s disabled, so it can’t start. Change its startup type to Manual first."),
        ServiceOutcome.Cancelled => T("No se hizo nada: Windows no recibió tu permiso.", "Nothing was done: Windows didn’t get your permission."),
        _ => Refused,
    };

    /// <summary>Qué pasó al cambiar el arranque.</summary>
    public static string DescribeStart(StartMode mode, ServiceReport report) => report.Outcome switch
    {
        ServiceOutcome.Done => mode switch
        {
            StartMode.Automatic => T("Arrancará con Windows.", "It will start with Windows."),
            StartMode.AutomaticDelayed => T("Arrancará con Windows, un par de minutos después.", "It will start with Windows, a couple of minutes later."),
            StartMode.Manual => T("Solo arrancará cuando algo lo pida. Ahora sigue como estaba.", "It will only start when something asks for it. For now, it stays as it was."),
            _ => T("No podrá arrancar hasta que lo cambies. Ahora sigue como estaba.", "It won’t be able to start until you change this. For now, it stays as it was."),
        },
        ServiceOutcome.Partial => T(
            $"Windows no lo cambió del todo: el tipo de inicio ha quedado en «{NameOf(report.Left)}». Puedes volver atrás con «Deshacer cambios».",
            $"Windows didn’t change it completely: its startup type is now “{NameOf(report.Left)}”. You can go back with “Undo changes”."),
        ServiceOutcome.Cancelled => T("No se hizo nada: Windows no recibió tu permiso.", "Nothing was done: Windows didn’t get your permission."),
        _ => Refused,
    };

    public static string Blocked(IReadOnlyList<string> dependents) =>
        T(
            $"Hay servicios en marcha que dependen de él. Detén antes: {string.Join(", ", dependents)}.",
            $"Other running services depend on it. Stop these first: {string.Join(", ", dependents)}.");
}
