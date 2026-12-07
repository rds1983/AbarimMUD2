using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// One level of a skill: the modifiers and abilities it grants while the skill is trained to
/// that level.
/// </summary>
public sealed class SkillLevel
{
	/// <summary>
	/// Modifiers added by this skill level, keyed by what they modify. These stack with
	/// whatever the creature already has.
	/// </summary>
	public Dictionary<ModifierType, int> Modifiers { get; set; } = new();

	/// <summary>
	/// Abilities this level grants, mapped to the power it adds to each. Written as
	/// <c>{ "kick": 2 }</c>; the ids are resolved to real abilities at load.
	/// </summary>
	[JsonConverter(typeof(AbilityPowerMapConverter))]
	public Dictionary<Ability, int> Abilities { get; set; } = new();
}

