using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class InventoryTests
{
	private static Item CreateItem(string id) => new()
	{
		Id = id,
		ShortName = "an item",
		Description = "An item.",
		Keywords = { "item" },
		Type = ItemType.Potion,
	};

	private static ItemInstance Instance(string id) => new(CreateItem(id));

	[Fact]
	public void Add_GroupsSimilarItemsIntoOneEntry()
	{
		var inventory = new Inventory();
		var potion = Instance("novicePotionOfHealing");

		inventory.Add(potion, 2);
		inventory.Add(potion, 3);

		var entry = Assert.Single(inventory.Entries);
		Assert.Equal(5, entry.Quantity);
	}

	[Fact]
	public void Add_KeepsDifferentItemsApart()
	{
		var inventory = new Inventory();

		inventory.Add(Instance("novicePotionOfHealing"), 1);
		inventory.Add(Instance("ironSword"), 1);

		Assert.Equal(2, inventory.Entries.Count);
	}

	[Fact]
	public void Add_NegativeQuantityReducesExistingEntry()
	{
		var inventory = new Inventory();
		var potion = Instance("novicePotionOfHealing");
		inventory.Add(potion, 5);

		inventory.Add(potion, -2);

		Assert.Equal(3, Assert.Single(inventory.Entries).Quantity);
	}

	[Fact]
	public void Add_RemovesEntryWhenQuantityReachesZero()
	{
		var inventory = new Inventory();
		var potion = Instance("novicePotionOfHealing");
		inventory.Add(potion, 2);

		inventory.Add(potion, -2);

		Assert.Empty(inventory.Entries);
	}

	[Fact]
	public void Add_IgnoredWhenAddingNegativeOfAbsentItem()
	{
		var inventory = new Inventory();

		inventory.Add(Instance("novicePotionOfHealing"), -1);

		Assert.Empty(inventory.Entries);
	}

	[Fact]
	public void GetQuantity_ReturnsHeldAmount()
	{
		var inventory = new Inventory();
		inventory.Add(Instance("novicePotionOfHealing"), 4);

		Assert.Equal(4, inventory.GetQuantity(Instance("novicePotionOfHealing")));
		Assert.Equal(0, inventory.GetQuantity(Instance("ironSword")));
	}

	[Fact]
	public void Add_KeepsEnchantedAndUnenchantedStacksApart()
	{
		var inventory = new Inventory();
		var plain = Instance("ironSword");
		var enchanted = Instance("ironSword");
		enchanted.Enchantment = new Enchantment { Id = "accuracy" };
		var sameEnchantment = Instance("ironSword");
		sameEnchantment.Enchantment = new Enchantment { Id = "accuracy" };

		inventory.Add(plain, 1);
		inventory.Add(enchanted, 1);
		inventory.Add(sameEnchantment, 1);

		Assert.Equal(2, inventory.Entries.Count);
		Assert.Equal(1, inventory.GetQuantity(plain));
		Assert.Equal(2, inventory.GetQuantity(enchanted));
	}

	[Fact]
	public void Player_RoundTripsInventoryThroughJson()
	{
		var player = new Player { Name = "Aragorn", Account = new Account { Name = "acct" } };
		player.Inventory.Add(Instance("novicePotionOfHealing"), 4);
		player.Inventory.Add(Instance("ironSword"), 1);

		var roundTripped = GameDataSerializer.DeserializePlayer(
			GameDataSerializer.SerializePlayer(player));

		Assert.Equal(4, roundTripped.Inventory.GetQuantity(Instance("novicePotionOfHealing")));
		Assert.Equal(1, roundTripped.Inventory.GetQuantity(Instance("ironSword")));
	}
}
