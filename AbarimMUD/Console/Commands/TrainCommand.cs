using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Trains with a guild master present: <c>train</c> lists their skills, and
/// <c>train &lt;skill&gt;</c> spends 1 skill point to raise that skill by one level.
/// </summary>
public sealed class TrainCommand : BaseCommand
{
	public const int SkillPointCost = 1;

	public override IReadOnlyCollection<string> Names { get; } = new[] { "train" };

	public override string Usage => "train [skill]";

	public override string Description => "list trainable skills or advance a skill level";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can train.", Ansi.Red));
			return;
		}

		if (context.CurrentRoom is not { } room)
		{
			context.WriteLine(context.Color("There is no guild master here to train you.", Ansi.Red));
			return;
		}

		var trainerInstance = context.Game.GetRoomMobiles(room)
			.FirstOrDefault(mobile => mobile.Definition is AreaMobile { Class: not null });

		if (trainerInstance?.Definition is not AreaMobile trainer || trainer.Class is not { } trainerClass)
		{
			context.WriteLine(context.Color("There is no guild master here to train you.", Ansi.Red));
			return;
		}

		var trainerSkills = context.Game.Skills.Values
			.Where(skill => string.Equals(
				skill.Class.Id,
				trainerClass.Id,
				StringComparison.OrdinalIgnoreCase))
			.ToList();

		var requested = context.Argument.Trim();
		if (requested.Length == 0)
		{
			TellTrainableSkills(context, player, trainerInstance, trainerSkills);
			return;
		}

		// Prefer an exact id or name match; otherwise accept an unambiguous prefix.
		var matches = trainerSkills
			.Where(skill =>
				skill.Id.StartsWith(requested, StringComparison.OrdinalIgnoreCase)
				|| skill.Name.StartsWith(requested, StringComparison.OrdinalIgnoreCase))
			.ToList();

		var skill = matches.FirstOrDefault(skill =>
				string.Equals(skill.Id, requested, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(skill.Name, requested, StringComparison.OrdinalIgnoreCase))
			?? (matches.Count == 1 ? matches[0] : null);

		if (skill is null)
		{
			if (matches.Count > 1)
			{
				var names = string.Join(", ", matches.Select(s => s.Name));
				context.WriteLine(context.Color(
					$"Which skill? '{requested}' matches {names}.",
					Ansi.Red));
			}
			else
			{
				context.WriteLine(context.Color(
					$"{TrainerName(trainer)} cannot train you in '{requested}'.",
					Ansi.Red));
			}
			return;
		}

		var playerSkill = player.Skills.FirstOrDefault(playerSkill =>
			string.Equals(playerSkill.Skill.Id, skill.Id, StringComparison.OrdinalIgnoreCase));

		if (playerSkill is not null && playerSkill.Level >= skill.Levels.Count)
		{
			context.WriteLine(context.Color($"Your {skill.Name} is already at its maximum level.", Ansi.Gray));
			return;
		}

		var nextLevel = playerSkill is null ? 1 : playerSkill.Level + 1;
		var requiredLevel = skill.GetRequiredPlayerLevel(nextLevel, player.Class);
		if (player.Level < requiredLevel)
		{
			context.WriteLine(context.Color(
				$"You must be at least level {requiredLevel} to train {skill.Name} to level {nextLevel}.",
				Ansi.Red));
			return;
		}

		if (player.SkillPoints < SkillPointCost)
		{
			context.WriteLine(context.Color("You do not have a skill point to spend.", Ansi.Red));
			return;
		}

		var goldCost = context.Game.GetSkillCost(player.SkillPointsSpent).Gold;
		if (!player.TrySpendGold(goldCost))
		{
			context.WriteLine(context.Color(
				$"You need {LongJsonConverter.Format(goldCost)} gold to train {skill.Name}.",
				Ansi.Red));
			return;
		}

		player.SkillPoints -= SkillPointCost;
		player.SkillPointsSpent++;
		int newLevel;
		if (playerSkill is null)
		{
			newLevel = 1;
			player.Skills.Add(new PlayerSkill(skill, newLevel));
		}
		else
		{
			playerSkill.Level++;
			newLevel = playerSkill.Level;
		}

		player.Save();

		var costText = goldCost == 0
			? "for free"
			: $"for {SkillPointCost} skill point and {LongJsonConverter.Format(goldCost)} gold";
		context.WriteLine(context.Color(
			$"You train {skill.Name} to level {newLevel} {costText}.",
			Ansi.Green));
	}

	private static void TellTrainableSkills(
		CommandContext context,
		Player player,
		MobileInstance trainerInstance,
		IReadOnlyList<Skill> trainerSkills)
	{
		var trainable = trainerSkills
			.Select(skill => new
			{
				Skill = skill,
				Trained = player.Skills.FirstOrDefault(playerSkill =>
					string.Equals(playerSkill.Skill.Id, skill.Id, StringComparison.OrdinalIgnoreCase)),
			})
			.OrderBy(entry => entry.Skill.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

		var goldCost = context.Game.GetSkillCost(player.SkillPointsSpent).Gold;
		var costSentence = goldCost == 0
			? $"Training costs {SkillPointCost} skill point."
			: $"Training costs {SkillPointCost} skill point and {LongJsonConverter.Format(goldCost)} gold.";

		var message = trainable.Count == 0
			? "I have nothing to teach you."
			: "I can train you in: " + string.Join(", ", trainable.Select(entry =>
				$"{entry.Skill.Name} ({entry.Trained?.Level ?? 0}/{entry.Skill.Levels.Count})"))
				+ ". " + costSentence;

		// The guild master speaks through the usual tell command so the player sees it
		// as a message from them.
		var tellContext = new CommandContext(
			trainerInstance,
			"tell",
			$"{player.Name} {message}",
			context.Connection,
			_ => { });
		new TellCommand().Execute(tellContext);
	}

	private static string TrainerName(AreaMobile trainer)
	{
		var name = trainer.ShortName;
		if (name.Length == 0)
			return name;

		return char.ToUpperInvariant(name[0]) + name[1..];
	}
}
