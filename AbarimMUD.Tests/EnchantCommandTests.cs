using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class EnchantCommandTests
{
	private static Item CreateSword() => new()
	{
		Id = "ironSword",
		ShortName = "an iron sword",
		Description = "An iron sword.",
		Keywords = { "sword", "ironsword" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Slash,
		DamageRange = new ValueRange(2, 8),
		Price = 800,
		Material = "iron",
		EnchantmentTier = 1,
	};

	private static Item CreateTunic() => new()
	{
		Id = "leatherTunic",
		ShortName = "a leather tunic",
		Description = "A leather tunic.",
		Keywords = { "tunic", "leathertunic" },
		Type = ItemType.EquipmentBody,
		Price = 1000,
		Material = "leather",
		EnchantmentTier = 1,
		WornAffects = { [ModifierType.ArmorClass] = 9 },
	};

	private static Item CreateCloak() => new()
	{
		Id = "cloakOfTheRookie",
		ShortName = "a cloak of the rookie",
		Description = "A cloak.",
		Keywords = { "cloak" },
		Type = ItemType.EquipmentCloak,
		Price = 1000,
		WornAffects = { [ModifierType.AttackBonus] = 10 },
	};

	private static Item CreateStone() => new()
	{
		Id = "tinyEnchantmentStone",
		ShortName = "a tiny enchantment stone",
		Description = "A stone.",
		Keywords = { "tiny", "enchantment", "stone", "tinyenchantmentstone" },
		Type = ItemType.Enchant1,
		Price = 1000,
	};

	private static Enchantment CreateAccuracy() => new()
	{
		Id = "accuracy",
		Name = "accuracy",
		Keywords = { "accuracy" },
		EnchantmentStones = 4,
		Price = 1000,
		Affects = { [ModifierType.AttackBonus] = 10 },
		Materials = { "leather" },
	};

	private static Enchantment CreateFury() => new()
	{
		Id = "fury",
		Name = "fury",
		Keywords = { "fury" },
		EnchantmentStones = 10,
		Price = 10000,
		Affects = { [ModifierType.AttackBonus] = 20, [ModifierType.Damage] = 2 },
		SlotTypes = { ItemType.EquipmentWeapon },
	};

	private static Enchantment CreateHealth() => new()
	{
		Id = "health",
		Name = "health",
		Keywords = { "health" },
		EnchantmentStones = 2,
		Price = 1000,
		Affects = { [ModifierType.Hitpoints] = 5 },
	};

	private static Game CreateGame(
		bool includeEnchanter = true,
		IEnumerable<Account>? accounts = null,
		IEnumerable<Player>? players = null)
	{
		var room = new Room { Id = 1, Name = "Magic Shop", Description = "A dim shop." };
		if (includeEnchanter)
			room.AddMobileSpawn("enchanter");

		var enchanter = new Mobile
		{
			Id = "enchanter",
			ShortName = "the enchanter",
			Description = "An enchanter.",
			Keywords = { "enchanter" },
			Flags = MobileFlags.Sentinel | MobileFlags.Enchanter,
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
		};
		var warrior = new PlayerClass
		{
			Id = "warrior",
			Name = "Warrior",
			Description = "A warrior.",
			StartingHitpoints = 100,
			StartingMana = 100,
			StartingMoves = 100,
		};

		var game = new Game(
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
			accounts ?? Array.Empty<Account>(),
			players ?? Array.Empty<Player>(),
			mobiles: new[] { enchanter },
			playerClasses: new[] { warrior },
			items: new[] { CreateSword(), CreateTunic(), CreateCloak(), CreateStone() },
			enchantments: new[] { CreateAccuracy(), CreateFury(), CreateHealth() },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();

		return game;
	}

	private static Player AddPlayer(Game game)
	{
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["warrior"],
			Gold = 10000,
		};
		game.AddPlayerInstance(player, game.GetStartingRoom());
		return player;
	}

	private static CommandContext CreateContext(Player player, string argument) =>
		new(
			player,
			"enchant",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			_ => { });

	private static ItemInstance Give(Game game, Player player, string itemId, int quantity = 1)
	{
		var instance = new ItemInstance(game.Items[itemId]);
		player.Inventory.Add(instance, quantity);
		return instance;
	}

	[Fact]
	public void Game_ResolvesEnchantmentOnPlayerItem()
	{
		var account = new Account { Name = "acct" };
		account.SetPassword("secret");
		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass { Id = "warrior" },
		};
		var tunic = new ItemInstance(new Item { Id = "leatherTunic" })
		{
			Enchantment = new Enchantment { Id = "accuracy" },
		};
		player.Inventory.Add(tunic, 1);

		var game = CreateGame(
			includeEnchanter: false,
			accounts: new[] { account },
			players: new[] { player });

		var found = Assert.Single(player.Inventory.Entries).Item;
		Assert.Same(game.Items["leatherTunic"], found.Definition);
		Assert.Same(game.Enchantments["accuracy"], found.Enchantment);
		Assert.Equal("a leather tunic of accuracy", found.Name);
	}

	[Fact]
	public void Enchant_ListShowsOptionsWithoutChangingItems()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var tunic = Give(game, player, "leatherTunic");

		new EnchantCommand().Execute(CreateContext(player, "list"));

		Assert.Null(tunic.Enchantment);
		Assert.Equal(10000L, player.Gold);
	}

	[Fact]
	public void Enchant_RequiresAnEnchanter()
	{
		var game = CreateGame(includeEnchanter: false);
		var player = AddPlayer(game);
		Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		Assert.Null(player.Inventory.Find("tunic")!.Enchantment);
		Assert.Equal(4, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
		Assert.Equal(10000L, player.Gold);
	}

	[Fact]
	public void Enchant_AppliesEnchantmentConsumesStonesAndGold()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		var tunic = player.Inventory.Find("tunic")!;
		Assert.NotNull(tunic.Enchantment);
		Assert.Equal("accuracy", tunic.Enchantment!.Id);
		Assert.Equal("a leather tunic of accuracy", tunic.Name);
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
		Assert.Equal(9000L, player.Gold);
	}

	[Fact]
	public void Enchant_WorksByNumber()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic 1"));

		Assert.Equal("accuracy", player.Inventory.Find("tunic")!.Enchantment!.Id);
	}

	[Fact]
	public void Enchant_OnlyEnchantsOneItemFromAStack()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		Give(game, player, "leatherTunic", 2);
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		var plain = new ItemInstance(game.Items["leatherTunic"]);
		var enchanted = new ItemInstance(game.Items["leatherTunic"])
		{
			Enchantment = game.Enchantments["accuracy"],
		};
		Assert.Equal(1, player.Inventory.GetQuantity(plain));
		Assert.Equal(1, player.Inventory.GetQuantity(enchanted));
	}

	[Fact]
	public void Enchant_SavesTheEnchantedItem()
	{
		var dataDirectory = Path.Combine(
			Path.GetTempPath(), "abarim-enchant-save-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dataDirectory);
		try
		{
			GameContext.Store = new GameStore(dataDirectory);
			var game = CreateGame();
			var player = AddPlayer(game);
			Give(game, player, "leatherTunic");
			Give(game, player, "tinyEnchantmentStone", 4);

			new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

			var path = AccountPaths.GetPlayerFilePath(
				dataDirectory, player.Account.Name, player.Name);
			Assert.True(File.Exists(path));
			var saved = GameDataSerializer.DeserializePlayer(File.ReadAllText(path));
			var savedTunic = Assert.Single(
				saved.Inventory.Entries,
				entry => entry.Item.Definition.Id == "leatherTunic");
			Assert.Equal("accuracy", savedTunic.Item.Enchantment!.Id);
		}
		finally
		{
			if (Directory.Exists(dataDirectory))
				Directory.Delete(dataDirectory, recursive: true);
		}
	}

	[Fact]
	public void Enchantment_AffectsWornStats()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));
		var tunic = player.Inventory.Find("tunic")!;
		player.Inventory.Add(tunic, -1);
		player.Equip(tunic);

		Assert.Equal(10, player.CreatureStats.Attacks[0].AttackBonus);
		Assert.Equal(9, player.CreatureStats.ArmorClass);
	}

	[Fact]
	public void Enchant_RejectsItemWithoutEnchantmentTier()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var cloak = Give(game, player, "cloakOfTheRookie");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "cloak accuracy"));

		Assert.Null(cloak.Enchantment);
		Assert.Equal(4, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
		Assert.Equal(10000L, player.Gold);
	}

	[Fact]
	public void Enchant_RejectsSlotRestrictedEnchantment()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var tunic = Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 12);

		new EnchantCommand().Execute(CreateContext(player, "tunic fury"));

		Assert.Null(tunic.Enchantment);
		Assert.Equal(12, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
	}

	[Fact]
	public void Enchant_RejectsMaterialRestrictedEnchantment()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var sword = Give(game, player, "ironSword");
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "sword accuracy"));

		Assert.Null(sword.Enchantment);
		Assert.Equal(4, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
	}

	[Fact]
	public void Enchant_RejectsAlreadyEnchantedItem()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var tunic = Give(game, player, "leatherTunic");
		tunic.Enchantment = game.Enchantments["health"];
		Give(game, player, "tinyEnchantmentStone", 4);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		Assert.Equal("health", tunic.Enchantment!.Id);
		Assert.Equal(4, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
	}

	[Fact]
	public void Enchant_RejectsMissingStonesWithoutSpendingGold()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var tunic = Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 3);

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		Assert.Null(tunic.Enchantment);
		Assert.Equal(3, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
		Assert.Equal(10000L, player.Gold);
	}

	[Fact]
	public void Enchant_RejectsInsufficientGoldWithoutConsumingStones()
	{
		var game = CreateGame();
		var player = AddPlayer(game);
		var tunic = Give(game, player, "leatherTunic");
		Give(game, player, "tinyEnchantmentStone", 4);
		player.Gold = 999;

		new EnchantCommand().Execute(CreateContext(player, "tunic accuracy"));

		Assert.Null(tunic.Enchantment);
		Assert.Equal(4, player.Inventory.GetQuantity(new ItemInstance(game.Items["tinyEnchantmentStone"])));
		Assert.Equal(999L, player.Gold);
	}
}
