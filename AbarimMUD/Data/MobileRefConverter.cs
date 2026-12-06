using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="Mobile"/> reference as just its id. Deserializing produces a
/// stub holding only the id, which <see cref="Model.Game"/> later resolves to the real
/// mobile. Applied to reference properties only, never to the mobile definition itself.
/// </summary>
public sealed class MobileRefConverter : JsonConverter<Mobile>
{
	public override Mobile? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id)
			? null
			: new Mobile { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Mobile value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Id);
	}
}
