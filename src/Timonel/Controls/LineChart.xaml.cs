using System.Globalization;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Timonel.Core.Monitoring;
using Timonel.Core.Text;
using Windows.Foundation;
using static Timonel.Core.Text.Texts;

namespace Timonel.Controls;

/// <summary>
/// Una línea con los dos últimos minutos, y si hace falta una segunda, discontinua. Un valor <c>null</c> corta la línea.
/// Al pasar el ratón dice el valor de ese momento.
/// </summary>
public sealed partial class LineChart : UserControl
{
    private const int SecondsPerSample = 2;

    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(object), typeof(LineChart), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty SecondaryValuesProperty = DependencyProperty.Register(
        nameof(SecondaryValues), typeof(object), typeof(LineChart), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(double), typeof(LineChart), new PropertyMetadata(100.0, OnChanged));

    private Point? _pointer;

    public LineChart()
    {
        InitializeComponent();
        Loaded += (_, _) => Draw();
    }

    /// <summary>De la muestra más antigua a la más reciente, pegadas a la derecha.</summary>
    public IReadOnlyList<double?>? Values
    {
        get => (IReadOnlyList<double?>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public IReadOnlyList<double?>? SecondaryValues
    {
        get => (IReadOnlyList<double?>?)GetValue(SecondaryValuesProperty);
        set => SetValue(SecondaryValuesProperty, value);
    }

    /// <summary>Valor en lo alto del eje, que siempre empieza en cero.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Si los valores son bytes por segundo y no porcentajes.</summary>
    public bool IsRate { get; set; }

    /// <summary>Nombre de la línea principal; solo hace falta con dos.</summary>
    public string PrimaryName { get; set; } = "";

    public string SecondaryName { get; set; } = "";

    protected override AutomationPeer OnCreateAutomationPeer() => new ChartPeer(this);

    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((LineChart)sender).Draw();

    private void OnPlotSizeChanged(object sender, SizeChangedEventArgs e) => Draw();

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        // Con el dedo, el globo quedaría debajo de él y sin forma de quitarlo.
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Touch) return;

        _pointer = e.GetCurrentPoint(Plot).Position;
        ShowTip();
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _pointer = null;
        ShowTip();
    }

    private void Draw()
    {
        if (!IsLoaded || Plot.ActualWidth <= 0 || Plot.ActualHeight <= 0) return;

        MaximumLabel.Text = Describe(Maximum);
        PrimaryLine.Data = Build(Values, closed: false);
        Area.Data = Build(Values, closed: true);
        SecondaryLine.Data = Build(SecondaryValues, closed: false);
        ShowTip();
    }

    private double XOf(int index, int count) => Plot.ActualWidth * (SystemMonitor.Capacity - count + index) / (SystemMonitor.Capacity - 1);

    private static Point At(double x, double y) => new((float)x, (float)y);

    private double YOf(double value) => Plot.ActualHeight * (1 - Math.Clamp(value / Maximum, 0, 1));

    private PathGeometry Build(IReadOnlyList<double?>? values, bool closed)
    {
        var geometry = new PathGeometry();
        PolyLineSegment? line = null;
        for (int i = 0; i < (values?.Count ?? 0); i++)
        {
            if (values![i] is not { } value)
            {
                Close(i - 1);
                line = null;
                continue;
            }

            var point = At(XOf(i, values.Count), YOf(value));
            if (line is null)
            {
                line = new PolyLineSegment();
                Point start = closed ? At(point.X, Plot.ActualHeight) : point;
                var figure = new PathFigure { StartPoint = start, IsFilled = closed, IsClosed = closed };
                figure.Segments.Add(line);
                geometry.Figures.Add(figure);
            }

            line.Points.Add(point);
        }

        Close((values?.Count ?? 0) - 1);
        return geometry;

        // El relleno baja hasta el eje donde acaba cada tramo.
        void Close(int last)
        {
            if (closed && line is not null) line.Points.Add(At(XOf(last, values!.Count), Plot.ActualHeight));
        }
    }

    private void ShowTip()
    {
        int count = Values?.Count ?? 0;
        int index = _pointer is { } p
            ? (int)Math.Round(p.X / Plot.ActualWidth * (SystemMonitor.Capacity - 1)) - (SystemMonitor.Capacity - count)
            : -1;
        bool visible = index >= 0 && index < count && Values![index] is not null;
        Cursor.Visibility = Tip.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible) return;

        int seconds = (count - 1 - index) * SecondsPerSample;
        string when = seconds == 0 ? T("Ahora", "Now") : T($"Hace {seconds} s", $"{seconds} s ago");
        TipText.Text = SecondaryValues is { } second && index < second.Count && second[index] is { } other
            ? $"{when}\n{PrimaryName}: {Describe(Values![index]!.Value)}\n{SecondaryName}: {Describe(other)}"
            : $"{when}: {Describe(Values![index]!.Value)}";

        double x = XOf(index, count);
        Cursor.Height = Plot.ActualHeight;
        Canvas.SetLeft(Cursor, x);

        // A la derecha del cursor, salvo que no quepa.
        Tip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = Tip.DesiredSize.Width;
        Canvas.SetLeft(Tip, x + 8 + width <= Plot.ActualWidth ? x + 8 : Math.Max(0, x - 8 - width));
        Canvas.SetTop(Tip, 4);
    }

    private string Describe(double value) => IsRate
        ? Format.Rate(value, CultureInfo.CurrentCulture)
        : Format.Percent(value, CultureInfo.CurrentCulture);

    /// <summary>Para el lector de pantalla es una imagen con nombre; los valores están escritos al lado.</summary>
    private sealed partial class ChartPeer(LineChart owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override IList<AutomationPeer> GetChildrenCore() => [];
    }
}
