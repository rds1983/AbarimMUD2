using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>An immediate effect an ability applies, with the range of its power.</summary>
public sealed class InstantEffect
{
	/// <summary>What the effect does.</summary>
	public InstantEffectType Type { get; set; }

	/// <summary>Inclusive range of the effect's power.</summary>
	[JsonConverter(typeof(ValueRangeJsonConverter))]
	public ValueRange Power { get; set; }

	public void Validate(string abilityId)
	{
		if (!Enum.IsDefined(Type))
			throw new GameDataException(
				$"Ability '{abilityId}' has an unknown instant effect type '{Type}'.");

		if (!Power.IsValid || Power.Max < 1)
			throw new GameDataException(
				$"Ability '{abilityId}' instant effect power must have 0 <= min <= max and max > 0 but was {Power}.");
	}
}
