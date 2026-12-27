using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class ShopLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-shop-tests-" + Guid.NewGuid().ToString("N"));

	public ShopLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "shops"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteShop(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "shops", fileName), json);

	[Fact]
	public void Load_ReadsShopStockAndItemTypes()
	{
		WriteShop("smithy.json", """
			{
			  "id": "smithy",
			  "unlimitedItems": [ "ironSword", "ironShield" ],
			  "limitedItems": [
			    { "item": "ironDagger", "quantity": 2 }
			  ],
			  "itemTypes": [ "equipmentWeapon", "equipmentShield" ]
			}
			""");

		var shop = Assert.Single(new ShopLoader(_dataDirectory).Load());

		Assert.Equal("smithy", shop.Id);
		Assert.Equal(2, shop.UnlimitedItems.Count);
		Assert.Equal("ironSword", shop.UnlimitedItems[0].Id);
		Assert.Equal(2, shop.LimitedItems.Entries.Single().Quantity);
		Assert.Equal("ironDagger", shop.LimitedItems.Entries.Single().Item.Definition.Id);
		Assert.NotNull(shop.ItemTypes);
		Assert.Contains(ItemType.EquipmentWeapon, shop.ItemTypes);
		Assert.Contains(ItemType.EquipmentShield, shop.ItemTypes);
	}

	[Fact]
	public void Load_ReadsCraftingRecipes()
	{
		WriteShop("alchemist.json", """
			{
			  "id": "alchemist",
			  "unlimitedItems": [],
			  "limitedItems": [],
			  "itemTypes": null,
			  "crafting": [
			    {
			      "result": "novicePotionOfHealing",
			      "components": [ { "item": "rabbitHeart", "quantity": 2 } ],
			      "price": 10
			    }
			  ]
			}
			""");

		var shop = Assert.Single(new ShopLoader(_dataDirectory).Load());

		var recipe = Assert.Single(shop.Crafting);
		Assert.Equal("novicePotionOfHealing", recipe.Result.Id);
		Assert.Equal(10, recipe.Price);
		var component = Assert.Single(recipe.Components.Entries);
		Assert.Equal("rabbitHeart", component.Item.Definition.Id);
		Assert.Equal(2, component.Quantity);
	}

	[Fact]
	public void Load_ReadsNullItemTypesAsAcceptAny()
	{
		WriteShop("secondHandShop.json", """
			{
			  "id": "secondHandShop",
			  "unlimitedItems": [],
			  "limitedItems": [],
			  "itemTypes": null
			}
			""");

		var shop = Assert.Single(new ShopLoader(_dataDirectory).Load());

		Assert.Null(shop.ItemTypes);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFolderMissing()
	{
		var empty = Path.Combine(Path.GetTempPath(), "abarim-shop-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new ShopLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsFileNameNotMatchingId()
	{
		WriteShop("wrong.json", """
			{
			  "id": "smithy",
			  "unlimitedItems": [],
			  "limitedItems": [],
			  "itemTypes": []
			}
			""");

		Assert.Throws<GameDataException>(() => new ShopLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsDuplicateShopIds()
	{
		const string json = """
			{
			  "id": "smithy",
			  "unlimitedItems": [],
			  "limitedItems": [],
			  "itemTypes": []
			}
			""";
		WriteShop("smithy.json", json);
		WriteShop("smithy2.json", json);

		Assert.Throws<GameDataException>(() => new ShopLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsUnknownItemType()
	{
		WriteShop("smithy.json", """
			{
			  "id": "smithy",
			  "unlimitedItems": [],
			  "limitedItems": [],
			  "itemTypes": [ "notAType" ]
			}
			""");

		Assert.Throws<GameDataException>(() => new ShopLoader(_dataDirectory).Load());
	}

	private static Item CreateItem(string id, int price = 100) => new()
	{
		Id = id,
		ShortName = $"an {id}",
		Description = "An item.",
		Keywords = { id },
		Type = ItemType.Potion,
		Price = price,
	};

	private static Game CreateGame(
		IEnumerable<Item> items,
		IEnumerable<Shop>? shops = null,
		IEnumerable<Mobile>? mobiles = null)
	{
		return new Game(
			new World(new[]
			{
				new Area
				{
					Name = "Area",
					Description = "Desc",
					IdRange = new IdRange(1, 10),
					RepopPeriodMinutes = 5,
					Rooms = { new Room { Id = 1, Name = "Room", Description = "A room." } },
				},
			}),
			new GameSettings { StartingRoom = new Room { Id = 1 } },
			Array.Empty<Account>(),
			Array.Empty<Player>(),
			mobiles: mobiles,
			items: items,
			shops: shops,
			moveCosts: new[] { new MoveCost { Type = RoomType.Indoor, Moves = 1 } });
	}

	[Fact]
	public void Game_ResolvesShopAndMobileReferences()
	{
		var sword = CreateItem("ironSword", 800);
		var shop = new Shop
		{
			Id = "smithy",
			UnlimitedItems = { new Item { Id = "ironSword" } },
			ItemTypes = new HashSet<ItemType> { ItemType.EquipmentWeapon },
		};
		var mobile = new Mobile
		{
			Id = "merchant",
			ShortName = "a merchant",
			Description = "A merchant.",
			Keywords = { "merchant" },
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
			Shop = new Shop { Id = "smithy" },
		};

		var game = CreateGame(new[] { sword }, new[] { shop }, new[] { mobile });

		Assert.True(game.TryGetShop("smithy", out var loadedShop));
		Assert.Same(shop, loadedShop);
		Assert.Same(shop, mobile.Shop);
		Assert.Same(sword, shop.UnlimitedItems.Single());
	}

	[Fact]
	public void Game_RejectsMobileReferencingUnknownShop()
	{
		var mobile = new Mobile
		{
			Id = "merchant",
			ShortName = "a merchant",
			Description = "A merchant.",
			Keywords = { "merchant" },
			Attacks = { new Attack { AttackType = AttackType.Hit, MinimumDamage = 1, MaximumDamage = 1 } },
			Shop = new Shop { Id = "missing" },
		};

		Assert.Throws<GameDataException>(() => CreateGame(Array.Empty<Item>(), mobiles: new[] { mobile }));
	}

	[Fact]
	public void Game_RejectsShopReferencingUnknownItem()
	{
		var shop = new Shop
		{
			Id = "smithy",
			UnlimitedItems = { new Item { Id = "missing" } },
		};

		Assert.Throws<GameDataException>(
			() => CreateGame(Array.Empty<Item>(), new[] { shop }));
	}

	[Fact]
	public void Game_RejectsCraftingRecipeReferencingUnknownItem()
	{
		var shop = new Shop
		{
			Id = "alchemist",
			Crafting =
			{
				new CraftingRecipe
				{
					Result = new Item { Id = "missing" },
					Price = 10,
				},
			},
		};

		Assert.Throws<GameDataException>(
			() => CreateGame(Array.Empty<Item>(), new[] { shop }));
	}
}
