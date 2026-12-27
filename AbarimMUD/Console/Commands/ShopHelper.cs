using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Shared helpers for the shopkeeper commands.</summary>
public static class ShopHelper
{
	public static MobileInstance? FindShopkeeper(CommandContext context)
	{
		ArgumentNullException.ThrowIfNull(context);

		if (context.CurrentRoom is not { } room)
			return null;

		return context.Game.GetRoomMobiles(room).FirstOrDefault(mobile => mobile.Shop is not null);
	}

	public static bool HasRequiredItems(Player player, Inventory required)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(required);

		foreach (var entry in required.Entries)
		{
			if (player.Inventory.GetQuantity(new ItemInstance(entry.Item.Definition)) < entry.Quantity)
				return false;
		}

		return true;
	}

	public static void TakeItems(Player player, Inventory required)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(required);

		foreach (var entry in required.Entries)
			player.Inventory.Add(new ItemInstance(entry.Item.Definition), -entry.Quantity);
	}

	public static string DescribeItems(Inventory items)
	{
		ArgumentNullException.ThrowIfNull(items);

		return string.Join(
			", ",
			items.Entries.Select(entry =>
				entry.Quantity > 1 ? $"{entry.Item.Name} x{entry.Quantity}" : entry.Item.Name));
	}
}
