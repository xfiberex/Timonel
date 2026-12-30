using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Timonel.Core.Updating;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using Windows.System;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        PageVisits.Track(
            this,
            enter: () =>
            {
                AppUpdate.PropertyChanged += OnAppUpdateChanged;
                UpdateButtons();
            },
            leave: () => AppUpdate.PropertyChanged -= OnAppUpdateChanged);
    }

    public SettingsViewModel ViewModel { get; } = App.Services.Settings;

    public AppUpdateViewModel AppUpdate { get; } = App.Services.AppUpdate;

    public static Uri SupportUri { get; } = new(AppLinks.Support);

    public static Uri RepositoryUri { get; } = new(AppLinks.Repository);

    public static Uri ReleasesUri { get; } = new(AppLinks.Releases);

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Lo que un lector de pantalla dice de un ajuste además de su nombre. Si algo ha ido mal, eso va delante.</summary>
    public static string Explain(string help, string error) => error.Length > 0 ? $"{error} {help}" : help;

    private void OnAppUpdateChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        CheckButton.IsEnabled = !AppUpdate.IsChecking;
        UpdateButton.Visibility = AppUpdate.CanUpdate ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void OnAutoKillToggled(object sender, RoutedEventArgs e) =>
        await ViewModel.SetAutoKillAsync(((ToggleSwitch)sender).IsOn, ConfirmAutoKillAsync);

    /// <summary>Si mientras se comprobaba se ha cambiado de sección, no hay dónde preguntar y se queda apagado.</summary>
    private async Task<bool> ConfirmAutoKillAsync(string detail) =>
        IsLoaded && await DialogGate.AskAsync(
            XamlRoot, T("¿Encender el Auto-Kill?", "Turn on Auto-Kill?"), detail,
            T("Encender el Auto-Kill", "Turn on Auto-Kill"), isActionDefault: false);

    private async void OnCheckClick(object sender, RoutedEventArgs e) => await AppUpdate.CheckAsync();

    private void OnUpdateClick(object sender, RoutedEventArgs e) => App.Services.ShowAppUpdate?.Invoke();

    private void OnAddProgramClick(object sender, RoutedEventArgs e) => AddProgram();

    private void OnProgramKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter) return;

        AddProgram();
        e.Handled = true;
    }

    private void AddProgram()
    {
        if (ViewModel.AddProgram(ProgramBox.Text)) ProgramBox.Text = "";
    }

    private void OnRemoveProgramClick(object sender, RoutedEventArgs e) => ViewModel.RemoveProgram((string)((FrameworkElement)sender).Tag);
}
