namespace Timonel.Core.Navigation;

/// <summary>Una sección del menú lateral.</summary>
/// <param name="Id">Identificador estable; también sirve de <c>AutomationId</c>.</param>
/// <param name="Title">Nombre visible.</param>
/// <param name="Glyph">Carácter de la fuente Segoe Fluent Icons.</param>
/// <param name="Description">Qué se podrá hacer en ella.</param>
/// <param name="Phase">Fase de la hoja de ruta en la que se construye.</param>
public sealed record Section(string Id, string Title, string Glyph, string Description, int Phase);

/// <summary>El menú de la app, en el orden en que se muestra.</summary>
public static class Sections
{
    public static Section Home { get; } = new(
        "home", "Inicio", "\uE80F", "El estado del equipo de un vistazo.", 1);

    public static IReadOnlyList<Section> All { get; } =
    [
        Home,
        new("processes", "Procesos", "\uE9F5",
            "Qué se está ejecutando, cuánto consume y qué puerto ocupa.", 2),
        new("performance", "Rendimiento", "\uE9D9",
            "Gráficas de CPU, memoria, disco y red.", 2),
        new("programs", "Programas", "\uE71D",
            "Buscar, instalar, actualizar y desinstalar programas con winget.", 4),
        new("cleanup", "Limpieza", "\uE74D",
            "Archivos temporales y archivos grandes que ocupan espacio.", 5),
        new("startup", "Arranque", "\uE7E8",
            "Qué programas se abren al iniciar Windows, para desactivar los que sobran.", 5),
        new("services", "Servicios", "\uE90F",
            "Servicios de Windows: verlos, arrancarlos y detenerlos. Los de desarrollo llegan primero.", 3),
    ];

    /// <summary>Los ajustes, que van al pie del menú.</summary>
    public static Section Settings { get; } = new("settings", "Ajustes", "\uE713", "Cómo se comporta Timonel.", 3);

    /// <summary>La sección con ese identificador, o Inicio si no existe.</summary>
    public static Section Find(string? id) => id == Settings.Id ? Settings : All.FirstOrDefault(s => s.Id == id) ?? Home;
}
