using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Reads and writes an ability's affects map, where each modifier is either a number or the
/// word <c>"power"</c> to use the ability power account.
/// </summary>
public sealed class AffectsJsonConverter : JsonConverter<Dictionary<ModifierType, Affect>>
{
	private const string Power = "power";

	public override Dictionary<ModifierType, Affect>? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		if (reader.TokenType != JsonTokenType.StartObject)
			throw new JsonException("Affects values must be a JSON object.");

		var result = new Dictionary<ModifierType, Affect>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndObject)
				return result;

			if (reader.TokenType != JsonTokenType.PropertyName)
				throw new JsonException("Expected a modifier name property.");

			var modifierName = reader.GetString();
			if (string.IsNullOrWhiteSpace(modifierName)
				|| !Enum.TryParse<ModifierType>(modifierName, ignoreCase: true, out var modifier)
				|| !Enum.IsDefined(modifier))
			{
				throw new JsonException($"Unknown modifier '{modifierName}' in affects.");
			}

			reader.Read();
			int? value;
			if (reader.TokenType == JsonTokenType.Number)
			{
				value = reader.GetInt32();
			}
			else if (reader.TokenType == JsonTokenType.String)
			{
				var text = reader.GetString();
				if (string.Equals(text, Power, StringComparison.OrdinalIgnoreCase))
					value = null;
				else if (int.TryParse(text, out var parsed))
					value = parsed;
				else
					throw new JsonException($"Invalid affect value '{text}' for '{modifier}'.");
			}
			else
			{
				throw new JsonException($"Invalid affect value for '{modifier}'.");
			}

			result[modifier] = new Affect(modifier, value);
		}

		throw new JsonException("Unexpected end of JSON while reading affects.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		Dictionary<ModifierType, Affect> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		foreach (var (modifier, affect) in value)
		{
			writer.WritePropertyName(JsonNamingPolicy.CamelCase.ConvertName(modifier.ToString()));
			if (affect.Value is null)
				writer.WriteStringValue(Power);
			else
				writer.WriteNumberValue(affect.Value.Value);
		}

		writer.WriteEndObject();
	}
}
