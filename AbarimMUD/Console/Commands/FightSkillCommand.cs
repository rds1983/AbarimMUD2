using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Chooses the ability used automatically in fights: <c>fightskill kick</c>, or
/// <c>fightskill off</c> to clear it.
/// </summary>
public sealed class FightSkillCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "fightskill" };

	public override string Usage => "fightskill <ability>|off";

	public override string Description => "choose the ability used automatically in fights";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can set a fight skill.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(player.FightSkill is { } current
				? $"Your fight skill is {current.Name}."
				: "You have no fight skill set.");
			return;
		}

		if (string.Equals(argument, "off", StringComparison.OrdinalIgnoreCase))
		{
			player.FightSkill = null;
			Save(player);
			context.WriteLine(context.Color("Fight skill cleared.", Ansi.Green));
			return;
		}

		if (!context.Game.TryGetAbility(argument, out var ability))
		{
			context.WriteLine(context.Color($"There is no ability called '{argument}'.", Ansi.Red));
			return;
		}

		if ((ability.Flags & AbilityFlags.FightSkill) == 0
			|| (ability.Flags & AbilityFlags.Offensive) == 0)
		{
			context.WriteLine(context.Color($"{ability.Name} cannot be used as a fight skill.", Ansi.Red));
			return;
		}

		if (!OffensiveAbilityUse.TryGetPower(player, ability, out _))
		{
			context.WriteLine(context.Color("You do not know that ability.", Ansi.Red));
			return;
		}

		player.FightSkill = ability;
		Save(player);
		context.WriteLine(context.Color($"Fight skill set to {ability.Name}.", Ansi.Green));
	}

	private static void Save(Player player) =>
		GameContext.StoreOrDefault?.SavePlayer(player.Account.Name, player);
}
