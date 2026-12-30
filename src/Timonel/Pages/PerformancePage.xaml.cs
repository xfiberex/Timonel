using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;
using Timonel.Shell;

namespace Timonel.Pages;

public sealed partial class PerformancePage : Page
{
    private const double TwoColumnsWidth = 720;
    private const double CardHeight = 236;

    private readonly Border[] _cards;

    public PerformancePage()
    {
        InitializeComponent();
        _cards = [Card1, Card2, Card5, Card3, Card4];
        foreach (Border card in _cards) card.MinHeight = CardHeight;
        Arrange(columns: 2);
        PageVisits.Track(
            this,
            enter: () =>
            {
                ViewModel.PropertyChanged += OnChanged;

                // La GPU puede haber aparecido con la página fuera.
                if (Cards.ActualWidth > 0) Arrange(Cards.ActualWidth >= TwoColumnsWidth ? 2 : 1);
            },
            leave: () => ViewModel.PropertyChanged -= OnChanged);
    }

    public PerformanceViewModel ViewModel { get; } = App.Services.Performance;

    private void OnCardsSizeChanged(object sender, SizeChangedEventArgs e) => Arrange(e.NewSize.Width >= TwoColumnsWidth ? 2 : 1);

    /// <summary>La de la GPU puede aparecer o irse, y las demás tienen que ocupar su sitio.</summary>
    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.HasGpu)) Arrange(Cards.ActualWidth >= TwoColumnsWidth ? 2 : 1);
    }

    private void Arrange(int columns)
    {
        SecondColumn.Width = columns == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Cards.ColumnSpacing = columns == 2 ? 12 : 0;
        Border[] shown = [.. _cards.Where(c => c != Card5 || ViewModel.HasGpu)];
        for (int i = 0; i < shown.Length; i++)
        {
            Grid.SetRow(shown[i], 1 + (i / columns));
            Grid.SetColumn(shown[i], i % columns);

            // Una impar al final ocupa las dos columnas, para no dejar un hueco.
            Grid.SetColumnSpan(shown[i], columns == 2 && i == shown.Length - 1 && i % 2 == 0 ? 2 : 1);
        }
    }
}
