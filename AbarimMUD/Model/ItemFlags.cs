namespace AbarimMUD.Model;

/// <summary>Special properties of an item.</summary>
[Flags]
public enum ItemFlags
{
	None = 0,

	/// <summary>
	/// The weapon can be used for a stab attack. Only meaningful on weapons.
	/// </summary>
	Stab = 1,
}
