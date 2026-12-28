using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Navigation;

/// <summary>Una sección del menú lateral.</summary>
/// <param name="Id">Identificador estable; también sirve de <c>AutomationId</c>.</param>
/// <param name="Title">Nombre visible.</param>
/// <param name="Glyph">Carácter de la fuente Segoe Fluent Icons.</param>
public sealed record Section(string Id, string Title, string Glyph);

/// <summary>El menú de la app, en el orden en que se muestra.</summary>
public static class Sections
{
    public static Section Home => new("home", T("Inicio", "Home"), "\uE80F");

    public static IReadOnlyList<Section> All =>
    [
        Home,
        new("processes", T("Procesos", "Processes"), "\uE9F5"),
        new("performance", T("Rendimiento", "Performance"), "\uE9D9"),
        new("connections", T("Conexiones", "Connections"), "\uE774"),
        new("programs", T("Programas", "Programs"), "\uE71D"),
        new("cleanup", T("Limpieza", "Cleanup"), "\uE74D"),
        new("startup", T("Arranque", "Startup"), "\uE7E8"),
        new("services", T("Servicios", "Services"), "\uE90F"),
    ];

    /// <summary>Los ajustes, que van al pie del menú.</summary>
    public static Section Settings => new("settings", T("Ajustes", "Settings"), "\uE713");

    /// <summary>La sección con ese identificador, o Inicio si no existe.</summary>
    public static Section Find(string? id) => id == Settings.Id ? Settings : All.FirstOrDefault(s => s.Id == id) ?? Home;
}
