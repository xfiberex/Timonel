using static Timonel.Core.Text.Texts;

namespace Timonel.Core.Storage;

/// <summary>Un archivo de datos, con el nombre que tiene para el usuario.</summary>
/// <param name="Name">Cómo se llama en una frase: «los ajustes».</param>
/// <param name="File">El archivo.</param>
/// <param name="WhenLost">Qué más hay que saber si no se pudo leer o estaba dañado.</param>
public sealed record DataSource(string Name, IDataFile File, string WhenLost = "");

/// <summary>Lo que hay que contar de los archivos de datos: lo que no se leyó al abrir y lo que no se está pudiendo guardar.</summary>
public sealed class DataReport
{
    private readonly Lock _lock = new();
    private readonly DataSource[] _sources;
    private readonly HashSet<DataSource> _unsaved = [];

    /// <param name="sources">Los archivos, ya leídos.</param>
    public DataReport(params DataSource[] sources)
    {
        _sources = sources;
        foreach (DataSource source in sources) source.File.Saved += saved => OnSaved(source, saved);
    }

    /// <summary>El texto ha cambiado, y si es porque algo ha dejado de guardarse. Llega en cualquier hilo.</summary>
    public event Action<bool>? Changed;

    /// <summary>Lo que hay que contar, o vacío si todo va bien.</summary>
    public string Text
    {
        get
        {
            var lines = new List<string>();
            DataSource[] unreadable = [.. _sources.Where(s => s.File.IsUnreadable)], unsaved;
            lock (_lock) unsaved = [.. _sources.Where(_unsaved.Contains)];
            if (unreadable.Length > 0)
            {
                lines.Add(T(
                    $"No se ha podido leer: {Names(unreadable)}. Lo guardado sigue intacto, pero lo que cambies ahí ahora no se guardará. Para arreglarlo, cierra Timonel del todo y vuelve a abrirlo.",
                    $"Couldn’t read: {Names(unreadable)}. What was saved is still intact, but changes you make there now won’t be saved. To fix it, close Timonel completely and open it again."));
            }

            foreach (DataSource source in _sources)
            {
                if (source.File.DamagedCopy is { } copy)
                    lines.Add(T($"Se ha empezado de cero con {source.Name}: el archivo estaba dañado. El anterior quedó en {copy}", $"Starting from scratch with {source.Name}: the file was damaged. The old one is in {copy}"));
            }

            lines.AddRange(_sources.Where(s => s.WhenLost.Length > 0 && (s.File.IsUnreadable || s.File.DamagedCopy is not null)).Select(s => s.WhenLost));
            if (unsaved.Length > 0)
            {
                lines.Add(T(
                    $"No se ha podido guardar: {Names(unsaved)}. Se volverá a intentar con el próximo cambio, y si cierras Timonel antes se perderá. Comprueba que quede sitio en el disco.",
                    $"Couldn’t save: {Names(unsaved)}. Timonel will try again with the next change, and it will be lost if you close Timonel before that. Check that there’s space left on the disk."));
            }

            return string.Join(Environment.NewLine, lines);
        }
    }

    private static string Names(DataSource[] sources) => List([.. sources.Select(s => s.Name)]);

    private void OnSaved(DataSource source, bool saved)
    {
        bool isNew;
        lock (_lock) isNew = saved ? _unsaved.Remove(source) : _unsaved.Add(source);
        if (isNew) Changed?.Invoke(!saved);
    }
}
