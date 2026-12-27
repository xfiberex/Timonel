using Timonel.Core.Storage;

namespace Timonel.Core.Processes;

/// <summary>Un cierre hecho desde Timonel.</summary>
public sealed record CloseRecord(DateTimeOffset When, string Name, string ImageName, int Count, IReadOnlyList<int> Ports);

/// <summary>Los últimos cierres, guardados en disco. Se puede usar desde varios hilos.</summary>
public sealed class CloseHistory
{
    /// <summary>Cierres que se conservan.</summary>
    public const int Capacity = 200;

    private readonly Lock _lock = new();
    private readonly JsonFile<List<CloseRecord>> _file;
    private readonly List<CloseRecord> _records;

    public CloseHistory(JsonFile<List<CloseRecord>> file)
    {
        _file = file;
        _records = file.Load();
    }

    /// <summary>Copia de los cierres, del más reciente al más antiguo.</summary>
    public IReadOnlyList<CloseRecord> Records
    {
        get
        {
            lock (_lock) return [.. _records];
        }
    }

    /// <summary>Anota un cierre.</summary>
    public void Add(CloseRecord record)
    {
        lock (_lock)
        {
            _records.Insert(0, record);
            if (_records.Count > Capacity) _records.RemoveRange(Capacity, _records.Count - Capacity);
            _file.Save(_records);
        }
    }

    /// <summary>Borra todo el historial.</summary>
    public void Clear()
    {
        lock (_lock)
        {
            _records.Clear();
            _file.Save(_records);
        }
    }
}
