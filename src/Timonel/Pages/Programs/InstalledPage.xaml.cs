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
        ExportButton.IsEnabled = !_worker.IsRunning && !ViewModel.IsLoading && ViewModel.ToExport().Programs.Count > 0;
        ActionButton.IsEnabled = !_worker.IsRunning && !ViewModel.IsLoading && count > 0;
        ActionButton.Content = count > 1 ? $"Desinstalar {count}" : "Desinstalar";
    }

    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        (IReadOnlyList<InstalledProgram> programs, int left) = ViewModel.ToExport();
        if (await ListFile.PickToSaveAsync() is not { } path) return;

        bool saved = await ListFile.WriteAsync(path, ProgramList.Write(programs, DateTimeOffset.Now));
        string others = left switch
        {
            0 => "",
            1 => " Queda fuera 1 que no está en ningún catálogo: ese tendrás que instalarlo a mano.",
            _ => $" Quedan fuera {left} que no están en ningún catálogo: esos tendrás que instalarlos a mano.",
        };
        _host?.ShowResult(
            saved ? $"Lista guardada en {path} con {(programs.Count == 1 ? "1 programa" : $"{programs.Count} programas")}.{others}"
                : $"No se pudo guardar en {path}.",
            saved);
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
