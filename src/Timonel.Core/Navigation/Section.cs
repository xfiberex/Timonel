namespace Timonel.Core.Navigation;

/// <summary>Una sección del menú lateral.</summary>
/// <param name="Id">Identificador estable; también sirve de <c>AutomationId</c>.</param>
/// <param name="Title">Nombre visible.</param>
/// <param name="Glyph">Carácter de la fuente Segoe Fluent Icons.</param>
public sealed record Section(string Id, string Title, string Glyph);

/// <summary>El menú de la app, en el orden en que se muestra.</summary>
public static class Sections
{
    public static Section Home { get; } = new("home", "Inicio", "\uE80F");

    public static IReadOnlyList<Section> All { get; } =
    [
        Home,
        new("processes", "Procesos", "\uE9F5"),
        new("performance", "Rendimiento", "\uE9D9"),
        new("programs", "Programas", "\uE71D"),
        new("cleanup", "Limpieza", "\uE74D"),
        new("startup", "Arranque", "\uE7E8"),
        new("services", "Servicios", "\uE90F"),
    ];

    /// <summary>Los ajustes, que van al pie del menú.</summary>
    public static Section Settings { get; } = new("settings", "Ajustes", "\uE713");

    /// <summary>La sección con ese identificador, o Inicio si no existe.</summary>
    public static Section Find(string? id) => id == Settings.Id ? Settings : All.FirstOrDefault(s => s.Id == id) ?? Home;
}
