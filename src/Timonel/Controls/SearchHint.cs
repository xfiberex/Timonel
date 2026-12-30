using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using static Timonel.Core.Text.Texts;

namespace Timonel.Controls;

/// <summary>
/// Lo que un cuadro de búsqueda dice que se puede escribir. Si no cabe entero dice «Buscar», y no media frase. Entero está siempre en su
/// globo, con el atajo de teclado si lo tiene.
/// </summary>
public sealed partial class SearchHint : DependencyObject
{
    /// <summary>Lo que gasta el cuadro en márgenes y en la lupa.</summary>
    private const double Around = 60;

    public static readonly DependencyProperty SaysProperty = DependencyProperty.RegisterAttached(
        "Says", typeof(string), typeof(SearchHint), new PropertyMetadata("", OnSaysChanged));

    public static readonly DependencyProperty KeysProperty = DependencyProperty.RegisterAttached(
        "Keys", typeof(string), typeof(SearchHint), new PropertyMetadata("", OnKeysChanged));

    public static string GetSays(DependencyObject element) => (string)element.GetValue(SaysProperty);

    public static void SetSays(DependencyObject element, string value) => element.SetValue(SaysProperty, value);

    public static string GetKeys(DependencyObject element) => (string)element.GetValue(KeysProperty);

    public static void SetKeys(DependencyObject element, string value) => element.SetValue(KeysProperty, value);

    private static void OnSaysChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not AutoSuggestBox box) return;

        box.SizeChanged -= OnSizeChanged;
        box.SizeChanged += OnSizeChanged;
        Describe(box);
        Fit(box);
    }

    private static void OnKeysChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is AutoSuggestBox box) Describe(box);
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => Fit((AutoSuggestBox)sender);

    private static void Describe(AutoSuggestBox box) =>
        ToolTipService.SetToolTip(box, GetKeys(box).Length > 0 ? $"{GetSays(box)} ({GetKeys(box)})" : GetSays(box));

    private static void Fit(AutoSuggestBox box)
    {
        string text = GetSays(box);
        var whole = new TextBlock { Text = text, FontSize = box.FontSize };
        whole.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));

        // Sin colocar todavía no se sabe el ancho: se vuelve a mirar cuando lo tenga.
        box.PlaceholderText = box.ActualWidth == 0 || whole.DesiredSize.Width + Around <= box.ActualWidth ? text : T("Buscar", "Search");
    }
}
