using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Chooses the offensive ability used automatically during combat.</summary>
internal sealed class FightSkillSetting : PlayerSetting
{
	public override string Name => "fightskill";

	public override string Description =>
		"The offensive fight-skill ability used automatically during combat.";

	public override string Usage => "options fightskill <ability|off>";

	public override string GetValue(Player player) =>
		player.FightSkill is { } ability ? ability.Name : "none";

	public override void Set(CommandContext context, Player player, string value)
	{
		if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
		{
			player.FightSkill = null;
			player.Save();
			context.WriteLine(context.Color("Fight skill cleared.", Ansi.Green));
			return;
		}

		if (!context.Game.TryGetAbility(value, out var ability))
		{
			context.WriteLine(context.Color($"There is no ability called '{value}'.", Ansi.Red));
			return;
		}

		if ((ability.Flags & AbilityFlags.FightSkill) == 0
			|| (ability.Flags & AbilityFlags.Offensive) == 0)
		{
			context.WriteLine(context.Color($"{ability.Name} cannot be used as a fight skill.", Ansi.Red));
			return;
		}

		if (!player.KnownAbilities.ContainsKey(ability))
		{
			context.WriteLine(context.Color("You don't know that ability.", Ansi.Red));
			return;
		}

		player.FightSkill = ability;
		player.Save();
		context.WriteLine(context.Color($"Fight skill set to {ability.Name}.", Ansi.Green));
	}
}
