using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Sells a carried item to the local shopkeeper: <c>sell</c>.</summary>
public sealed class SellCommand : BaseCommand
{
	/// <summary>Percentage of an item's price a shopkeeper pays when buying it.</summary>
	public const int SellPricePercent = 50;

	public override IReadOnlyCollection<string> Names { get; } = new[] { "sell" };

	public override string Usage => "sell <item>";

	public override string Description => "sell an item to the local shopkeeper";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can shop.", Ansi.Red));
			return;
		}

		var shopkeeper = ShopHelper.FindShopkeeper(context);
		if (shopkeeper?.Shop is not { } shop)
		{
			context.WriteLine(context.Color("There is no shopkeeper here.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Sell what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var matches = player.Inventory.Entries
			.Where(entry => entry.Item.MatchesKeyword(argument))
			.Select(entry => entry.Item)
			.DistinctBy(item => item.Definition.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();

		if (matches.Count == 0)
		{
			context.WriteLine(context.Color("You are not carrying that.", Ansi.Red));
			return;
		}

		if (matches.Count > 1)
		{
			var names = string.Join(", ", matches.Select(match => match.Name));
			context.WriteLine(context.Color(
				$"Which item? '{argument}' matches {names}.", Ansi.Red));
			return;
		}

		var item = matches[0];

		if (shop.ItemTypes is { } itemTypes && !itemTypes.Contains(item.Type))
		{
			context.WriteLine(context.Color("The shopkeeper does not buy that kind of item.", Ansi.Red));
			return;
		}

		var price = item.Definition.Price * SellPricePercent / 100;
		player.Inventory.Add(item, -1);
		shopkeeper.ShopAddItem(item, 1);
		player.GainGold(price);
		player.Save();

		context.WriteLine(context.Color(
			$"You sell {item.Name} for {LongJsonConverter.Format(price)} gold.", Ansi.Green));
	}
}
