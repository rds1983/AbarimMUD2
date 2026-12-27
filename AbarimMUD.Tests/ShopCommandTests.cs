using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class ShopCommandTests
{
	private static Item CreateWeapon(string id, string shortName, int price) => new()
	{
		Id = id,
		ShortName = shortName,
		Description = "A weapon.",
		Keywords = { id.Replace("iron", "").ToLowerInvariant(), "weapon" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Slash,
		DamageRange = new ValueRange(1, 2),
		Price = price,
	};

	private static Item CreatePotion(string id, string shortName, int price) => new()
	{
		Id = id,
		ShortName = shortName,
		Description = "A potion.",
		Keywords = { "potion" },
		Type = ItemType.Potion,
		Price = price,
	};

	private static Item CreateArmor(string id, string shortName, int price) => new()
	{
		Id = id,
		ShortName = shortName,
		Description = "Armor.",
		Keywords = { "armor" },
		Type = ItemType.EquipmentBody,
		Price = price,
	};

	private static (Game Game, Player Player, MobileInstance? Shopkeeper) CreateGame(
		bool includeShopkeeper = true)
	{
		var sword = CreateWeapon("ironSword", "an iron sword", 800);
		var dagger = CreateWeapon("ironDagger", "an iron dagger", 500);
		var potion = CreatePotion("novicePotionOfHealing", "a novice potion of healing", 200);
		var armor = CreateArmor("ironCuirass", "an iron cuirass", 1000);

		var shop = new Shop
		{
			Id = "smithy",
			UnlimitedItems = { new Item { Id = "ironSword" }, new Item { Id = "novicePotionOfHealing" } },
			ItemTypes = new HashSet<ItemType>
			{
				ItemType.EquipmentWeapon,
				ItemType.Potion,
				ItemType.EquipmentShield,
			},
		};
		shop.LimitedItems.Add(new ItemInstance(new Item { Id = "ironDagger" }), 2);

		var room = new Room { Id = 1, Name = "Shop", Description = "A shop." };
		if (includeShopkeeper)
			room.AddMobileSpawn("merchant");

		var merchant = new Mobile
		{
			Id = "merchant",
			ShortName = "a merchant",
			Description = "A merchant.",
			Keywords = { "merchant" },
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
			Shop = new Shop { Id = "smithy" },
		};

		var playerClass = new PlayerClass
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
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { merchant },
			playerClasses: new[] { playerClass },
			items: new[] { sword, dagger, potion, armor },
			shops: new[] { shop },
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = game.PlayerClasses["warrior"],
			Gold = 1000,
		};
		game.AddPlayerInstance(player, room);

		return (game, player, game.MobileInstances.SingleOrDefault());
	}

	private static (CommandContext Context, List<string> Output) CreateContext(
		Player player,
		string command,
		string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			player,
			command,
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		return (context, output);
	}

	[Fact]
	public void MobileInstance_ShopInventorySeedsLimitedItemsAndLooksUpByNumberOrKeyword()
	{
		var (game, _, shopkeeper) = CreateGame();
		Assert.NotNull(shopkeeper);

		Assert.Equal("an iron sword", shopkeeper!.GetShopItemByNumber(1)!.Name);
		Assert.Equal("a novice potion of healing", shopkeeper.GetShopItemByNumber(2)!.Name);
		Assert.Equal("an iron dagger", shopkeeper.GetShopItemByNumber(3)!.Name);
		Assert.Null(shopkeeper.GetShopItemByNumber(4));
		Assert.Equal("an iron sword", shopkeeper.GetShopItemByKeyword("sword")!.Name);
		Assert.Equal("an iron dagger", shopkeeper.GetShopItemByKeyword("dagger")!.Name);

		var dagger = game.Items["ironDagger"];
		Assert.Equal(2, shopkeeper.ShopInventory.GetQuantity(new ItemInstance(dagger)));

		shopkeeper.ShopAddItem(new ItemInstance(game.Items["ironSword"]), -1);
		Assert.Equal(2, shopkeeper.ShopInventory.GetQuantity(new ItemInstance(dagger)));

		shopkeeper.ShopAddItem(new ItemInstance(dagger), -2);
		Assert.Equal(0, shopkeeper.ShopInventory.GetQuantity(new ItemInstance(dagger)));
	}

	[Fact]
	public void ListCommand_ReportsShopStock()
	{
		var (_, player, _) = CreateGame();
		var (context, output) = CreateContext(player, "list", string.Empty);

		new ListCommand().Execute(context);

		Assert.NotEmpty(output);
	}

	[Fact]
	public void BuyCommand_BuysUnlimitedItemByNumber()
	{
		var (game, player, shopkeeper) = CreateGame();
		var sword = game.Items["ironSword"];
		var dagger = game.Items["ironDagger"];
		var (context, _) = CreateContext(player, "buy", "1");

		new BuyCommand().Execute(context);

		Assert.Equal(200L, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.Equal(2, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));
	}

	[Fact]
	public void BuyCommand_BuysLimitedItemByKeywordAndDepletesStock()
	{
		var (game, player, shopkeeper) = CreateGame();
		var dagger = game.Items["ironDagger"];
		var (context, _) = CreateContext(player, "buy", "dagger");

		new BuyCommand().Execute(context);

		Assert.Equal(500L, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(1, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));

		new BuyCommand().Execute(CreateContext(player, "buy", "3").Context);

		Assert.Equal(0L, player.Gold);
		Assert.Equal(2, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Empty(shopkeeper.ShopInventory.Entries);
	}

	[Fact]
	public void BuyCommand_RejectsAmbiguousKeywordWithoutChangingState()
	{
		var (game, player, shopkeeper) = CreateGame();
		var sword = game.Items["ironSword"];
		var dagger = game.Items["ironDagger"];
		var (context, output) = CreateContext(player, "buy", "weapon");

		new BuyCommand().Execute(context);

		Assert.Equal(1000L, player.Gold);
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(2, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void SellCommand_RejectsAmbiguousKeywordWithoutChangingState()
	{
		var (game, player, shopkeeper) = CreateGame();
		var sword = game.Items["ironSword"];
		var dagger = game.Items["ironDagger"];
		player.Gold = 0;
		player.Inventory.Add(new ItemInstance(sword), 1);
		player.Inventory.Add(new ItemInstance(dagger), 1);
		var (context, output) = CreateContext(player, "sell", "weapon");

		new SellCommand().Execute(context);

		Assert.Equal(0L, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(2, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void BuyCommand_RejectsWhenCannotAffordWithoutChangingState()
	{
		var (game, player, _) = CreateGame();
		var sword = game.Items["ironSword"];
		player.Gold = 799;
		var (context, output) = CreateContext(player, "buy", "1");

		new BuyCommand().Execute(context);

		Assert.Equal(799L, player.Gold);
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void SellCommand_PaysHalfPriceAndAddsLimitedStock()
	{
		var (game, player, shopkeeper) = CreateGame();
		var sword = game.Items["ironSword"];
		var dagger = game.Items["ironDagger"];
		player.Gold = 0;
		player.Inventory.Add(new ItemInstance(sword), 1);
		player.Inventory.Add(new ItemInstance(dagger), 1);

		new SellCommand().Execute(CreateContext(player, "sell", "sword").Context);
		new SellCommand().Execute(CreateContext(player, "sell", "dagger").Context);

		Assert.Equal(400L + 250L, player.Gold);
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(dagger)));
		Assert.Equal(3, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));
	}

	[Fact]
	public void SellCommand_AcceptsAnyItemTypeWhenShopItemTypesIsNull()
	{
		var (game, player, shopkeeper) = CreateGame();
		var armor = game.Items["ironCuirass"];
		game.Shops["smithy"].ItemTypes = null;
		player.Gold = 0;
		player.Inventory.Add(new ItemInstance(armor), 1);

		new SellCommand().Execute(CreateContext(player, "sell", "armor").Context);

		Assert.Equal(500L, player.Gold);
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(armor)));
		Assert.Equal(1, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(armor)));
	}

	[Fact]
	public void SellCommand_RejectsItemTypeShopDoesNotBuy()
	{
		var (game, player, shopkeeper) = CreateGame();
		var armor = game.Items["ironCuirass"];
		var dagger = game.Items["ironDagger"];
		player.Gold = 0;
		player.Inventory.Add(new ItemInstance(armor), 1);
		var (context, output) = CreateContext(player, "sell", "armor");

		new SellCommand().Execute(context);

		Assert.Equal(0L, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(armor)));
		Assert.Equal(2, shopkeeper!.ShopInventory.GetQuantity(new ItemInstance(dagger)));
		Assert.NotEmpty(output);
	}

	[Fact]
	public void BuySellList_WithoutShopkeeperDoNothing()
	{
		var (game, player, _) = CreateGame(includeShopkeeper: false);
		var sword = game.Items["ironSword"];
		player.Inventory.Add(new ItemInstance(sword), 1);
		player.Gold = 500;

		new BuyCommand().Execute(CreateContext(player, "buy", "1").Context);
		new SellCommand().Execute(CreateContext(player, "sell", "sword").Context);
		var (listContext, listOutput) = CreateContext(player, "list", string.Empty);
		new ListCommand().Execute(listContext);

		Assert.Equal(500L, player.Gold);
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(sword)));
		Assert.NotEmpty(listOutput);
	}
}
