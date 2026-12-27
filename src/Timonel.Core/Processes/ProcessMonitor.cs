namespace Timonel.Core.Processes;

/// <summary>
/// La única lectura de procesos de la app. La comparten la página Procesos, el Zombie Finder, el Auto-Kill y el atajo.
/// </summary>
public sealed class ProcessMonitor(IProcessReader reader, int processors)
{
    private ProcessReading? _previous;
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
    public void Pause() => _previous = null;

    private async Task ReadAsync()
    {
        try
        {
            ProcessReading reading = await Task.Run(reader.Read);
            Processes = ProcessUsage.Between(_previous, reading, processors);
            Timestamp = reading.Timestamp;
            _previous = reading;
            HasError = false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            HasError = true;
        }

        Updated?.Invoke();
    }
}
