using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class EnchantmentLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-enchantment-tests-" + Guid.NewGuid().ToString("N"));

	public EnchantmentLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "enchantments"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteEnchantment(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "enchantments", fileName), json);

	[Fact]
	public void Load_ReadsOneEnchantmentPerFile()
	{
		WriteEnchantment("accuracy.json", """
			{
			  "id": "accuracy",
			  "name": "accuracy",
			  "keywords": [ "accuracy" ],
			  "enchantmentStones": 4,
			  "price": 1000,
			  "affects": { "attackBonus": 10 },
			  "slotTypes": [],
			  "materials": [ "leather" ]
			}
			""");
		WriteEnchantment("fury.json", """
			{
			  "id": "fury",
			  "name": "fury",
			  "keywords": [ "fury" ],
			  "enchantmentStones": 10,
			  "price": 10000,
			  "affects": { "attackBonus": 20, "damage": 2 },
			  "slotTypes": [ "equipmentWeapon" ],
			  "materials": []
			}
			""");

		var enchantments = new EnchantmentLoader(_dataDirectory).Load();

		Assert.Equal(2, enchantments.Count);
		var accuracy = Assert.Single(enchantments, e => e.Id == "accuracy");
		Assert.Equal(4, accuracy.EnchantmentStones);
		Assert.Equal(1000, accuracy.Price);
		Assert.Equal(10, accuracy.Affects[ModifierType.AttackBonus]);
		Assert.Empty(accuracy.SlotTypes);
		Assert.Equal("leather", Assert.Single(accuracy.Materials));

		var fury = Assert.Single(enchantments, e => e.Id == "fury");
		Assert.Equal(20, fury.Affects[ModifierType.AttackBonus]);
		Assert.Equal(2, fury.Affects[ModifierType.Damage]);
		Assert.Equal(ItemType.EquipmentWeapon, Assert.Single(fury.SlotTypes));
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFolderMissing()
	{
		var empty = Path.Combine(
			Path.GetTempPath(), "abarim-enchantment-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new EnchantmentLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsFileNameNotMatchingId()
	{
		WriteEnchantment("wrong.json", """
			{
			  "id": "accuracy",
			  "name": "accuracy",
			  "keywords": [ "accuracy" ],
			  "affects": { "attackBonus": 10 }
			}
			""");

		Assert.Throws<GameDataException>(
			() => new EnchantmentLoader(_dataDirectory).Load());
	}
}

public sealed class EnchantmentValidationTests
{
	private static Enchantment CreateValid() => new()
	{
		Id = "accuracy",
		Name = "accuracy",
		Keywords = { "accuracy" },
		Affects = { [ModifierType.AttackBonus] = 10 },
	};

	[Fact]
	public void Enchantment_Validates()
	{
		CreateValid().Validate();
	}

	[Fact]
	public void Enchantment_RejectsUnknownAffect()
	{
		var enchantment = CreateValid();
		enchantment.Affects.Clear();
		enchantment.Affects[(ModifierType)999] = 1;

		Assert.Throws<GameDataException>(enchantment.Validate);
	}

	[Fact]
	public void Enchantment_RejectsZeroAffect()
	{
		var enchantment = CreateValid();
		enchantment.Affects[ModifierType.AttackBonus] = 0;

		Assert.Throws<GameDataException>(enchantment.Validate);
	}

	[Fact]
	public void Enchantment_RejectsNonEquipmentSlot()
	{
		var enchantment = CreateValid();
		enchantment.SlotTypes.Add(ItemType.Potion);

		Assert.Throws<GameDataException>(enchantment.Validate);
	}

	[Theory]
	[InlineData(-1)]
	public void Enchantment_RejectsNegativeStoneCost(int stones)
	{
		var enchantment = CreateValid();
		enchantment.EnchantmentStones = stones;

		Assert.Throws<GameDataException>(enchantment.Validate);
	}

	[Fact]
	public void Enchantment_RejectsNegativePrice()
	{
		var enchantment = CreateValid();
		enchantment.Price = -1;

		Assert.Throws<GameDataException>(enchantment.Validate);
	}
}
