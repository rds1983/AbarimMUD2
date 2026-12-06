using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="Skill"/> reference as just its id. Deserializing produces a stub
/// holding only the id, which <see cref="Model.Game"/> later resolves to the real skill.
/// </summary>
public sealed class SkillRefConverter : JsonConverter<Skill>
{
	public override Skill? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var id = reader.GetString();
		return string.IsNullOrWhiteSpace(id) ? null : new Skill { Id = id };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Skill value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Id);
	}
}
