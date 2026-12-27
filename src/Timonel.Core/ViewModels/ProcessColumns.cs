using CommunityToolkit.Mvvm.ComponentModel;

namespace Timonel.Core.ViewModels;

/// <summary>Por qué columna se ordena.</summary>
public enum ProcessSort
{
    Name,
    Id,
    Port,
    Cpu,
    Memory,
    Io,
}

/// <summary>
/// Anchos de las columnas, compartidos por la cabecera y las filas. En una ventana estrecha se quitan las menos
/// importantes: primero el PID y después la E/S. El puerto se queda, porque es a lo que se viene.
/// </summary>
public sealed partial class ProcessColumns : ObservableObject
{
    [ObservableProperty]
    public partial double Id { get; private set; } = 76;

    [ObservableProperty]
    public partial double Port { get; private set; } = 96;

    [ObservableProperty]
    public partial double Cpu { get; private set; } = 76;

    [ObservableProperty]
    public partial double Memory { get; private set; } = 96;

    [ObservableProperty]
    public partial double Io { get; private set; } = 100;

    /// <summary>Ajusta las columnas al ancho disponible para la tabla.</summary>
    public void Fit(double width)
    {
        bool narrow = width < 580;
        Id = width < 700 ? 0 : 76;
        Io = narrow ? 0 : 100;

        // Lo que se les quita a las demás es sitio para el nombre.
        Port = narrow ? 80 : 96;
        Cpu = narrow ? 62 : 76;
        Memory = narrow ? 86 : 96;
    }
}
