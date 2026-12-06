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
		context.WriteLine(string.Empty);
	}
}
