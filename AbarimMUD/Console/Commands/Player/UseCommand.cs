using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// Uses a potion from the player's inventory: <c>use healing</c>. The item is consumed and
/// invokes its ability, which applies the potion's temporary affects.
/// </summary>
public sealed class UseCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "use" };

	public override string Usage => "use <item>";

	public override string Description => "use a potion from your inventory";

	protected override void InternalExecute(CommandContext context)
	{
		if (context.Actor is not Player player)
		{
			context.WriteLine(context.Color("Only players can use items.", Ansi.Red));
			return;
		}

		var argument = context.Argument.Trim();
		if (argument.Length == 0)
		{
			context.WriteLine(context.Color($"Use what? Usage: {Usage}.", Ansi.Red));
			return;
		}

		var matches = player.Inventory.Entries
			.Where(entry => entry.Item.MatchesKeyword(argument))
			.Select(entry => entry.Item)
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
				$"Which item? '{argument}' matches {names}.",
				Ansi.Red));
			return;
		}

		var item = matches[0];
		if (item.Type != ItemType.Potion)
		{
			context.WriteLine(context.Color($"You cannot use {item.Name}.", Ansi.Red));
			return;
		}

		player.Inventory.Add(item, -1);

		if (item.Definition.Ability is not null)
			context.UseAbilityNoChecks(item.Definition.Ability);

		var (verb, thirdPersonVerb) = item.Type switch
		{
			ItemType.Potion => ("quaff", "quaffs"),
			_ => ("use", "uses"),
		};

		context.WriteLine(context.Color($"You {verb} {item.Name}.", Ansi.Gray));
		context.TellRoom(context.CurrentRoom, context.Actor, supportsColor =>
			$"{Ansi.Wrap(context.Actor.Name, Ansi.BoldCyan, supportsColor)} {thirdPersonVerb} " +
			$"{Ansi.Wrap(item.Name, Ansi.BoldYellow, supportsColor)}.");

		player.Save();
	}
}
