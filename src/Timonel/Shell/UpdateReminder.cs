using Microsoft.UI.Dispatching;
using Timonel.Core.Programs;
using Timonel.Core.Storage;
using Timonel.Core.ViewModels;

namespace Timonel.Shell;

/// <summary>
/// El reloj que hace mirar si hay versiones nuevas, de los programas y del propio Timonel, también con la ventana minimizada.
/// Despierta cada hora, pero solo se pregunta una vez al día, y con las dos cosas apagadas no hace nada.
/// </summary>
internal sealed class UpdateReminder
{
    /// <summary>La primera vez se espera un poco, para no competir con el arranque.</summary>
    private static readonly TimeSpan _first = TimeSpan.FromSeconds(30), _next = TimeSpan.FromHours(1);

    private readonly AppSettings _settings;
    private readonly DispatcherQueueTimer _timer;
    private Notifier? _notifier;

    public UpdateReminder(UpdateWatch watch, AppUpdateViewModel app, AppSettings settings, Heartbeat heartbeat, DispatcherQueue queue)
    {
        // Con la ventana a la vista ya lo dice ella.
        app.Found += text =>
        {
            if (!heartbeat.IsRunning) _notifier?.Show("Timonel", text);
        };
        _settings = settings;
        watch.Found += (title, text) => _notifier?.Show(title, text);
        _timer = queue.CreateTimer();
        _timer.Interval = _first;
        _timer.Tick += (_, _) =>
        {
            _timer.Interval = _next;
            _ = watch.CheckAsync();
            _ = app.CheckAutomaticallyAsync();
        };
    }

    public void Attach(Notifier notifier)
    {
        _notifier = notifier;
        Apply();
    }

    public void Detach() => _timer.Stop();

    /// <summary>Se pone en marcha o se para según los ajustes.</summary>
    public void Apply()
    {
        if (!_settings.NotifyUpdates && !_settings.CheckForNewVersion)
        {
            _timer.Stop();
            _timer.Interval = _first;
        }
        else if (!_timer.IsRunning)
        {
            _timer.Start();
        }
    }
}
