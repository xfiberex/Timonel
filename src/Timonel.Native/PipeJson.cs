using System.Text.Json.Serialization;

namespace Timonel.Native;

/// <summary>Lo que se cuentan Timonel y su proceso elevado por la tubería. El código que lo lee y lo escribe se genera al compilar.</summary>
[JsonSerializable(typeof(WorkerMessage))]
[JsonSerializable(typeof(MeterMessage))]
internal sealed partial class PipeJson : JsonSerializerContext;
