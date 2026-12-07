using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes an <see cref="Ability"/> reference as just its id. Deserializing produces a
/// stub holding only the id, which <see cref="Model.Game"/> later resolves to the real one.
/// </summary>
public sealed class AbilityRefConverter : JsonConverter<Ability>
{
	public override Ability? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id)
			? null
			: new Ability { Id = id };
	}

	public override void Write(Utf8JsonWriter writer, Ability value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Id);
	}
}
