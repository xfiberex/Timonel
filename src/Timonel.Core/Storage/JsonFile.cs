using System.Text.Encodings.Web;
using System.Text.Json;

namespace Timonel.Core.Storage;

/// <summary>Cómo fue la lectura de un archivo de datos, para poder contarlo.</summary>
public interface IDataFile
{
    /// <summary>No se pudo leer: lo que hay en disco no se toca hasta que se vuelva a abrir la app.</summary>
    bool IsUnreadable { get; }

    /// <summary>Dónde quedó el archivo que estaba dañado, o <c>null</c> si no lo estaba.</summary>
    string? DamagedCopy { get; }
}

/// <summary>Un archivo JSON con los datos de la app. Un fallo de disco no lanza: se sigue con lo que hay en memoria.</summary>
/// <param name="path">Dónde está.</param>
/// <param name="pause">Cómo esperar entre dos intentos de lectura. Solo lo cambian las pruebas.</param>
public sealed class JsonFile<T>(string path, Action<TimeSpan>? pause = null) : IDataFile where T : new()
{
    // Otro programa suele soltar el archivo enseguida. Al arrancar se leen cuatro en el hilo de la interfaz: con todos
    // cogidos, la espera no llega a medio segundo.
    private static readonly int[] _waits = [10, 20, 40, 50];

    // Sin escapar los acentos: el archivo se puede leer y editar a mano, y nunca acaba en una página web.
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public bool IsUnreadable { get; private set; }

    public string? DamagedCopy { get; private set; }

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
                return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), _options) ?? new T() : new T();
            }
            catch (JsonException)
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
    public string Serialize(T value) => JsonSerializer.Serialize(value, _options);

    /// <summary>Guarda un texto que salió de <see cref="Serialize"/>.</summary>
    public bool SaveText(string text) => !IsUnreadable && TryDo(() =>
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, text);
        File.Move(temporary, path, overwrite: true);
    });

    private static bool TryDo(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
