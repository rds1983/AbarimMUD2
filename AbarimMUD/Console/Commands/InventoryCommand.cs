using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Lists what the player is carrying, one line per item with its quantity:
/// <c>inventory</c> (or <c>inv</c>).
/// </summary>
public sealed class InventoryCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "inventory", "inv" };

	public override string Usage => "inventory (inv)";

	public override string Description => "show what you are carrying";

	public override void Execute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players carry an inventory.", Ansi.Red));
			return;
		}

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("Inventory", Ansi.BoldCyan));

		if (player.Inventory.Entries.Count == 0)
		{
			context.WriteLine(context.Color(" You are carrying nothing.", Ansi.Gray));
		}
		else
		{
			foreach (var entry in player.Inventory.Entries)
			{
				context.WriteLine(
					$" {entry.Item.Name}" +
					(entry.Quantity > 1 ? $" {context.Color($"x{entry.Quantity}", Ansi.Gray)}" : string.Empty));
			}
		}

		context.WriteLine(string.Empty);
	}
}
