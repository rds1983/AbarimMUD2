using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AbarimMUD.Data;

/// <summary>
/// Serializes a 64-bit integer as a comma-separated string (for example <c>"1,234,567"</c>)
/// and reads either that form or a plain JSON number back.
/// </summary>
public sealed class LongJsonConverter : JsonConverter<long>
{
	public override long Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options) => ReadLong(ref reader);

	/// <summary>Reads a long from either a JSON number or a comma-separated string.</summary>
	public static long ReadLong(ref Utf8JsonReader reader)
	{
		if (reader.TokenType == JsonTokenType.Number)
			return reader.GetInt64();

		if (reader.TokenType != JsonTokenType.String)
			throw new JsonException($"Expected a long value but found {reader.TokenType}.");

		var text = reader.GetString();
		if (string.IsNullOrWhiteSpace(text))
			throw new JsonException("Expected a long value but found an empty string.");

		var trimmed = text.Trim();
		var negative = trimmed.StartsWith('-');
		var digits = negative ? trimmed[1..] : trimmed;
		if (digits.Length == 0)
			throw new JsonException($"Expected a long value but found \"{text}\".");

		if (digits.Contains(','))
		{
			var groups = digits.Split(',');
			if (groups[0].Length is < 1 or > 3
				|| !groups[0].All(char.IsAsciiDigit)
				|| groups.Skip(1).Any(group => group.Length != 3 || !group.All(char.IsAsciiDigit)))
			{
				throw new JsonException($"Expected a comma-formatted long value but found \"{text}\".");
			}

			digits = string.Concat(groups);
		}
		else if (!digits.All(char.IsAsciiDigit))
		{
			throw new JsonException($"Expected a long value but found \"{text}\".");
		}

		var normalized = negative ? "-" + digits : digits;
		if (!long.TryParse(normalized, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
			throw new JsonException($"Long value \"{text}\" is out of range.");

		return value;
	}

	/// <summary>Formats <paramref name="value"/> with comma thousands separators.</summary>
	public static string Format(long value) =>
		value.ToString("N0", CultureInfo.InvariantCulture);

	public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) =>
		writer.WriteStringValue(Format(value));
}
