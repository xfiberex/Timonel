using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.ViewModels;
using Timonel.Shell;

namespace Timonel.Pages.Programs;

public sealed partial class CataloguePage : Page
{
    private readonly ProgramWorker _worker = App.Services.ProgramWorker;
    private ProgramsPage? _host;

    public CataloguePage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public CatalogueViewModel ViewModel { get; } = App.Services.Catalogue;

    private IReadOnlyList<CatalogueRow> Selected => [.. List.SelectedItems.OfType<CatalogueRow>().Where(r => r.IsAvailable)];

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (ProgramsPage)e.Parameter;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += OnChanged;
        _worker.PropertyChanged += OnChanged;
        UpdateButtons();
        SearchBox.Focus(FocusState.Programmatic);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged -= OnChanged;
        _worker.PropertyChanged -= OnChanged;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        int count = Selected.Count;
        SearchBox.IsEnabled = !_worker.IsRunning;
        ImportButton.IsEnabled = !_worker.IsRunning && !ViewModel.IsSearching;
        ActionButton.IsEnabled = !_worker.IsRunning && count > 0;
        ActionButton.Content = count > 1 ? $"Instalar {count}" : "Instalar";
    }

    private async void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        await ViewModel.SearchAsync(args.QueryText);
        UpdateButtons();
    }

    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        if (await ListFile.PickToOpenAsync() is not { } path) return;

        _host?.ShowResult("", isFine: true);
        IReadOnlyList<CatalogueRow> missing = await ViewModel.ImportAsync(Path.GetFileName(path), () => ListFile.ReadAsync(path));

        // Vienen marcados: es lo que se quiere al importar, y todavía falta pulsar Instalar y confirmarlo.
        foreach (CatalogueRow row in missing) List.SelectedItems.Add(row);
        UpdateButtons();
    }

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<CatalogueRow> rows = Selected;
        string what = rows.Count == 1 ? rows[0].Name : $"{rows.Count} programas";
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            $"¿Instalar {what}?",
            string.Join("\n", rows.Select(r => $"    {r.Name}, de {r.SourceText} ({r.Program.Id})"))
                + $"\n\nAl instalar se aceptan sus licencias. {ViewModel.DescribePermission(rows)}.",
            rows.Count == 1 ? "Instalar 1 programa" : $"Instalar {what}");
        if (!accepted) return;

        List.SelectedItems.Clear();
        _host?.ShowResult("", isFine: true);
        string summary = await ViewModel.InstallAsync(rows);
        _host?.ShowResult(summary, rows.All(r => r.Status == ProgramStatus.Done));
        UpdateButtons();
    }
}
