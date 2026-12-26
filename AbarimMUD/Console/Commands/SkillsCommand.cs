using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Shows the player's trained skills and their levels: <c>skills</c>.</summary>
public sealed class SkillsCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "skills" };

	public override string Usage => "skills";

	public override string Description =>
		"show your trained skills, levels, next requirements and training cost";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players have skills.", Ansi.Red));
			return;
		}

		var skills = player.Skills
			.OrderBy(playerSkill => playerSkill.Skill.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Skills", Ansi.BoldCyan));

		if (skills.Count == 0)
		{
			context.WriteLine(context.Color(" You have no trained skills.", Ansi.Gray));
		}
		else
		{
			foreach (var playerSkill in skills)
			{
				var level = playerSkill.Level;
				var maxLevel = playerSkill.Skill.Levels.Count;
				var line =
					$" {context.Color(playerSkill.Skill.Name, Ansi.BoldYellow)}" +
					$" {context.Color($"{level}/{maxLevel}", Ansi.Green)}";

				if (level < maxLevel)
				{
					var requiredLevel = playerSkill.Skill.GetRequiredPlayerLevel(level + 1, player.Class);
					if (requiredLevel > player.Level)
						line += context.Color($" (next at level {requiredLevel})", Ansi.Gray);
				}

				context.WriteLine(line);
			}
		}

		if (context.Game.SkillCosts.Count > 0)
		{
			var goldCost = context.Game.GetSkillCost(player.SkillPointsSpent).Gold;
			var costText = goldCost == 0
				? $"{TrainCommand.SkillPointCost} skill point"
				: $"{TrainCommand.SkillPointCost} skill point and {LongJsonConverter.Format(goldCost)} gold";
			context.WriteLine(
				$" {context.Color("Next training cost: ", Ansi.Gray)}" +
				context.Color(costText, Ansi.Yellow));
		}
	}
}
