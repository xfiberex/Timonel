using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Timonel.Core.ViewModels;
using Timonel.Shell;

namespace Timonel.Pages;

public sealed partial class StartupPage : Page
{
    public StartupPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
    }

    public StartupViewModel ViewModel { get; } = App.Services.Startup;

    private StartupRow? Selected => List.SelectedItem as StartupRow;

    public static Visibility IsShown(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    private async void OnEnter()
    {
        await ViewModel.LoadAsync();
        UpdateButtons();
    }

    /// <summary>La página se reutiliza: que no vuelva con un programa elegido ni con el resultado de la otra vez.</summary>
    private void OnLeave()
    {
        List.SelectedItem = null;
        Result.IsOpen = false;
    }

    private void OnListSizeChanged(object sender, SizeChangedEventArgs e) => ViewModel.Columns.Fit(e.NewSize.Width);

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        bool canChange = !ViewModel.IsWorking && Selected is { Entry.IsLocked: false };
        EnableButton.IsEnabled = canChange && Selected is { IsEnabled: false };
        DisableButton.IsEnabled = canChange && Selected is { IsEnabled: true };
    }

    private async void OnEnableClick(object sender, RoutedEventArgs e) => await SetAsync(true);

    private async void OnDisableClick(object sender, RoutedEventArgs e) => await SetAsync(false);

    private async Task SetAsync(bool isEnabled)
    {
        if (Selected is not { } row) return;

        Task<(string Message, bool IsFine)> change = ViewModel.SetAsync(row, isEnabled);
        UpdateButtons();
        (string message, bool isFine) = await change;
        UpdateButtons();
        if (message.Length == 0) return;

        Result.IsOpen = false;
        Result.Title = row.Name;
        Result.Message = message;
        Result.Severity = isFine ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        Result.IsOpen = true;
    }
}
