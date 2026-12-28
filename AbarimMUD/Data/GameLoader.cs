using System.Text.Json;
using System.Text.Json.Nodes;
using AbarimMUD.Model;

namespace AbarimMUD.Data;

public sealed class GameLoader
{
	private const string SettingsFileName = "settings.json";
	private const string LocalSettingsFileName = "settings.local.json";

	public GameLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	/// <summary>
	/// The settings file that supplied the final values: <c>settings.local.json</c> when it
	/// exists, otherwise <c>settings.json</c>.
	/// </summary>
	public string? SettingsFileUsed { get; private set; }

	public Game Load()
	{
		var world = new WorldLoader(DataDirectory).Load();
		var settings = LoadSettings();
		var mobiles = new MobileLoader(DataDirectory).Load();
		var playerClasses = new PlayerClassLoader(DataDirectory).Load();
		var items = new ItemLoader(DataDirectory).Load();
		var skills = new SkillLoader(DataDirectory).Load();
		var abilities = new AbilityLoader(DataDirectory).Load();
		var levelCosts = new LevelCostLoader(DataDirectory).Load();
		var skillCosts = new SkillCostLoader(DataDirectory).Load();
		var moveCosts = new MoveCostLoader(DataDirectory).Load();
		var shops = new ShopLoader(DataDirectory).Load();
		var enchantments = new EnchantmentLoader(DataDirectory).Load();
		var genericLoot = new GenericLootLoader(DataDirectory).Load();

		var (accounts, players) = LoadAccounts();

		// Loaded players must declare a class; Game resolves it (and throws if unknown).
		foreach (var player in players)
		{
			if (string.IsNullOrWhiteSpace(player.Class?.Id))
				throw new GameDataException($"Player '{player.Name}' has no class.");
		}

		// The Game resolves every symbolic reference (accounts, classes, starting room,
		// default player, mobile spawns, exits) and throws if any cannot be resolved.
		return new Game(
			world,
			settings,
			accounts,
			players,
			mobiles,
			playerClasses,
			items,
			skills,
			abilities,
			levelCosts,
			skillCosts,
			moveCosts,
			shops,
			enchantments,
			genericLoot);
	}

	/// <summary>
	/// Loads the game settings from <c>settings.json</c>. If a <c>settings.local.json</c>
	/// exists, it is parsed too and each setting it defines overrides the same setting from
	/// <c>settings.json</c>; settings it omits keep their value from <c>settings.json</c>.
	/// </summary>
	public GameSettings LoadSettings()
	{
		var basePath = Path.Combine(DataDirectory, SettingsFileName);
		var json = ReadSettingsJson(basePath);

		var localPath = Path.Combine(DataDirectory, LocalSettingsFileName);
		if (File.Exists(localPath))
		{
			json = MergeSettingsJson(json, basePath, ReadSettingsJson(localPath), localPath);
			SettingsFileUsed = localPath;
		}
		else
		{
			SettingsFileUsed = basePath;
		}

		return GameDataSerializer.DeserializeSettings(json);
	}

	private static string ReadSettingsJson(string path)
	{
		if (!File.Exists(path))
			throw new GameDataException($"Data file '{path}' does not exist.");

		return File.ReadAllText(path);
	}

	/// <summary>
	/// Overlays <paramref name="overrideJson"/> on <paramref name="baseJson"/>, letting each
	/// top-level property from the override replace the base's property of the same name
	/// (case-insensitively) while keeping every other base property.
	/// </summary>
	private static string MergeSettingsJson(
		string baseJson,
		string basePath,
		string overrideJson,
		string overridePath)
	{
		var merged = ParseSettingsObject(baseJson, basePath);
		var overrides = ParseSettingsObject(overrideJson, overridePath);

		foreach (var property in overrides)
		{
			var existingKey = merged
				.Select(pair => pair.Key)
				.FirstOrDefault(key => string.Equals(key, property.Key, StringComparison.OrdinalIgnoreCase));
			if (existingKey is not null)
				merged.Remove(existingKey);

			merged[property.Key] = property.Value?.DeepClone();
		}

		return merged.ToJsonString();
	}

	private static JsonObject ParseSettingsObject(string json, string path)
	{
		try
		{
			return JsonNode.Parse(json) as JsonObject
				?? throw new GameDataException($"Data file '{path}' must contain a JSON object.");
		}
		catch (JsonException ex)
		{
			throw new GameDataException($"Data file '{path}' JSON is invalid: {ex.Message}", ex);
		}
	}

	private (List<Account> Accounts, List<Player> Players) LoadAccounts()
	{
		var accountsRoot = AccountPaths.GetAccountsRoot(DataDirectory);
		var accounts = new List<Account>();
		var players = new List<Player>();

		if (!Directory.Exists(accountsRoot))
			return (accounts, players);

		foreach (var accountFile in Directory.EnumerateFiles(
					 accountsRoot, AccountPaths.AccountFileName, SearchOption.AllDirectories))
		{
			var account = ReadFile(accountFile, GameDataSerializer.DeserializeAccount);
			account.Validate();
			accounts.Add(account);

			var accountDirectory = Path.GetDirectoryName(accountFile)!;
			players.AddRange(LoadPlayers(account, accountDirectory));
		}

		return (accounts, players);
	}

	private static IEnumerable<Player> LoadPlayers(Account account, string accountDirectory)
	{
		var playerFiles = Directory.EnumerateFiles(
			accountDirectory, AccountPaths.PlayerFileName, SearchOption.AllDirectories);

		foreach (var playerFile in playerFiles)
		{
			var player = ReadFile(playerFile, GameDataSerializer.DeserializePlayer);
			player.Account = account;
			yield return player;
		}
	}

	private static T ReadFile<T>(string path, Func<string, T> deserialize)
	{
		if (!File.Exists(path))
			throw new GameDataException($"Data file '{path}' does not exist.");

		return deserialize(File.ReadAllText(path));
	}
}
