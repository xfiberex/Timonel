using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.Programs;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;

namespace Timonel.Pages.Programs;

public sealed partial class InstalledPage : Page
{
    private readonly ProgramWorker _worker = App.Services.ProgramWorker;
    private ProgramsPage? _host;

    public InstalledPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public InstalledViewModel ViewModel { get; } = App.Services.Installed;

    private IReadOnlyList<InstalledRow> Selected => [.. List.SelectedItems.OfType<InstalledRow>().Where(r => r.IsAvailable)];

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (ProgramsPage)e.Parameter;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += OnChanged;
        _worker.PropertyChanged += OnChanged;
        UpdateButtons();
        await ViewModel.EnsureLoadedAsync();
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
        ActionButton.IsEnabled = !_worker.IsRunning && !ViewModel.IsLoading && count > 0;
        ActionButton.Content = count > 1 ? $"Desinstalar {count}" : "Desinstalar";
    }

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<InstalledRow> rows = Selected;
        string what = rows.Count == 1 ? rows[0].Name : $"{rows.Count} programas";
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            $"¿Desinstalar {what}?",
            string.Join("\n", rows.Select(r => $"    {r.Name} {r.VersionText}"))
                + "\n\nWindows puede pedirte permiso. Una vez empezado, un desinstalador no se puede cancelar.",
            rows.Count == 1 ? "Desinstalar 1 programa" : $"Desinstalar {what}",
            isActionDefault: false);
        if (!accepted) return;

        List.SelectedItems.Clear();
        _host?.ShowResult("", isFine: true);
        (string summary, IReadOnlyList<Leftover> leftovers) = await ViewModel.UninstallAsync(rows);
        _host?.ShowResult(summary, rows.All(r => r.Status == ProgramStatus.Done));
        UpdateButtons();
        if (leftovers.Count > 0 && IsLoaded) await DialogGate.ShowAsync(new LeftoversDialog(leftovers), XamlRoot);
    }
}
