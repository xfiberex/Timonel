using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Timonel.Controls;
using Timonel.Core.Navigation;
using Timonel.Core.Windowing;
using Timonel.Dialogs;
using Timonel.Pages;
using Timonel.Shell;
using Windows.Graphics;
using static Timonel.Core.Text.Texts;

namespace Timonel;

public sealed partial class MainWindow : Window
{
    private const int DesignWidth = 1120;
    private const int DesignHeight = 740;
    private const int MinWidth = 500;
    private const int MinHeight = 480;
    private const int Margin = 16;
    private const int PaneWidth = 240;

    /// <summary>La página de cada sección.</summary>
    private static readonly Dictionary<string, Type> _pages = new()
    {
        ["home"] = typeof(HomePage),
        ["processes"] = typeof(ProcessesPage),
        ["performance"] = typeof(PerformancePage),
        ["connections"] = typeof(ConnectionsPage),
        ["programs"] = typeof(Pages.Programs.ProgramsPage),
        ["cleanup"] = typeof(Pages.Cleanup.CleanupPage),
        ["services"] = typeof(ServicesPage),
        ["startup"] = typeof(StartupPage),
        ["settings"] = typeof(SettingsPage),
    };

    private readonly Notifier _notifier;
    private bool _isExiting;

    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(IconPath);
        SizeAndCenter();
        ((FrameworkElement)Content).SizeChanged += (_, e) => PageLayout.Current.Fit(e.NewSize.Height);

        foreach (Section section in Sections.All) Navigation.MenuItems.Add(CreateItem(section));
        Navigation.FooterMenuItems.Add(CreateItem(Sections.Settings));

        // Con las letras al doble basta con un cuarto más: a tamaño normal sobra sitio, y los iconos y los márgenes no crecen.
        TextScale.Follow(DispatcherQueue, factor => Navigation.OpenPaneLength = PaneWidth * (3 + factor) / 4);

        Navigation.SelectedItem = Navigation.MenuItems[0];
        Navigation.Loaded += OnLoaded;
        AppWindow.Closing += OnClosing;
        App.Services.MainWindowHandle = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        _notifier = new Notifier(App.Services.MainWindowHandle, IconPath, DispatcherQueue);
        _notifier.Opened += BringToFront;
        _notifier.ExitRequested += () => _ = ExitAsync();
        _notifier.MayEnd = () => !App.Services.ProgramWorker.IsRunning;
        _notifier.Ending += Exit;
        App.Services.Notifier = _notifier;
        App.Services.ApplyTray();
        SingleInstance.Listen(() => DispatcherQueue.TryEnqueue(BringToFront));
        Closed += (_, _) =>
        {
            SingleInstance.Release();
            App.Services.Connections.StopMeasuring();
            App.Services.Heartbeat.Stop();
            App.Services.Watch.Detach();
            App.Services.UpdateReminder.Detach();
            _notifier.Remove();
            App.Services.FinishSaving();
        };

        // Se queda puesto hasta que se cierre: quien abrió en la bandeja lo ve al enseñar la ventana.
        ShowDataReport(opens: true);
        App.Services.Data.Changed += isProblem => DispatcherQueue.TryEnqueue(() => ShowDataReport(isProblem));
        App.Services.Watch.Attach(App.Services.MainWindowHandle, _notifier);
        App.Services.UpdateReminder.Attach(_notifier);
        App.Services.ShowAppUpdate = () => _ = ShowAppUpdateAsync();
        App.Services.AppUpdate.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(App.Services.AppUpdate.BannerText)) return;
            UpdateBar.Message = App.Services.AppUpdate.BannerText;
            UpdateBar.IsOpen = UpdateBar.Message.Length > 0;
        };
        App.Services.Updates.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(App.Services.Updates.PendingCount)) ShowPendingUpdates();
        };
    }

    /// <param name="opens">Si se abre. Al arreglarse algo solo cambia el texto: el resto puede haberlo cerrado ya el usuario.</param>
    private void ShowDataReport(bool opens)
    {
        DataBar.Message = App.Services.Data.Text;
        DataBar.IsOpen = DataBar.Message.Length > 0 && (opens || DataBar.IsOpen);
    }

    private static string IconPath => Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");

    private static NavigationViewItem CreateItem(Section section)
    {
        var item = new NavigationViewItem
        {
            Content = section.Title,
            Icon = new FontIcon { Glyph = section.Glyph },
            Tag = section.Id,
        };
        AutomationProperties.SetAutomationId(item, $"Nav_{section.Id}");
        return item;
    }

    /// <summary>Cuántas actualizaciones hay, junto a Programas en el menú.</summary>
    private void ShowPendingUpdates()
    {
        NavigationViewItem item = Navigation.MenuItems.OfType<NavigationViewItem>().First(i => (string)i.Tag == "programs");
        int count = App.Services.Updates.PendingCount;
        item.InfoBadge = count > 0 ? new InfoBadge { Value = count } : null;
        AutomationProperties.SetName(item, count switch
        {
            0 => T("Programas", "Programs"),
            1 => T("Programas, 1 actualización", "Programs, 1 update"),
            _ => T($"Programas, {count} actualizaciones", $"Programs, {count} updates"),
        });
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Navigation.XamlRoot.Changed += (root, _) =>
        {
            if (root.IsHostVisible) App.Services.Heartbeat.Start();
            else App.Services.Heartbeat.Stop();
        };

        // Abierta en la bandeja, el contenido se carga igual, y seguiría leyendo días sin que nadie lo mirara.
        if (AppWindow.IsVisible) App.Services.Heartbeat.Start();
    }

    /// <summary>
    /// Se queda en la bandeja sin enseñar la ventana. Sin bandeja, la enseña: apagada en los ajustes, o porque Windows, que al
    /// iniciar sesión va cargado, no acepta el icono ni esperando.
    /// </summary>
    public async Task OpenInTrayAsync()
    {
        const int Attempts = 15;
        for (int i = 0; i < Attempts && App.Services.Settings.KeepInTray && !_notifier.IsKept; i++)
        {
            await Task.Delay(1000);
            App.Services.ApplyTray();
        }

        if (_notifier.IsKept) App.Services.Memory.ReleaseSoon();
        else BringToFront();
    }

    /// <summary>La X esconde la ventana si el icono de la bandeja está puesto. Si no, cierra.</summary>
    private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_isExiting) return;

        if (_notifier.IsKept)
        {
            args.Cancel = true;
            sender.Hide();
            App.Services.Heartbeat.Stop();

            // Medir la red cuesta, y para quien ha cerrado la ventana se ha acabado.
            App.Services.Connections.StopMeasuring();
        }
        else if (App.Services.ProgramWorker.IsRunning)
        {
            args.Cancel = true;
            _ = ExitAsync();
        }
    }

    /// <summary>Enseña la ventana, esté escondida, minimizada o detrás de otras.</summary>
    private void BringToFront()
    {
        // Activate y no solo Show: la primera vez, si se abrió en la bandeja, es quien pone el contenido.
        AppWindow.Show();
        Activate();
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter) presenter.Restore();
        _ = SetForegroundWindow(App.Services.MainWindowHandle);
        App.Services.Heartbeat.Start();
    }

    /// <summary>Cierra la app. A mitad de una instalación pregunta antes: se quedaría sin nadie que cuente cómo acabó.</summary>
    private async Task ExitAsync()
    {
        if (!App.Services.ProgramWorker.IsRunning || await ConfirmExitAsync()) Exit();
    }

    private void Exit()
    {
        _isExiting = true;
        App.Services.ProgramWorker.Cancel();
        Close();
    }

    private async Task<bool> ConfirmExitAsync()
    {
        BringToFront();
        return await DialogGate.AskAsync(
            Navigation.XamlRoot,
            T("Hay una instalación en marcha", "An installation is in progress"),
            T(
                "Si cierras Timonel, el instalador que ya haya empezado sigue por su cuenta, pero lo demás se queda sin hacer.",
                "If you close Timonel, an installer that has already started carries on by itself, but the rest won’t be done."),
            T("Cerrar igualmente", "Close anyway"),
            T("Seguir", "Keep going"),
            isActionDefault: false);
    }

    private void OnShowUpdateClick(object sender, RoutedEventArgs e) => _ = ShowAppUpdateAsync();

    private void OnUpdateBarClosed(InfoBar sender, object args) => App.Services.AppUpdate.DismissBanner();

    private async Task ShowAppUpdateAsync()
    {
        if (App.Services.AppUpdate.Available is not { } release) return;

        // El instalador cerraría Timonel con un programa a medio instalar.
        if (App.Services.ProgramWorker.IsRunning)
        {
            await DialogGate.ShowAsync(
                new ContentDialog
                {
                    Title = T("Hay una instalación en marcha", "An installation is in progress"),
                    Content = T("Cuando termine podrás actualizar Timonel.", "You’ll be able to update Timonel when it finishes."),
                    CloseButtonText = T("Cerrar", "Close"),
                },
                Navigation.XamlRoot);
            return;
        }

        var dialog = new UpdateDialog(App.Services.AppUpdate, release);
        await DialogGate.ShowAsync(dialog, Navigation.XamlRoot);
        if (dialog.HasStarted) Exit();
    }

    private void OnPaneToggleRequested(TitleBar sender, object args) =>
        Navigation.IsPaneOpen = !Navigation.IsPaneOpen;

    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        Section section = Sections.Find((args.SelectedItemContainer?.Tag ?? (args.SelectedItem as NavigationViewItem)?.Tag) as string);
        ContentFrame.Navigate(_pages[section.Id], section, new EntranceNavigationTransitionInfo());

        // Cada página se crea una vez y se reutiliza (NavigationCacheMode, en su XAML): WinUI no devuelve entera la memoria de las que se
        // tiran, y se nota en una app que pasa días abierta. Sin botón Atrás, el historial no sirve de nada.
        ContentFrame.BackStack.Clear();
        App.Services.Memory.ReleaseSoon();
    }

    private void SizeAndCenter()
    {
        double scale = GetDpiForWindow(Win32Interop.GetWindowFromWindowId(AppWindow.Id)) / 96.0;
        RectInt32 work = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;

        WindowBounds bounds = WindowSizing.ComputeSizeAndCenter(
            DesignWidth, DesignHeight, scale, work.X, work.Y, work.Width, work.Height, Margin);
        AppWindow.MoveAndResize(new RectInt32(bounds.X, bounds.Y, bounds.Width, bounds.Height));

        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            (int width, int height) = WindowSizing.ScaleMinSize(MinWidth, MinHeight, scale, work.Width, work.Height, Margin);
            presenter.PreferredMinimumWidth = width;
            presenter.PreferredMinimumHeight = height;
        }
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);
}
