using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;

namespace Timonel.Controls;

/// <summary>
/// Las medidas que comparten las páginas. Con poca altura se aprietan, para que la lista no se quede en una fila: el título sube a la línea
/// de las pestañas, los márgenes encogen, y se quitan las cabeceras de columna que no sirven para ordenar.
/// </summary>
public sealed partial class PageLayout : ObservableObject
{
    /// <summary>Por debajo de esta altura, con un aviso abierto, en alguna lista no cabrían tres filas.</summary>
    private const double LowHeight = 620;

    private PageLayout()
    {
    }

    /// <summary>Las de la ventana, que es una.</summary>
    public static PageLayout Current { get; } = new();

    public bool IsLow { get; private set; }

    public bool IsTall => !IsLow;

    /// <summary>El margen de una página con una lista, que llega hasta abajo.</summary>
    public Thickness Padding => IsLow ? new(12, 4, 12, 6) : new(36, 24, 36, 16);

    /// <summary>El de una página que se desplaza entera.</summary>
    public Thickness ScrollPadding => IsLow ? new(12, 4, 12, 12) : new(36, 24, 36, 36);

    /// <summary>La separación entre lo que va uno debajo de otro.</summary>
    public double Gap => IsLow ? 6 : 12;

    /// <summary>La separación entre los botones de una fila.</summary>
    public double ButtonGap => IsLow ? 4 : 8;

    public Style TitleStyle => (Style)Application.Current.Resources[IsLow ? "SubtitleTextBlockStyle" : "TitleTextBlockStyle"];

    /// <summary>Lo que falta entre el título y lo de debajo, dentro de un <see cref="FlowPanel"/> con las líneas a 4.</summary>
    public Thickness TitleMargin => IsLow ? default : new(0, 0, 0, 8);

    /// <summary>El de un título sin pestañas: con poca altura baja hasta donde queda el que comparte línea con ellas.</summary>
    public Thickness LoneTitleMargin => IsLow ? new(0, 10, 0, 0) : default;

    /// <summary>Lo que falta por encima de lo que va debajo de las pestañas, también con las líneas a 4.</summary>
    public Thickness BelowMargin => IsLow ? default : new(0, 8, 0, 0);

    /// <summary>Cuántas líneas ocupa la explicación de una página; cero son las que hagan falta. Entera está en su globo.</summary>
    public int HelpLines => IsLow ? 1 : 0;

    public Visibility HeaderVisibility => IsLow ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>El alto mínimo de una fila de dos líneas.</summary>
    public double RowHeight => IsLow ? 44 : 56;

    public Thickness RowPadding => IsLow ? new(0, 4, 0, 4) : new(0, 8, 0, 8);

    /// <summary>El de las listas largas, que van más juntas.</summary>
    public double ShortRowHeight => IsLow ? 44 : 52;

    /// <summary>Se ajusta a la altura de la ventana.</summary>
    public void Fit(double height)
    {
        bool isLow = height < LowHeight;
        if (isLow == IsLow) return;

        IsLow = isLow;
        OnPropertyChanged(string.Empty);
    }
}
