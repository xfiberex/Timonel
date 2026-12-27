using Timonel.Core.Storage;

namespace Timonel.Core.Programs;

/// <summary>Una actualización hecha desde Timonel.</summary>
/// <param name="When">Cuándo terminó.</param>
/// <param name="Name">El programa.</param>
/// <param name="From">La versión que había.</param>
/// <param name="To">La versión que se instaló o se intentó.</param>
/// <param name="Problem">Por qué falló, o <c>null</c> si fue bien.</param>
public sealed record UpdateRecord(DateTimeOffset When, string Name, string From, string To, string? Problem);

/// <summary>Las últimas actualizaciones, guardadas en disco. Solo se usa desde el hilo de la interfaz.</summary>
public sealed class UpdateHistory(JsonFile<List<UpdateRecord>> file)
{
    /// <summary>Actualizaciones que se conservan.</summary>
    public const int Capacity = 300;

    private readonly List<UpdateRecord> _records = file.Load();

    /// <summary>De la más reciente a la más antigua.</summary>
    public IReadOnlyList<UpdateRecord> Records => _records;

    public void Add(UpdateRecord record)
    {
        _records.Insert(0, record);
        if (_records.Count > Capacity) _records.RemoveRange(Capacity, _records.Count - Capacity);
        file.Save(_records);
    }

    public void Clear()
    {
        _records.Clear();
        file.Save(_records);
    }
}
