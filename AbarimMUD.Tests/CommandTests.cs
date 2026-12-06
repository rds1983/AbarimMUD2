using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public class CommandTests
{
	private static (CommandContext Context, List<string> Output) CreateContext(
		Room? room = null,
		string command = "",
		bool supportsColor = false)
	{
		var world = new World(new[]
		{
			new Area
			{
				Name = "Area",
				Description = "Desc",
				RoomIdRange = new RoomIdRange(1, 10),
				RepopPeriodMinutes = 5,
				Rooms =
				{
					new Room
					{
						Id = 1,
						Name = "Hall",
						Description = "A plain hall.",
						Exits = { [Direction.North] = 2 },
					},
					new Room { Id = 2, Name = "Chamber", Description = "A chamber." },
				},
			},
		});

		var game = new Game(
			world,
			new GameSettings { StartingRoomId = 1 },
			Array.Empty<Account>(),
			Array.Empty<Player>());

		var output = new List<string>();
		var connection = new TextConnection(new StringReader(""), new StringWriter(), supportsColor);
		var context = new CommandContext(
			game,
			new Player { Name = "Hero", AccountName = "acct" },
			room ?? world.GetRoom(1),
			command,
			connection,
			output.Add);

		return (context, output);
	}

	[Fact]
	public void MoveCommand_MatchesDirectionsAndAliases()
	{
		var command = new MoveCommand();

		foreach (var name in new[] { "north", "n", "south", "s", "east", "e", "west", "w", "up", "u", "down", "d" })
			Assert.True(command.Matches(name), $"Expected {name} to match.");

		Assert.False(command.Matches("look"));
	}

	[Fact]
	public void MoveCommand_MovesToExitRoom()
	{
		var (context, _) = CreateContext(command: "north");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
	}

	[Fact]
	public void MoveCommand_NoExitStaysPut()
	{
		var (context, output) = CreateContext(command: "south");
		var command = new MoveCommand();

		command.Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Contains(output, l => l.Contains("can't go south", StringComparison.OrdinalIgnoreCase));
	}

	[Fact]
	public void LookCommand_RendersCurrentRoom()
	{
		var (context, output) = CreateContext();
		var command = new LookCommand();

		command.Execute(context);

		Assert.Contains("Hall", output);
		Assert.Contains("A plain hall.", output);
	}

	[Fact]
	public void HelpCommand_ListsAllCommands()
	{
		var commands = new List<BaseCommand>
		{
			new MoveCommand(),
			new LookCommand(),
			new QuitCommand(),
		};
		commands.Add(new HelpCommand(commands));

		var (context, output) = CreateContext();
		commands.OfType<HelpCommand>().Single().Execute(context);

		var text = string.Join("\n", output);
		Assert.Contains("Available commands:", text);
		Assert.Contains("north", text);
		Assert.Contains("look (l)", text);
		Assert.Contains("quit (q)", text);
		Assert.Contains("help (h, ?)", text);
	}

	[Fact]
	public void QuitCommand_IsTerminating()
	{
		Assert.True(new QuitCommand().IsTerminating);
		Assert.Contains("quit", new QuitCommand().Names);
		Assert.Contains("q", new QuitCommand().Names);
	}
}
