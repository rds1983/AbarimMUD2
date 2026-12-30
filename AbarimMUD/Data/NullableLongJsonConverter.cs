using System.Text.Json;
using System.Text.Json.Serialization;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a nullable 64-bit integer using the same comma-separated string format as
/// <see cref="LongJsonConverter"/>, writing <c>null</c> when the value is absent.
/// </summary>
public sealed class NullableLongJsonConverter : JsonConverter<long?>
{
	public override long? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options) =>
		reader.TokenType == JsonTokenType.Null
			? null
			: LongJsonConverter.ReadLong(ref reader);

	public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
	{
		if (value is null)
			writer.WriteNullValue();
		else
			writer.WriteStringValue(LongJsonConverter.Format(value.Value));
	}
}
