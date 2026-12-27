using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Timonel.Core.Navigation;
using Timonel.Core.Windowing;
using Timonel.Pages;
using Windows.Graphics;

namespace Timonel;

public sealed partial class MainWindow : Window
{
    private const int DesignWidth = 1120;
    private const int DesignHeight = 740;
    private const int MinWidth = 500;
    private const int MinHeight = 400;
    private const int Margin = 16;

    /// <summary>La página de cada sección; las que faltan caen en <see cref="PendingPage"/>.</summary>
    private static readonly Dictionary<string, Type> _pages = new()
    {
        ["home"] = typeof(HomePage),
        ["processes"] = typeof(ProcessesPage),
        ["performance"] = typeof(PerformancePage),
        ["programs"] = typeof(ProgramsPage),
        ["services"] = typeof(ServicesPage),
        ["settings"] = typeof(SettingsPage),
    };

    private bool _isAsking;
    private bool _isClosingAnyway;

    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(IconPath);
        SizeAndCenter();

        foreach (Section section in Sections.All) Navigation.MenuItems.Add(CreateItem(section));
        Navigation.FooterMenuItems.Add(CreateItem(Sections.Settings));

        Navigation.SelectedItem = Navigation.MenuItems[0];
        Navigation.Loaded += OnLoaded;
        AppWindow.Closing += OnClosing;
        Closed += (_, _) =>
        {
            App.Services.Heartbeat.Stop();
            App.Services.Watch.Detach();
        };
        App.Services.MainWindowHandle = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        App.Services.Watch.Attach(App.Services.MainWindowHandle, IconPath, DispatcherQueue);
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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Navigation.XamlRoot.Changed += (root, _) =>
        {
            if (root.IsHostVisible) App.Services.Heartbeat.Start();
            else App.Services.Heartbeat.Stop();
        };
        App.Services.Heartbeat.Start();
    }

    /// <summary>Cerrar la app a mitad de una actualización la dejaría sin nadie que cuente cómo acabó.</summary>
    private async void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!App.Services.Programs.IsUpdating || _isClosingAnyway) return;

        args.Cancel = true;
        if (_isAsking) return;

        _isAsking = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Navigation.XamlRoot,
                Title = "Hay una actualización en marcha",
                Content = new TextBlock
                {
                    Text = "Si cierras Timonel, el instalador que ya haya empezado sigue por su cuenta, pero los demás no se actualizan.",
                    TextWrapping = TextWrapping.Wrap,
                },
                PrimaryButtonText = "Cerrar igualmente",
                CloseButtonText = "Seguir actualizando",
                DefaultButton = ContentDialogButton.Close,
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

            _isClosingAnyway = true;
            App.Services.Programs.Cancel();
            Close();
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            // Ya había otro diálogo abierto en la página: basta con no cerrar.
        }
        finally
        {
            _isAsking = false;
        }
    }

    private void OnPaneToggleRequested(TitleBar sender, object args) =>
        Navigation.IsPaneOpen = !Navigation.IsPaneOpen;

    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        Section section = Sections.Find((args.SelectedItemContainer?.Tag ?? (args.SelectedItem as NavigationViewItem)?.Tag) as string);
        ContentFrame.Navigate(_pages.GetValueOrDefault(section.Id, typeof(PendingPage)), section, new EntranceNavigationTransitionInfo());

        // Sin botón Atrás, el historial solo serviría para retener páginas en memoria.
        ContentFrame.BackStack.Clear();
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
}
