using AbarimMUD.Console.Commands;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class MoveCommandTests
{
	private static (Game Game, Player Player) CreateGame(int startingMoves = 10)
	{
		var hall = new Room { Id = 1, Name = "Hall", Description = "A hall.", Type = RoomType.Street };
		var grove = new Room { Id = 2, Name = "Grove", Description = "A grove.", Type = RoomType.Woodland };
		var river = new Room { Id = 3, Name = "River", Description = "A river.", Type = RoomType.Water };
		var beyond = new Room { Id = 11, Name = "Beyond", Description = "Beyond.", Type = RoomType.Street };
		hall.Exits[Direction.North] = new Room { Id = 2 };
		grove.Exits[Direction.East] = new Room { Id = 3 };
		grove.Exits[Direction.West] = new Room { Id = 11 };

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { hall, grove, river },
				},
				new Area
				{
					Name = "Far Land",
					Description = "Desc",
					IdRange = new IdRange(11, 20),
					RepopPeriodMinutes = 5,
					Rooms = { beyond },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[]
			{
				new MoveCost { Type = RoomType.Street, Moves = 1 },
				new MoveCost { Type = RoomType.Woodland, Moves = 3 },
				new MoveCost { Type = RoomType.Water, Moves = 4 },
			});

		GameContext.Game = game;
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass
			{
				StartingHitpoints = 100,
				StartingMana = 100,
				StartingMoves = startingMoves,
			},
		};
		game.AddPlayerInstance(player, hall);
		return (game, player);
	}

	private static CommandContext CreateContext(
		Player player,
		string command,
		List<string> output)
	{
		return new CommandContext(
			player,
			command,
			string.Empty,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
	}

	[Fact]
	public void MoveCommand_SubtractsDestinationRoomTypeCost()
	{
		var (_, player) = CreateGame(startingMoves: 10);
		var movesBefore = player.CurrentMoves;
		var context = CreateContext(player, "north", new List<string>());

		new MoveCommand().Execute(context);

		Assert.Equal(2, context.CurrentRoom.Id);
		Assert.Equal(movesBefore - 3, player.CurrentMoves);
	}

	[Fact]
	public void MoveCommand_ChargesEachDestinationRoom()
	{
		var (_, player) = CreateGame(startingMoves: 10);
		var context = CreateContext(player, "north", new List<string>());

		new MoveCommand().Execute(context);
		context = CreateContext(player, "east", new List<string>());
		new MoveCommand().Execute(context);

		Assert.Equal(3, context.CurrentRoom.Id);
		Assert.Equal(3, player.CurrentMoves);
	}

	[Fact]
	public void MoveCommand_RefusesMoveWhenMovesAreInsufficient()
	{
		var (_, player) = CreateGame(startingMoves: 2);
		var output = new List<string>();
		var context = CreateContext(player, "north", output);

		new MoveCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Equal(2, player.CurrentMoves);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void MoveCommand_NoExitSpendsNoMoves()
	{
		var (_, player) = CreateGame(startingMoves: 10);
		var output = new List<string>();
		var context = CreateContext(player, "south", output);

		new MoveCommand().Execute(context);

		Assert.Equal(1, context.CurrentRoom.Id);
		Assert.Equal(10, player.CurrentMoves);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void MoveCommand_AddsMessageWhenEnteringAnotherArea()
	{
		var (_, player) = CreateGame();
		var withinArea = new List<string>();
		new MoveCommand().Execute(CreateContext(player, "north", withinArea));

		var acrossAreas = new List<string>();
		var context = CreateContext(player, "west", acrossAreas);
		new MoveCommand().Execute(context);

		Assert.Equal(11, context.CurrentRoom.Id);
		Assert.Equal(withinArea.Count + 1, acrossAreas.Count);
	}
}
