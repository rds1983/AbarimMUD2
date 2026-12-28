namespace AbarimMUD.Model;

/// <summary>How a mobile reacts to players entering its room.</summary>
public enum AggroType
{
	/// <summary>The mobile never attacks players on its own.</summary>
	None,

	/// <summary>The mobile warns players before eventually attacking one.</summary>
	Protective,

	/// <summary>The mobile attacks eligible players immediately.</summary>
	Aggro,
}
