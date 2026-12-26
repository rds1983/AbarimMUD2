namespace AbarimMUD.Model;

/// <summary>The new level, attribute gains and skill points from one level up.</summary>
public readonly record struct LevelUpGain(
	int Level,
	int Hitpoints,
	int Mana,
	int Moves,
	int SkillPoints);
