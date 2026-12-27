using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;

namespace Timonel.Pages;

public sealed partial class PerformancePage : Page
{
    private const double TwoColumnsWidth = 720;
    private const double CardHeight = 236;

    private readonly Border[] _cards;

    public PerformancePage()
    {
        InitializeComponent();
        _cards = [Card1, Card2, Card3, Card4];
        foreach (Border card in _cards) card.Height = CardHeight;
        Arrange(columns: 2);
    }

    public PerformanceViewModel ViewModel { get; } = App.Services.Performance;

    private void OnCardsSizeChanged(object sender, SizeChangedEventArgs e) => Arrange(e.NewSize.Width >= TwoColumnsWidth ? 2 : 1);

    private void Arrange(int columns)
    {
        SecondColumn.Width = columns == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Cards.ColumnSpacing = columns == 2 ? 16 : 0;
        for (int i = 0; i < _cards.Length; i++)
        {
            Grid.SetRow(_cards[i], 1 + (i / columns));
            Grid.SetColumn(_cards[i], i % columns);
        }
    }
}
