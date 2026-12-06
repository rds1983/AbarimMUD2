using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a list of <see cref="Skill"/> references as an array of ids. Deserializing
/// produces stubs holding only their ids, which <see cref="Model.Game"/> later resolves to
/// the real skills.
/// </summary>
public sealed class SkillRefListConverter : JsonConverter<List<Skill>>
{
	public override List<Skill>? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		if (reader.TokenType != JsonTokenType.StartArray)
			throw new JsonException("Expected an array of skill ids.");

		var skills = new List<Skill>();
		while (reader.Read())
		{
			if (reader.TokenType == JsonTokenType.EndArray)
				return skills;

			var id = reader.GetString();
			if (!string.IsNullOrWhiteSpace(id))
				skills.Add(new Skill { Id = id });
		}

		throw new JsonException("Unexpected end of skill id array.");
	}

	public override void Write(
		Utf8JsonWriter writer,
		List<Skill> value,
		JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (var skill in value)
			writer.WriteStringValue(skill.Id);
		writer.WriteEndArray();
	}
}
