using System.Globalization;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Utility;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Lists an enchanter's options (<c>enchant list</c>) or applies an enchantment to a carried
/// item (<c>enchant &lt;item&gt; &lt;number|name&gt;</c>).
/// </summary>
public sealed class EnchantCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "enchant" };

	public override string Usage => "enchant list|<item> <number|name>";

	public override string Description => "list enchantments or enchant a carried item";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can use an enchanter.", Ansi.Red));
			return;
		}

		var enchanter = context.CurrentRoom is { } room
			? context.Game.GetRoomMobiles(room)
				.FirstOrDefault(m => (m.Definition.Flags & MobileFlags.Enchanter) != 0)
			: null;
		if (enchanter is null)
		{
			context.WriteLine(context.Color("There is no enchanter here.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (string.Equals(argument, "list", StringComparison.OrdinalIgnoreCase))
		{
			ListEnchantments(context);
			return;
		}

		var separatorIndex = argument.IndexOfAny(new[] { ' ', '\t' });
		if (separatorIndex < 0)
		{
			context.WriteLine(context.Color($"Enchant what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var itemKeyword = argument[..separatorIndex].Trim();
		var enchantmentKeyword = argument[(separatorIndex + 1)..].Trim();
		if (itemKeyword.Length == 0 || enchantmentKeyword.Length == 0)
		{
			context.WriteLine(context.Color($"Enchant what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var item = player.Inventory.Find(itemKeyword);
		if (item is null)
		{
			context.WriteLine(context.Color("You are not carrying that.", Ansi.Red));
			return;
		}

		if (item.Enchantment is not null)
		{
			context.WriteLine(context.Color(
				$"{item.Name} already holds an enchantment.", Ansi.Red));
			return;
		}

		if (item.Definition.EnchantmentTier is not { } tier || !item.Type.IsEquipment())
		{
			context.WriteLine(context.Color($"{item.Name} can't be enchanted.", Ansi.Red));
			return;
		}

		var enchantments = context.Game.Enchantments.Values
			.OrderBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();

		Enchantment? enchantment;
		if (int.TryParse(
			enchantmentKeyword,
			NumberStyles.Integer,
			CultureInfo.InvariantCulture,
			out var enchantmentNumber))
		{
			enchantment = enchantmentNumber >= 1 && enchantmentNumber <= enchantments.Count
				? enchantments[enchantmentNumber - 1]
				: null;
		}
		else
		{
			var matches = enchantments
				.Where(e => e.MatchesKeyword(enchantmentKeyword))
				.ToList();
			if (matches.Count > 1)
			{
				var names = string.Join(", ", matches.Select(match => match.Name));
				context.WriteLine(context.Color(
					$"Which enchantment? '{enchantmentKeyword}' matches {names}.", Ansi.Red));
				return;
			}

			enchantment = matches.FirstOrDefault();
		}

		if (enchantment is null)
		{
			context.WriteLine(context.Color(
				$"The enchanter doesn't offer '{enchantmentKeyword}'.", Ansi.Red));
			return;
		}

		if (!enchantment.AllowsSlot(item.Type))
		{
			var slots = string.Join(
				", ",
				enchantment.SlotTypes.Select(slot => slot.DisplayName()));
			context.WriteLine(context.Color(
				$"{enchantment.Name} cannot be applied to {item.Name}; it works only on {slots}.",
				Ansi.Red));
			return;
		}

		if (!enchantment.AllowsMaterial(item.Definition.Material))
		{
			var materials = string.Join(", ", enchantment.Materials);
			context.WriteLine(context.Color(
				$"{enchantment.Name} cannot be applied to {item.Name}; it works only on {materials}.",
				Ansi.Red));
			return;
		}

		var stoneType = tier.ToEnchantmentItemType();
		var stone = context.Game.Items.Values.FirstOrDefault(definition => definition.Type == stoneType);
		if (stone is null)
		{
			context.WriteLine(context.Color(
				"The enchanter lacks the stones needed for that enchantment.", Ansi.Red));
			return;
		}

		var heldStones = player.Inventory.GetQuantity(new ItemInstance(stone));
		if (heldStones < enchantment.EnchantmentStones)
		{
			context.WriteLine(context.Color(
				$"You need {enchantment.EnchantmentStones}x {stone.ShortName} to pay the enchanter (you have {heldStones}).",
				Ansi.Red));
			return;
		}

		if (player.Gold < enchantment.Price)
		{
			context.WriteLine(context.Color(
				$"You need {LongJsonConverter.Format(enchantment.Price)} gold to pay the enchanter.",
				Ansi.Red));
			return;
		}

		var enchantedItem = new ItemInstance(item.Definition)
		{
			Enchantment = enchantment,
		};
		player.Inventory.Add(new ItemInstance(item.Definition), -1);
		player.Inventory.Add(enchantedItem, 1);
		player.Inventory.Add(new ItemInstance(stone), -enchantment.EnchantmentStones);
		player.TrySpendGold(enchantment.Price);
		player.Save();

		context.WriteLine(context.Color(
			$"You hand {enchanter.Name} {enchantment.EnchantmentStones}x {stone.ShortName} and {LongJsonConverter.Format(enchantment.Price)} gold.",
			Ansi.Gray));
		context.WriteLine(context.Color(
			$"{enchanter.Name} works over {enchantedItem.JustName}; it glows softly and becomes {enchantedItem.Name}.",
			Ansi.Green));
	}

	private static void ListEnchantments(CommandContext context)
	{
		var enchantments = context.Game.Enchantments.Values
			.OrderBy(e => e.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();
		if (enchantments.Count == 0)
		{
			context.WriteLine(context.Color("The enchanter offers no enchantments.", Ansi.Gray));
			return;
		}

		context.WriteLine(context.Color("The enchanter offers:", Ansi.BoldCyan));

		var table = new AsciiTable(
			"#",
			"Name",
			"Stones",
			"Gold",
			"Affects",
			"Slots",
			"Materials");
		for (var i = 0; i < enchantments.Count; i++)
		{
			var enchantment = enchantments[i];
			var affects = string.Join(
				", ",
				enchantment.Affects.Select(pair => $"+{pair.Value} {pair.Key}"));
			var slots = enchantment.HasSlotTypesFilters
				? string.Join(", ", enchantment.SlotTypes.Select(slot => slot.DisplayName()))
				: "any";
			var materials = enchantment.HasMaterialsFilters
				? string.Join(", ", enchantment.Materials)
				: "any";

			table.AddRow(
				i + 1,
				enchantment.Name,
				enchantment.EnchantmentStones,
				LongJsonConverter.Format(enchantment.Price),
				affects,
				slots,
				materials);
		}

		foreach (var line in table.ToLines())
			context.WriteLine(line);
	}
}
