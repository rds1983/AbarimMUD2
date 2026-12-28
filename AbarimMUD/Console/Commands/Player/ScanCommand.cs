using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Shows the mobiles present in rooms reached by the current room's exits.</summary>
public sealed class ScanCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "scan" };

	public override string Usage => "scan";

	public override string Description => "show mobiles in adjacent rooms";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player)
		{
			context.WriteLine(context.Color("Only players can scan.", Ansi.Red));
			return;
		}

		if (context.CurrentRoom is not { } room)
		{
			context.WriteLine(context.Color("You are not in a room.", Ansi.Red));
			return;
		}

		var entries = new List<(Direction Direction, IReadOnlyList<MobileInstance> Mobiles)>();
		foreach (var (direction, adjacent) in room.Exits.OrderBy(exit => exit.Key))
		{
			var mobiles = context.Game.GetRoomMobiles(adjacent)
				.Where(mobile => mobile.IsAlive)
				.ToList();
			if (mobiles.Count > 0)
				entries.Add((direction, mobiles));
		}

		if (entries.Count == 0)
		{
			context.WriteLine(context.Color("You detect no mobiles in adjacent rooms.", Ansi.Gray));
			return;
		}

		context.WriteLine(context.Color("You scan the surrounding rooms:", Ansi.BoldCyan));
		foreach (var (direction, mobiles) in entries)
		{
			context.WriteLine(
				$" {context.Color($"{direction.ToString().ToLowerInvariant()}:", Ansi.Gray)} " +
				context.Color(string.Join(", ", mobiles.Select(mobile => mobile.Name)), Ansi.Yellow));
		}
	}
}
