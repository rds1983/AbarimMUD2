namespace AbarimMUD.Model;

/// <summary>
/// One attack a creature can make. Identical attacks are stored once, with
/// <see cref="Count"/> recording how many times the creature makes that attack.
/// </summary>
public sealed class Attack
{
	public AttackType AttackType { get; set; }

	public int AttackBonus { get; set; }

	public int MinimumDamage { get; set; }

	public int MaximumDamage { get; set; }

	/// <summary>How many times the creature makes this exact attack each round.</summary>
	public int Count { get; set; } = 1;

	/// <summary>The attack's average base damage for one blow.</summary>
	public int AverageDamage => MinimumDamage + (MaximumDamage - MinimumDamage) / 2;

	/// <summary>
	/// True when every field except <see cref="Count"/> matches, so the two attacks can
	/// be grouped together.
	/// </summary>
	public bool HasSameValues(Attack other) =>
		other is not null &&
		AttackType == other.AttackType &&
		AttackBonus == other.AttackBonus &&
		MinimumDamage == other.MinimumDamage &&
		MaximumDamage == other.MaximumDamage;
}
