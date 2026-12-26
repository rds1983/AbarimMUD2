using System.Globalization;
using AbarimMUD.Combat;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Grants experience, skill points or gold to a player: <c>award xp 10000 rds</c>,
/// <c>award sp 2 rds</c> or <c>award gold 50 rds</c>. Only admins and above may use it.
/// </summary>
public sealed class AwardCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "award" };

	public override string Usage => "award xp|sp|gold <amount> <player>";

	public override string Description => "grant experience, skill points or gold to a player";

	public override Role MinRole => Role.Admin;

	protected override void InternalExecute(CommandContext context)
	{
		var callerRole = (context.Actor as Player)?.Role ?? Role.Player;
		if (!IsAvailableTo(callerRole))
		{
			context.WriteLine(context.Color("You are not powerful enough to award anything.", Ansi.Red));
			return;
		}

		var parts = context.Argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 3)
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		var awardType = parts[0].ToLowerInvariant();
		if (awardType is not ("xp" or "sp" or "gold"))
		{
			context.WriteLine(context.Color($"Unknown award type '{parts[0]}'. Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (!long.TryParse(
				parts[1],
				NumberStyles.AllowThousands | NumberStyles.AllowLeadingSign,
				CultureInfo.InvariantCulture,
				out var amount)
			|| amount <= 0)
		{
			context.WriteLine(context.Color("The amount must be a positive number.", Ansi.Red));
			return;
		}

		var targetName = parts[2];
		if (!context.Game.TryGetPlayer(targetName, out var target))
		{
			context.WriteLine(context.Color($"There is no player named '{targetName}'.", Ansi.Red));
			return;
		}

		if (awardType == "xp")
		{
			var levelUps = target.GainExperience(amount);
			var amountText = LongJsonConverter.Format(amount);
			Deliver(
				context,
				target,
				levelUps,
				$"You award yourself {amountText} experience.",
				$"You award {amountText} experience to {target.Name}.",
				$"{context.Actor.Name} awards you {amountText} experience.");
			return;
		}

		if (awardType == "gold")
		{
			target.GainGold(amount);
			var amountText = LongJsonConverter.Format(amount);
			Deliver(
				context,
				target,
				Array.Empty<LevelUpGain>(),
				$"You award yourself {amountText} gold.",
				$"You award {amountText} gold to {target.Name}.",
				$"{context.Actor.Name} awards you {amountText} gold.");
			return;
		}

		if (amount > int.MaxValue)
		{
			context.WriteLine(context.Color("The amount must fit in a 32-bit integer.", Ansi.Red));
			return;
		}

		var points = (int)amount;
		target.SkillPoints += points;
		target.Save();

		var unit = points == 1 ? "skill point" : "skill points";
		Deliver(
			context,
			target,
			Array.Empty<LevelUpGain>(),
			$"You award yourself {points} {unit}.",
			$"You award {points} {unit} to {target.Name}.",
			$"{context.Actor.Name} awards you {points} {unit}.");
	}

	private static void Deliver(
		CommandContext context,
		Player target,
		IReadOnlyList<LevelUpGain> levelUps,
		string selfMessage,
		string otherMessage,
		string targetMessage)
	{
		if (ReferenceEquals(target, context.Actor))
		{
			context.WriteLine(context.Color(selfMessage, Ansi.Green));
			foreach (var levelUp in levelUps)
				context.WriteLine(FightRenderer.RenderLevelUp(levelUp, context.Connection.SupportsColor));
			return;
		}

		context.WriteLine(context.Color(otherMessage, Ansi.Green));

		if (target.Session is not { } session)
			return;

		var lines = new List<string>
		{
			Ansi.Wrap(targetMessage, Ansi.Green, session.Connection.SupportsColor),
		};

		foreach (var levelUp in levelUps)
			lines.Add(FightRenderer.RenderLevelUp(levelUp, session.Connection.SupportsColor));

		session.SendExternalBatch(lines);
	}
}
