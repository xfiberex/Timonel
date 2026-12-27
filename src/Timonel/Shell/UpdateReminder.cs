using Microsoft.UI.Dispatching;
using Timonel.Core.Programs;
using Timonel.Core.Storage;

namespace Timonel.Shell;

/// <summary>
/// El reloj que hace mirar si hay actualizaciones nuevas, también con la ventana minimizada. Apagado, como viene, no hace
/// nada. Despierta cada hora, pero a winget solo se le pregunta una vez al día.
/// </summary>
internal sealed class UpdateReminder
{
    /// <summary>La primera vez se espera un poco, para no competir con el arranque.</summary>
    private static readonly TimeSpan _first = TimeSpan.FromSeconds(30), _next = TimeSpan.FromHours(1);

    private readonly AppSettings _settings;
    private readonly DispatcherQueueTimer _timer;
    private Notifier? _notifier;

    public UpdateReminder(UpdateWatch watch, AppSettings settings, DispatcherQueue queue)
    {
        _settings = settings;
        watch.Found += (title, text) => _notifier?.Show(title, text);
        _timer = queue.CreateTimer();
        _timer.Interval = _first;
        _timer.Tick += (_, _) =>
        {
            _timer.Interval = _next;
            _ = watch.CheckAsync();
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
        if (!_settings.NotifyUpdates)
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
