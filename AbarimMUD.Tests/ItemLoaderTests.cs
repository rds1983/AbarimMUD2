using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class ItemLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-item-tests-" + Guid.NewGuid().ToString("N"));

	public ItemLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "Items"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteItem(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "Items", fileName), json);

	[Fact]
	public void Load_ReadsOneItemPerFile()
	{
		WriteItem("shortSword.json", """
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword", "shortsword" ],
			  "type": "equipmentWeapon",
			  "attackType": "slash",
			  "damageRange": "3-7"
			}
			""");
		WriteItem("healingPotion.json", """
			{
			  "id": "healingPotion",
			  "shortName": "a healing potion",
			  "description": "A vial of crimson liquid.",
			  "keywords": [ "potion" ],
			  "type": "potion"
			}
			""");

		var items = new ItemLoader(_dataDirectory).Load();

		Assert.Equal(2, items.Count);

		var sword = Assert.Single(items, i => i.Id == "shortSword");
		Assert.Equal(ItemType.EquipmentWeapon, sword.Type);
		Assert.Equal(AttackType.Slash, sword.AttackType);
		Assert.Equal(new ValueRange(3, 7), sword.DamageRange);

		var potion = Assert.Single(items, i => i.Id == "healingPotion");
		Assert.Equal(ItemType.Potion, potion.Type);
		Assert.Null(potion.AttackType);
		Assert.Null(potion.DamageRange);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFolderMissing()
	{
		var empty = Path.Combine(Path.GetTempPath(), "abarim-item-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new ItemLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsFileNameNotMatchingId()
	{
		WriteItem("wrongName.json", """
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsDuplicateIds()
	{
		const string json = """
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword" ],
			  "type": "potion"
			}
			""";
		WriteItem("shortSword.json", json);
		WriteItem("shortSword2.json", json);

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsWeaponWithoutAttackTypeAndDamageRange()
	{
		WriteItem("bareBlade.json", """
			{
			  "id": "bareBlade",
			  "shortName": "a bare blade",
			  "description": "A blade with no combat data.",
			  "keywords": [ "blade" ],
			  "type": "equipmentWeapon"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsInvalidItem()
	{
		WriteItem("broken.json", """
			{
			  "id": "broken",
			  "shortName": "",
			  "description": "Broken.",
			  "keywords": [],
			  "type": "potion"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}
}

public sealed class ItemValidationTests
{
	private static Item CreateValid() => new()
	{
		Id = "shortSword",
		ShortName = "a short sword",
		Description = "A plain short sword.",
		Keywords = { "sword" },
		Type = ItemType.EquipmentWeapon,
		AttackType = AttackType.Slash,
		DamageRange = new ValueRange(3, 7),
	};

	[Fact]
	public void Item_Validates()
	{
		CreateValid().Validate();
	}

	[Fact]
	public void Item_RejectsMissingDescription()
	{
		var item = CreateValid();
		item.Description = "";

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsWeaponWithoutAttackType()
	{
		var item = CreateValid();
		item.AttackType = null;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsWeaponWithoutDamageRange()
	{
		var item = CreateValid();
		item.DamageRange = null;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsAttackTypeOnNonWeapon()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = AttackType.Slash;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsDamageRangeOnNonWeapon()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.DamageRange = new ValueRange(1, 2);

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Theory]
	[InlineData(5, 3)]
	[InlineData(-1, 3)]
	public void Item_RejectsInvalidDamageRange(int min, int max)
	{
		var item = CreateValid();
		item.DamageRange = new ValueRange(min, max);

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_MatchesKeywordByPrefix()
	{
		var item = CreateValid();
		item.Keywords.Add("shortsword");

		Assert.True(item.MatchesKeyword("sw"));
		Assert.True(item.MatchesKeyword("short"));
		Assert.True(item.MatchesKeyword("SHORT"));
		Assert.False(item.MatchesKeyword("axe"));
	}

	[Fact]
	public void DeserializeItem_ReadsDamageRangeFromMinMaxString()
	{
		var item = GameDataSerializer.DeserializeItem("""
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "attackType": "slash",
			  "damageRange": "3-7"
			}
			""");

		Assert.Equal(new ValueRange(3, 7), item.DamageRange);
	}

	[Fact]
	public void SerializeItem_WritesDamageRangeAsMinMaxString()
	{
		var json = GameDataSerializer.SerializeItem(CreateValid());

		Assert.Contains("\"damageRange\": \"3-7\"", json);
	}

	[Fact]
	public void DeserializeItem_RejectsMalformedDamageRange()
	{
		const string json = """
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "attackType": "slash",
			  "damageRange": "seven"
			}
			""";

		Assert.Throws<GameDataException>(() => GameDataSerializer.DeserializeItem(json));
	}

	[Fact]
	public void DeserializeItem_ReadsWornAffects()
	{
		var item = GameDataSerializer.DeserializeItem("""
			{
			  "id": "shortSword",
			  "shortName": "a short sword",
			  "description": "A plain short sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "attackType": "slash",
			  "damageRange": "3-7",
			  "wornAffects": { "attackBonus": 2, "damage": 1 }
			}
			""");

		Assert.Equal(2, item.WornAffects[ModifierType.AttackBonus]);
		Assert.Equal(1, item.WornAffects[ModifierType.Damage]);
	}

	[Fact]
	public void SerializeItem_WritesWornAffects()
	{
		var item = CreateValid();
		item.WornAffects[ModifierType.ArmorClass] = 4;

		var json = GameDataSerializer.SerializeItem(item);

		Assert.Contains("\"wornAffects\"", json);
		Assert.Contains("\"armorClass\": 4", json);
	}

	[Fact]
	public void Item_RejectsWornAffectsOnNonEquipment()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = null;
		item.DamageRange = null;
		item.WornAffects[ModifierType.ArmorClass] = 2;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsUnknownWornAffect()
	{
		var item = CreateValid();
		item.WornAffects[(ModifierType)42] = 1;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsZeroWornAffect()
	{
		var item = CreateValid();
		item.WornAffects[ModifierType.ArmorClass] = 0;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_AcceptsNegativeWornAffect()
	{
		var item = CreateValid();
		item.WornAffects[ModifierType.ArmorClass] = -2;

		item.Validate();
	}

	[Theory]
	[InlineData(ItemType.EquipmentLight, true)]
	[InlineData(ItemType.EquipmentWeapon, true)]
	[InlineData(ItemType.Potion, false)]
	[InlineData(ItemType.Scroll, false)]
	public void ItemType_IsEquipment(ItemType type, bool expected)
	{
		Assert.Equal(expected, type.IsEquipment());
	}
}

/// <summary>
/// Checks the item data that ships in the repository under <c>Data/Items/</c>.
/// </summary>
public sealed class ShippedItemDataTests
{
	private static IReadOnlyList<Item> LoadItems()
	{
		// Walk up from the test assembly to the repository root, then use its Data directory.
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Data", "Items")))
			directory = directory.Parent;

		Assert.NotNull(directory);
		return new ItemLoader(Path.Combine(directory!.FullName, "Data")).Load();
	}

	[Fact]
	public void ShippedItems_Load()
	{
		var items = LoadItems();

		Assert.Contains(items, i => i.Id == "leatherCap");
		Assert.Contains(items, i => i.Id == "ironHelm");
		Assert.Contains(items, i => i.Id == "ironCuirass");
		Assert.Contains(items, i => i.Id == "ironShield");
	}

	[Fact]
	public void ShippedGame_LoadsAndResolvesStartingEquipment()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "Data", "PlayerClasses")))
			directory = directory.Parent;

		Assert.NotNull(directory);
		var game = new GameLoader(Path.Combine(directory!.FullName, "Data")).Load();

		Assert.True(game.TryGetPlayerClass("warrior", out var warrior));
		Assert.Contains(warrior!.StartingEquipment, i => i.Id == "ironAxe");

		// The loader resolves the class's starting items to their real definitions.
		var axe = warrior.StartingEquipment.Single(i => i.Id == "ironAxe");
		Assert.Equal(ItemType.EquipmentWeapon, axe.Type);
		Assert.NotNull(axe.DamageRange);
	}

	[Fact]
	public void IronArmor_IsTougherThanLeatherForTheSameSlot()
	{
		var items = LoadItems().ToDictionary(i => i.Id, StringComparer.OrdinalIgnoreCase);

		int Armor(string id) => items[id].WornAffects.GetValueOrDefault(ModifierType.ArmorClass);

		// Each iron piece out-armors the leather piece worn in the same slot.
		Assert.True(Armor("ironHelm") > Armor("leatherCap"));
		Assert.True(Armor("ironCuirass") > Armor("leatherTunic"));
		Assert.True(Armor("ironLeggings") > Armor("leatherLeggings"));
		Assert.True(Armor("ironBoots") > Armor("leatherBoots"));
		Assert.True(Armor("ironGauntlets") > Armor("leatherGloves"));
		Assert.True(Armor("ironVambraces") > Armor("leatherBracers"));
		Assert.True(Armor("ironShield") > Armor("woodenShield"));
	}

	[Fact]
	public void IronWeapons_TradeDamageForAttackBonus()
	{
		var items = LoadItems().ToDictionary(i => i.Id, StringComparer.OrdinalIgnoreCase);

		int AttackBonus(string id) => items[id].WornAffects.GetValueOrDefault(ModifierType.AttackBonus);
		int MaxDamage(string id) => items[id].DamageRange!.Value.Max;

		// The mace hits least but has the biggest attack bonus.
		Assert.True(AttackBonus("ironMace") > AttackBonus("ironSword"));
		Assert.True(AttackBonus("ironSword") > AttackBonus("ironAxe"));
		Assert.Equal(0, AttackBonus("ironAxe"));

		// The axe hits hardest, the mace weakest.
		Assert.True(MaxDamage("ironAxe") > MaxDamage("ironSword"));
		Assert.True(MaxDamage("ironSword") > MaxDamage("ironMace"));
	}
}
