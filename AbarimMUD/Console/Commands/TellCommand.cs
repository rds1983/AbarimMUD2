namespace AbarimMUD.Console.Commands;

/// <summary>
/// Speaks to a single player anywhere in the game:
/// <c>tell rds how are you?</c>. The recipient sees "&lt;name&gt; tells you, '...'" and the
/// caller sees "You tell &lt;name&gt;, '...'".
/// </summary>
public sealed class TellCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "tell" };

	public override string Usage => "tell <player> <message>";

	public override string Description => "send a private message to a player";

	protected override void InternalExecute(CommandContext context)
	{
		var spaceIndex = context.Argument.IndexOf(' ');
		if (spaceIndex <= 0 || spaceIndex == context.Argument.Length - 1)
		{
			context.WriteLine(context.Color($"Tell whom? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var name = context.Argument[..spaceIndex];
		var message = context.Argument[(spaceIndex + 1)..].Trim();

		var target = context.FindPlayerInGame(name);
		if (target is null)
		{
			context.WriteLine(context.Color("You do not see that player in the game.", Ansi.Red));
			return;
		}

		if (ReferenceEquals(target, context.Actor))
		{
			context.WriteLine(context.Color("You cannot tell yourself.", Ansi.Red));
			return;
		}

		var quoted = $"'{message}'";
		context.SendTo(target, supportsColor =>
			$"{Ansi.Wrap(context.Actor.Name, Ansi.BoldCyan, supportsColor)} tells you, " +
			$"{Ansi.Wrap(quoted, Ansi.Green, supportsColor)}");

		context.WriteLine(
			$"{context.Color("You tell", Ansi.Gray)} {context.Color(target.Name, Ansi.BoldCyan)}, " +
			$"{context.Color(quoted, Ansi.Green)}");
	}
}
