using Microsoft.UI.Xaml;
using Timonel.Shell;

namespace Timonel;

public partial class App : Application
{
    private Window? _window;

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
        _window = new MainWindow();
        _window.Activate();
    }
}
