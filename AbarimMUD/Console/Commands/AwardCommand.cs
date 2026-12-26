using System.Globalization;
using AbarimMUD.Combat;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Grants experience to a player: <c>award xp 10000 rds</c>. Only admins and above may use it.
/// </summary>
public sealed class AwardCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "award" };

	public override string Usage => "award xp 10000 rds";

	public override string Description => "grant experience to a player";

	public override Role MinRole => Role.Admin;

	protected override void InternalExecute(CommandContext context)
	{
		var callerRole = (context.Actor as Player)?.Role ?? Role.Player;
		if (!IsAvailableTo(callerRole))
		{
			context.WriteLine(context.Color("You are not powerful enough to award experience.", Ansi.Red));
			return;
		}

		var parts = context.Argument.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 3)
		{
			context.WriteLine(context.Color($"Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (!string.Equals(parts[0], "xp", StringComparison.OrdinalIgnoreCase))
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

		var levelUps = target.GainExperience(amount);

		if (ReferenceEquals(target, context.Actor))
		{
			context.WriteLine(context.Color(
				$"You award yourself {LongJsonConverter.Format(amount)} experience.",
				Ansi.Green));
			foreach (var levelUp in levelUps)
				context.WriteLine(FightRenderer.RenderLevelUp(levelUp, context.Connection.SupportsColor));
			return;
		}

		context.WriteLine(context.Color(
			$"You award {LongJsonConverter.Format(amount)} experience to {target.Name}.",
			Ansi.Green));

		if (target.Session is not { } session)
			return;

		var lines = new List<string>
		{
			Ansi.Wrap(
				$"{context.Actor.Name} awards you {LongJsonConverter.Format(amount)} experience.",
				Ansi.Green,
				session.Connection.SupportsColor),
		};

		foreach (var levelUp in levelUps)
			lines.Add(FightRenderer.RenderLevelUp(levelUp, session.Connection.SupportsColor));

		session.SendExternalBatch(lines);
	}
}
