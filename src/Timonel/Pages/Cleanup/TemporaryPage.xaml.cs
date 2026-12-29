using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Cleanup;

public sealed partial class TemporaryPage : Page
{
    private CleanupPage? _host;

    public TemporaryPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public CleanupViewModel ViewModel { get; } = App.Services.Cleanup;

    private IReadOnlyList<CleanupRow> Selected => [.. List.SelectedItems.OfType<CleanupRow>().Where(r => !r.IsBlocked)];

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (CleanupPage)e.Parameter;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += OnChanged;
        UpdateButtons();
        if (ViewModel.HasAnalyzed) SelectSuggested();
        else await AnalyzeAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => ViewModel.PropertyChanged -= OnChanged;

    private void OnChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private async void OnAnalyzeClick(object sender, RoutedEventArgs e)
    {
        _host?.ShowResult("", isFine: true);
        await AnalyzeAsync();
    }

    private async Task AnalyzeAsync()
    {
        await ViewModel.AnalyzeAsync();
        App.Services.Memory.ReleaseSoon();
        SelectSuggested();
    }

    private void SelectSuggested()
    {
        List.SelectedItems.Clear();
        foreach (CleanupRow row in ViewModel.Rows.Where(r => r.Category.IsSuggested && !r.IsBlocked)) List.SelectedItems.Add(row);
    }

    private void UpdateButtons()
    {
        bool isFree = ViewModel.Working.Length == 0;
        IReadOnlyList<CleanupRow> rows = Selected;
        AnalyzeButton.IsEnabled = isFree;
        CleanButton.IsEnabled = isFree && rows.Count > 0;
        CleanButton.Content = T("Limpiar", "Clean up") + (rows.Count > 0 ? $" {ViewModel.Total(rows)}" : "");
    }

    private static string Line(CleanupRow row) =>
        $"    {row.Name}, {row.SizeText}" + (row.Category.ShownFolder.Length > 0 ? $"\n        {row.Category.ShownFolder}" : "");

    private async void OnCleanClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<CleanupRow> rows = Selected;
        string total = ViewModel.Total(rows);
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            T($"¿Borrar {total}?", $"Delete {total}?"),
            string.Join("\n", rows.Select(Line)) + "\n\n"
                + T("No va a la papelera: no se podrá recuperar.", "It doesn’t go to the Recycle Bin: you won’t be able to get it back."),
            T("Borrar", "Delete"),
            isActionDefault: false);
        if (!accepted) return;

        _host?.ShowResult("", isFine: true);
        (string message, bool isFine) = await ViewModel.CleanAsync(rows);
        App.Services.Memory.ReleaseSoon();
        _host?.ShowResult(message, isFine);
        UpdateButtons();
    }
}
