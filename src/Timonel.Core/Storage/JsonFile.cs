using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace Timonel.Core.Storage;

/// <summary>Cómo fue la lectura de un archivo de datos, para poder contarlo.</summary>
public interface IDataFile
{
    /// <summary>No se pudo leer: lo que hay en disco no se toca hasta que se vuelva a abrir la app.</summary>
    bool IsUnreadable { get; }

    /// <summary>Dónde quedó el archivo que estaba dañado, o <c>null</c> si no lo estaba.</summary>
    string? DamagedCopy { get; }

    /// <summary>Se ha intentado guardar, y si se pudo. Llega en el hilo que guardaba.</summary>
    event Action<bool>? Saved;
}

/// <summary>Un archivo JSON con los datos de la app. Un fallo de disco no lanza: se sigue con lo que hay en memoria.</summary>
/// <param name="path">Dónde está.</param>
/// <param name="pause">Cómo esperar entre dos intentos. Solo lo cambian las pruebas.</param>
public sealed class JsonFile<T>(string path, Action<TimeSpan>? pause = null) : IDataFile where T : new()
{
    // Otro programa suele soltar el archivo enseguida. Al arrancar se leen cuatro en el hilo de la interfaz: con todos
    // cogidos, la espera no llega a medio segundo.
    private static readonly int[] _waits = [10, 20, 40, 50];

    private static readonly JsonTypeInfo<T> _type = StoreJson.Readable.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>
        ?? throw new NotSupportedException(typeof(T).FullName);

    public bool IsUnreadable { get; private set; }

    public string? DamagedCopy { get; private set; }

    /// <inheritdoc />
    public event Action<bool>? Saved;

    /// <summary>
    /// Lee el archivo. Si está dañado, lo aparta con la extensión <c>.bad</c> y empieza de cero. Si no se deja leer ni
    /// insistiendo, devuelve uno vacío y ya no guarda nada: lo pisaría.
    /// </summary>
    public T Load()
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return File.Exists(path) ? Read(File.ReadAllText(path)) : new T();
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                // Si no se puede apartar, el siguiente guardado se lo llevaría por delante.
                if (TryDo(() => File.Move(path, path + ".bad", overwrite: true))) DamagedCopy = path + ".bad";
                else IsUnreadable = true;
                return new T();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == _waits.Length)
                {
                    IsUnreadable = true;
                    return new T();
                }

                (pause ?? Thread.Sleep)(TimeSpan.FromMilliseconds(_waits[attempt]));
            }
        }
    }

    /// <summary>
    /// Guarda en un archivo aparte y lo cambia por el bueno, para que un corte a medias no deje uno roto. Devuelve si se
    /// pudo.
    /// </summary>
    public bool Save(T value) => SaveText(Serialize(value));

    /// <summary>El texto que se guardaría, para poder escribirlo después desde otro hilo.</summary>
    public string Serialize(T value) => JsonSerializer.Serialize(value, _type);

    /// <summary>Guarda un texto que salió de <see cref="Serialize"/>.</summary>
    public bool SaveText(string text)
    {
        // De esto ya se avisó al abrir.
        if (IsUnreadable) return false;

        bool saved = TryDo(() =>
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            string temporary = path + ".tmp";
            using (FileStream file = File.Create(temporary))
            {
                file.Write(Encoding.UTF8.GetBytes(text));

                // Hasta el disco antes del cambio de nombre: si se va la luz, Windows podría conservar el nombre nuevo sin su contenido.
                file.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
        });
        Saved?.Invoke(saved);
        return saved;
    }

    /// <summary>
    /// Entiende el texto, sin los <c>null</c> que alguien haya puesto a mano: un ajuste se queda como de fábrica, y de una lista se quita
    /// ese elemento, en lugar de perder el archivo entero.
    /// </summary>
    private static T Read(string text)
    {
        JsonNode? root = JsonNode.Parse(text);
        Clean(root, dropsProperties: root is JsonObject);
        return root is null ? new T() : root.Deserialize(_type) ?? new T();
    }

    /// <param name="node">Por dónde se va.</param>
    /// <param name="dropsProperties">Si se quitan también las propiedades: en un registro de historial, faltar no es estar como de fábrica.</param>
    private static void Clean(JsonNode? node, bool dropsProperties)
    {
        if (node is JsonArray list)
        {
            list.RemoveAll(item => item is null);
            foreach (JsonNode? item in list) Clean(item, dropsProperties);
        }
        else if (node is JsonObject item)
        {
            foreach ((string name, JsonNode? value) in item.ToList())
            {
                if (value is null && dropsProperties) item.Remove(name);
                else Clean(value, dropsProperties);
            }
        }
    }

    /// <summary>Insiste igual que la lectura: basta con que otro programa esté leyendo el archivo para que Windows no deje cambiarlo.</summary>
    private bool TryDo(Action action)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == _waits.Length) return false;
                (pause ?? Thread.Sleep)(TimeSpan.FromMilliseconds(_waits[attempt]));
            }
        }
    }
}
