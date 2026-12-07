using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Makes another creature run a command, for example <c>force guard east</c> or
/// <c>force rds south</c>. Only builders and above may use it, and it is refused when the
/// target outranks the caller.
/// </summary>
public sealed class ForceCommand : BaseCommand
{
	private readonly IReadOnlyList<BaseCommand> _commands;

	public ForceCommand(IReadOnlyList<BaseCommand> commands)
	{
		_commands = commands ?? throw new ArgumentNullException(nameof(commands));
	}

	public override IReadOnlyCollection<string> Names { get; } = new[] { "force" };

	public override string Usage => "force <creature> <command>";

	public override string Description => "make a creature run a command";

	public override Role MinRole => Role.Builder;

	protected override void InternalExecute(CommandContext context)
	{
		var callerRole = (context.Actor as Player)?.Role ?? Role.Player;

		if (!IsAvailableTo(callerRole))
		{
			context.WriteLine(context.Color("You are not powerful enough to force anyone.", Ansi.Red));
			return;
		}

		var spaceIndex = context.Argument.IndexOf(' ');
		if (spaceIndex <= 0 || spaceIndex == context.Argument.Length - 1)
		{
			context.WriteLine(context.Color($"Force what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var targetKeyword = context.Argument[..spaceIndex];
		var commandLine = context.Argument[(spaceIndex + 1)..].Trim();

		var target = context.FindCreature(targetKeyword);
		if (target is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			return;
		}

		if (ReferenceEquals(target, context.Actor))
		{
			context.WriteLine(context.Color("You cannot force yourself.", Ansi.Red));
			return;
		}

		// A target that outranks the caller cannot be forced.
		var targetRole = (target as Player)?.Role ?? Role.Player;
		if (targetRole > callerRole)
		{
			context.WriteLine(context.Color($"You cannot force {target.Name}.", Ansi.Red));
			return;
		}

		var subSpace = commandLine.IndexOf(' ');
		var subWord = (subSpace < 0 ? commandLine : commandLine[..subSpace]).ToLowerInvariant();
		var subArgument = subSpace < 0 ? string.Empty : commandLine[(subSpace + 1)..].Trim();

		var subCommand = Console.CommandResolver.Resolve(_commands, subWord).Command;
		if (subCommand is null)
		{
			context.WriteLine(context.Color($"Force {target.Name} to do what? Unknown command '{subWord}'.", Ansi.Red));
			return;
		}

		// Output of the forced command goes to the target, not the caller. A mobile has no
		// session, so its output is discarded.
		var targetConnection = context.Connection;
		Action<string> targetWrite = _ => { };
		var targetSession = (target as Player)?.Session;

		if (targetSession is not null)
		{
			targetConnection = targetSession.Connection;
			targetWrite = targetSession.SendLine;
		}

		targetWrite($"{context.Actor.Name} forced you to '{commandLine}'.");
		context.WriteLine(context.Color($"You forced {target.Name} to do '{commandLine}'.", Ansi.Gray));

		// The forced command is its own batch for the target: it prompts the target's session
		// itself. A mobile has no session, so its output is discarded.
		var forced = new CommandContext(
			target,
			subWord,
			subArgument,
			targetConnection,
			targetWrite);
		subCommand.Execute(forced);
	}
}
