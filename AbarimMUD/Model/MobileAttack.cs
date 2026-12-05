namespace AbarimMUD.Model;

/// <summary>
/// One entry in a mobile's attack list. Identical attacks are stored once, with
/// <see cref="Count"/> recording how many times the mobile makes that attack.
/// </summary>
public sealed class MobileAttack
{
	public AttackType AttackType { get; set; }

	public int AttackBonus { get; set; }

	public int Penetration { get; set; }

	public int MinimumDamage { get; set; }

	public int MaximumDamage { get; set; }

	/// <summary>How many times the mobile makes this exact attack each round.</summary>
	public int Count { get; set; } = 1;

	/// <summary>
	/// True when every field except <see cref="Count"/> matches, so the two attacks can
	/// be grouped together.
	/// </summary>
	public bool HasSameValues(MobileAttack other) =>
		other is not null &&
		AttackType == other.AttackType &&
		AttackBonus == other.AttackBonus &&
		Penetration == other.Penetration &&
		MinimumDamage == other.MinimumDamage &&
		MaximumDamage == other.MaximumDamage;
}
