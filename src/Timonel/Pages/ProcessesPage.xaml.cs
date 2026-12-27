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
    private List<ProcessRow> _selected = [];
    private bool _rowsChanging;
    private bool _pointerInList;
    private bool _menuOpen;
    private bool _dialogOpen;

    public ProcessesPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ViewBar.SelectedItem = ViewModel.IsDevelopment ? DevelopmentItem : AllItem;
    }

    public ProcessesViewModel ViewModel { get; } = App.Services.Processes;

    /// <summary>Lo que cerrarían las filas elegidas.</summary>
    private IReadOnlyList<ProcessSnapshot> SelectedProcesses => [.. _selected.SelectMany(r => r.Closable)];

    // Funciones de la plantilla de las filas.
    public static Thickness Indent(bool isChild) => new(isChild ? 28 : 0, 0, 0, 0);

    public static string ExpandGlyph(bool isExpanded) => isExpanded ? "\uE70D" : "\uE76C";

    public static string ExpandName(bool isExpanded) => isExpanded ? "Plegar" : "Desplegar";

    public static string NameTip(string name, string detail) => detail.Length > 0 ? $"{name}\n{detail}" : name;

    public static string? PortTip(string ports) => ports.Length > 0 ? ports : null;

    public static Visibility IsIdle(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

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
        _heartbeat.Paused += App.Services.Monitor.Pause;
        ViewModel.RowsChanging += OnRowsChanging;
        ViewModel.RowsChanged += OnRowsChanged;
        ViewModel.IsActive = true;

        // Dos lecturas seguidas, para no enseñar dos segundos de ceros.
        await ViewModel.RefreshAsync();
        await Task.Delay(500);
        if (IsLoaded) await ViewModel.RefreshAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ViewModel.IsActive = false;
        _heartbeat.Beat -= OnBeat;
        _heartbeat.Paused -= App.Services.Monitor.Pause;
        ViewModel.RowsChanging -= OnRowsChanging;
        ViewModel.RowsChanged -= OnRowsChanged;
        App.Services.Monitor.Pause();
    }

    private async void OnBeat()
    {
        // Con una pregunta abierta, la lista de detrás se queda quieta.
        if (_dialogOpen) return;

        UpdateHold();
        await ViewModel.RefreshAsync();
    }

    // ── Vista ──────────────────────────────────────────────────────────────
    private void OnViewChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        bool development = sender.SelectedItem == DevelopmentItem;

        // Varias a la vez, solo en Desarrollo: los cierres en lote no tocan nada más.
        List.SelectionMode = development ? ListViewSelectionMode.Extended : ListViewSelectionMode.Single;
        _selected = [];
        ViewModel.Show(development);
        ShowSort();
        UpdateButtons();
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

        _selected = [.. List.SelectedItems.OfType<RowSlot>().Select(s => s.Row)];
        UpdateButtons();
    }

    private void OnRowsChanging() => _rowsChanging = true;

    /// <summary>La selección sigue a los programas, no a los huecos donde estaban.</summary>
    private void OnRowsChanged()
    {
        _selected = [.. _selected.Where(ViewModel.Rows.Contains)];
        List<RowSlot> slots = [.. ViewModel.Slots.Where(s => _selected.Contains(s.Row))];
        if (List.SelectionMode == ListViewSelectionMode.Single)
        {
            if (!ReferenceEquals(List.SelectedItem, slots.FirstOrDefault())) List.SelectedItem = slots.FirstOrDefault();
        }
        else if (!slots.ToHashSet().SetEquals(List.SelectedItems.OfType<RowSlot>()))
        {
            List.SelectedItems.Clear();
            foreach (RowSlot slot in slots) List.SelectedItems.Add(slot);
        }

        _rowsChanging = false;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        int count = SelectedProcesses.Count;
        CloseButton.IsEnabled = count > 0;
        CloseButton.Content = _selected.Count > 1 && count > 1 ? $"Finalizar {count}" : "Finalizar tarea";
        CloseAllButton.IsEnabled = ViewModel.IsDevelopment && ViewModel.ClosableDevelopment().Count > 0;
    }

    private void OnExpandClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is RowSlot { Row: var row }) ViewModel.SetExpanded(row, !row.IsExpanded);
    }

    private void OnListKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_selected.Count == 0) return;

        ProcessRow row = _selected[0];
        switch (e.Key)
        {
            case VirtualKey.Delete:
                _ = CloseSelectionAsync();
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

        // Sobre una fila ya elegida, el menú vale para todas las elegidas, como en el Explorador.
        if (!_selected.Contains(slot.Row)) List.SelectedItem = slot;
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
        Add((string)CloseButton.Content, () => _ = CloseSelectionAsync(), SelectedProcesses.Count > 0, VirtualKey.Delete);
        if (_selected.Count > 1) return menu;

        IReadOnlyList<string> names = [.. App.Services.Guard.NamesProtecting(row.First)];
        if (names.Count > 0)
        {
            Add($"Quitar la protección a {string.Join(" y ", names)}", () => _ = SetProtectedAsync(names, false));
        }
        else if (row.Protection != Protection.Critical)
        {
            // En desarrollo el ejecutable es el mismo para todos: lo útil es proteger el proyecto o el script.
            if (!row.CanExpand && row.First.Dev?.Project is { } project)
                Add($"Proteger el proyecto {project}", () => _ = SetProtectedAsync([project], true));
            if (!row.CanExpand && row.First.Dev?.Script is { } script)
                Add($"Proteger {script}", () => _ = SetProtectedAsync([script], true));
            Add($"Proteger {row.ImageName}", () => _ = SetProtectedAsync([row.ImageName], true));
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
    private async void OnCloseClick(object sender, RoutedEventArgs e) => await CloseSelectionAsync();

    private async void OnCloseAllClick(object sender, RoutedEventArgs e) =>
        await CloseManyAsync(ViewModel.ClosableDevelopment(), "¿Cerrar todo lo de desarrollo?");

    private async Task CloseSelectionAsync()
    {
        // Se cierra lo que se enseña en la pregunta, aunque la lista cambie mientras se contesta.
        IReadOnlyList<ProcessSnapshot> processes = SelectedProcesses;
        if (processes.Count == 0)
        {
            if (_selected.FirstOrDefault() is { } locked)
                ShowResult(locked.PlainName, ProtectionTip(locked.Protection)!, InfoBarSeverity.Informational);
            return;
        }

        if (_selected.Count > 1)
        {
            await CloseManyAsync(processes, "¿Finalizar los procesos elegidos?");
            return;
        }

        if (!await AskAsync($"¿Finalizar {_selected[0].PlainName}?", CloseMessages.Confirm(processes), "Finalizar")) return;

        CloseReport report = await ViewModel.CloseAsync(processes);
        ShowResult(report.Name, CloseMessages.Describe(report), SeverityOf(report.Problem));
    }

    private async Task CloseManyAsync(IReadOnlyList<ProcessSnapshot> processes, string question)
    {
        if (processes.Count == 0) return;

        string detail = processes.Count == 1 ? CloseMessages.Confirm(processes) : CloseMessages.ConfirmMany(processes);
        string action = processes.Count == 1 ? "Cerrar 1 proceso" : $"Cerrar {processes.Count} procesos";
        if (!await AskAsync(question, detail, action)) return;

        BatchReport report = await ViewModel.CloseManyAsync(processes);
        ShowResult("Desarrollo", CloseMessages.Describe(report), SeverityOf(report.Problem));
    }

    private async Task<bool> AskAsync(string question, string detail, string action)
    {
        var dialog = new ContentDialog
        {
            Title = question,
            Content = new ScrollViewer { Content = new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap } },
            PrimaryButtonText = action,
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };
        return await ShowAsync(dialog) == ContentDialogResult.Primary;
    }

    private static InfoBarSeverity SeverityOf(CloseResult? problem) => problem switch
    {
        null => InfoBarSeverity.Success,
        CloseResult.AlreadyGone => InfoBarSeverity.Informational,
        _ => InfoBarSeverity.Warning,
    };

    private async Task SetProtectedAsync(IReadOnlyList<string> names, bool isProtected)
    {
        bool saved = await App.Services.SetProtectedAsync(names, isProtected);
        if (!saved) ShowResult(names[0], "El cambio vale hasta que cierres Timonel: no se pudo guardar.", InfoBarSeverity.Warning);
    }

    private void ShowResult(string title, string message, InfoBarSeverity severity)
    {
        Result.IsOpen = false;
        Result.Title = title;
        Result.Message = message;
        Result.Severity = severity;
        Result.IsOpen = true;
    }

    private async void OnHistoryClick(object sender, RoutedEventArgs e) =>
        await ShowAsync(new HistoryDialog("Historial de cierres", "Todavía no has cerrado nada desde Timonel.",
            () => [.. App.Services.History.Records.Select(HistoryLine.From)], App.Services.History.Clear));

    private async void OnProtectedClick(object sender, RoutedEventArgs e) => await ShowAsync(new ProtectedDialog(App.Services));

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
