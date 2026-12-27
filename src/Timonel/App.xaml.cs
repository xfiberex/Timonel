using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Timonel.Shell;

namespace Timonel;

public partial class App : Application
{
    private Window? _window;

    /// <summary>Las piezas compartidas por las páginas.</summary>
    internal static AppServices Services { get; private set; } = null!;

    public App()
    {
        InitializeComponent();

        // Se anota y se avisa, pero no se marca como resuelto: tras un fallo desconocido no se sabe en qué estado quedó
        // la app, y esta va a poder cerrar procesos.
        UnhandledException += (_, e) =>
        {
            CrashLog.Write("App.UnhandledException", e.Exception);
            CrashLog.Notify();
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Services = new AppServices(DispatcherQueue.GetForCurrentThread());
        _window = new MainWindow();
        _window.Activate();
    }
}
