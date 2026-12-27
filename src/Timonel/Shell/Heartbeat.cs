using Microsoft.UI.Dispatching;

namespace Timonel.Shell;

/// <summary>
/// El ritmo al que se refresca la app. Solo late con la ventana a la vista: minimizada no se lee nada.
/// </summary>
internal sealed class Heartbeat
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

    private readonly DispatcherQueueTimer _timer;

    public Heartbeat(DispatcherQueue queue)
    {
        _timer = queue.CreateTimer();
        _timer.Interval = _interval;
        _timer.Tick += (_, _) => Beat?.Invoke();
    }

    /// <summary>Toca leer.</summary>
    public event Action? Beat;

    /// <summary>La ventana dejó de verse.</summary>
    public event Action? Paused;

    public bool IsRunning => _timer.IsRunning;

    public async void Start()
    {
        if (IsRunning) return;

        _timer.Start();
        await BeatTwiceAsync();
    }

    public void Stop()
    {
        if (!IsRunning) return;

        _timer.Stop();
        Paused?.Invoke();
    }

    /// <summary>Dos lecturas seguidas: los porcentajes salen de comparar dos, y no hay que esperar al siguiente latido.</summary>
    private async Task BeatTwiceAsync()
    {
        Beat?.Invoke();
        await Task.Delay(500);
        if (IsRunning) Beat?.Invoke();
    }
}
