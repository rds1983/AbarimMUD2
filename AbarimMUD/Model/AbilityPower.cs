namespace AbarimMUD.Model;

/// <summary>
/// An ability together with its power (for example a potion's <c>potionOfHealing:60</c>).
/// Its <see cref="Ability"/> starts as an id stub when loaded and is resolved by
/// <see cref="Game"/>.
/// </summary>
public sealed class AbilityPower
{
	public AbilityPower()
	{
	}

	public AbilityPower(Ability ability, int power = 0)
	{
		Ability = ability ?? throw new ArgumentNullException(nameof(ability));
		Power = power;
	}

	public Ability Ability { get; set; } = new();

	public int Power { get; set; }
}
