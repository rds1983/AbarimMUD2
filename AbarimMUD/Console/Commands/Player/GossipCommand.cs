namespace AbarimMUD.Console.Commands;

/// <summary>
/// Speaks to every player in the game: <c>gossip hello, MUD</c>. The speaker sees
/// "You gossip, '...'"; every other player in the game sees "&lt;name&gt; gossips, '...'".
/// </summary>
public sealed class GossipCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "gossip" };

	public override string Usage => "gossip <message>";

	public override string Description => "speak to everyone in the game";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color("Gossip what?", Ansi.Red));
			return;
		}

		var message = $"'{context.Argument}'";
		context.TellGame(context.Actor, supportsColor =>
			$"{Ansi.Wrap(context.Actor.Name, Ansi.BoldYellow, supportsColor)} gossips, " +
			$"{Ansi.Wrap(message, Ansi.Yellow, supportsColor)}");

		context.WriteLine(
			$"{context.Color("You gossip,", Ansi.Gray)} {context.Color(message, Ansi.Yellow)}");
	}
}
