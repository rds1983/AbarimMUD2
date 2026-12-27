namespace AbarimMUD.Model;

/// <summary>Behavior flags for mobiles.</summary>
[Flags]
public enum MobileFlags
{
	None = 0,

	/// <summary>The mobile stays in its room instead of wandering.</summary>
	Sentinel = 1,

	/// <summary>The mobile attacks ordinary players who enter its room.</summary>
	Aggressive = 2,
}
