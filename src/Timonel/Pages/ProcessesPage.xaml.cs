using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Timonel.Controls;
using Timonel.Core.Processes;
using Timonel.Core.Text;
using Timonel.Core.ViewModels;
using Timonel.Dialogs;
using Timonel.Shell;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages;

public sealed partial class ProcessesPage : Page
{
    private readonly Heartbeat _heartbeat = App.Services.Heartbeat;
    private List<ProcessRow> _selected = [];
    private bool _rowsChanging;
    private bool _pointerInList;
    private bool _menuOpen;

    public ProcessesPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
        ViewBar.SelectedItem = ViewBar.Items[(int)ViewModel.View];
    }

    public ProcessesViewModel ViewModel { get; } = App.Services.Processes;

    /// <summary>Lo que cerrarían las filas elegidas.</summary>
    private List<ProcessSnapshot> SelectedProcesses => [.. _selected.SelectMany(r => r.Closable)];

    // Funciones de la plantilla de las filas.
    public static Thickness Indent(bool isChild) => new(isChild ? 28 : 0, 0, 0, 0);

    public static string ExpandGlyph(bool isExpanded) => isExpanded ? "\uE70D" : "\uE76C";

    public static string ExpandName(bool isExpanded) => isExpanded ? T("Plegar", "Collapse") : T("Desplegar", "Expand");

    public static string NameTip(string name, string detail) => detail.Length > 0 ? $"{name}\n{detail}" : name;

    public static string? PortTip(string ports) => ports.Length > 0 ? ports : null;

    public static Visibility IsIdle(string text) => text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility IsLocked(Protection protection) =>
        protection == Protection.None ? Visibility.Collapsed : Visibility.Visible;

    public static string? ProtectionTip(Protection protection) => protection switch
    {
        Protection.Critical => T("Windows depende de él: no se puede cerrar", "Windows depends on it: it can’t be closed"),
        Protection.ByUser => T("Protegido: quítale la protección para cerrarlo", "Protected: remove its protection to close it"),
        _ => null,
    };

    private async void OnEnter()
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

    private void OnLeave()
    {
        ViewModel.IsActive = false;
        _heartbeat.Beat -= OnBeat;
        _heartbeat.Paused -= App.Services.Monitor.Pause;
        ViewModel.RowsChanging -= OnRowsChanging;
        ViewModel.RowsChanged -= OnRowsChanged;
        App.Services.Monitor.Pause();

        // La página se reutiliza: que no vuelva con un proceso elegido que ya nadie mira, ni con el resultado de la otra vez. Y nadie
        // avisa de que el ratón ya no está encima.
        List.SelectedItem = null;
        _selected = [];
        _pointerInList = _menuOpen = false;
        Result.IsOpen = false;
    }

    private async void OnBeat()
    {
        // Con una pregunta abierta, la lista de detrás se queda quieta.
        if (DialogGate.IsOpen) return;

        UpdateHold();
        await ViewModel.RefreshAsync();
    }

    // ── Vista ──────────────────────────────────────────────────────────────
    private void OnViewChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        // Las pestañas van en el orden de ProcessView.
        var view = (ProcessView)sender.Items.IndexOf(sender.SelectedItem);

        // Varias a la vez, solo en Desarrollo: los cierres en lote no tocan nada más.
        List.SelectionMode = view == ProcessView.Development ? ListViewSelectionMode.Extended : ListViewSelectionMode.Single;
        _selected = [];
        ViewModel.Show(view);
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
            (HeaderName, T("Nombre", "Name")), (HeaderId, "PID"), (HeaderPort, T("Puerto", "Port")),
            (HeaderCpu, "CPU"), (HeaderMemory, T("Memoria", "Memory")), (HeaderIo, T("E/S", "I/O")),
        })
        {
            bool isActive = Enum.Parse<ProcessSort>((string)header.Tag) == ViewModel.Sort;
            header.Content = isActive ? $"{title} {(ViewModel.IsDescending ? "↓" : "↑")}" : title;
            AutomationProperties.SetName(header, !isActive ? T($"Ordenar por {title}", $"Sort by {title}")
                : ViewModel.IsDescending ? T($"{title}, orden descendente. Invertir", $"{title}, descending order. Reverse")
                : T($"{title}, orden ascendente. Invertir", $"{title}, ascending order. Reverse"));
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
        CloseButton.Content = _selected.Count > 1 && count > 1 ? T($"Finalizar {count}", $"End {count}") : T("Finalizar tarea", "End task");
        CloseAllButton.IsEnabled = ViewModel.IsDevelopment && ViewModel.ClosableDevelopment().Count > 0;
    }

    private void OnExpandClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is RowSlot { Row: var row }) SetExpanded(row, !row.IsExpanded);
    }

    private void SetExpanded(ProcessRow row, bool isExpanded)
    {
        ViewModel.SetExpanded(row, isExpanded);
        Accessible.Say(List, $"{row.Name}, {GroupText.StateOf(isExpanded)}");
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
                SetExpanded(row, true);
                break;
            case VirtualKey.Left when row.IsExpanded:
                SetExpanded(row, false);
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
        if (row.IsOwner) return;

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

        string[] names = [.. App.Services.Guard.NamesProtecting(row.First)];
        if (names.Length > 0)
        {
            Add(T($"Quitar la protección a {Texts.List(names)}", $"Remove protection from {Texts.List(names)}"), () => _ = SetProtectedAsync(names, false));
        }
        else if (row.Protection != Protection.Critical)
        {
            // En desarrollo el ejecutable es el mismo para todos: lo útil es proteger el proyecto o el script.
            if (!row.CanExpand && row.First.Dev?.Project is { } project)
                Add(T($"Proteger el proyecto {project}", $"Protect the project {project}"), () => _ = SetProtectedAsync([project], true));
            if (!row.CanExpand && row.First.Dev?.Script is { } script)
                Add(T($"Proteger {script}", $"Protect {script}"), () => _ = SetProtectedAsync([script], true));
            Add(T($"Proteger {row.ImageName}", $"Protect {row.ImageName}"), () => _ = SetProtectedAsync([row.ImageName], true));
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        if (row.IdText.Length > 0) Add(T("Ver detalles", "View details"), () => _ = DialogGate.ShowAsync(new DetailsDialog(row.PlainName, ViewModel.Describe(row.First)), XamlRoot));
        if (row.IdText.Length > 0) Add(T("Copiar PID", "Copy PID"), () => Copy(row.IdText));
        if (row.AllPorts.Length > 0) Add(row.AllPorts.Contains(',') ? T("Copiar puertos", "Copy ports") : T("Copiar puerto", "Copy port"), () => Copy(row.AllPorts));
        Add(T("Copiar ruta", "Copy path"), () => Copy(row.Path!), row.Path is not null);
        Add(T("Abrir la carpeta del programa", "Open the program’s folder"), () => OpenFolder(row.Path!), row.Path is not null);
        return menu;

        void Add(string text, Action action, bool isEnabled = true, VirtualKey key = VirtualKey.None)
        {
            var item = new MenuFlyoutItem { Text = text, IsEnabled = isEnabled };
            if (key == VirtualKey.Delete) item.KeyboardAcceleratorTextOverride = T("Supr", "Del");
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
        await CloseManyAsync(ViewModel.ClosableDevelopment(), T("¿Cerrar todo lo de desarrollo?", "Close everything in Development?"));

    private async Task CloseSelectionAsync()
    {
        // Se cierra lo que se enseña en la pregunta, aunque la lista cambie mientras se contesta.
        IReadOnlyList<ProcessSnapshot> processes = SelectedProcesses;
        if (processes.Count == 0)
        {
            if (_selected.FirstOrDefault() is { } locked && ProtectionTip(locked.Protection) is { } reason)
                ShowResult(locked.PlainName, reason, InfoBarSeverity.Informational);
            return;
        }

        if (_selected.Count > 1)
        {
            await CloseManyAsync(processes, T("¿Finalizar los procesos elegidos?", "End the selected processes?"));
            return;
        }

        if (!await DialogGate.AskAsync(XamlRoot, T($"¿Finalizar {_selected[0].PlainName}?", $"End {_selected[0].PlainName}?"), CloseMessages.Confirm(processes, mayAskPermission: true), T("Finalizar", "End"))) return;

        CloseReport report = await ViewModel.CloseAsync(processes);
        ShowResult(report.Name, CloseMessages.Describe(report), SeverityOf(report.Problem));
    }

    private async Task CloseManyAsync(IReadOnlyList<ProcessSnapshot> processes, string question)
    {
        if (processes.Count == 0) return;

        string detail = processes.Count == 1 ? CloseMessages.Confirm(processes) : CloseMessages.ConfirmMany(processes);
        string action = processes.Count == 1
            ? T("Cerrar 1 proceso", "Close 1 process")
            : T($"Cerrar {processes.Count} procesos", $"Close {processes.Count} processes");
        if (!await DialogGate.AskAsync(XamlRoot, question, detail, action)) return;

        BatchReport report = await ViewModel.CloseManyAsync(processes);
        ShowResult(T("Desarrollo", "Development"), CloseMessages.Describe(report), SeverityOf(report.Problem));
    }

    private static InfoBarSeverity SeverityOf(CloseResult? problem) => problem switch
    {
        null => InfoBarSeverity.Success,
        CloseResult.AlreadyGone or CloseResult.Cancelled => InfoBarSeverity.Informational,
        _ => InfoBarSeverity.Warning,
    };

    private async Task SetProtectedAsync(string[] names, bool isProtected)
    {
        bool saved = await App.Services.SetProtectedAsync(names, isProtected);
        if (!saved) ShowResult(names[0], T(
            "El cambio vale hasta que cierres Timonel: no se pudo guardar.",
            "The change lasts until you close Timonel: it couldn’t be saved."), InfoBarSeverity.Warning);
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
        await DialogGate.ShowAsync(new HistoryDialog(
            T("Historial de cierres", "Closing history"), T("Todavía no has cerrado nada desde Timonel.", "You haven’t closed anything from Timonel yet."),
            () => [.. App.Services.History.Records.Select(HistoryLine.From)], App.Services.History.Clear), XamlRoot);

    private async void OnProtectedClick(object sender, RoutedEventArgs e) => await DialogGate.ShowAsync(new ProtectedDialog(App.Services), XamlRoot);
}
