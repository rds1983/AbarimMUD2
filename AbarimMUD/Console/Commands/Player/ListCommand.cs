using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>Lists what the local shopkeeper sells: <c>list</c>.</summary>
public sealed class ListCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "list" };

	public override string Usage => "list";

	public override string Description => "list what the local shopkeeper sells";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player)
		{
			context.WriteLine(context.Color("Only players can browse a shop.", Ansi.Red));
			return;
		}

		var shopkeeper = ShopHelper.FindShopkeeper(context);
		if (shopkeeper?.Shop is not { } shop)
		{
			context.WriteLine(context.Color("There is no shopkeeper here.", Ansi.Red));
			return;
		}

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color("For sale", Ansi.BoldCyan));

		var number = 1;
		foreach (var item in shop.UnlimitedItems)
		{
			context.WriteLine(
				$" {context.Color($"{number++}.", Ansi.Gray)} {context.Color(item.ShortName, Ansi.BoldYellow)}" +
				$" - {LongJsonConverter.Format(item.Price)} gold");
		}

		foreach (var entry in shopkeeper.ShopInventory.Entries)
		{
			context.WriteLine(
				$" {context.Color($"{number++}.", Ansi.Gray)} {context.Color(entry.Item.Name, Ansi.BoldYellow)}" +
				$" - {LongJsonConverter.Format(entry.Item.Definition.Price)} gold" +
				$" {context.Color($"(x{entry.Quantity})", Ansi.Gray)}");
		}

		if (number == 1)
			context.WriteLine(context.Color(" The shopkeeper has nothing for sale.", Ansi.Gray));
	}
}
