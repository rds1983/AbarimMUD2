using AbarimMUD.Console.Commands;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public sealed class MakeCommandTests
{
	private static Item CreateItem(
		string id,
		string shortName,
		ItemType type,
		params string[] keywords) => new()
	{
		Id = id,
		ShortName = shortName,
		Description = "An item.",
		Keywords = keywords.ToList(),
		Type = type,
		Price = 10,
	};

	private static CraftingRecipe CreateRecipe(
		string resultId,
		(string ItemId, int Quantity)[] components,
		int price)
	{
		var recipe = new CraftingRecipe
		{
			Result = new Item { Id = resultId },
			Price = price,
		};
		foreach (var (itemId, quantity) in components)
			recipe.Components.Add(new ItemInstance(new Item { Id = itemId }), quantity);
		return recipe;
	}

	private static (Game Game, Player Player, MobileInstance Shopkeeper) CreateGame(
		bool includeShopkeeper = true)
	{
		var heart = CreateItem("rabbitHeart", "a rabbit heart", ItemType.AlchemicalComponent, "heart", "rabbit");
		var wolfHeart = CreateItem("wolfHeart", "a wolf heart", ItemType.AlchemicalComponent, "heart", "wolf");
		var healing = CreateItem(
			"novicePotionOfHealing", "a novice potion of healing", ItemType.Potion, "potion", "healing");
		var mana = CreateItem(
			"novicePotionOfMana", "a novice potion of mana", ItemType.Potion, "potion", "mana");

		var shop = new Shop
		{
			Id = "alchemist",
			Crafting =
			{
				CreateRecipe("novicePotionOfHealing", new[] { ("rabbitHeart", 2) }, 10),
				CreateRecipe("novicePotionOfMana", new[] { ("wolfHeart", 1) }, 10),
			},
		};

		var room = new Room { Id = 1, Name = "Shop", Description = "A shop." };
		if (includeShopkeeper)
			room.AddMobileSpawn("alchemist");

		var alchemist = new Mobile
		{
			Id = "alchemist",
			ShortName = "an alchemist",
			Description = "An alchemist.",
			Keywords = { "alchemist" },
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
			Shop = new Shop { Id = "alchemist" },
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
			mobiles: new[] { alchemist },
			playerClasses: new[] { playerClass },
			items: new[] { heart, wolfHeart, healing, mana },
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
			Gold = 100,
		};
		game.AddPlayerInstance(player, room);

		return (game, player, game.MobileInstances.SingleOrDefault()!);
	}

	private static (CommandContext Context, List<string> Output) CreateContext(
		Player player,
		string argument)
	{
		var output = new List<string>();
		var context = new CommandContext(
			player,
			"make",
			argument,
			new TextConnection(new StringReader(""), new StringWriter()),
			output.Add);
		return (context, output);
	}

	[Fact]
	public void Game_ResolvesCraftingRecipeReferences()
	{
		var (game, _, _) = CreateGame();
		var shop = game.Shops["alchemist"];
		var recipe = shop.Crafting[0];

		Assert.Same(game.Items["novicePotionOfHealing"], recipe.Result);
		var component = Assert.Single(recipe.Components.Entries);
		Assert.Same(game.Items["rabbitHeart"], component.Item.Definition);
		Assert.Equal(2, component.Quantity);
		Assert.Equal(10, recipe.Price);
	}

	[Fact]
	public void MakeCommand_ListsCraftingOptions()
	{
		var (_, player, _) = CreateGame();
		var (context, output) = CreateContext(player, "list");

		new MakeCommand().Execute(context);

		Assert.NotEmpty(output);
	}

	[Fact]
	public void MakeCommand_CraftsByNumberAndConsumesComponentsAndGold()
	{
		var (game, player, _) = CreateGame();
		var heart = game.Items["rabbitHeart"];
		var healing = game.Items["novicePotionOfHealing"];
		player.Inventory.Add(new ItemInstance(heart), 2);

		new MakeCommand().Execute(CreateContext(player, "1").Context);

		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(healing)));
		Assert.Equal(90L, player.Gold);
	}

	[Fact]
	public void MakeCommand_CraftsByKeyword()
	{
		var (game, player, _) = CreateGame();
		var heart = game.Items["rabbitHeart"];
		var healing = game.Items["novicePotionOfHealing"];
		player.Inventory.Add(new ItemInstance(heart), 2);

		new MakeCommand().Execute(CreateContext(player, "healing").Context);

		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(healing)));
		Assert.Equal(90L, player.Gold);
	}

	[Fact]
	public void MakeCommand_RejectsAmbiguousKeywordWithoutCrafting()
	{
		var (game, player, _) = CreateGame();
		var heart = game.Items["rabbitHeart"];
		player.Inventory.Add(new ItemInstance(heart), 2);
		var (context, output) = CreateContext(player, "potion");

		new MakeCommand().Execute(context);

		Assert.Equal(2, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(100L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void MakeCommand_RejectsMissingComponentsWithoutSpendingGold()
	{
		var (game, player, _) = CreateGame();
		var heart = game.Items["rabbitHeart"];
		var healing = game.Items["novicePotionOfHealing"];
		player.Inventory.Add(new ItemInstance(heart), 1);
		var (context, output) = CreateContext(player, "1");

		new MakeCommand().Execute(context);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(healing)));
		Assert.Equal(100L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void MakeCommand_RejectsInsufficientGoldWithoutConsumingComponents()
	{
		var (game, player, _) = CreateGame();
		var heart = game.Items["rabbitHeart"];
		var healing = game.Items["novicePotionOfHealing"];
		player.Inventory.Add(new ItemInstance(heart), 2);
		player.Gold = 9;
		var (context, output) = CreateContext(player, "1");

		new MakeCommand().Execute(context);

		Assert.Equal(2, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(healing)));
		Assert.Equal(9L, player.Gold);
		Assert.NotEmpty(output);
	}

	[Fact]
	public void MakeCommand_WithoutShopkeeperDoesNothing()
	{
		var (game, player, _) = CreateGame(includeShopkeeper: false);
		var heart = game.Items["rabbitHeart"];
		player.Inventory.Add(new ItemInstance(heart), 2);
		var (context, output) = CreateContext(player, "1");

		new MakeCommand().Execute(context);

		Assert.Equal(2, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(100L, player.Gold);
		Assert.NotEmpty(output);
	}
}
