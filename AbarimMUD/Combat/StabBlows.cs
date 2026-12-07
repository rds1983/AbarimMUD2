using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>Shared helpers for stab-type abilities that deal several weapon blows.</summary>
public static class StabBlows
{
	/// <summary>Total damage of <paramref name="power"/> weapon blows against <paramref name="target"/>.</summary>
	public static int Calculate(Attack attack, Creature target, int power)
	{
		ArgumentNullException.ThrowIfNull(attack);
		ArgumentNullException.ThrowIfNull(target);

		var reduction = Math.Max(0, target.CreatureStats.DamageReduction - attack.Penetration);
		var total = 0;
		for (var blow = 0; blow < power; blow++)
		{
			var baseDamage = Random.Shared.Next(attack.MinimumDamage, attack.MaximumDamage + 1);
			total += (int)Math.Round(baseDamage * (100 - reduction) / 100.0, MidpointRounding.ToEven);
		}

		return total;
	}

	/// <summary>True when the player wields a weapon that can stab.</summary>
	public static bool HasStabWeapon(Player player) =>
		player.Equipment.Weapon?.Definition is { } weapon
		&& (weapon.Flags & ItemFlags.Stab) != 0;
}
