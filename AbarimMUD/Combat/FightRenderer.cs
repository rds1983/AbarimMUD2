using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Combat;

/// <summary>
/// Renders <see cref="FightEvent"/>s into colourised text from a particular viewer's point
/// of view: the attacker reads "you slash", the victim reads "{name} slashes you", and any
/// other creature present reads the third-person "{name} slashes {target}". The message is
/// white; only the target's name and the damage are coloured.
/// </summary>
public static class FightRenderer
{
	public static string Render(FightEvent fightEvent, Creature viewer, bool supportsColor)
	{
		ArgumentNullException.ThrowIfNull(viewer);

		string Paint(string text, string color) => supportsColor ? Console.Ansi.Wrap(text, color) : text;
		string Plain(string text) => Paint(text, Console.Ansi.White);

		var isAttacker = ReferenceEquals(viewer, fightEvent.Attacker);
		var isDefender = ReferenceEquals(viewer, fightEvent.Defender);
		var attacker = fightEvent.Attacker.Name;
		var defender = fightEvent.Defender.Name;
		var verb = fightEvent.AttackType.ToString().ToLowerInvariant();
		var verbThird = ThirdPerson(verb);
		var defenderName = Paint(defender, Console.Ansi.Yellow);
		var damage = Paint(
			fightEvent.Damage.ToString(),
			isAttacker ? Console.Ansi.BoldGreen : Console.Ansi.Red);
		var experience = Paint(
			LongJsonConverter.Format(fightEvent.Experience),
			Console.Ansi.BoldGreen);
		var gold = Paint(
			LongJsonConverter.Format(fightEvent.Gold),
			Console.Ansi.BoldYellow);

		switch (fightEvent.Kind)
		{
			case FightEventKind.Miss:
				return isAttacker
					? Plain("You miss ") + defenderName + Plain(".")
					: isDefender
						? Plain($"{attacker} misses you.")
						: Plain($"{attacker} misses ") + defenderName + Plain(".");

			case FightEventKind.Hit:
				return isAttacker
					? Plain($"You {verb} ") + defenderName + Plain(" for ") + damage + Plain(" damage.")
					: isDefender
						? Plain($"{attacker} {verbThird} you for ") + damage + Plain(" damage.")
						: Plain($"{attacker} {verbThird} ") + defenderName + Plain(" for ") + damage + Plain(" damage.");

			case FightEventKind.Death:
				return isDefender
					? Plain($"You are dead! {attacker} has slain you.")
					: isAttacker
						? Plain("You have slain ") + defenderName + Plain("!")
						: defenderName + Plain($" is dead, slain by {attacker}.");

			case FightEventKind.Bury:
				return isAttacker
					? Plain("You bury the corpse of ") + defenderName + Plain(".")
					: isDefender
						? Plain($"{attacker} buries your corpse.")
						: Plain($"{attacker} buries the corpse of ") + defenderName + Plain(".");

			case FightEventKind.Experience:
				return isAttacker
					? Plain("You gain ") + experience + Plain(" experience.")
					: string.Empty;

			case FightEventKind.LevelUp:
				return isAttacker && fightEvent.LevelUp is { } gain
					? RenderLevelUp(gain, supportsColor)
					: string.Empty;

			case FightEventKind.Gold:
				if (isAttacker)
				{
					return Plain("You get ") + gold + Plain(" coins from the corpse of ") +
						defenderName + Plain(".");
				}

				return isDefender
					? Plain($"{attacker} gets ") + gold + Plain(" coins from your corpse.")
					: Plain($"{attacker} gets ") + gold + Plain(" coins from the corpse of ") +
						defenderName + Plain(".");

			case FightEventKind.Loot:
				if (fightEvent.LootItem is not { } lootItem)
					return string.Empty;

				var itemName = Paint(lootItem.ShortName, Console.Ansi.BoldYellow);
				if (isAttacker)
				{
					return Plain("You take ") + itemName + Plain(" from the corpse of ") +
						defenderName + Plain(".");
				}

				return isDefender
					? Plain($"{attacker} takes ") + itemName + Plain(" from your corpse.")
					: Plain($"{attacker} takes ") + itemName + Plain(" from the corpse of ") +
						defenderName + Plain(".");

			default:
				return string.Empty;
		}
	}

	/// <summary>Renders a level-up message for the player who gained the level.</summary>
	public static string RenderLevelUp(LevelUpGain gain, bool supportsColor)
	{
		string Paint(string text, string color) =>
			supportsColor ? Console.Ansi.Wrap(text, color) : text;
		string Plain(string text) => Paint(text, Console.Ansi.White);

		var hitpointsUnit = gain.Hitpoints == 1 ? "hit point" : "hit points";
		var movesUnit = gain.Moves == 1 ? "move" : "moves";
		var skillPointsUnit = gain.SkillPoints == 1 ? "skill point" : "skill points";
		return Plain("You have reached level ")
			+ Paint(LongJsonConverter.Format(gain.Level), Console.Ansi.BoldYellow)
			+ Plain("! You gain ")
			+ Paint(LongJsonConverter.Format(gain.Hitpoints), Console.Ansi.BoldGreen)
			+ Plain($" {hitpointsUnit}, ")
			+ Paint(LongJsonConverter.Format(gain.Mana), Console.Ansi.BoldGreen)
			+ Plain(" mana, ")
			+ Paint(LongJsonConverter.Format(gain.Moves), Console.Ansi.BoldGreen)
			+ Plain($" {movesUnit} and ")
			+ Paint(LongJsonConverter.Format(gain.SkillPoints), Console.Ansi.BoldGreen)
			+ Plain($" {skillPointsUnit}.");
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
