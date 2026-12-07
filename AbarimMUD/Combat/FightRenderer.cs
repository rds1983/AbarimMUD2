using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Renders <see cref="FightEvent"/>s into colourised text from a particular viewer's point
/// of view: the attacker reads "you slash", the victim reads "{name} slashes you", and any
/// other creature present reads the third-person "{name} slashes {target}".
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
		var verb = fightEvent.AttackType.ToString().ToLowerInvariant();
		var verbThird = ThirdPerson(verb);

		switch (fightEvent.Kind)
		{
			case FightEventKind.Miss:
				return isAttacker
					? $"You miss {Paint(defender, Console.Ansi.Yellow)}."
					: isDefender
						? $"{Paint(attacker, Console.Ansi.BoldYellow)} misses you."
						: $"{Paint(attacker, Console.Ansi.BoldYellow)} misses {Paint(defender, Console.Ansi.Yellow)}.";

			case FightEventKind.Hit:
				return isAttacker
					? $"You {Paint(verb, Console.Ansi.Gray)} {Paint(defender, Console.Ansi.Yellow)} for {Paint(fightEvent.Damage.ToString(), Console.Ansi.BoldGreen)} damage."
					: isDefender
						? $"{Paint(attacker, Console.Ansi.BoldYellow)} {Paint(verbThird, Console.Ansi.Gray)} you for {Paint(fightEvent.Damage.ToString(), Console.Ansi.BoldRed)} damage."
						: $"{Paint(attacker, Console.Ansi.BoldYellow)} {Paint(verbThird, Console.Ansi.Gray)} {Paint(defender, Console.Ansi.Yellow)} for {Paint(fightEvent.Damage.ToString(), Console.Ansi.Red)} damage.";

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
	/// Turns an attack verb into its third-person singular form: "slash" becomes "slashes",
	/// "bite" becomes "bites", "punch" becomes "punches".
	/// </summary>
	private static string ThirdPerson(string verb)
	{
		var addEs = verb.EndsWith("s", StringComparison.Ordinal)
			|| verb.EndsWith("x", StringComparison.Ordinal)
			|| verb.EndsWith("z", StringComparison.Ordinal)
			|| verb.EndsWith("ch", StringComparison.Ordinal)
			|| verb.EndsWith("sh", StringComparison.Ordinal)
			|| verb.EndsWith("o", StringComparison.Ordinal);

		return addEs ? verb + "es" : verb + "s";
	}
}
