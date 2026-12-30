using CommunityToolkit.Mvvm.ComponentModel;

namespace Timonel.Core.ViewModels;

/// <summary>Anchos de las columnas de Arranque. Si no caben, se quita la memoria.</summary>
public sealed partial class StartupColumns : ObservableObject, IScaledColumns
{
    private double _width = 800;

    /// <inheritdoc />
    public double Scale
    {
        get;
        set
        {
            field = value;
            Update();
        }
    } = 1;

    [ObservableProperty]
    public partial double State { get; private set; } = 128;

    [ObservableProperty]
    public partial double Memory { get; private set; } = 104;

    /// <summary>Ajusta las columnas al ancho disponible para la lista.</summary>
    public void Fit(double width)
    {
        _width = width;
        Update();
    }

    private void Update()
    {
        State = Scale * 128;
        Memory = Scale * (_width / Scale < 400 ? 0 : 104);
    }
}
