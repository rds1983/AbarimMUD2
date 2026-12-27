using AbarimMUD.Combat;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class LootTests
{
	private static Item CreateItem(string id, ItemType type = ItemType.AlchemicalComponent) => new()
	{
		Id = id,
		ShortName = $"a {id}",
		Description = "A loot item.",
		Keywords = { id },
		Type = type,
	};

	private static Mobile CreateMobile(string id, params LootEntry[] loot) => new()
	{
		Id = id,
		ShortName = $"a {id}",
		Description = "A creature.",
		Keywords = { id },
		Level = 1,
		Hitpoints = 10,
		Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
		Loot = loot.ToList(),
	};

	private static (Game Game, Player Player, MobileInstance Mobile) CreateWorld(
		Mobile mobile,
		IEnumerable<Item> items)
	{
		var room = new Room { Id = 1, Name = "Meadow", Description = "A meadow." };
		room.AddMobileSpawn(mobile.Id);

		var game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { room },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: new[] { mobile },
			items: items,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });

		GameContext.Game = game;
		game.World.Areas[0].BuildSpawnSlots();
		game.RespawnAreas();

		var player = new Player
		{
			Name = "Hero",
			Account = new Account { Name = "acct" },
			Class = new PlayerClass
			{
				Id = "warrior",
				StartingHitpoints = 100,
				StartingMana = 100,
				StartingMoves = 100,
			},
		};
		game.AddPlayerInstance(player, room);

		var instance = game.MobileInstances.Single();
		instance.TakeDamage(instance.CurrentHitpoints);
		return (game, player, instance);
	}

	[Fact]
	public void Game_ResolvesMobileLootItemReferences()
	{
		var heart = CreateItem("rabbitHeart");
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item { Id = "rabbitHeart" },
			Percentage = 100,
		});

		var (_, _, instance) = CreateWorld(mobile, new[] { heart });

		Assert.Same(heart, mobile.Loot.Single().Item);
		Assert.Same(heart, instance.Definition.Loot.Single().Item);
	}

	[Fact]
	public void Game_RejectsUnknownLootItem()
	{
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item { Id = "missing" },
			Percentage = 100,
		});

		Assert.Throws<GameDataException>(() => CreateWorld(mobile, Array.Empty<Item>()));
	}

	[Fact]
	public void DeathHandler_GrantsGuaranteedLootToPlayerKiller()
	{
		var heart = CreateItem("rabbitHeart");
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item { Id = "rabbitHeart" },
			Percentage = 100,
		});
		var (_, player, victim) = CreateWorld(mobile, new[] { heart });
		var events = new List<FightEvent>();

		DeathHandler.Process(victim, player, events.Add);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(heart)));
		var lootEvent = Assert.Single(events, e => e.Kind == FightEventKind.Loot);
		Assert.Same(heart, lootEvent.LootItem);
		Assert.NotEmpty(FightRenderer.Render(lootEvent, player, supportsColor: false));
		Assert.Empty(FightRenderer.Render(lootEvent, victim, supportsColor: false));
	}

	[Fact]
	public void DeathHandler_ReportsEveryDroppedItem()
	{
		var heart = CreateItem("rabbitHeart");
		var skin = CreateItem("leatherSkin", ItemType.CraftingMaterial);
		var mobile = CreateMobile(
			"rabbit",
			new LootEntry { Item = new Item { Id = "rabbitHeart" }, Percentage = 100 },
			new LootEntry { Item = new Item { Id = "leatherSkin" }, Percentage = 100 });
		var (_, player, victim) = CreateWorld(mobile, new[] { heart, skin });
		var events = new List<FightEvent>();

		DeathHandler.Process(victim, player, events.Add);

		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(heart)));
		Assert.Equal(1, player.Inventory.GetQuantity(new ItemInstance(skin)));
		Assert.Equal(2, events.Count(e => e.Kind == FightEventKind.Loot));
		Assert.All(
			events.Where(e => e.Kind == FightEventKind.Loot),
			e => Assert.NotEmpty(FightRenderer.Render(e, player, supportsColor: false)));
	}

	[Fact]
	public void DeathHandler_SkipsLootWithZeroPercentage()
	{
		var skin = CreateItem("leatherSkin", ItemType.CraftingMaterial);
		var mobile = CreateMobile("wolf", new LootEntry
		{
			Item = new Item { Id = "leatherSkin" },
			Percentage = 0,
		});
		var (_, player, victim) = CreateWorld(mobile, new[] { skin });
		var events = new List<FightEvent>();

		DeathHandler.Process(victim, player, events.Add);

		Assert.Equal(0, player.Inventory.GetQuantity(new ItemInstance(skin)));
		Assert.DoesNotContain(events, e => e.Kind == FightEventKind.Loot);
	}

	[Fact]
	public void DeathHandler_DoesNotGrantLootToMobileKiller()
	{
		var heart = CreateItem("rabbitHeart");
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item { Id = "rabbitHeart" },
			Percentage = 100,
		});
		var (_, _, victim) = CreateWorld(mobile, new[] { heart });
		var killer = new MobileInstance(
			CreateMobile("bear"),
			new Room { Id = 2, Name = "Woods", Description = "Woods." });

		DeathHandler.Process(victim, killer, _ => { });

		Assert.Equal(0, killer.Inventory.GetQuantity(new ItemInstance(heart)));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(101)]
	public void Mobile_RejectsLootPercentageOutOfRange(int percentage)
	{
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item { Id = "rabbitHeart" },
			Percentage = percentage,
		});

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Mobile_RejectsBlankLootItem()
	{
		var mobile = CreateMobile("rabbit", new LootEntry
		{
			Item = new Item(),
			Percentage = 100,
		});

		Assert.Throws<GameDataException>(mobile.Validate);
	}
}
