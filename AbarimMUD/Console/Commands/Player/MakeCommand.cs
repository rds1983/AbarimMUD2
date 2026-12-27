using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Lists a shopkeeper's crafting options (<c>make list</c>) or crafts one by number or result
/// item keyword (<c>make &lt;number|item&gt;</c>).
/// </summary>
public sealed class MakeCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "make" };

	public override string Usage => "make list|<number|item>";

	public override string Description => "list crafting options or make an item";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can craft.", Ansi.Red));
			return;
		}

		var shopkeeper = ShopHelper.FindShopkeeper(context);
		if (shopkeeper?.Shop is not { } shop)
		{
			context.WriteLine(context.Color("There is no shopkeeper here.", Ansi.Red));
			return;
		}

		var craftable = shop.Crafting;
		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Make what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (string.Equals(argument, "list", StringComparison.OrdinalIgnoreCase))
		{
			if (craftable.Count == 0)
			{
				context.WriteLine(context.Color("The shopkeeper has nothing they can make.", Ansi.Gray));
				return;
			}

			context.WriteLine(string.Empty);
			context.WriteLine(context.Color("Crafting options", Ansi.BoldCyan));
			for (var i = 0; i < craftable.Count; i++)
			{
				var result = craftable[i];
				var listComponents = result.CraftingComponents;
				var componentsText = listComponents.Entries.Count == 0
					? "no components"
					: ShopHelper.DescribeItems(listComponents);
				context.WriteLine(
					$" {context.Color($"{i + 1}.", Ansi.Gray)} " +
					$"{context.Color(result.ShortName, Ansi.BoldYellow)}" +
					$" - {componentsText}" +
					$" + {LongJsonConverter.Format(result.CraftingPrice)} gold");
			}

			return;
		}

		Item? chosen;
		if (int.TryParse(argument, out var number))
		{
			chosen = number >= 1 && number <= craftable.Count
				? craftable[number - 1]
				: null;
		}
		else
		{
			var matches = craftable
				.Where(result => result.MatchesKeyword(argument))
				.ToList();
			if (matches.Count > 1)
			{
				var names = string.Join(", ", matches.Select(match => match.ShortName));
				context.WriteLine(context.Color(
					$"Which recipe? '{argument}' matches {names}.", Ansi.Red));
				return;
			}

			chosen = matches.FirstOrDefault();
		}

		if (chosen is null)
		{
			context.WriteLine(context.Color("The shopkeeper has no such crafting option.", Ansi.Red));
			return;
		}

		var components = chosen.CraftingComponents;
		if (!ShopHelper.HasRequiredItems(player, components))
		{
			context.WriteLine(context.Color(
				$"You need {ShopHelper.DescribeItems(components)} to make {chosen.ShortName}.",
				Ansi.Red));
			return;
		}

		if (!player.TrySpendGold(chosen.CraftingPrice))
		{
			context.WriteLine(context.Color(
				$"You need {LongJsonConverter.Format(chosen.CraftingPrice)} gold to pay the shopkeeper.",
				Ansi.Red));
			return;
		}

		ShopHelper.TakeItems(player, components);
		player.Inventory.Add(new ItemInstance(chosen), 1);
		player.Save();

		context.WriteLine(context.Color(
			$"The shopkeeper makes {chosen.ShortName} for you.", Ansi.Green));
	}
}
