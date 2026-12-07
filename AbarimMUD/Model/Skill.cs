using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A trainable skill definition. Stored one-per-file under <c>Data/Skills/</c>, with the
/// file named after the id (for example <c>melee.json</c>).
/// </summary>
public sealed class Skill
{
	/// <summary>Symbolic id such as <c>melee</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Display name, for example "Melee".</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>Description shown when the skill is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// The player class this skill belongs to. Serialized as just its id; the loader resolves
	/// the stub to the real class.
	/// </summary>
	[JsonConverter(typeof(PlayerClassRefConverter))]
	public PlayerClass Class { get; set; } = new();

	/// <summary>
	/// The skill's levels, one per level of training. Level 1 is the first entry.
	/// </summary>
	public List<SkillLevel> Levels { get; set; } = new();

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Skill id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Skill id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException($"Skill '{Id}' must have a name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Skill '{Id}' must have a description.");

		if (Class is null || string.IsNullOrWhiteSpace(Class.Id))
			throw new GameDataException($"Skill '{Id}' must belong to a player class.");

		if (Levels is null || Levels.Count == 0)
			throw new GameDataException($"Skill '{Id}' must have at least one level.");

		for (var i = 0; i < Levels.Count; i++)
		{
			var level = Levels[i];
			if (level is null)
				throw new GameDataException($"Skill '{Id}' level {i + 1} is null.");

			if (level.Modifiers is null)
				level.Modifiers = new();

			foreach (var (modifier, value) in level.Modifiers)
			{
				if (!Enum.IsDefined(modifier))
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} has an unknown modifier '{modifier}'.");

				if (value == 0)
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} modifier '{modifier}' must not be zero.");
			}

			if (level.Abilities is null)
				level.Abilities = new();

			foreach (var ability in level.Abilities.Keys)
			{
				if (ability is null || string.IsNullOrWhiteSpace(ability.Id))
					throw new GameDataException(
						$"Skill '{Id}' level {i + 1} has an ability with a blank id.");
			}
		}
	}
}
