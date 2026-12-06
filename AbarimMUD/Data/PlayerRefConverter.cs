using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="Player"/> reference as just its name. Deserializing produces a
/// stub holding only the name, which the loader resolves to the real player.
/// </summary>
public sealed class PlayerRefConverter : JsonConverter<Player>
{
	public override Player? Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.Null)
			return null;

		var name = reader.GetString();
		return string.IsNullOrWhiteSpace(name)
			? null
			: new Player { Name = name };
	}

	public override void Write(
		Utf8JsonWriter writer,
		Player value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Name);
	}
}
