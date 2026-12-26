using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Shows the player's trained skills and their levels: <c>skills</c>.</summary>
public sealed class SkillsCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "skills" };

	public override string Usage => "skills";

	public override string Description => "show your trained skills, their levels and next training levels";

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
			return;
		}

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
}
