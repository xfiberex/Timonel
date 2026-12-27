using System.Globalization;
using Microsoft.UI.Dispatching;
using Timonel.Core.Processes;
using Timonel.Core.Storage;
using Timonel.Core.Text;
using Timonel.Core.ViewModels;
using static Timonel.Core.Text.Texts;

namespace Timonel.Shell;

/// <summary>
/// Lo que trabaja con la ventana minimizada o en otra sección: el Auto-Kill, el Zombie Finder y el atajo global. Con los
/// tres apagados, como vienen, no hace nada.
/// </summary>
internal sealed class DevelopmentWatch
{
    /// <summary>Más despacio que la página: una fuga de memoria no crece en dos segundos, y esto puede estar horas puesto.</summary>
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(5);

    private readonly AppServices _services;
    private readonly AppSettings _settings;
    private readonly ProcessKiller _killer;
    private readonly DispatcherQueueTimer _timer;
    private readonly DoublePress _press = new(TimeProvider.System);
    private GlobalHotkey? _hotkey;
    private Notifier? _notifier;
    private bool _isFiring;

    public DevelopmentWatch(AppServices services, AppSettings settings, ProcessKiller killer, DispatcherQueue queue)
    {
        _services = services;
        _settings = settings;
        _killer = killer;
        var autoKill = new AutoKill(services.Monitor, killer, services.Guard, settings);
        autoKill.Closed += report => _notifier?.Show("Auto-Kill", CloseMessages.AutoKill(report, Limit));
        services.Monitor.Updated += () => _ = autoKill.CheckAsync();

        _timer = queue.CreateTimer();
        _timer.Interval = _interval;
        _timer.Tick += (_, _) => _ = services.Monitor.RefreshAsync();
    }

    private string Limit => Format.Bytes((ulong)_settings.AutoKillMegabytes * 1024 * 1024, CultureInfo.CurrentCulture);

    private string HotkeyName => SettingsViewModel.HotkeyNames[(int)_settings.HotkeyChoice];

    /// <summary>Se llama cuando ya existe la ventana, que es quien recibe el atajo.</summary>
    public void Attach(nint window, Notifier notifier)
    {
        _notifier = notifier;
        _hotkey = new GlobalHotkey(window, OnHotkey);
        Apply();
    }

    public void Detach()
    {
        _timer.Stop();
        _ = _hotkey?.Set(null);
    }

    /// <summary>Pone en marcha o para cada cosa según los ajustes.</summary>
    public void Apply()
    {
        if (_settings.AutoKill || _settings.ZombieFinder) _timer.Start();
        else _timer.Stop();

        bool works = _hotkey?.Set(_settings.Hotkey ? _settings.HotkeyChoice : null) ?? true;
        _services.Settings.HotkeyError = works ? "" : T($"Otro programa ya usa {HotkeyName}. Elige otra combinación.", $"Another program already uses {HotkeyName}. Choose other keys.");
        _press.Reset();
    }

    private async void OnHotkey()
    {
        if (_isFiring) return;

        _isFiring = true;
        try
        {
            // Antes de leer: lo que cuenta es cuándo se pulsó.
            bool fires = _press.Press();
            await _services.Monitor.RefreshAfterChangeAsync();
            IReadOnlyList<ProcessSnapshot> targets = _services.Processes.ClosableDevelopment();
            if (targets.Count == 0) _press.Reset();

            if (!fires || targets.Count == 0)
            {
                _notifier?.Show(T("Cerrar todo lo de desarrollo", "Close everything in Development"), CloseMessages.Armed(targets.Count, HotkeyName));
                return;
            }

            BatchReport report = await Task.Run(() => _killer.CloseDevelopment(targets, CloseOrigin.Hotkey));
            await _services.Monitor.RefreshAfterChangeAsync();
            _notifier?.Show(T("Desarrollo cerrado", "Development closed"), CloseMessages.Describe(report));
        }
        finally
        {
            _isFiring = false;
        }
    }
}
