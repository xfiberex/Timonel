using System.Text.RegularExpressions;

namespace Timonel.Core.Services;

/// <summary>Qué servicios no se tocan. La app los enseña, y el proceso elevado se niega aunque se lo pidan.</summary>
public static partial class ServiceRules
{
    /// <summary>
    /// Sin ellos Windows no funciona, no deja entrar o se queda sin protección. Muchos los defiende ya el propio Windows, pero
    /// no todos: el firewall, por ejemplo, se puede deshabilitar.
    /// </summary>
    private static readonly HashSet<string> _essential = new(StringComparer.OrdinalIgnoreCase)
    {
        // Las piezas de las que cuelga todo lo demás.
        "RpcSs", "RpcEptMapper", "DcomLaunch", "LSM", "BrokerInfrastructure", "SystemEventsBroker", "TimeBrokerSvc",
        "CoreMessagingRegistrar", "PlugPlay", "Power", "EventLog", "EventSystem", "Schedule", "Winmgmt", "StateRepository", "nsi",

        // Entrar, los usuarios y sus claves.
        "SamSs", "Netlogon", "ProfSvc", "UserManager", "gpsvc", "KeyIso", "VaultSvc", "CryptSvc", "seclogon", "Appinfo",

        // La protección: el antivirus, el firewall y las actualizaciones de los componentes de Windows.
        "WinDefend", "WdNisSvc", "MDCoreSvc", "Sense", "SecurityHealthService", "wscsvc", "SgrmBroker", "webthreatdefsvc",
        "webthreatdefusersvc", "mpssvc", "BFE", "AppIDSvc", "TrustedInstaller", "WaaSMedicSvc",
    };

    /// <summary>Si es de los que no se tocan.</summary>
    public static bool IsEssential(string name) => _essential.Contains(UserSuffix().Replace(name, ""));

    /// <summary>
    /// Si es la copia que Windows crea para cada sesión, como <c>WpnUserService_691b0</c>. Desaparece al salir, así que cambiar
    /// su arranque no serviría de nada.
    /// </summary>
    /// <remarks>Una instancia de SQL Server llamada <c>PRUEBAS_2019</c> acaba igual y no lo es.</remarks>
    public static bool IsPerSession(string name) => DevServices.Classify(name) is null && UserSuffix().IsMatch(name);

    /// <summary>Si en ese proceso corre alguno de los intocables: cerrarlo sería detenerlo por otro camino.</summary>
    public static bool HostsEssential(int processId, IEnumerable<ServiceEntry> services) =>
        services.Any(s => s.ProcessId == processId && IsEssential(s.Name));

    // Windows lo escribe en minúsculas, pero abre el mismo servicio de las dos formas.
    [GeneratedRegex(@"_[0-9a-f]{4,8}\z", RegexOptions.IgnoreCase)]
    private static partial Regex UserSuffix();
}
