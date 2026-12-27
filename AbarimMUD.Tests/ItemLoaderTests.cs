using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class ItemLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-item-tests-" + Guid.NewGuid().ToString("N"));

	public ItemLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "items"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteItem(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "items", fileName), json);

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
		WriteItem("novicePotionOfHealing.json", """
			{
			  "id": "novicePotionOfHealing",
			  "shortName": "a novice potion of healing",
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

		var potion = Assert.Single(items, i => i.Id == "novicePotionOfHealing");
		Assert.Equal(ItemType.Potion, potion.Type);
		Assert.Null(potion.AttackType);
		Assert.Null(potion.DamageRange);
	}

	[Fact]
	public void Load_ReadsPrice()
	{
		WriteItem("ironSword.json", """
			{
			  "id": "ironSword",
			  "shortName": "an iron sword",
			  "description": "An iron sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "price": 800,
			  "attackType": "slash",
			  "damageRange": "2-8"
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		Assert.Equal(800, item.Price);
	}

	[Fact]
	public void Load_RejectsNegativePrice()
	{
		WriteItem("ironSword.json", """
			{
			  "id": "ironSword",
			  "shortName": "an iron sword",
			  "description": "An iron sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "price": -1,
			  "attackType": "slash",
			  "damageRange": "2-8"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ReadsMaterialAndEnchantmentTier()
	{
		WriteItem("ironSword.json", """
			{
			  "id": "ironSword",
			  "shortName": "an iron sword",
			  "description": "An iron sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "material": "iron",
			  "enchantmentTier": 1,
			  "attackType": "slash",
			  "damageRange": "2-8"
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		Assert.Equal("iron", item.Material);
		Assert.Equal(1, item.EnchantmentTier);
	}

	[Fact]
	public void Load_ReadsCraftingComponentsAndPrice()
	{
		WriteItem("novicePotionOfHealing.json", """
			{
			  "id": "novicePotionOfHealing",
			  "shortName": "a novice potion of healing",
			  "description": "A potion.",
			  "keywords": [ "potion", "healing" ],
			  "type": "potion",
			  "craftingComponents": [
			    { "item": "rabbitHeart", "quantity": 2 }
			  ],
			  "craftingPrice": 10
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		var component = Assert.Single(item.CraftingComponents.Entries);
		Assert.Equal("rabbitHeart", component.Item.Definition.Id);
		Assert.Equal(2, component.Quantity);
		Assert.Equal(10, item.CraftingPrice);
	}

	[Fact]
	public void Load_ReadsItemAbilityReference()
	{
		WriteItem("novicePotionOfHealing.json", """
			{
			  "id": "novicePotionOfHealing",
			  "shortName": "a novice potion of healing",
			  "description": "A potion.",
			  "keywords": [ "potion", "healing" ],
			  "type": "potion",
			  "ability": "potionOfHealing:60"
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		Assert.NotNull(item.Ability);
		Assert.Equal("potionOfHealing", item.Ability.Ability.Id);
		Assert.Equal(60, item.Ability.Power);
	}

	[Fact]
	public void Load_ReadsItemFlags()
	{
		WriteItem("dagger.json", """
			{
			  "id": "dagger",
			  "shortName": "a dagger",
			  "description": "A dagger.",
			  "keywords": [ "dagger" ],
			  "type": "equipmentWeapon",
			  "attackType": "stab",
			  "damageRange": "2-4",
			  "flags": "stab"
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		Assert.Equal(ItemFlags.Stab, item.Flags);
	}

	[Fact]
	public void Load_ReadsChopAttackType()
	{
		WriteItem("ironAxe.json", """
			{
			  "id": "ironAxe",
			  "shortName": "an iron axe",
			  "description": "An iron axe.",
			  "keywords": [ "axe" ],
			  "type": "equipmentWeapon",
			  "attackType": "chop",
			  "damageRange": "5-7"
			}
			""");

		var item = Assert.Single(new ItemLoader(_dataDirectory).Load());

		Assert.Equal(AttackType.Chop, item.AttackType);
	}

	[Fact]
	public void Load_RejectsStabOnNonWeapon()
	{
		WriteItem("potion.json", """
			{
			  "id": "potion",
			  "shortName": "a potion",
			  "description": "A potion.",
			  "keywords": [ "potion" ],
			  "type": "potion",
			  "flags": "stab"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_RejectsUnknownItemFlags()
	{
		WriteItem("sword.json", """
			{
			  "id": "sword",
			  "shortName": "a sword",
			  "description": "A sword.",
			  "keywords": [ "sword" ],
			  "type": "equipmentWeapon",
			  "attackType": "slash",
			  "damageRange": "1-2",
			  "flags": "nope"
			}
			""");

		Assert.Throws<GameDataException>(() => new ItemLoader(_dataDirectory).Load());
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
	[InlineData(0)]
	[InlineData(6)]
	public void Item_RejectsInvalidEnchantmentTier(int tier)
	{
		var item = CreateValid();
		item.EnchantmentTier = tier;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsNegativeCraftingPrice()
	{
		var item = CreateValid();
		item.CraftingPrice = -1;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsMaterialOnNonEquipment()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = null;
		item.DamageRange = null;
		item.Material = "leather";

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsEnchantmentTierOnNonEquipment()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = null;
		item.DamageRange = null;
		item.EnchantmentTier = 1;

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_RejectsNegativeAbilityPower()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = null;
		item.DamageRange = null;
		item.Ability = new AbilityPower
		{
			Ability = new Ability { Id = "potionOfHealing" },
			Power = -1,
		};

		Assert.Throws<GameDataException>(item.Validate);
	}

	[Fact]
	public void Item_AcceptsLongIdentifier()
	{
		var item = CreateValid();
		item.Id = "novicePotionOfHealing";

		item.Validate();
	}

	[Fact]
	public void SerializeItem_WritesAbilityReference()
	{
		var item = CreateValid();
		item.Type = ItemType.Potion;
		item.AttackType = null;
		item.DamageRange = null;
		item.Ability = new AbilityPower
		{
			Ability = new Ability { Id = "potionOfHealing" },
			Power = 60,
		};

		var json = GameDataSerializer.SerializeItem(item);

		Assert.Contains("\"ability\": \"potionOfHealing:60\"", json);
	}

	[Theory]
	[InlineData(ItemType.EquipmentLight, true)]
	[InlineData(ItemType.EquipmentWeapon, true)]
	[InlineData(ItemType.Potion, false)]
	[InlineData(ItemType.Scroll, false)]
	[InlineData(ItemType.AlchemicalComponent, false)]
	[InlineData(ItemType.CraftingMaterial, false)]
	[InlineData(ItemType.Enchant1, false)]
	[InlineData(ItemType.Enchant5, false)]
	public void ItemType_IsEquipment(ItemType type, bool expected)
	{
		Assert.Equal(expected, type.IsEquipment());
	}
}
