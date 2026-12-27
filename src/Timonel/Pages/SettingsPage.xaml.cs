using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Timonel.Core.ViewModels;
using Windows.System;

namespace Timonel.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsPage() => InitializeComponent();

    public SettingsViewModel ViewModel { get; } = App.Services.Settings;

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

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
