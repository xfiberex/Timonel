using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.Programs;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Programs;

public sealed partial class InstalledPage : Page, ITab
{
    private ProgramsPage? _host;

    public InstalledPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
    }

    public InstalledViewModel ViewModel { get; } = App.Services.Installed;

    public ProgramWorker Worker { get; } = App.Services.ProgramWorker;

    InfoBar ITab.Notice => Result;

    private List<InstalledRow> Selected => [.. List.SelectedItems.OfType<InstalledRow>().Where(r => r.IsAvailable)];

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (ProgramsPage)e.Parameter;

    private async void OnEnter()
    {
        ViewModel.PropertyChanged += OnChanged;
        Worker.PropertyChanged += OnChanged;
        UpdateButtons();
        await ViewModel.EnsureLoadedAsync();

        // Si la desinstalación acabó mientras se miraba otra cosa.
        if (!Worker.IsRunning) await OfferLeftoversAsync();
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
        ReloadButton.IsEnabled = !Worker.IsRunning && !ViewModel.IsLoading;
        ExportButton.IsEnabled = !Worker.IsRunning && !ViewModel.IsLoading && ViewModel.ToExport().Programs.Count > 0;
        ActionButton.IsEnabled = !Worker.IsRunning && !ViewModel.IsLoading && count > 0;
        ActionButton.Content = T("Desinstalar", "Uninstall") + (count > 1 ? $" {count}" : "");
    }

    private async void OnReloadClick(object sender, RoutedEventArgs e) => await ViewModel.ReloadAsync();

    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        (IReadOnlyList<InstalledProgram> programs, int left) = ViewModel.ToExport();
        if (await ListFile.PickToSaveAsync() is not { } path) return;

        bool saved = await ListFile.WriteAsync(path, ProgramList.Write(programs, DateTimeOffset.Now));
        string others = left switch
        {
            0 => "",
            1 => T(
                " Queda fuera 1 que no está en ningún catálogo: ese tendrás que instalarlo a mano.",
                " 1 is left out because it isn’t in any catalog: you’ll have to install that one yourself."),
            _ => T(
                $" Quedan fuera {left} que no están en ningún catálogo: esos tendrás que instalarlos a mano.",
                $" {left} are left out because they aren’t in any catalog: you’ll have to install those yourself."),
        };
        string count = programs.Count == 1 ? T("1 programa", "1 program") : T($"{programs.Count} programas", $"{programs.Count} programs");
        _host?.Tabs.Show(
            this,
            saved ? T($"Lista guardada en {path} con {count}.", $"List saved to {path} with {count}.") + others
                : T($"No se pudo guardar en {path}.", $"Couldn’t save to {path}."),
            saved);
    }

    private async void OnActionClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<InstalledRow> rows = Selected;
        string what = rows.Count == 1 ? rows[0].Name : T($"{rows.Count} programas", $"{rows.Count} programs");
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            T($"¿Desinstalar {what}?", $"Uninstall {what}?"),
            string.Join("\n", rows.Select(r => $"    {r.Name} {r.VersionText}"))
                + "\n\n" + T(
                    "Windows puede pedirte permiso. Una vez empezado, un desinstalador no se puede cancelar.",
                    "Windows may ask for your permission. Once an uninstaller has started, it can’t be canceled."),
            rows.Count == 1 ? T("Desinstalar 1 programa", "Uninstall 1 program") : T($"Desinstalar {what}", $"Uninstall {what}"),
            isActionDefault: false);
        if (!accepted) return;

        List.SelectedItems.Clear();
        _host?.Tabs.Show(this, "", isFine: true);
        string summary = await ViewModel.UninstallAsync(rows);
        _host?.Tabs.Show(this, summary, rows.All(r => r.Status == ProgramStatus.Done));
        UpdateButtons();
        await OfferLeftoversAsync();
    }

    /// <summary>Enseña los restos de lo desinstalado. Si no se está en la página, o hay otra pregunta abierta, esperan a la próxima visita.</summary>
    private async Task OfferLeftoversAsync()
    {
        if (!IsLoaded || DialogGate.IsOpen) return;

        IReadOnlyList<Leftover> leftovers = await ViewModel.TakeLeftoversAsync();
        if (leftovers.Count > 0) await DialogGate.ShowAsync(new LeftoversDialog(leftovers), XamlRoot);
    }
}
