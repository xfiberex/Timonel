using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Timonel.Core.Processes;
using Timonel.Core.Programs;
using Timonel.Core.Services;

namespace Timonel.Core.Storage;

/// <summary>
/// Lo que se puede guardar con <see cref="JsonFile{T}"/>. El código que lo lee y lo escribe se genera al compilar: en la app
/// publicada, que es nativa, no se puede averiguar en marcha.
/// </summary>
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(List<CloseRecord>))]
[JsonSerializable(typeof(List<ServiceChange>))]
[JsonSerializable(typeof(List<UpdateRecord>))]
internal sealed partial class StoreJson : JsonSerializerContext
{
    // Sin escapar los acentos: el archivo se puede leer y editar a mano, y nunca acaba en una página web.
    public static StoreJson Readable { get; } = new(new JsonSerializerOptions
    {
        WriteIndented = true,

        // Lo que en el código no puede faltar tampoco puede faltar en el archivo. Sin esto se leería un null, y fallaría más tarde.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });
}
