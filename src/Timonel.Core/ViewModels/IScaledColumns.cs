namespace Timonel.Core.ViewModels;

/// <summary>
/// Unas columnas de ancho fijo que crecen con el tamaño de texto de Windows. Con el texto grande caben menos: se quitan como en una
/// ventana estrecha.
/// </summary>
public interface IScaledColumns
{
    /// <summary>Cuánto se agranda el texto; 1 es lo normal.</summary>
    double Scale { get; set; }
}
