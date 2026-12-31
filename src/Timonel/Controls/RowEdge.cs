using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Timonel.Controls;

/// <summary>
/// Hace que la cabecera de una lista acabe donde sus filas. WinUI las redondea y deja a su derecha un hueco de hasta 4, que cambia con el ancho
/// de la ventana y con la escala de la pantalla: ningún margen escrito a mano acierta siempre, así que se mide una fila.
/// </summary>
public sealed partial class RowEdge : DependencyObject
{
    /// <summary>El margen derecho de las filas, al que se añade ese hueco. La lista tiene que estar en el mismo panel que la cabecera.</summary>
    public static readonly DependencyProperty MarginProperty = DependencyProperty.RegisterAttached(
        "Margin", typeof(double), typeof(RowEdge), new PropertyMetadata(double.NaN, OnMarginChanged));

    public static double GetMargin(DependencyObject element) => (double)element.GetValue(MarginProperty);

    public static void SetMargin(DependencyObject element, double value) => element.SetValue(MarginProperty, value);

    private static void OnMarginChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not Grid header) return;

        header.Loaded -= OnLoaded;
        header.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var header = (Grid)sender;
        if (header.Parent is not Panel parent || parent.Children.OfType<ListView>().FirstOrDefault() is not { } list) return;

        // Una vez basta: las páginas se reutilizan, y son siempre las mismas dos.
        header.Loaded -= OnLoaded;
        list.SizeChanged += (_, _) => Follow(header, list);
        list.ContainerContentChanging += (_, args) =>
        {
            // La primera fila que llega todavía no está colocada.
            if (args.ItemIndex == 0) list.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => Follow(header, list));
        };
        Follow(header, list);
    }

    private static void Follow(Grid header, ListView list)
    {
        if (list.ItemsPanelRoot is not ItemsStackPanel { FirstVisibleIndex: >= 0 and int first }
            || list.ContainerFromIndex(first) is not FrameworkElement { ActualWidth: > 0 and double width }) return;

        double right = GetMargin(header) + Math.Max(0, list.ActualWidth - width);
        if (Math.Abs(header.Padding.Right - right) > 0.01) header.Padding = header.Padding with { Right = right };
    }
}
