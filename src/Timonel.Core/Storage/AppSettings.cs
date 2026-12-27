namespace Timonel.Core.Storage;

/// <summary>Los ajustes del usuario, en <c>settings.json</c>.</summary>
public sealed class AppSettings
{
    /// <summary>Ejecutables que Timonel no deja cerrar.</summary>
    public List<string> ProtectedPrograms { get; set; } = [];
}
