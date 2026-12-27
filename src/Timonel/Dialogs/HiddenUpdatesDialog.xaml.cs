using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;

namespace Timonel.Dialogs;

/// <summary>Una actualización oculta, escrita para leerse.</summary>
public sealed record HiddenUpdateLine(string Id, string Detail)
{
    public override string ToString() => $"{Id}, {Detail}";
}

/// <summary>Lo que el usuario no quiere ver en Programas.</summary>
public sealed partial class HiddenUpdatesDialog : ContentDialog
{
    private readonly ProgramsViewModel _viewModel;

    public HiddenUpdatesDialog(ProgramsViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        Fill();
    }

    private void Fill()
    {
        List.ItemsSource = _viewModel.Hidden
            .Select(h => new HiddenUpdateLine(h.Id, h.Version is null ? "Siempre oculto" : $"Solo la versión {h.Version}")).ToList();
        Empty.Visibility = _viewModel.Hidden.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnShowClick(object sender, RoutedEventArgs e)
    {
        _viewModel.Unhide((string)((FrameworkElement)sender).Tag);
        Fill();
    }
}
