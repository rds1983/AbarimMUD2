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

	/// <summary>
	/// Returns true when this command handles the supplied command word.
	/// </summary>
	public virtual bool Matches(string command) => Names.Contains(command);

	/// <summary>
	/// Whether the command ends the in-game session (for example <c>quit</c>).
	/// </summary>
	public virtual bool IsTerminating => false;

	/// <summary>Executes the command.</summary>
	public abstract Task ExecuteAsync(CommandContext context);
}
