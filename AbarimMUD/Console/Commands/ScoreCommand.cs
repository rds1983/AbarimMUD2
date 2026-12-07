using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Shows a summary of the player's character: name, class, level, sex, role, the current
/// and maximum attributes with their regeneration per minute, and account details.
/// </summary>
public sealed class ScoreCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "score" };

	public override string Usage => "score";

	public override string Description => "show your character summary";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players have a score.", Ansi.Red));
			return;
		}

		var game = context.Game;
		var settings = game.Settings;
		var account = player.Account;

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color(player.Name, Ansi.BoldCyan));
		context.WriteLine(
			$" {context.Color(player.Class.Name, Ansi.BoldYellow)}, level {player.Level}" +
			$" ({player.Sex.ToString().ToLowerInvariant()}, {player.Role.ToString().ToLowerInvariant()})");
		context.WriteLine(string.Empty);

		context.WriteLine(context.Color("Attributes", Ansi.BoldCyan));
		WriteAttribute(context, "Hit points", "hp",
			player.CurrentHitpoints, player.MaxHitpoints,
			RegenPerMinute(player.NaturalHitpoints, settings.HitpointsRegenPercentPerMinute));
		WriteAttribute(context, "Mana", "ma",
			player.CurrentMana, player.MaxMana,
			RegenPerMinute(player.NaturalMana, settings.ManaRegenPercentPerMinute));
		WriteAttribute(context, "Moves", "mv",
			player.CurrentMoves, player.MaxMoves,
			RegenPerMinute(player.NaturalMoves, settings.MovesRegenPercentPerMinute));
		context.WriteLine(
			$" {context.Color("Armor class: ", Ansi.Gray)}{player.CreatureStats.ArmorClass}");
		context.WriteLine(
			$" {context.Color("Damage reduction: ", Ansi.Gray)}{player.CreatureStats.DamageReduction}%");
		context.WriteLine(string.Empty);

		context.WriteLine(context.Color("Attacks", Ansi.BoldCyan));
		if (player.CreatureStats.Attacks.Count == 0)
		{
			context.WriteLine(context.Color(" You have no attacks.", Ansi.Gray));
		}
		else
		{
			// One line per attack; an attack made several times gets one line each.
			foreach (var attack in player.CreatureStats.Attacks)
			{
				for (var i = 0; i < attack.Count; i++)
				{
					context.WriteLine(
						$" {context.Color(attack.AttackType.ToString().ToLowerInvariant(), Ansi.BoldYellow)} " +
						$"{attack.MinimumDamage}-{attack.MaximumDamage}" +
						$"  {context.Color($"(+{attack.AttackBonus} hit, {attack.Penetration} pen)", Ansi.Green)}");
				}
			}
		}

		context.WriteLine(string.Empty);

		context.WriteLine(context.Color("Account", Ansi.BoldCyan));
		context.WriteLine($" {context.Color("Name: ", Ansi.Gray)}{account.Name}");
		context.WriteLine(
			$" {context.Color("Created: ", Ansi.Gray)}{account.CreationDateTime:yyyy-MM-dd HH:mm} UTC");
		context.WriteLine(
			$" {context.Color("Last login: ", Ansi.Gray)}" +
			(account.LastLoginDateTime is { } login ? $"{login:yyyy-MM-dd HH:mm} UTC" : "never"));
		context.WriteLine(string.Empty);
	}

	private static void WriteAttribute(
		CommandContext context,
		string label,
		string unit,
		int current,
		int max,
		double regenPerMinute)
	{
		context.WriteLine(
			$" {context.Color($"{label}: ", Ansi.Gray)}{current}/{max} {unit}" +
			$"  {context.Color($"(+{regenPerMinute:0.##}/min)", Ansi.Green)}");
	}

	/// <summary>
	/// How much of <paramref name="natural"/> regenerates each minute at
	/// <paramref name="percentPerMinute"/> percent.
	/// </summary>
	private static double RegenPerMinute(int natural, int percentPerMinute) =>
		natural * percentPerMinute / 100.0;
}
