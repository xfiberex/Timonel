using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Timonel.Shell;
using Windows.Foundation;

namespace Timonel.Controls;

/// <summary>
/// Una fila que baja a la línea siguiente lo que no cabe, en lugar de cortarlo. Lo alineado a la derecha se pega a ese lado mientras
/// comparta línea. Sus botones no pierden el foco al desactivarse. El <c>WrapPanel</c> de WinUI todavía es experimental.
/// </summary>
public sealed partial class FlowPanel : Panel
{
    /// <summary>
    /// Lo que ya ha bajado no vuelve a subir hasta que sobre este sitio: un texto que cambia en cada lectura movería la lista de debajo
    /// arriba y abajo.
    /// </summary>
    private const double ReturnMargin = 40;

    /// <summary>El ancho desde el que un elemento ocupa lo que sobre en su línea, hasta su <c>MaxWidth</c>. Crece con el tamaño de texto.</summary>
    public static readonly DependencyProperty FillFromProperty = DependencyProperty.RegisterAttached(
        "FillFrom", typeof(double), typeof(FlowPanel), new PropertyMetadata(0d));

    /// <summary>Que un elemento no comparta línea con ninguno, aunque quepan.</summary>
    public static readonly DependencyProperty IsAloneProperty = DependencyProperty.RegisterAttached(
        "IsAlone", typeof(bool), typeof(FlowPanel), new PropertyMetadata(false, (sender, _) => (VisualTreeHelper.GetParent(sender) as FlowPanel)?.InvalidateMeasure()));

    private readonly HashSet<UIElement> _lowered = [];
    private List<Line> _lines = [];

    public FlowPanel() => Accessible.SetKeepsFocus(this, true);

    /// <summary>La separación entre los de una misma línea.</summary>
    public double Spacing
    {
        get;
        set
        {
            field = value;
            InvalidateMeasure();
        }
    } = 8;

    public double LineSpacing
    {
        get;
        set
        {
            field = value;
            InvalidateMeasure();
        }
    } = 8;

    public static double GetFillFrom(DependencyObject element) => (double)element.GetValue(FillFromProperty);

    public static void SetFillFrom(DependencyObject element, double value) => element.SetValue(FillFromProperty, value);

    public static bool GetIsAlone(DependencyObject element) => (bool)element.GetValue(IsAloneProperty);

    public static void SetIsAlone(DependencyObject element, bool value) => element.SetValue(IsAloneProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        double available = availableSize.Width;
        var lines = new List<Line>();
        bool isAlone = false;
        foreach (UIElement child in Children)
        {
            double fillFrom = GetFillFrom(child) * TextScale.Factor;
            child.Measure(new Size(available, double.PositiveInfinity));

            // Lo oculto y los textos vacíos no gastan ni la separación.
            if (child.DesiredSize.Width == 0) continue;

            double width = fillFrom > 0 ? Math.Min(fillFrom, available) : child.DesiredSize.Width;
            double margin = _lowered.Contains(child) ? ReturnMargin : 0;
            bool breaks = isAlone;
            isAlone = GetIsAlone(child);
            if (lines.Count == 0 || breaks || isAlone)
            {
                _lowered.Remove(child);
                lines.Add(new Line());
            }
            else if (lines[^1].Width + Spacing + width + margin > available)
            {
                _lowered.Add(child);
                lines.Add(new Line());
            }
            else
            {
                _lowered.Remove(child);
            }

            Line line = lines[^1];
            line.Width += (line.Items.Count > 0 ? Spacing : 0) + width;
            line.Items.Add(new Item(child, width, fillFrom > 0));
        }

        foreach (Line line in lines)
        {
            Fill(line, available);
            line.Height = line.Items.Max(i => i.Element.DesiredSize.Height);
        }

        _lines = lines;
        return new Size(lines.Count == 0 ? 0 : lines.Max(l => l.Width), lines.Sum(l => l.Height) + (Math.Max(0, lines.Count - 1) * LineSpacing));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (UIElement child in Children.Where(c => c.DesiredSize.Width == 0)) child.Arrange(new Rect(0, 0, 0, 0));

        double y = 0;
        foreach (Line line in _lines)
        {
            double x = 0, spare = Math.Max(0, finalSize.Width - line.Width);
            foreach (Item item in line.Items)
            {
                if (x > 0 && spare > 0 && item.Element is FrameworkElement { HorizontalAlignment: HorizontalAlignment.Right })
                {
                    x += spare;
                    spare = 0;
                }

                item.Element.Arrange(new Rect(x, y, item.Width, line.Height));
                x += item.Width + Spacing;
            }

            y += line.Height + LineSpacing;
        }

        return finalSize;
    }

    /// <summary>Reparte lo que sobra. El elemento se vuelve a medir: con otro ancho, su texto puede ocupar más o menos líneas.</summary>
    private static void Fill(Line line, double available)
    {
        if (double.IsInfinity(available)) return;

        foreach (Item item in line.Items.Where(i => i.Fills))
        {
            double most = item.Element is FrameworkElement element ? element.MaxWidth : double.PositiveInfinity;
            double width = Math.Max(item.Width, Math.Min(most, item.Width + available - line.Width));
            line.Width += width - item.Width;
            item.Width = width;
            item.Element.Measure(new Size(width, double.PositiveInfinity));
        }
    }

    private sealed class Line
    {
        public List<Item> Items { get; } = [];

        public double Width { get; set; }

        public double Height { get; set; }
    }

    private sealed class Item(UIElement element, double width, bool fills)
    {
        public UIElement Element { get; } = element;

        public double Width { get; set; } = width;

        public bool Fills { get; } = fills;
    }
}
