using AbarimMUD.Model;

namespace AbarimMUD.Console.Commands;

public sealed class LookCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "look", "l" };

	public override string Usage => "look (l) [keyword]";

	public override string Description => "describe your current room, or a creature you name";

	public override void Execute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color("You look around.", Ansi.Gray));
			RoomRenderer.Show(context);
			return;
		}

		var creature = context.FindCreature(context.Argument);

		if (creature is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			return;
		}

		context.WriteLine(context.Color($"You look at {creature.Name}.", Ansi.Gray));
		context.WriteLine(string.Empty);
		context.WriteLine(context.Color(creature.Name, Ansi.BoldYellow));
		context.WriteLine(
			string.IsNullOrWhiteSpace(creature.LookDescription)
				? $"You see nothing special about {creature.Name}."
				: creature.LookDescription);
		context.WriteLine(
			$"{creature.Name} is {context.Color(creature.HealthDescription, HealthColor(creature))}.");

		// Show what the creature is wearing, one line per occupied slot.
		var worn = creature.Equipment.Slots
			.OrderBy(entry => entry.Key)
			.ToList();
		if (worn.Count > 0)
		{
			context.WriteLine(string.Empty);
			context.WriteLine(context.Color("Equipment", Ansi.BoldCyan));
			foreach (var (slot, item) in worn)
			{
				context.WriteLine(
					$" {context.Color($"{slot.DisplayName(),-9}", Ansi.Gray)} {context.Color(item.Name, Ansi.BoldYellow)}");
			}
		}

		context.WriteLine(string.Empty);
	}

	/// <summary>
	/// Colours a creature's condition: green when healthy, darkening through yellow to red
	/// as it gets closer to death.
	/// </summary>
	private static string HealthColor(Creature creature)
	{
		if (!creature.IsAlive)
			return Ansi.Red;

		var max = creature.MaxHitpoints;
		var fraction = max <= 0 ? 1.0 : (double)creature.CurrentHitpoints / max;

		return fraction switch
		{
			>= 0.75 => Ansi.Green,
			>= 0.5 => Ansi.Yellow,
			>= 0.25 => Ansi.BoldYellow,
			_ => Ansi.Red,
		};
	}
}
