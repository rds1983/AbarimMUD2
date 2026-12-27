using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class EquipmentCommandTests : IDisposable
{
	private readonly string _dataDirectory;
	private readonly Game _game;

	public EquipmentCommandTests()
	{
		_dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-equipment-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(_dataDirectory);
		GameContext.Store = new GameStore(_dataDirectory);

		var helm = new Item
		{
			Id = "leatherCap",
			ShortName = "a leather cap",
			Description = "A cap.",
			Keywords = { "cap", "leathercap" },
			Type = ItemType.EquipmentHead,
			Price = 400,
		};
		var room = new Room { Id = 1, Name = "Room", Description = "A room." };
		var warrior = new PlayerClass
		{
			Id = "warrior",
			Name = "Warrior",
			Description = "A warrior.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		};

		_game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			Array.Empty<Mobile>(),
			new[] { warrior },
			new[] { helm },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		_game.World.Areas[0].BuildSpawnSlots();
		GameContext.Game = _game;
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private Player AddPlayer(Game game)
	{
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["warrior"],
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		return player;
	}

	private static CommandContext CreateContext(Player player, string command, string argument) =>
		new(
			player,
			command,
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			_ => { });

	private Player LoadSavedPlayer(string playerName)
	{
		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "acct", playerName);
		return GameDataSerializer.DeserializePlayer(File.ReadAllText(path));
	}

	[Fact]
	public void WearCommand_SavesPlayerEquipment()
	{
		var player = AddPlayer(_game);
		var helm = _game.Items["leatherCap"];
		player.Inventory.Add(new ItemInstance(helm), 1);

		new WearCommand().Execute(CreateContext(player, "wear", "cap"));

		var saved = LoadSavedPlayer(player.Name);
		Assert.Equal("leatherCap", saved.Equipment.Head!.Definition.Id);
		Assert.DoesNotContain(saved.Inventory.Entries, entry => entry.Item.Definition.Id == "leatherCap");
	}

	[Fact]
	public void RemoveCommand_SavesPlayerEquipment()
	{
		var player = AddPlayer(_game);
		var helm = _game.Items["leatherCap"];
		player.Equip(new ItemInstance(helm));

		new RemoveCommand().Execute(CreateContext(player, "remove", "cap"));

		var saved = LoadSavedPlayer(player.Name);
		Assert.Null(saved.Equipment.Head);
		Assert.Contains(saved.Inventory.Entries, entry => entry.Item.Definition.Id == "leatherCap");
	}
}
