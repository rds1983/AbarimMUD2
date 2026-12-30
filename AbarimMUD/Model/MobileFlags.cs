namespace AbarimMUD.Model;

/// <summary>Behavior flags for mobiles.</summary>
[Flags]
public enum MobileFlags
{
	None = 0,

	/// <summary>The mobile stays in its room instead of wandering.</summary>
	Sentinel = 1,

	/// <summary>The mobile can enchant equipment for players.</summary>
	Enchanter = 2,

	/// <summary>The mobile heals hurt players in its room.</summary>
	Healer = 4,
}
