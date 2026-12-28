using System.Text.Json;
using System.Text.Json.Serialization;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

public static class GameDataSerializer
{
	public static readonly JsonSerializerOptions Options = CreateOptions();

	private static JsonSerializerOptions CreateOptions()
	{
		var options = new JsonSerializerOptions
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			PropertyNameCaseInsensitive = true,
			ReadCommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true,
			WriteIndented = true,
		};

		options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
		options.Converters.Add(new LongJsonConverter());

		return options;
	}

	public static Area DeserializeArea(string json) => Deserialize<Area>(json, "Area");

	public static string SerializeArea(Area area) => Serialize(area);

	public static GameSettings DeserializeSettings(string json) =>
		Deserialize<GameSettings>(json, "Settings");

	public static string SerializeSettings(GameSettings settings) => Serialize(settings);

	public static Account DeserializeAccount(string json) => Deserialize<Account>(json, "Account");

	public static string SerializeAccount(Account account) => Serialize(account);

	public static Player DeserializePlayer(string json) => Deserialize<Player>(json, "Player");

	public static string SerializePlayer(Player player) => Serialize(player);

	public static Mobile DeserializeMobile(string json) => Deserialize<Mobile>(json, "Mobile");

	public static string SerializeMobile(Mobile mobile) => Serialize(mobile);

	public static PlayerClass DeserializePlayerClass(string json) =>
		Deserialize<PlayerClass>(json, "Player class");

	public static string SerializePlayerClass(PlayerClass playerClass) => Serialize(playerClass);

	public static Item DeserializeItem(string json) => Deserialize<Item>(json, "Item");

	public static string SerializeItem(Item item) => Serialize(item);

	public static Skill DeserializeSkill(string json) => Deserialize<Skill>(json, "Skill");

	public static string SerializeSkill(Skill skill) => Serialize(skill);

	public static Ability DeserializeAbility(string json) => Deserialize<Ability>(json, "Ability");

	public static string SerializeAbility(Ability ability) => Serialize(ability);

	public static List<LevelCost> DeserializeLevelCosts(string json) =>
		Deserialize<List<LevelCost>>(json, "Level costs");

	public static string SerializeLevelCosts(List<LevelCost> levelCosts) => Serialize(levelCosts);

	public static List<SkillCost> DeserializeSkillCosts(string json) =>
		Deserialize<List<SkillCost>>(json, "Skill costs");

	public static string SerializeSkillCosts(List<SkillCost> skillCosts) => Serialize(skillCosts);

	public static List<MoveCost> DeserializeMoveCosts(string json) =>
		Deserialize<List<MoveCost>>(json, "Move costs");

	public static string SerializeMoveCosts(List<MoveCost> moveCosts) => Serialize(moveCosts);

	public static Shop DeserializeShop(string json) => Deserialize<Shop>(json, "Shop");

	public static string SerializeShop(Shop shop) => Serialize(shop);

	public static List<GenericLootEntry> DeserializeGenericLoot(string json) =>
		Deserialize<List<GenericLootEntry>>(json, "Generic loot");

	public static string SerializeGenericLoot(List<GenericLootEntry> entries) => Serialize(entries);

	public static Enchantment DeserializeEnchantment(string json) =>
		Deserialize<Enchantment>(json, "Enchantment");

	public static string SerializeEnchantment(Enchantment enchantment) => Serialize(enchantment);

	private static T Deserialize<T>(string json, string label)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(json);

		T? value;
		try
		{
			value = JsonSerializer.Deserialize<T>(json, Options);
		}
		catch (JsonException ex)
		{
			throw new GameDataException($"{label} JSON is invalid: {ex.Message}", ex);
		}

		return value ?? throw new GameDataException($"{label} JSON was empty.");
	}

	private static string Serialize<T>(T value)
	{
		ArgumentNullException.ThrowIfNull(value);
		return JsonSerializer.Serialize(value, Options);
	}
}
