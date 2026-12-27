using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Wears an item the player is carrying: <c>wear sword</c>. The item moves from the
/// inventory into the matching equipment slot.
/// </summary>
public sealed class WearCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "wear" };

	public override string Usage => "wear <item>";

	public override string Description => "wear an item you are carrying";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players wear items.", Ansi.Red));
			return;
		}

		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color($"Wear what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var item = player.Inventory.Find(context.Argument);
		if (item is null)
		{
			context.WriteLine(context.Color("You are not carrying that.", Ansi.Red));
			return;
		}

		if (TryWear(context, player, item))
			player.Save();
	}

	/// <summary>
	/// Moves <paramref name="item"/> from the player's inventory into its equipment slot,
	/// replacing anything worn there, and reports the change. Returns false when the item
	/// cannot be worn.
	/// </summary>
	public static bool TryWear(CommandContext context, Player player, ItemInstance item)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(item);

		if (!item.Type.IsEquipment())
		{
			context.WriteLine(context.Color($"You cannot wear {item.Name}.", Ansi.Red));
			return false;
		}

		player.Inventory.Add(item, -1);
		var replaced = player.Equipment.Get(item.Type);
		if (replaced is not null)
			player.Inventory.Add(replaced, 1);

		player.Equip(item);
		context.WriteLine(context.Color(EquipmentWording.Wear(item.Type, item.Name), Ansi.Gray));
		return true;
	}
}
