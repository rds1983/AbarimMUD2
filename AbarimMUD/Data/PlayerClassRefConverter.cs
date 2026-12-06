using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="PlayerClass"/> reference as just its id. Deserializing produces
/// a stub holding only the id, which <see cref="Model.Game"/> later resolves to the real
/// class.
/// </summary>
public sealed class PlayerClassRefConverter : JsonConverter<PlayerClass>
{
	public override PlayerClass? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id)
			? null
			: new PlayerClass { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		PlayerClass value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Id);
	}
}
