using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Timonel.Core.Processes;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace Timonel.Pages;

public sealed partial class ProcessesPage : Page
{
    private readonly Heartbeat _heartbeat = App.Services.Heartbeat;
    private ProcessRow? _selected;
    private bool _rowsChanging;
    private bool _pointerInList;
    private bool _menuOpen;
    private bool _dialogOpen;

    public ProcessesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ShowSort();
    }

    public ProcessesViewModel ViewModel { get; } = App.Services.Processes;

    // Funciones de la plantilla de las filas.
    public static Thickness Indent(bool isChild) => new(isChild ? 28 : 0, 0, 0, 0);

    public static string ExpandGlyph(bool isExpanded) => isExpanded ? "\uE70D" : "\uE76C";

    public static string ExpandName(bool isExpanded) => isExpanded ? "Plegar" : "Desplegar";

    public static string? PortTip(string ports) => ports.Length > 0 ? ports : null;

    public static Visibility IsLocked(Protection protection) =>
        protection == Protection.None ? Visibility.Collapsed : Visibility.Visible;

    public static string? ProtectionTip(Protection protection) => protection switch
    {
        Protection.Critical => "Windows depende de él: no se puede cerrar",
        Protection.ByUser => "Protegido: quítale la protección para cerrarlo",
        _ => null,
    };

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _heartbeat.Beat += OnBeat;
        _heartbeat.Paused += ViewModel.Pause;
        ViewModel.RowsChanging += OnRowsChanging;
        ViewModel.RowsChanged += OnRowsChanged;

        // Dos lecturas seguidas, para no enseñar dos segundos de ceros.
        await ViewModel.RefreshAsync();
        await Task.Delay(500);
        if (IsLoaded) await ViewModel.RefreshAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _heartbeat.Beat -= OnBeat;
        _heartbeat.Paused -= ViewModel.Pause;
        ViewModel.RowsChanging -= OnRowsChanging;
        ViewModel.RowsChanged -= OnRowsChanged;
        ViewModel.Pause();
    }

    private async void OnBeat()
    {
        // Con una pregunta abierta, la lista de detrás se queda quieta.
        if (_dialogOpen) return;

        UpdateHold();
        await ViewModel.RefreshAsync();
    }

    // ── Orden ──────────────────────────────────────────────────────────────
    private void OnHeaderClick(object sender, RoutedEventArgs e)
    {
        ViewModel.SortBy(Enum.Parse<ProcessSort>((string)((Button)sender).Tag));
        ShowSort();
    }

    private void ShowSort()
    {
        foreach ((Button header, string title) in new[]
        {
            (HeaderName, "Nombre"), (HeaderId, "PID"), (HeaderPort, "Puerto"),
            (HeaderCpu, "CPU"), (HeaderMemory, "Memoria"), (HeaderIo, "E/S"),
        })
        {
            bool isActive = Enum.Parse<ProcessSort>((string)header.Tag) == ViewModel.Sort;
            header.Content = isActive ? $"{title} {(ViewModel.IsDescending ? "↓" : "↑")}" : title;
            AutomationProperties.SetName(header, !isActive ? $"Ordenar por {title}"
                : $"{title}, orden {(ViewModel.IsDescending ? "descendente" : "ascendente")}. Invertir");
        }
    }

    // ── Las filas no se mueven mientras se usan ────────────────────────────
    private void UpdateHold()
    {
        // El foco del teclado cuenta; el que deja un clic no, o la tabla no volvería a ordenarse sola.
        bool keyboardInList = XamlRoot is not null
            && FocusManager.GetFocusedElement(XamlRoot) is ListViewItem { FocusState: FocusState.Keyboard } item
            && List.IndexFromContainer(item) >= 0;
        ViewModel.HoldOrder = _pointerInList || _menuOpen || keyboardInList;
    }

    private void OnListPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _pointerInList = true;
        UpdateHold();
    }

    private void OnListPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _pointerInList = false;
        UpdateHold();
    }

    private void OnListFocusChanged(object sender, RoutedEventArgs e) => UpdateHold();

    private void OnListSizeChanged(object sender, SizeChangedEventArgs e) => ViewModel.Columns.Fit(e.NewSize.Width);

    // ── Selección y teclado ────────────────────────────────────────────────
    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_rowsChanging) return;

        _selected = (List.SelectedItem as RowSlot)?.Row;
        UpdateCloseButton();
    }

    private void OnRowsChanging() => _rowsChanging = true;

    private void OnRowsChanged()
    {
        // La selección sigue al programa, no al hueco donde estaba.
        int index = -1;
        for (int i = 0; _selected is not null && index < 0 && i < ViewModel.Rows.Count; i++)
        {
            if (ReferenceEquals(ViewModel.Rows[i], _selected)) index = i;
        }

        if (index < 0) _selected = null;
        if (List.SelectedIndex != index) List.SelectedIndex = index;
        _rowsChanging = false;
        UpdateCloseButton();
    }

    private void UpdateCloseButton() => CloseButton.IsEnabled = _selected is { Protection: Protection.None };

    private void OnExpandClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is RowSlot { Row: var row }) ViewModel.SetExpanded(row, !row.IsExpanded);
    }

    private void OnListKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_selected is not { } row) return;

        switch (e.Key)
        {
            case VirtualKey.Delete:
                _ = CloseAsync(row);
                break;
            case VirtualKey.Right when row is { CanExpand: true, IsExpanded: false }:
                ViewModel.SetExpanded(row, true);
                break;
            case VirtualKey.Left when row.IsExpanded:
                ViewModel.SetExpanded(row, false);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnFindInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        SearchBox.Focus(FocusState.Keyboard);
        args.Handled = true;
    }

    // ── Menú contextual ────────────────────────────────────────────────────
    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        ListViewItem? container = FindContainer(args.OriginalSource as DependencyObject);
        if (container is null || List.ItemFromContainer(container) is not RowSlot slot) return;

        List.SelectedItem = slot;
        ProcessRow row = slot.Row;
        MenuFlyout menu = BuildMenu(row);
        _menuOpen = true;
        UpdateHold();
        menu.Closed += (_, _) =>
        {
            _menuOpen = false;
            UpdateHold();
        };

        if (args.TryGetPosition(container, out Windows.Foundation.Point position)) menu.ShowAt(container, position);
        else menu.ShowAt(container);
        args.Handled = true;
    }

    private MenuFlyout BuildMenu(ProcessRow row)
    {
        var menu = new MenuFlyout();
        Add("Finalizar tarea", () => _ = CloseAsync(row), row.Protection == Protection.None, VirtualKey.Delete);
        if (row.Protection != Protection.Critical)
        {
            bool isProtected = row.Protection == Protection.ByUser;
            Add(isProtected ? $"Quitar la protección a {row.ImageName}" : $"Proteger {row.ImageName}",
                () => _ = SetProtectedAsync(row.ImageName, !isProtected));
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        if (row.IdText.Length > 0) Add("Copiar PID", () => Copy(row.IdText));
        if (row.AllPorts.Length > 0) Add("Copiar puerto", () => Copy(row.AllPorts));
        Add("Copiar ruta", () => Copy(row.Path!), row.Path is not null);
        Add("Abrir la carpeta del programa", () => OpenFolder(row.Path!), row.Path is not null);
        return menu;

        void Add(string text, Action action, bool isEnabled = true, VirtualKey key = VirtualKey.None)
        {
            var item = new MenuFlyoutItem { Text = text, IsEnabled = isEnabled };
            if (key == VirtualKey.Delete) item.KeyboardAcceleratorTextOverride = "Supr";
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    private static ListViewItem? FindContainer(DependencyObject? element)
    {
        while (element is not null and not ListViewItem) element = VisualTreeHelper.GetParent(element);
        return element as ListViewItem;
    }

    private static void Copy(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
    }

    private static void OpenFolder(string path) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = false })?.Dispose();

    // ── Cerrar y proteger ──────────────────────────────────────────────────
    private async void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (_selected is { } row) await CloseAsync(row);
    }

    private async Task CloseAsync(ProcessRow row)
    {
        if (row.Protection != Protection.None)
        {
            ShowResult(row.ProgramName, ProtectionTip(row.Protection)!, InfoBarSeverity.Informational);
            return;
        }

        // Se cierra lo que se enseña en la pregunta, aunque la lista cambie mientras se contesta.
        IReadOnlyList<ProcessSnapshot> processes = row.Processes;
        var dialog = new ContentDialog
        {
            Title = $"¿Finalizar {row.ProgramName}?",
            Content = new TextBlock { Text = CloseMessages.Confirm(row), TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = "Finalizar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };
        if (await ShowAsync(dialog) != ContentDialogResult.Primary) return;

        CloseReport report = await ViewModel.CloseAsync(processes);
        InfoBarSeverity severity = report.Problem is null ? InfoBarSeverity.Success
            : report.Problem == CloseResult.AlreadyGone ? InfoBarSeverity.Informational
            : InfoBarSeverity.Warning;
        ShowResult(report.Name, CloseMessages.Describe(report), severity);
        UpdateCloseButton();
    }

    private async Task SetProtectedAsync(string imageName, bool isProtected)
    {
        bool saved = await App.Services.SetProtectedAsync(imageName, isProtected);
        UpdateCloseButton();
        if (!saved) ShowResult(imageName, "El cambio vale hasta que cierres Timonel: no se pudo guardar.", InfoBarSeverity.Warning);
    }

    private void ShowResult(string title, string message, InfoBarSeverity severity)
    {
        Result.IsOpen = false;
        Result.Title = title;
        Result.Message = message;
        Result.Severity = severity;
        Result.IsOpen = true;
    }

    private async void OnHistoryClick(object sender, RoutedEventArgs e) => await ShowAsync(new HistoryDialog(App.Services.History));

    private async void OnProtectedClick(object sender, RoutedEventArgs e)
    {
        await ShowAsync(new ProtectedDialog(App.Services));
        UpdateCloseButton();
    }

    /// <summary>WinUI lanza si se abre un segundo diálogo: pasa con una pulsación doble de Supr.</summary>
    private async Task<ContentDialogResult> ShowAsync(ContentDialog dialog)
    {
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
        }
    }
}
