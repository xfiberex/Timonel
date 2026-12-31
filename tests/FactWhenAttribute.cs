namespace Timonel;

/// <summary>
/// Una prueba que necesita algo que no todos los equipos tienen. Sin ello sale como omitida, con el motivo: si volviera sin más, contaría como
/// superada sin haber probado nada. Se mira al buscar las pruebas, porque xunit 2 no sabe omitir una que ya está en marcha.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class FactWhenAttribute : FactAttribute
{
    /// <param name="type">Dónde está la condición.</param>
    /// <param name="condition">El nombre de una propiedad estática que dice si se puede probar.</param>
    /// <param name="otherwise">Por qué no, para el informe.</param>
    public FactWhenAttribute(Type type, string condition, string otherwise)
    {
        if (type.GetProperty(condition)?.GetValue(null) is not true) Skip = otherwise;
    }
}
