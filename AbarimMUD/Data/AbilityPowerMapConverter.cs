using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Reads and writes a map of ability id to power as a plain JSON object such as
/// <c>{ "kick": 2 }</c>. Deserializing produces <see cref="Ability"/> stubs holding only the
/// id, which <see cref="Model.Game"/> later resolves to the real abilities.
/// </summary>
public sealed class AbilityPowerMapConverter : JsonConverter<Dictionary<Ability, int>>
{
	public override Dictionary<Ability, int>? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		if (reader.TokenType != JsonTokenType.StartObject)
			throw new JsonException("Ability map must be a JSON object.");

		var result = new Dictionary<Ability, int>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				return result;

			if (reader.TokenType != JsonTokenType.PropertyName)
				throw new JsonException("Expected an ability id property name.");

			var id = reader.GetString();
			reader.Read();
			var power = reader.GetInt32();

			if (!string.IsNullOrWhiteSpace(id))
				result[new Ability { Id = id }] = power;
		}

		throw new JsonException("Unexpected end of JSON while reading ability map.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Dictionary<Ability, int> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var (ability, power) in value)
		{
			writer.WritePropertyName(ability.Id);
			writer.WriteNumberValue(power);
		}

		writer.WriteEndObject();
	}
}
