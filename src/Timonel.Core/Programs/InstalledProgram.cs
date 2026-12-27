namespace Timonel.Core.Programs;

/// <summary>Un programa del catálogo.</summary>
/// <param name="Name">Nombre para leer.</param>
/// <param name="Id">Identificador en winget.</param>
/// <param name="Version">Última versión, o <c>Unknown</c> en los de Microsoft Store.</param>
/// <param name="Source">Origen: <c>winget</c> o <c>msstore</c>.</param>
public sealed record CatalogueProgram(string Name, string Id, string Version, string Source);

/// <summary>Un programa instalado, lo instalara quien lo instalara.</summary>
/// <param name="Name">Nombre para leer.</param>
/// <param name="Id">
/// Identificador: el del catálogo si está en él, o uno que empieza por <c>ARP\</c> (los de «Agregar o quitar programas») o
/// <c>MSIX\</c> (las aplicaciones de la Store).
/// </param>
/// <param name="Version">Versión instalada.</param>
/// <param name="Source">Origen, o vacío si no está en ningún catálogo.</param>
public sealed record InstalledProgram(string Name, string Id, string Version, string Source)
{
    private static readonly string[] _components =
    [
        "Microsoft.WindowsAppRuntime", "Microsoft.WinAppRuntime", "MicrosoftCorporationII.WinAppRuntime", "Microsoft.VCLibs",
        "Microsoft.UI.Xaml", "Microsoft.NET.Native", "Microsoft.Winget.Source", "Microsoft.DesktopAppInstaller", "Microsoft.Services.Store",
        "Microsoft.StorePurchaseApp", "Microsoft.SecHealthUI", "Microsoft.LanguageExperiencePack", "MicrosoftWindows.",
        "Microsoft.Windows.",
    ];

    /// <summary>
    /// Si es una pieza que usan otros programas o el propio Windows. No se ofrecen: quitarlas rompe cosas que no tienen
    /// nada que ver con su nombre.
    /// </summary>
    public bool IsComponent
    {
        get
        {
            string id = Id.StartsWith(@"MSIX\", StringComparison.OrdinalIgnoreCase) ? Id[5..] : Id;

            // Las dos únicas aplicaciones de verdad entre las piezas internas que llevan ese prefijo.
            if (id.StartsWith("Microsoft.Windows.Photos", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("Microsoft.Windows.DevHome", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return _components.Any(c => id.StartsWith(c, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// La versión que hay que nombrar para desinstalar este y no otro con el mismo identificador, o <c>null</c> si no hace
    /// falta: con dos versiones, winget se niega a elegir.
    /// </summary>
    public string? VersionToName(IEnumerable<InstalledProgram> installed) =>
        ProgramVersion.IsKnown(Version) && installed.Count(p => p.Id.Equals(Id, StringComparison.OrdinalIgnoreCase)) > 1 ? Version : null;
}
