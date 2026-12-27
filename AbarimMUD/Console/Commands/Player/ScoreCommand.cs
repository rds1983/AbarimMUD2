using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Shows a summary of the player's character: name, class, level, experience, sex, role,
/// the current and maximum attributes with their regeneration per minute, and account details.
/// </summary>
public sealed class ScoreCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "score" };

	public override string Usage => "score";

	public override string Description => "show your character summary";

	protected override void InternalExecute(CommandContext context)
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

		var experience = LongJsonConverter.Format(player.Experience);
		if (game.TryGetLevelCost(player.Level + 1, out var nextLevelCost))
			experience += $"/{LongJsonConverter.Format(nextLevelCost.Experience)}";
		context.WriteLine(
			$" {context.Color("Experience: ", Ansi.Gray)}{experience}");

		context.WriteLine(
			$" {context.Color("Skill points: ", Ansi.Gray)}{player.SkillPoints}");

		context.WriteLine(
			$" {context.Color("Gold: ", Ansi.Gray)}{LongJsonConverter.Format(player.Gold)}");

		context.WriteLine(string.Empty);

		context.WriteLine(context.Color("Attributes", Ansi.BoldCyan));
		// Regeneration is faster out of combat; show the rate that currently applies.
		var regenMultiplier = Regeneration.Multiplier(player, settings);
		var stats = player.CreatureStats;
		WriteAttribute(context, "Hit points", "hp",
			player.CurrentHitpoints, player.MaxHitpoints,
			Regeneration.PerMinute(stats.NaturalHitpoints,
				stats.HitpointsRegenPercent, stats.HitpointsRegenAbsolute,
				stats.HitpointsRegenAbsolute2, regenMultiplier));
		WriteAttribute(context, "Mana", "ma",
			player.CurrentMana, player.MaxMana,
			Regeneration.PerMinute(stats.NaturalMana,
				stats.ManaRegenPercent, stats.ManaRegenAbsolute,
				stats.ManaRegenAbsolute2, regenMultiplier));
		WriteAttribute(context, "Moves", "mv",
			player.CurrentMoves, player.MaxMoves,
			Regeneration.PerMinute(stats.NaturalMoves,
				stats.MovesRegenPercent, stats.MovesRegenAbsolute,
				stats.MovesRegenAbsolute2, regenMultiplier));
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
						$"  {context.Color($"(+{attack.AttackBonus} hit)", Ansi.Green)}");
				}
			}
		}

		context.WriteLine(string.Empty);

		if (player.TemporaryAffects.Count > 0)
		{
			context.WriteLine(context.Color("Affects", Ansi.BoldCyan));
			var now = DateTime.UtcNow;
			foreach (var temporaryAffect in player.TemporaryAffects.Values
				.OrderBy(a => a.AbilityPower.Ability.Name, StringComparer.OrdinalIgnoreCase))
			{
				var ability = temporaryAffect.AbilityPower.Ability;
				var left = Math.Max(
					0,
					(ability.Affects?.DurationInSeconds ?? 0)
					- (int)(now - temporaryAffect.Started).TotalSeconds);
				context.WriteLine(
					$" {context.Color(ability.Name, Ansi.BoldYellow)}" +
					$" {context.Color($"({left}s)", Ansi.Green)}");
			}

			context.WriteLine(string.Empty);
		}

		context.WriteLine(
			$" {context.Color("Fight skill: ", Ansi.Gray)}" +
			(player.FightSkill is { } fightSkill
				? context.Color(fightSkill.Name, Ansi.BoldYellow)
				: "none"));

		if (!string.IsNullOrWhiteSpace(player.StabWeapon))
		{
			var stabWeapon = AbilityHelper.FindStabWeapon(
				player,
				player.StabWeapon,
				out var isWielded);
			var stabText = stabWeapon is null
				? $"{player.StabWeapon} (not found)"
				: stabWeapon.Name + (isWielded ? " (wielded)" : string.Empty);
			context.WriteLine(
				$" {context.Color("Stab weapon: ", Ansi.Gray)}" +
				context.Color(stabText, Ansi.BoldYellow));
		}

		context.WriteLine(string.Empty);

		context.WriteLine(context.Color("Account", Ansi.BoldCyan));
		context.WriteLine($" {context.Color("Name: ", Ansi.Gray)}{account.Name}");
		context.WriteLine(
			$" {context.Color("Created: ", Ansi.Gray)}{account.CreationDateTime:yyyy-MM-dd HH:mm} UTC");
		context.WriteLine(
			$" {context.Color("Last login: ", Ansi.Gray)}" +
			(account.LastLoginDateTime is { } login ? $"{login:yyyy-MM-dd HH:mm} UTC" : "never"));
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
}
