using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Shell;

namespace Timonel.Dialogs;

/// <summary>Los programas que el usuario ha protegido.</summary>
public sealed partial class ProtectedDialog : ContentDialog
{
    private readonly AppServices _services;

    internal ProtectedDialog(AppServices services)
    {
        _services = services;
        InitializeComponent();
        Fill();
    }

    private void Fill()
    {
        IReadOnlyList<string> programs = _services.Guard.ProtectedPrograms;
        List.ItemsSource = programs;
        Empty.Visibility = programs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        await _services.SetProtectedAsync((string)((Button)sender).Tag, false);
        Fill();
    }
}
