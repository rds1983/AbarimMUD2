namespace AbarimMUD.Console.Commands;

public sealed class NameCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "name" };

	public override string Usage => "name <keyword>";

	public override string Description => "list the keywords of a creature you name";

	public override void Execute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			context.WriteLine(context.Color("Name what?", Ansi.Red));
			return;
		}

		var creature = context.FindCreature(context.Argument);
		if (creature is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			return;
		}

		context.WriteLine(string.Empty);
		context.WriteLine(
			$"{creature.GetRoomDescription()} {context.Color($"({string.Join(", ", creature.Keywords)})", Ansi.Gray)}");
		context.WriteLine(string.Empty);
	}
}
