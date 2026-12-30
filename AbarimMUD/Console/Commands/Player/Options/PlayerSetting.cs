using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>A simple, named player setting shown and changed by <c>options</c>.</summary>
internal abstract class PlayerSetting
{
	public virtual Role MinRole => Role.Player;

	public abstract string Name { get; }

	public abstract string Description { get; }

	public abstract string Usage { get; }

	public abstract string GetValue(Player player);

	public abstract void Set(CommandContext context, Player player, string value);
}
