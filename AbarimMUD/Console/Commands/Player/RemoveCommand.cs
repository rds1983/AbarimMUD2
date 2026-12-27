using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Takes off a worn item and puts it in the player's inventory: <c>remove sword</c>. The
/// keyword may name either the item's keywords or its slot (for example <c>weapon</c>).
/// </summary>
public sealed class RemoveCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "remove" };

	public override string Usage => "remove <item>";

	public override string Description => "take off an item you are wearing";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players remove items.", Ansi.Red));
			return;
		}

		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color($"Remove what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var worn = FindWorn(player, context.Argument);
		if (worn is null)
		{
			context.WriteLine(context.Color("You are not wearing that.", Ansi.Red));
			return;
		}

		if (RemoveWorn(context, player, worn.Type) is not null)
			player.Save();
	}

	/// <summary>
	/// Takes off whatever is worn in <paramref name="slot"/>, puts it in the player's
	/// inventory, and reports the change. Returns the removed item, or <c>null</c> when the
	/// slot was empty.
	/// </summary>
	public static ItemInstance? RemoveWorn(CommandContext context, Player player, ItemType slot)
	{
		ArgumentNullException.ThrowIfNull(context);
		ArgumentNullException.ThrowIfNull(player);

		var removed = player.Remove(slot);
		if (removed is null)
			return null;

		player.Inventory.Add(removed, 1);
		context.WriteLine(context.Color(EquipmentWording.Remove(removed.Type, removed.Name), Ansi.Gray));
		return removed;
	}

	private static ItemInstance? FindWorn(Player player, string keyword)
	{
		foreach (var item in player.Equipment.WornItems)
		{
			if (item.MatchesKeyword(keyword))
				return item;
		}

		// Fall back to naming the slot itself (for example "weapon" or "head").
		foreach (var (slot, item) in player.Equipment.Slots)
		{
			var slotName = slot.ToString();
			const string prefix = "Equipment";
			if (slotName.StartsWith(prefix, StringComparison.Ordinal))
				slotName = slotName[prefix.Length..];

			if (string.Equals(slotName, keyword, StringComparison.OrdinalIgnoreCase))
				return item;
		}

		return null;
	}
}
