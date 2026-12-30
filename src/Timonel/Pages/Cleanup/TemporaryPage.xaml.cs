using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Cleanup;

public sealed partial class TemporaryPage : Page, ITab
{
    private CleanupPage? _host;
    private bool _isApplying;

    public TemporaryPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
    }

    public CleanupViewModel ViewModel { get; } = App.Services.Cleanup;

    InfoBar ITab.Notice => Result;

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (CleanupPage)e.Parameter;

    private async void OnEnter()
    {
        ViewModel.PropertyChanged += OnChanged;
        ApplyChosen();
        if (!ViewModel.HasAnalyzed) await AnalyzeAsync();
    }

    private void OnLeave() => ViewModel.PropertyChanged -= OnChanged;

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Al terminar, las filas son nuevas. También si el análisis lo pidió una página anterior.
        if (e.PropertyName == nameof(ViewModel.Working) && ViewModel.Working.Length == 0) ApplyChosen();
        else UpdateButtons();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // También llega al rellenar la lista o al tirar la página, y eso no lo ha decidido nadie.
        if (_isApplying || !IsLoaded) return;

        ViewModel.Choose(e.AddedItems.OfType<CleanupRow>(), e.RemovedItems.OfType<CleanupRow>());
        UpdateButtons();
    }

    private async void OnAnalyzeClick(object sender, RoutedEventArgs e)
    {
        _host?.Tabs.Show(this, "", isFine: true);
        await AnalyzeAsync();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => ViewModel.Cancel();

    private async Task AnalyzeAsync()
    {
        await ViewModel.AnalyzeAsync();
        App.Services.Memory.ReleaseSoon();
    }

    private void ApplyChosen()
    {
        _isApplying = true;
        List.SelectedItems.Clear();
        foreach (CleanupRow row in ViewModel.Chosen) List.SelectedItems.Add(row);
        _isApplying = false;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        bool isFree = ViewModel.Working.Length == 0;
        IReadOnlyList<CleanupRow> rows = ViewModel.Chosen;
        AnalyzeButton.IsEnabled = isFree;
        CleanButton.IsEnabled = isFree && rows.Count > 0;
        CleanButton.Content = T("Limpiar", "Clean up") + (rows.Count > 0 ? $" {ViewModel.Total(rows)}" : "");
    }

    private static string Line(CleanupRow row) =>
        $"    {row.Name}, {row.SizeText}" + (row.Category.ShownFolder.Length > 0 ? $"\n        {row.Category.ShownFolder}" : "");

    private async void OnCleanClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<CleanupRow> rows = ViewModel.Chosen;
        string total = ViewModel.Total(rows);
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            T($"¿Borrar {total}?", $"Delete {total}?"),
            string.Join("\n", rows.Select(Line)) + "\n\n"
                + T("No va a la papelera: no se podrá recuperar.", "It doesn’t go to the Recycle Bin: you won’t be able to get it back."),
            T("Borrar", "Delete"),
            isActionDefault: false);
        if (!accepted) return;

        _host?.Tabs.Show(this, "", isFine: true);
        (string message, bool isFine) = await ViewModel.CleanAsync(rows);
        App.Services.Memory.ReleaseSoon();
        _host?.Tabs.Show(this, message, isFine);
        UpdateButtons();
    }
}
