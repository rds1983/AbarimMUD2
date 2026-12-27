using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Buys an item from the local shopkeeper by list number or keyword: <c>buy</c>.</summary>
public sealed class BuyCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "buy" };

	public override string Usage => "buy <number|keyword>";

	public override string Description => "buy an item from the local shopkeeper";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can shop.", Ansi.Red));
			return;
		}

		var shopkeeper = ShopHelper.FindShopkeeper(context);
		if (shopkeeper is null)
		{
			context.WriteLine(context.Color("There is no shopkeeper here.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Buy what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		ItemInstance? offered;
		if (int.TryParse(argument, out var number))
		{
			offered = shopkeeper.GetShopItemByNumber(number);
		}
		else
		{
			var matches = shopkeeper.GetShopItemsByKeyword(argument);
			if (matches.Count > 1)
			{
				var names = string.Join(", ", matches.Select(match => match.Name));
				context.WriteLine(context.Color(
					$"Which item? '{argument}' matches {names}.", Ansi.Red));
				return;
			}

			offered = matches.FirstOrDefault();
		}

		if (offered is null)
		{
			context.WriteLine(context.Color("The shopkeeper has no such item for sale.", Ansi.Red));
			return;
		}

		var price = offered.Definition.Price;
		if (!player.TrySpendGold(price))
		{
			context.WriteLine(context.Color(
				$"You cannot afford {offered.Name} ({LongJsonConverter.Format(price)} gold).", Ansi.Red));
			return;
		}

		player.Inventory.Add(new ItemInstance(offered.Definition), 1);
		shopkeeper.ShopAddItem(offered, -1);
		player.Save();

		context.WriteLine(context.Color(
			$"You buy {offered.Name} for {LongJsonConverter.Format(price)} gold.", Ansi.Green));
	}
}
