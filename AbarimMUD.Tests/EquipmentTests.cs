using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class EquipmentTests
{
	private static ItemInstance CreateItem(ItemType type, string id = "item") =>
		new(new Item
		{
			Id = id,
			ShortName = "an item",
			Description = "An item.",
			Keywords = { "item" },
			Type = type,
		});

	private static Room CreateRoom() => new() { Id = 1, Name = "Meadow", Description = "A meadow." };

	public EquipmentTests()
	{
		// A player's stats (the unarmed attack range) read the game settings.
		GameContext.Game = new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 50),
					RepopPeriodMinutes = 5,
					Rooms = { CreateRoom() },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
	}

	[Fact]
	public void ItemInstance_WrapsItsDefinition()
	{
		var definition = new Item
		{
			Id = "ironSword",
			ShortName = "an iron sword",
			Description = "An iron sword.",
			Keywords = { "sword" },
			Type = ItemType.EquipmentWeapon,
		};

		var instance = new ItemInstance(definition);

		Assert.Same(definition, instance.Definition);
		Assert.Equal("an iron sword", instance.Name);
		Assert.Equal(ItemType.EquipmentWeapon, instance.Type);
		Assert.True(instance.MatchesKeyword("sw"));
	}

	[Fact]
	public void Slots_StartEmpty()
	{
		var equipment = new Equipment();

		Assert.Null(equipment.Head);
		Assert.Null(equipment.Weapon);
		Assert.Empty(equipment.WornItems);
	}

	[Fact]
	public void Set_WearsAnItemInItsSlot()
	{
		var equipment = new Equipment();
		var helm = CreateItem(ItemType.EquipmentHead, "ironHelm");

		equipment.Head = helm;

		Assert.Same(helm, equipment.Head);
		Assert.Same(helm, equipment.Get(ItemType.EquipmentHead));
		Assert.Contains(helm, equipment.WornItems);
	}

	[Fact]
	public void Set_NullClearsTheSlot()
	{
		var equipment = new Equipment();
		equipment.Head = CreateItem(ItemType.EquipmentHead);

		equipment.Head = null;

		Assert.Null(equipment.Head);
		Assert.Empty(equipment.WornItems);
	}

	[Fact]
	public void Set_RejectsWrongSlotType()
	{
		var equipment = new Equipment();
		var sword = CreateItem(ItemType.EquipmentWeapon, "ironSword");

		Assert.Throws<GameActionException>(() => equipment.Head = sword);
		Assert.Null(equipment.Head);
	}

	[Fact]
	public void Get_RejectsNonEquipmentSlot()
	{
		var equipment = new Equipment();

		Assert.Throws<ArgumentOutOfRangeException>(() => equipment.Get(ItemType.Potion));
	}

	[Fact]
	public void DifferentSlotsHoldDifferentItems()
	{
		var equipment = new Equipment();
		var helm = CreateItem(ItemType.EquipmentHead, "ironHelm");
		var body = CreateItem(ItemType.EquipmentBody, "ironCuirass");

		equipment.Head = helm;
		equipment.Body = body;

		Assert.Same(helm, equipment.Head);
		Assert.Same(body, equipment.Body);
		Assert.Equal(2, equipment.WornItems.Count);
	}

	[Fact]
	public void Player_RoundTripsEquipmentBySlot()
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.Equipment.Head = CreateItem(ItemType.EquipmentHead, "ironHelm");
		player.Equipment.Weapon = CreateItem(ItemType.EquipmentWeapon, "ironAxe");

		var json = GameDataSerializer.SerializePlayer(player);
		var roundTripped = GameDataSerializer.DeserializePlayer(json);

		Assert.Equal("ironHelm", roundTripped.Equipment.Head!.Definition.Id);
		Assert.Equal("ironAxe", roundTripped.Equipment.Weapon!.Definition.Id);
	}

	[Fact]
	public void Player_RoundTripsEnchantedEquipmentAndInventory()
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		var helm = CreateItem(ItemType.EquipmentHead, "ironHelm");
		helm.Enchantment = new Enchantment { Id = "accuracy" };
		player.Equipment.Head = helm;
		var potion = CreateItem(ItemType.Potion, "novicePotionOfHealing");
		potion.Enchantment = new Enchantment { Id = "health" };
		player.Inventory.Add(potion, 1);

		var json = GameDataSerializer.SerializePlayer(player);
		var roundTripped = GameDataSerializer.DeserializePlayer(json);

		Assert.Equal("accuracy", roundTripped.Equipment.Head!.Enchantment!.Id);
		var entry = Assert.Single(roundTripped.Inventory.Entries);
		Assert.Equal("health", entry.Item.Enchantment!.Id);
		Assert.Contains("\"enchantment\": \"accuracy\"", json);
		Assert.Contains("\"enchantment\": \"health\"", json);
	}

	[Fact]
	public void Player_PersistsOnlyPersistentData()
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.Equipment.Head = CreateItem(ItemType.EquipmentHead, "ironHelm");
		player.MoveTo(CreateRoom());

		var json = GameDataSerializer.SerializePlayer(player);

		// Runtime state must not be written to player.json.
		foreach (var forbidden in new[]
		{
			"currentRoom", "isInWorld", "maxHitpoints", "maxMana", "maxMoves",
			"currentHitpoints", "currentMana", "currentMoves", "isAlive", "keywords",
		})
		{
			Assert.DoesNotContain(forbidden, json);
		}

		// Equipment is persisted with camelCase slot names.
		Assert.Contains("\"head\": \"ironHelm\"", json);
	}

	[Fact]
	public void Creature_StartsWithEmptyEquipment()
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.MoveTo(CreateRoom());
		var wolf = new MobileInstance(
			new Mobile
			{
				Id = "grayWolf",
				ShortName = "a gray wolf",
				Description = "A wolf.",
				Keywords = { "wolf" },
				Attacks = { new Attack { AttackType = AttackType.Bite, MaximumDamage = 5 } },
			},
			CreateRoom());

		Assert.Empty(player.Equipment.WornItems);
		Assert.Empty(wolf.Equipment.WornItems);
		Assert.NotSame(player.Equipment, wolf.Equipment);
	}
}
