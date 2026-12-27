namespace Timonel.Core.Monitoring;

/// <summary>
/// Lee el equipo y guarda las últimas muestras. Lo comparten Inicio y Rendimiento, para que las gráficas ya tengan
/// historia al abrirlas. Quien lo usa decide cada cuánto se refresca.
/// </summary>
public sealed class SystemMonitor(ISystemReader reader)
{
    /// <summary>Muestras que se conservan: dos minutos con una lectura cada dos segundos.</summary>
    public const int Capacity = 60;

    private readonly List<SystemSample> _history = new(Capacity + 1);
    private SystemReading? _previous;
    private bool _isReading;

    /// <summary>Hay una lectura nueva, o la última falló. Llega en el mismo hilo que llamó a <see cref="RefreshAsync"/>.</summary>
    public event Action? Updated;

    /// <summary>Las últimas muestras, de la más antigua a la más reciente.</summary>
    public IReadOnlyList<SystemSample> History => _history;

    /// <summary>La última lectura buena.</summary>
    public SystemReading? Latest { get; private set; }

    /// <summary>Si la última lectura falló. Se conservan los valores anteriores.</summary>
    public bool HasError { get; private set; }

    /// <summary>
    /// Toma una lectura en segundo plano. Si la anterior sigue en marcha, no hace nada: con el disco ocupado, las
    /// peticiones se acumularían.
    /// </summary>
    public async Task RefreshAsync()
    {
        if (_isReading) return;

        _isReading = true;
        try
        {
            SystemReading reading = await Task.Run(reader.Read);
            Add(SystemSample.Between(_previous, reading));
            _previous = Latest = reading;
            HasError = false;
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception)
        {
            HasError = true;
        }
        finally
        {
            _isReading = false;
        }

        Updated?.Invoke();
    }

    /// <summary>
    /// La ventana dejó de verse. Se olvida la lectura previa, para no promediar el rato sin mirar, y se deja un hueco en
    /// la historia, para no unir con una línea dos momentos separados.
    /// </summary>
    public void Pause()
    {
        _previous = null;
        if (_history.Count > 0 && _history[^1] != default) Add(default);
    }

    private void Add(SystemSample sample)
    {
        _history.Add(sample);
        if (_history.Count > Capacity) _history.RemoveAt(0);
    }
}
