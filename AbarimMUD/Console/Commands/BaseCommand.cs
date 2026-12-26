using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Base class for an in-game command entered while a player is in the world.
/// </summary>
public abstract class BaseCommand
{
	/// <summary>
	/// All input strings (lowercase) that trigger this command, including aliases.
	/// </summary>
	public abstract IReadOnlyCollection<string> Names { get; }

	/// <summary>One-line description shown by <c>help</c>.</summary>
	public abstract string Description { get; }

	/// <summary>Usage string shown by <c>help</c>, e.g. <c>north (n)</c>.</summary>
	public abstract string Usage { get; }

	/// <summary>The lowest role allowed to use this command. Defaults to everyone.</summary>
	public virtual Role MinRole => Role.Player;

	/// <summary>True when a player with <paramref name="role"/> may use this command.</summary>
	public bool IsAvailableTo(Role role) => role >= MinRole;

	/// <summary>
	/// True when the command may be invoked by typing a prefix of one of its names. Set to
	/// false for commands that must be typed in full (for example <c>quit</c>).
	/// </summary>
	public virtual bool AllowsPrefixMatch => true;

	/// <summary>
	/// Returns true when this command handles the supplied command word. A word matches when
	/// it is a prefix of any of the command's names (so "sc" and "sco" both match "score"),
	/// unless <see cref="AllowsPrefixMatch"/> is false, in which case it must match a name
	/// exactly.
	/// </summary>
	public virtual bool Matches(string command)
	{
		if (string.IsNullOrEmpty(command))
			return false;

		return AllowsPrefixMatch
			? Names.Any(name => name.StartsWith(command, StringComparison.OrdinalIgnoreCase))
			: Names.Any(name => string.Equals(name, command, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// Whether the command ends the in-game session (for example <c>quit</c>).
	/// </summary>
	public virtual bool IsTerminating => false;

	/// <summary>
	/// Runs the command and then applies the command lag it asked for and draws the status
	/// prompt for the actor's session — the same handling whether the command was typed, used
	/// automatically by the fight skill, or forced. Commands implement
	/// <see cref="InternalExecute"/>.
	/// </summary>
	public void Execute(CommandContext context)
	{
		ArgumentNullException.ThrowIfNull(context);

		var role = (context.Actor as Player)?.Role ?? Role.Player;
		if (!IsAvailableTo(role))
		{
			context.WriteLine(context.Color(Console.CommandResolver.UnknownCommandMessage, Ansi.Red));
		}
		else
		{
			InternalExecute(context);
		}

		// A mobile has no session, so it is neither delayed nor prompted.
		if (context.Actor is not Player { Session: { } session })
			return;

		if (context.CommandLag > TimeSpan.Zero)
			session.DelayCommands(context.CommandLag);

		session.Prompt();
	}

	/// <summary>Executes the command's own logic.</summary>
	protected abstract void InternalExecute(CommandContext context);
}
