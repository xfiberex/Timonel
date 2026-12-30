using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages.Programs;

public sealed partial class UpdatesPage : Page, ITab
{
    private ProgramsPage? _host;

    public UpdatesPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
    }

    public UpdatesViewModel ViewModel { get; } = App.Services.Updates;

    public ProgramWorker Worker { get; } = App.Services.ProgramWorker;

    InfoBar ITab.Notice => Result;

    private List<UpdateRow> Selected => [.. List.SelectedItems.OfType<UpdateRow>().Where(r => r.IsAvailable)];

    private bool IsFree => !ViewModel.IsChecking && !Worker.IsRunning;

    public static bool IsText(string text) => text.Length > 0;

    public static Visibility HasText(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    protected override void OnNavigatedTo(NavigationEventArgs e) => _host = (ProgramsPage)e.Parameter;

    private async void OnEnter()
    {
        ViewModel.PropertyChanged += OnChanged;
        Worker.PropertyChanged += OnChanged;
        UpdateButtons();

        // La primera vez se consulta sola: es a lo que se viene.
        if (!ViewModel.HasChecked && IsFree) await ViewModel.CheckAsync();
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
        CheckButton.IsEnabled = IsFree;
        UpdateButton.IsEnabled = IsFree && count > 0;
        UpdateButton.Content = T("Actualizar", "Update") + (count > 1 ? $" {count}" : "");
        UpdateAllButton.IsEnabled = IsFree && ViewModel.ForAll().Count > 0;
    }

    // ── Acciones ───────────────────────────────────────────────────────────
    private async void OnCheckClick(object sender, RoutedEventArgs e) => await ViewModel.CheckAsync();

    private async void OnUpdateClick(object sender, RoutedEventArgs e) => await UpdateAsync(Selected);

    private async void OnUpdateAllClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<UpdateRow> rows = ViewModel.ForAll();
        int left = ViewModel.Rows.Count(r => r.IsAvailable) - rows.Count;
        string others = left switch
        {
            0 => "",
            1 => "\n\n" + T(
                "Queda fuera 1: no se conoce su versión, winget pide elegirlo a mano o no puede actualizarlo.",
                "1 is left out: its version is unknown, winget wants it chosen by hand, or winget can’t update it."),
            _ => "\n\n" + T(
                $"Quedan fuera {left}: no se conoce su versión, winget pide elegirlos a mano o no puede actualizarlos.",
                $"{left} are left out: their version is unknown, winget wants them chosen by hand, or winget can’t update them."),
        };
        bool accepted = await DialogGate.AskAsync(
            XamlRoot,
            rows.Count == 1
                ? T("¿Actualizar 1 programa?", "Update 1 program?")
                : T($"¿Actualizar {rows.Count} programas?", $"Update {rows.Count} programs?"),
            T("Se instalan de uno en uno y se aceptan sus licencias.", "They are installed one at a time, and their licenses are accepted.")
                + $" {ViewModel.DescribePermission(rows)}. "
                + T("Alguno puede cerrar el programa que actualiza.", "Some may close the program they update.")
                + others,
            T($"Actualizar {rows.Count}", $"Update {rows.Count}"));
        if (accepted) await UpdateAsync(rows);
    }

    private async Task UpdateAsync(IReadOnlyList<UpdateRow> rows)
    {
        List.SelectedItems.Clear();
        _host?.Tabs.Show(this, "", isFine: true);
        string summary = await ViewModel.UpdateAsync(rows);
        _host?.Tabs.Show(this, summary, rows.All(r => r.Status == ProgramStatus.Done));
        UpdateButtons();
    }

    // ── Menú contextual ────────────────────────────────────────────────────
    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        DependencyObject? element = args.OriginalSource as DependencyObject;
        while (element is not null and not ListViewItem) element = VisualTreeHelper.GetParent(element);
        if (element is not ListViewItem container || List.ItemFromContainer(container) is not UpdateRow row) return;

        var menu = new MenuFlyout();
        Add(T("Actualizar", "Update"), async () => await UpdateAsync(new[] { row }), IsFree && row.IsAvailable);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(T($"Omitir la versión {row.Update.Available}", $"Skip version {row.Update.Available}"), () => ViewModel.Hide(row, onlyThisVersion: true), IsFree);
        Add(T("No volver a mostrar este programa", "Don’t show this program again"), () => ViewModel.Hide(row, onlyThisVersion: false), IsFree);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add(T("Ver en el catálogo de winget", "View in the winget catalog"), () => OpenCatalogue(row.Update.Id), row.Update.Source == "winget");

        if (args.TryGetPosition(container, out Windows.Foundation.Point position)) menu.ShowAt(container, position);
        else menu.ShowAt(container);
        args.Handled = true;

        void Add(string text, Action action, bool isEnabled)
        {
            var item = new MenuFlyoutItem { Text = text, IsEnabled = isEnabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    /// <summary>Abre la ficha del paquete en el repositorio del catálogo.</summary>
    internal static void OpenCatalogue(string id) => Process.Start(new ProcessStartInfo(
        $"https://github.com/microsoft/winget-pkgs/tree/master/manifests/{char.ToLowerInvariant(id[0])}/{Uri.EscapeDataString(id).Replace(".", "/")}")
    { UseShellExecute = true })?.Dispose();

    private async void OnHistoryClick(object sender, RoutedEventArgs e) => await DialogGate.ShowAsync(
        new HistoryDialog(T("Historial de actualizaciones", "Update history"), T("Todavía no has actualizado nada desde Timonel.", "You haven’t updated anything from Timonel yet."),
            () => [.. App.Services.UpdateHistory.Records.Select(HistoryLine.From)], App.Services.UpdateHistory.Clear),
        XamlRoot);

    private async void OnHiddenClick(object sender, RoutedEventArgs e)
    {
        await DialogGate.ShowAsync(new HiddenUpdatesDialog(ViewModel), XamlRoot);
        UpdateButtons();
    }
}
