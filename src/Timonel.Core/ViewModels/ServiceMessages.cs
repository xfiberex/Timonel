using Timonel.Core.Services;

namespace Timonel.Core.ViewModels;

/// <summary>Los textos de los servicios.</summary>
public static class ServiceMessages
{
    /// <summary>Los tipos de arranque que se pueden elegir, en el orden del menú.</summary>
    public static IReadOnlyList<StartMode> Choices { get; } =
        [StartMode.Automatic, StartMode.AutomaticDelayed, StartMode.Manual, StartMode.Disabled];

    public static string NameOf(StartMode mode) => mode switch
    {
        StartMode.Automatic => "Con Windows",
        StartMode.AutomaticDelayed => "Con Windows, retrasado",
        StartMode.Manual => "Manual",
        StartMode.Disabled => "Deshabilitado",
        _ => "Desconocido",
    };

    /// <summary>Qué pasó al arrancar, detener o reiniciar.</summary>
    public static string Describe(ServiceVerb verb, ServiceReport report) => report.Outcome switch
    {
        ServiceOutcome.Done => verb switch
        {
            ServiceVerb.Start => "Está en marcha.",
            ServiceVerb.Stop => "Está detenido.",
            _ => "Se reinició y está en marcha.",
        },
        ServiceOutcome.StillChanging => "Windows aceptó la orden, pero el servicio sigue cambiando. Puede tardar un poco más.",
        ServiceOutcome.Blocked => Blocked(report.Dependents),
        ServiceOutcome.Disabled => "Está deshabilitado, y así no puede arrancar. Cambia antes su arranque a Manual.",
        ServiceOutcome.Cancelled => "No se hizo nada: Windows no recibió tu permiso.",
        _ => "Windows no lo permitió.",
    };

    /// <summary>Qué pasó al cambiar el arranque.</summary>
    public static string DescribeStart(StartMode mode, ServiceReport report) => report.Outcome switch
    {
        ServiceOutcome.Done => mode switch
        {
            StartMode.Automatic => "Arrancará con Windows.",
            StartMode.AutomaticDelayed => "Arrancará con Windows, un par de minutos después.",
            StartMode.Manual => "Solo arrancará cuando algo lo pida. Ahora sigue como estaba.",
            _ => "No podrá arrancar hasta que lo cambies. Ahora sigue como estaba.",
        },
        ServiceOutcome.Cancelled => "No se hizo nada: Windows no recibió tu permiso.",
        _ => "Windows no lo permitió.",
    };

    public static string Blocked(IReadOnlyList<string> dependents) =>
        $"Hay servicios en marcha que dependen de él. Detén antes: {string.Join(", ", dependents)}.";
}
