using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Renders <see cref="FightEvent"/>s into colourised text from a particular viewer's point
/// of view: the attacker reads "you hit", the victim reads "hits you", and any other
/// creature present reads the third-person "hits them".
/// </summary>
public static class FightRenderer
{
	public static string Render(FightEvent fightEvent, Creature viewer, bool supportsColor)
	{
		ArgumentNullException.ThrowIfNull(viewer);

		string Paint(string text, string color) => supportsColor ? Console.Ansi.Wrap(text, color) : text;

		var isAttacker = ReferenceEquals(viewer, fightEvent.Attacker);
		var isDefender = ReferenceEquals(viewer, fightEvent.Defender);
		var attacker = fightEvent.Attacker.Name;
		var defender = fightEvent.Defender.Name;
		var attack = fightEvent.AttackType.ToString().ToLowerInvariant();
		var possessive = Possessive(fightEvent.Attacker);

		switch (fightEvent.Kind)
		{
			case FightEventKind.Miss:
				return isAttacker
					? $"You miss {Paint(defender, Console.Ansi.Yellow)} with your {Paint(attack, Console.Ansi.Gray)}."
					: isDefender
						? $"{Paint(attacker, Console.Ansi.BoldYellow)} misses you with {possessive} {Paint(attack, Console.Ansi.Gray)}."
						: $"{Paint(attacker, Console.Ansi.BoldYellow)} misses {Paint(defender, Console.Ansi.Yellow)} with {possessive} {Paint(attack, Console.Ansi.Gray)}.";

			case FightEventKind.Hit:
				return isAttacker
					? $"You hit {Paint(defender, Console.Ansi.Yellow)} with your {Paint(attack, Console.Ansi.Gray)} for {Paint(fightEvent.Damage.ToString(), Console.Ansi.BoldGreen)} damage."
					: isDefender
						? $"{Paint(attacker, Console.Ansi.BoldYellow)} hits you with {possessive} {Paint(attack, Console.Ansi.Gray)} for {Paint(fightEvent.Damage.ToString(), Console.Ansi.BoldRed)} damage."
						: $"{Paint(attacker, Console.Ansi.BoldYellow)} hits {Paint(defender, Console.Ansi.Yellow)} with {possessive} {Paint(attack, Console.Ansi.Gray)} for {Paint(fightEvent.Damage.ToString(), Console.Ansi.Red)} damage.";

			case FightEventKind.Death:
				return isDefender
					? Paint($"You are dead! {attacker} has slain you.", Console.Ansi.BoldRed)
					: isAttacker
						? Paint($"You have slain {defender}!", Console.Ansi.BoldGreen)
						: Paint($"{defender} is dead, slain by {attacker}.", Console.Ansi.Red);

			case FightEventKind.Bury:
				return isAttacker
					? Paint($"You bury the corpse of {defender}.", Console.Ansi.Gray)
					: isDefender
						? Paint($"{attacker} buries your corpse.", Console.Ansi.Gray)
						: Paint($"{attacker} buries the corpse of {defender}.", Console.Ansi.Gray);

			default:
				return string.Empty;
		}
	}

	/// <summary>
	/// The possessive pronoun for a creature: "his" or "her" for a sexed creature, "its"
	/// otherwise (animals and anything without a sex).
	/// </summary>
	private static string Possessive(Creature creature)
	{
		var sex = creature switch
		{
			Player player => player.Sex,
			MobileInstance mobile => mobile.Definition.Sex,
			_ => (Sex?)null,
		};

		return sex switch
		{
			Sex.Male => "his",
			Sex.Female => "her",
			_ => "its",
		};
	}
}
