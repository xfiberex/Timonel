namespace Timonel.Core.Monitoring;

/// <summary>Un recurso con tamaño fijo, como la memoria o un disco, y lo que queda libre, en bytes.</summary>
public readonly record struct Capacity(ulong Total, ulong Free)
{
    /// <summary>Bytes ocupados; nunca negativo aunque la lectura sea incoherente.</summary>
    public ulong Used => Total > Free ? Total - Free : 0;

    /// <summary>Porcentaje ocupado, de 0 a 100.</summary>
    public double UsedPercent => Total == 0 ? 0 : Used * 100.0 / Total;
}
