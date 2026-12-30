using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Programs;

public sealed partial class CataloguePage : Page, ITab
{
    private ProgramsPage? _host;

    public CataloguePage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
    }

    public CatalogueViewModel ViewModel { get; } = App.Services.Catalogue;

    public ProgramWorker Worker { get; } = App.Services.ProgramWorker;

    InfoBar ITab.Notice => Result;

    private List<CatalogueRow> Selected => [.. List.SelectedItems.OfType<CatalogueRow>().Where(r => r.IsAvailable)];

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (ProgramsPage)e.Parameter;

    private void OnEnter()
    {
        ViewModel.PropertyChanged += OnChanged;
        Worker.PropertyChanged += OnChanged;
        UpdateButtons();
        SearchBox.Focus(FocusState.Programmatic);
    }

    private void OnLeave()
    {
        ViewModel.PropertyChanged -= OnChanged;
        Worker.PropertyChanged -= OnChanged;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        int count = Selected.Count;
        SearchBox.IsEnabled = !Worker.IsRunning;
        ImportButton.IsEnabled = !Worker.IsRunning && !ViewModel.IsSearching;
        ActionButton.IsEnabled = !Worker.IsRunning && count > 0;
        ActionButton.Content = T("Instalar", "Install") + (count > 1 ? $" {count}" : "");
    }

    private async void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        await ViewModel.SearchAsync(args.QueryText);
        UpdateButtons();
    }

    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        if (await ListFile.PickToOpenAsync() is not { } path) return;

        _host?.Tabs.Show(this, "", isFine: true);
        IReadOnlyList<CatalogueRow> missing = await ViewModel.ImportAsync(Path.GetFileName(path), () => ListFile.ReadAsync(path));

        // Vienen marcados: es lo que se quiere al importar, y todavía falta pulsar Instalar y confirmarlo.
        foreach (CatalogueRow row in missing) List.SelectedItems.Add(row);
        UpdateButtons();
    }

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<CatalogueRow> rows = Selected;
        string what = rows.Count == 1 ? rows[0].Name : T($"{rows.Count} programas", $"{rows.Count} programs");
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            T($"¿Instalar {what}?", $"Install {what}?"),
            // El identificador, delante: es lo que se instala, y el nombre lo pudo escribir cualquiera.
            string.Join("\n", rows.Select(r => $"    {r.Program.Id}: {r.Name}, {T("de", "from")} {r.SourceText}"))
                + $"\n\n{T("Al instalar, se aceptan sus licencias.", "Installing accepts their licenses.")} {ViewModel.DescribePermission(rows)}.",
            rows.Count == 1 ? T("Instalar 1 programa", "Install 1 program") : T($"Instalar {what}", $"Install {what}"));
        if (!accepted) return;

        List.SelectedItems.Clear();
        _host?.Tabs.Show(this, "", isFine: true);
        string summary = await ViewModel.InstallAsync(rows);
        _host?.Tabs.Show(this, summary, rows.All(r => r.Status == ProgramStatus.Done));
        UpdateButtons();
    }
}
