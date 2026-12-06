using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a <see cref="ValueRange"/> as a compact "min-max" string, for example
/// <c>"3-7"</c>, and reads it back. A null token yields <c>null</c> for nullable usages.
/// </summary>
public sealed class ValueRangeJsonConverter : JsonConverter<ValueRange>
{
	public override ValueRange Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		var text = reader.GetString();
		var parts = text?.Split('-', StringSplitOptions.TrimEntries);
		if (parts is null
			|| parts.Length != 2
			|| !int.TryParse(parts[0], out var min)
			|| !int.TryParse(parts[1], out var max))
		{
			throw new JsonException(
				$"Expected a value range like \"3-7\" but got \"{text}\".");
		}

		return new ValueRange(min, max);
	}

	public override void Write(
		Utf8JsonWriter writer,
		ValueRange value,
		JsonSerializerOptions options)
	{
		writer.WriteStringValue($"{value.Min}-{value.Max}");
	}
}
