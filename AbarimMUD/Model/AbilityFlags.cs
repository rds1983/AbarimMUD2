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
}
