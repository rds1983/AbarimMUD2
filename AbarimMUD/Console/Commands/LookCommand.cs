namespace AbarimMUD.Console.Commands;

public sealed class LookCommand : BaseCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "look", "l" };

	public override string Usage => "look (l) [keyword]";

	public override string Description => "describe your current room, or a mobile you name";

	public override void Execute(CommandContext context)
	{
		if (context.Argument.Length == 0)
		{
			RoomRenderer.Show(context);
			return;
		}

		var mobile = context.Game
			.GetRoomMobiles(context.CurrentRoom)
			.FirstOrDefault(m => m.Definition.MatchesKeyword(context.Argument));

		if (mobile is null)
		{
			context.WriteLine(context.Color("You do not see that here.", Ansi.Red));
			return;
		}

		context.WriteLine(string.Empty);
		context.WriteLine(context.Color(mobile.Definition.ShortName, Ansi.BoldYellow));
		context.WriteLine(mobile.Definition.Description);
		context.WriteLine(string.Empty);
	}
}
