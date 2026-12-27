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

		var recipes = shop.Crafting;
		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Make what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		if (string.Equals(argument, "list", StringComparison.OrdinalIgnoreCase))
		{
			if (recipes.Count == 0)
			{
				context.WriteLine(context.Color("The shopkeeper has nothing they can make.", Ansi.Gray));
				return;
			}

			context.WriteLine(string.Empty);
			context.WriteLine(context.Color("Crafting options", Ansi.BoldCyan));
			for (var i = 0; i < recipes.Count; i++)
			{
				var recipe = recipes[i];
				var components = recipe.Components.Entries.Count == 0
					? "no components"
					: ShopHelper.DescribeItems(recipe.Components);
				context.WriteLine(
					$" {context.Color($"{i + 1}.", Ansi.Gray)} " +
					$"{context.Color(recipe.Result.ShortName, Ansi.BoldYellow)}" +
					$" - {components}" +
					$" + {LongJsonConverter.Format(recipe.Price)} gold");
			}

			return;
		}

		CraftingRecipe? chosen;
		if (int.TryParse(argument, out var number))
		{
			chosen = number >= 1 && number <= recipes.Count
				? recipes[number - 1]
				: null;
		}
		else
		{
			var matches = recipes
				.Where(recipe => recipe.Result.MatchesKeyword(argument))
				.ToList();
			if (matches.Count > 1)
			{
				var names = string.Join(", ", matches.Select(match => match.Result.ShortName));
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

		if (!ShopHelper.HasRequiredItems(player, chosen.Components))
		{
			context.WriteLine(context.Color(
				$"You need {ShopHelper.DescribeItems(chosen.Components)} to make {chosen.Result.ShortName}.",
				Ansi.Red));
			return;
		}

		if (!player.TrySpendGold(chosen.Price))
		{
			context.WriteLine(context.Color(
				$"You need {LongJsonConverter.Format(chosen.Price)} gold to pay the shopkeeper.",
				Ansi.Red));
			return;
		}

		ShopHelper.TakeItems(player, chosen.Components);
		player.Inventory.Add(new ItemInstance(chosen.Result), 1);
		player.Save();

		context.WriteLine(context.Color(
			$"The shopkeeper makes {chosen.Result.ShortName} for you.", Ansi.Green));
	}
}
