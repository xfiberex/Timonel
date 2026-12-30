using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Timonel.Controls;
using Timonel.Core.ViewModels;
using Timonel.Shell;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using static Timonel.Core.Text.Texts;

namespace Timonel.Pages;

public sealed partial class ConnectionsPage : Page
{
    private ConnectionRow? _selected;
    private bool _pointerInList;
    private bool _menuOpen;

    public ConnectionsPage()
    {
        InitializeComponent();
        PageVisits.Track(this, OnEnter, OnLeave);
        ViewBar.SelectedItem = ViewBar.Items[(int)ViewModel.View];
    }

    public ConnectionsViewModel ViewModel { get; } = App.Services.Connections;

    public static string NameHeader(ConnectionView view) => view == ConnectionView.RemoteDesktop ? T("Usuario", "User") : T("Programa", "Program");

    public static string PlaceHeader(ConnectionView view) => view switch
    {
        ConnectionView.Ports => T("Alcance", "Reach"),
        ConnectionView.RemoteDesktop => T("Dirección", "Address"),
        _ => T("Dónde", "Where"),
    };

    /// <summary>En una ventana estrecha no hay columna del protocolo, y se dice aquí.</summary>
    public static string? PortTip(string port, string protocol) => port.Length == 0 ? null : protocol.Length == 0 ? port : $"{port} · {protocol}";

    public static string SearchHint(ConnectionView view) => view == ConnectionView.Ports
        ? T("Programa o puerto", "Program or port")
        : T("Programa, dirección o puerto", "Program, address, or port");

    public static string SearchName(ConnectionView view) => view == ConnectionView.Ports
        ? T("Buscar por programa o puerto", "Search by program or port")
        : T("Buscar por programa, dirección o puerto", "Search by program, address, or port");

    public static string Help(ConnectionView view) => view switch
    {
        ConnectionView.Ports => T(
            "Donde un programa espera que le hablen. Que esté abierto a la red no significa que se pueda llegar: el firewall puede impedirlo.",
            "Where a program waits to be contacted. Being open to the network doesn’t mean it can be reached: the firewall may prevent it."),
        ConnectionView.RemoteDesktop => T("Quién usa este equipo desde otro.", "Who is using this PC from another one."),
        _ => T(
            "Con quién habla cada programa por TCP. Lo que va por UDP, como parte de la navegación, solo se ve al medir el consumo.",
            "Who each program talks to over TCP. What goes over UDP, such as part of web browsing, only shows when measuring usage."),
    };

    private async void OnEnter()
    {
        App.Services.Heartbeat.Beat += OnBeat;
        ViewModel.RowsChanged += OnRowsChanged;
        await ViewModel.RefreshAsync();
    }

    private void OnLeave()
    {
        App.Services.Heartbeat.Beat -= OnBeat;
        ViewModel.RowsChanged -= OnRowsChanged;
        ViewModel.Leave();

        // La página se reutiliza, y nadie avisa de que el ratón ya no está encima.
        _pointerInList = _menuOpen = false;
        List.SelectedItem = _selected = null;
    }

    private async void OnBeat()
    {
        UpdateHold();
        await ViewModel.RefreshAsync();
    }

    private void OnViewChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args) =>
        ViewModel.Show((ConnectionView)sender.Items.IndexOf(sender.SelectedItem));

    // ── Consumo ────────────────────────────────────────────────────────────
    public static string MeasureText(bool isMeasuring) => isMeasuring ? T("Parar", "Stop") : T("Medir consumo", "Measure usage");

    public static bool Not(bool value) => !value;

    public static bool HasText(string text) => text.Length > 0;

    private async void OnMeasureClick(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsMeasuring) ViewModel.StopMeasuring();
        else await ViewModel.StartMeasuringAsync();
    }

    // ── Selección ──────────────────────────────────────────────────────────
    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (List.SelectedItem is ConnectionRow row) _selected = row;
    }

    /// <summary>Mover una fila le quita la selección, y al medir se mueven con el consumo.</summary>
    private void OnRowsChanged()
    {
        if (_selected is null || ReferenceEquals(List.SelectedItem, _selected)) return;

        if (ViewModel.Rows.Contains(_selected)) List.SelectedItem = _selected;
        else _selected = null;
    }

    // ── Las filas no se mueven mientras se usan ────────────────────────────
    private void UpdateHold()
    {
        // El foco del teclado cuenta; el que deja un clic no, o la lista no volvería a ponerse al día.
        bool keyboardInList = XamlRoot is not null
            && FocusManager.GetFocusedElement(XamlRoot) is ListViewItem { FocusState: FocusState.Keyboard } item
            && List.IndexFromContainer(item) >= 0;
        ViewModel.Hold = _pointerInList || _menuOpen || keyboardInList;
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

    // ── Teclado y menú ─────────────────────────────────────────────────────
    private void OnExpandClick(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is ConnectionRow row) SetExpanded(row, !row.IsExpanded);
    }

    private void SetExpanded(ConnectionRow row, bool isExpanded)
    {
        if (row.IsExpanded == isExpanded) return;

        ViewModel.SetExpanded(row, isExpanded);
        Accessible.Say(List, $"{row.Name}, {GroupText.StateOf(isExpanded)}");
    }

    private void OnListKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (List.SelectedItem is not ConnectionRow { CanExpand: true } row || e.Key is not (VirtualKey.Left or VirtualKey.Right)) return;

        SetExpanded(row, e.Key == VirtualKey.Right);
        e.Handled = true;
    }

    private void OnFindInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        SearchBox.Focus(FocusState.Keyboard);
        args.Handled = true;
    }

    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        DependencyObject? element = args.OriginalSource as DependencyObject;
        while (element is not null and not ListViewItem) element = VisualTreeHelper.GetParent(element);
        if (element is not ListViewItem container || List.ItemFromContainer(container) is not ConnectionRow row) return;

        List.SelectedItem = row;
        var menu = new MenuFlyout();
        if (row.Address.Length > 0) Add(T("Copiar dirección", "Copy address"), row.Address);
        if (row.PortText.Length > 0) Add(T("Copiar puerto", "Copy port"), row.PortText);
        if (menu.Items.Count == 0) return;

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

        void Add(string text, string copied)
        {
            var item = new MenuFlyoutItem { Text = text };
            item.Click += (_, _) =>
            {
                var package = new DataPackage();
                package.SetText(copied);
                Clipboard.SetContent(package);
            };
            menu.Items.Add(item);
        }
    }
}
