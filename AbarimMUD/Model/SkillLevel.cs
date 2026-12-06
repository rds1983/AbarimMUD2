namespace AbarimMUD.Model;

/// <summary>
/// One level of a skill: the modifiers it grants while the skill is trained to that level.
/// </summary>
public sealed class SkillLevel
{
	/// <summary>
	/// Modifiers added by this skill level, keyed by what they modify. These stack with
	/// whatever the creature already has.
	/// </summary>
	public Dictionary<ModifierType, int> Modifiers { get; set; } = new();
}
