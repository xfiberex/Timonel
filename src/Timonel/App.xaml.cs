using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.Globalization;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using Timonel.Native;
using Timonel.Shell;
using static Timonel.Core.Text.Texts;

namespace Timonel;

public partial class App : Application
{
    private readonly JsonFile<AppSettings> _settingsFile = AppServices.CreateSettingsFile();
    private readonly AppSettings _settings;
    private readonly bool _isBackground;
    private MainWindow? _window;

    /// <summary>Las piezas compartidas por las páginas.</summary>
    internal static AppServices Services { get; private set; } = null!;

    /// <param name="isBackground">Si la abre Windows al iniciar sesión.</param>
    public App(bool isBackground)
    {
        _isBackground = isBackground;

        // Antes que los recursos: los controles de WinUI traen sus propios textos, y los cogen al cargarse.
        _settings = _settingsFile.Load();
        Texts.Use(_settings.Language, CultureInfo.CurrentUICulture);
        string language = T("es-ES", "en-US");
        ApplicationLanguages.PrimaryLanguageOverride = language;
        ProcessLanguage.Use(language);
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
        Services = new AppServices(DispatcherQueue.GetForCurrentThread(), _settingsFile, _settings);
        _window = new MainWindow();
        if (_isBackground) _ = _window.OpenInTrayAsync();
        else _window.Activate();
    }
}
