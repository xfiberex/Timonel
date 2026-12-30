namespace Timonel.Core.Processes;

/// <summary>
/// La única lectura de procesos de la app. La comparten la página Procesos, el Zombie Finder, el Auto-Kill y el atajo.
/// </summary>
public sealed class ProcessMonitor(IProcessReader reader, int processors)
{
    /// <summary>
    /// Lo menos que puede haber entre dos lecturas para compararlas. Windows cuenta la CPU a saltos de unos 16 ms, y la página y el
    /// Auto-Kill leen cada uno a su ritmo: con dos lecturas casi seguidas, un proceso parado parecería ocupado.
    /// </summary>
    private static readonly TimeSpan _leastGap = TimeSpan.FromMilliseconds(400);

    /// <summary>La última lectura, y aquella con la que se compara, que es la misma salvo que quede demasiado cerca.</summary>
    private ProcessReading? _last, _previous;
    private Task _current = Task.CompletedTask;

    /// <summary>Hay una lectura nueva, o la última falló. Llega en el mismo hilo que llamó a <see cref="RefreshAsync"/>.</summary>
    public event Action? Updated;

    /// <summary>Los procesos de la última lectura buena.</summary>
    public IReadOnlyList<ProcessUsage> Processes { get; private set; } = [];

    /// <summary>Momento de esa lectura.</summary>
    public TimeSpan Timestamp { get; private set; }

    public bool HasError { get; private set; }

    /// <summary>Los de desarrollo.</summary>
    public IEnumerable<ProcessUsage> Development => Processes.Where(p => p.Snapshot.Dev is not null);

    /// <summary>Lee los procesos. Si ya hay una lectura en marcha, espera a esa y no pide otra.</summary>
    public Task RefreshAsync() => _current.IsCompleted ? _current = ReadAsync() : _current;

    /// <summary>Una lectura que empieza ahora, para ver el efecto de algo que se acaba de hacer.</summary>
    public async Task RefreshAfterChangeAsync()
    {
        while (!_current.IsCompleted) await _current;
        await RefreshAsync();
    }

    /// <summary>Olvida la lectura previa, para no promediar un rato sin mirar.</summary>
    public void Pause() => _last = _previous = null;

    private async Task ReadAsync()
    {
        try
        {
            ProcessReading reading = await Task.Run(reader.Read);
            if (_last is not null && reading.Timestamp - _last.Timestamp >= _leastGap) _previous = _last;
            Processes = ProcessUsage.Between(_previous, reading, processors);
            Timestamp = reading.Timestamp;
            _last = reading;
            HasError = false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            HasError = true;
        }

        Updated?.Invoke();
    }
}
