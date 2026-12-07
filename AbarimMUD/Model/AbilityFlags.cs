namespace AbarimMUD.Model;

/// <summary>Flags describing what an ability does.</summary>
[Flags]
public enum AbilityFlags
{
	None = 0,

	/// <summary>The ability attacks a target.</summary>
	Offensive = 1,

	/// <summary>The ability may be selected as the automatic fight skill.</summary>
	FightSkill = 2,

	/// <summary>The ability only works on a target at full hit points.</summary>
	TargetFullHp = 4,

	/// <summary>The ability only works on a target that is not fighting.</summary>
	NotFighting = 8,

	/// <summary>The ability strikes with the wielder's stab-capable weapon, dealing power blows.</summary>
	Stab = 16,
}
