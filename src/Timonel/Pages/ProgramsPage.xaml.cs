using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;

namespace Timonel.Pages;

public sealed partial class ProgramsPage : Page
{
    private bool _dialogOpen;

    public ProgramsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += (_, _) => ViewModel.PropertyChanged -= OnViewModelChanged;
    }

    public ProgramsViewModel ViewModel { get; } = App.Services.Programs;

    private IReadOnlyList<ProgramRow> Selected => [.. List.SelectedItems.OfType<ProgramRow>().Where(r => r.CanUpdate)];

    // Funciones de la plantilla de las filas.
    public static Visibility HasText(string text) => ToVisibility(text.Length > 0);

    public static Visibility HasFailed(ProgramStatus status) => ToVisibility(status == ProgramStatus.Failed);

    public static Visibility IsWorking(ProgramStatus status) => ToVisibility(status == ProgramStatus.Working);

    public static Visibility IsInProgress(ProgramStatus status) =>
        ToVisibility(status is ProgramStatus.Waiting or ProgramStatus.Working or ProgramStatus.Done);

    private static Visibility ToVisibility(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.PropertyChanged += OnViewModelChanged;
        UpdateButtons();

        // La primera vez se consulta sola: es a lo que se viene.
        if (!ViewModel.HasChecked && !ViewModel.IsBusy) await ViewModel.CheckAsync();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e) => UpdateButtons();

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void UpdateButtons()
    {
        int count = Selected.Count;
        bool free = !ViewModel.IsBusy;

        // Se turnan en el mismo sitio: juntos no caben en una ventana estrecha.
        CheckButton.Visibility = ToVisibility(free);
        UpdateButton.IsEnabled = free && count > 0;
        UpdateButton.Content = count > 1 ? $"Actualizar {count}" : "Actualizar";
        UpdateAllButton.IsEnabled = free && ViewModel.ForAll().Count > 0;
        CancelButton.Visibility = ToVisibility(!free);
        CancelButton.IsEnabled = !ViewModel.IsCancelling;
    }

    // ── Acciones ───────────────────────────────────────────────────────────
    private async void OnCheckClick(object sender, RoutedEventArgs e)
    {
        Result.IsOpen = false;
        await ViewModel.CheckAsync();
    }

    private async void OnUpdateClick(object sender, RoutedEventArgs e) => await UpdateAsync(Selected);

    private async void OnUpdateAllClick(object sender, RoutedEventArgs e)
    {
        IReadOnlyList<ProgramRow> rows = ViewModel.ForAll();
        int left = ViewModel.Rows.Count(r => r.CanUpdate) - rows.Count;
        string others = left switch
        {
            0 => "",
            1 => "\n\nQueda fuera 1 cuya versión instalada no se conoce, o que winget pide elegir a mano.",
            _ => $"\n\nQuedan fuera {left} cuya versión instalada no se conoce, o que winget pide elegir a mano.",
        };
        var dialog = new ContentDialog
        {
            Title = rows.Count == 1 ? "¿Actualizar 1 programa?" : $"¿Actualizar {rows.Count} programas?",
            Content = new TextBlock
            {
                Text = $"Se instalan de uno en uno y se aceptan sus licencias. Windows puede pedirte permiso con cada uno, y alguno puede cerrar el programa que actualiza.{others}",
                TextWrapping = TextWrapping.Wrap,
            },
            PrimaryButtonText = rows.Count == 1 ? "Actualizar 1" : $"Actualizar {rows.Count}",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };
        if (await ShowAsync(dialog) == ContentDialogResult.Primary) await UpdateAsync(rows);
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => ViewModel.Cancel();

    private async Task UpdateAsync(IReadOnlyList<ProgramRow> rows)
    {
        Result.IsOpen = false;
        List.SelectedItems.Clear();
        string summary = await ViewModel.UpdateAsync(rows);
        if (summary.Length == 0) return;

        Result.Message = summary;
        Result.Severity = rows.All(r => r.Status == ProgramStatus.Done) ? InfoBarSeverity.Success : InfoBarSeverity.Warning;
        Result.IsOpen = true;
        UpdateButtons();
    }

    // ── Menú contextual ────────────────────────────────────────────────────
    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        DependencyObject? element = args.OriginalSource as DependencyObject;
        while (element is not null and not ListViewItem) element = VisualTreeHelper.GetParent(element);
        if (element is not ListViewItem container || List.ItemFromContainer(container) is not ProgramRow row) return;

        var menu = new MenuFlyout();
        bool free = !ViewModel.IsBusy;
        Add("Actualizar", async () => await UpdateAsync([row]), free && row.CanUpdate);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add($"Omitir la versión {row.Update.Available}", () => ViewModel.Hide(row, onlyThisVersion: true), free);
        Add("No volver a mostrar este programa", () => ViewModel.Hide(row, onlyThisVersion: false), free);
        menu.Items.Add(new MenuFlyoutSeparator());
        Add("Ver en el catálogo de winget", () => OpenCatalogue(row.Update.Id), row.Update.Source == "winget");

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

    /// <summary>Abre la búsqueda del paquete en el repositorio del catálogo, donde está su ficha.</summary>
    private static void OpenCatalogue(string id) => Process.Start(new ProcessStartInfo(
        $"https://github.com/microsoft/winget-pkgs/tree/master/manifests/{char.ToLowerInvariant(id[0])}/{Uri.EscapeDataString(id).Replace(".", "/")}")
    { UseShellExecute = true })?.Dispose();

    private async void OnHistoryClick(object sender, RoutedEventArgs e) =>
        await ShowAsync(new HistoryDialog("Historial de actualizaciones", "Todavía no has actualizado nada desde Timonel.",
            () => [.. App.Services.Updates.Records.Select(HistoryLine.From)], App.Services.Updates.Clear));

    private async void OnHiddenClick(object sender, RoutedEventArgs e) => await ShowAsync(new HiddenUpdatesDialog(ViewModel));

    private async Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
        // WinUI lanza si se abre un segundo diálogo.
        if (_dialogOpen) return ContentDialogResult.None;

        _dialogOpen = true;
        try
        {
            dialog.XamlRoot = XamlRoot;
            return await dialog.ShowAsync();
        }
        finally
        {
            _dialogOpen = false;
            UpdateButtons();
        }
    }
}
