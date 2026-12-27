using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes an <see cref="AbilityPower"/> as <c>"abilityId:power"</c>. Deserializing
/// produces an ability stub holding only its id, which <see cref="Model.Game"/> resolves.
/// </summary>
public sealed class AbilityPowerRefConverter : JsonConverter<AbilityPower>
{
	public override AbilityPower? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var text = reader.GetString();
		if (string.IsNullOrWhiteSpace(text))
			return null;

		var parts = text.Split(':');
		if (parts.Length > 2 || string.IsNullOrWhiteSpace(parts[0]))
			throw new JsonException($"Invalid ability reference '{text}'.");

		var power = 0;
		if (parts.Length == 2 && !int.TryParse(parts[1], out power))
			throw new JsonException($"Invalid ability power in '{text}'.");

		return new AbilityPower
		{
			Ability = new Ability { Id = parts[0] },
			Power = power,
		};
	}

	public override void Write(
		Utf8JsonWriter writer,
		AbilityPower value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Power == 0
			? value.Ability.Id
			: $"{value.Ability.Id}:{value.Power}");
	}
}
