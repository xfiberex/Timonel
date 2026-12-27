using System.Text.Encodings.Web;
using System.Text.Json;

namespace Timonel.Core.Storage;

/// <summary>Un archivo JSON con los datos de la app. Un fallo de disco no lanza: se sigue con lo que hay en memoria.</summary>
public sealed class JsonFile<T>(string path) where T : new()
{
    // Sin escapar los acentos: el archivo se puede leer y editar a mano, y nunca acaba en una página web.
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Lee el archivo. Si está dañado, lo aparta con la extensión <c>.bad</c> y empieza de cero.</summary>
    public T Load()
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), _options) ?? new T() : new T();
        }
        catch (JsonException)
        {
            TryDo(() => File.Move(path, path + ".bad", overwrite: true));
            return new T();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new T();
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
    public bool SaveText(string text) => TryDo(() =>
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
