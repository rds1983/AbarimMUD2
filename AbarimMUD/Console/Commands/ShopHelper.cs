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
}
