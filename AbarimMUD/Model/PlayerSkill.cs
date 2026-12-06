using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A player's training in one skill: which skill and the level they have reached in it.
/// </summary>
public sealed class PlayerSkill
{
	public PlayerSkill(Skill skill, int level)
	{
		_skill = skill ?? throw new ArgumentNullException(nameof(skill));
		_level = level;
	}

	/// <summary>Raised when something that affects the player's stats changes.</summary>
	internal Action? Changed;

	/// <summary>
	/// The skill. Serialized as just its id; the loader resolves the stub to the real skill.
	/// </summary>
	[System.Text.Json.Serialization.JsonConverter(typeof(SkillRefConverter))]
	public Skill Skill
	{
		get => _skill;
		set
		{
			_skill = value;
			Changed?.Invoke();
		}
	}

	private Skill _skill;

	/// <summary>The level reached in this skill, at least 1.</summary>
	public int Level
	{
		get => _level;
		set
		{
			_level = value;
			Changed?.Invoke();
		}
	}

	private int _level;
}
