using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class GameLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-game-tests-" + Guid.NewGuid().ToString("N"));

	public GameLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "areas"));
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "playerClasses"));
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "enchantments"));
		WriteArea();
		WriteSettings();
		WritePlayerClass();
		WriteEnchantment();
		WriteLevelCosts();
		WriteSkillCosts();
		WriteMoveCosts();
		WriteAccount("account", "secret");
		WritePlayer("account", "Hero", Role.Owner);
	}

	private void WritePlayerClass() => File.WriteAllText(
		Path.Combine(_dataDirectory, "playerClasses", "warrior.json"),
		"""
		{
		  "id": "warrior",
		  "name": "Warrior",
		  "description": "A disciplined fighter.",
		  "startingHitpoints": 200,
		  "startingMana": 100,
		  "startingMoves": 150,
		  "hitpointsPerLevel": 12,
		  "manaPerLevel": 0,
		  "movesPerLevel": 8
		}
		""");

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteArea() => File.WriteAllText(
		Path.Combine(_dataDirectory, "areas", "area.json"),
		"""
        {
          "name": "Area",
          "description": "Desc",
          "idRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            { "id": 1, "name": "Start", "description": "Desc.", "type": "indoor", "exits": {} }
          ]
        }
        """);

	private void WriteEnchantment() => File.WriteAllText(
		Path.Combine(_dataDirectory, "enchantments", "accuracy.json"),
		"""
		{
		  "id": "accuracy",
		  "name": "accuracy",
		  "keywords": [ "accuracy" ],
		  "enchantmentStones": 4,
		  "price": 1000,
		  "affects": { "attackBonus": 10 }
		}
		""");

	private void WriteSettings() =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "settings.json"),
			"""{ "startingRoomId": 1 }""");

	private void WriteLevelCosts() =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "levelCosts.json"),
			"""
			[
			  { "level": 2, "experience": "2,000" },
			  { "level": 3, "experience": "4,000" }
			]
			""");

	private void WriteSkillCosts() =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "skillCosts.json"),
			"""
			[
			  { "pointsSpent": 0, "gold": "10" },
			  { "pointsSpent": 100, "gold": "1,000" }
			]
			""");

	private void WriteMoveCosts() =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "moveCosts.json"),
			"""
			[
			  { "type": "indoor", "moves": 1 },
			  { "type": "woodland", "moves": 3 }
			]
			""");

	private void WriteAccount(string name, string password)
	{
		var account = new Account { Name = name };
		account.SetPassword(password);

		var path = AccountPaths.GetAccountFilePath(_dataDirectory, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, GameDataSerializer.SerializeAccount(account));
	}

	private void WritePlayer(string accountName, string playerName, Role role)
	{
		var player = new Player
		{
			Name = playerName,
			Account = new Account { Name = accountName },
			Role = role,
			Class = new PlayerClass { Id = "warrior" },
		};

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, accountName, playerName);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, GameDataSerializer.SerializePlayer(player));
	}

	[Fact]
	public void Load_BuildsGameFromDirectoryTree()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Single(game.World.Rooms);
		Assert.Equal(1, game.Settings.StartingRoom.Id);
		Assert.Single(game.Accounts);
		Assert.True(game.Accounts["account"].VerifyPassword("secret"));
		Assert.Equal(Role.Owner, game.Players["hero"].Role);
	}

	[Fact]
	public void Load_ReadsEnchantments()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Single(game.Enchantments);
		Assert.True(game.TryGetEnchantment("accuracy", out var accuracy));
		Assert.Equal(4, accuracy!.EnchantmentStones);
		Assert.Equal(10, accuracy.Affects[ModifierType.AttackBonus]);
	}

	[Fact]
	public void Load_ReadsGenericLoot()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "items"));
		File.WriteAllText(
			Path.Combine(_dataDirectory, "items", "tinyEnchantmentStone.json"),
			"""
			{
			  "id": "tinyEnchantmentStone",
			  "shortName": "a tiny enchantment stone",
			  "description": "A small stone.",
			  "keywords": [ "stone" ],
			  "type": "enchant1"
			}
			""");
		File.WriteAllText(
			Path.Combine(_dataDirectory, "genericLoot.json"),
			"""
			[
			  { "item": "tinyEnchantmentStone", "percentage": 10, "maximumLevel": 19 }
			]
			""");

		var game = new GameLoader(_dataDirectory).Load();

		var entry = Assert.Single(game.GenericLoot);
		Assert.Same(game.Items["tinyEnchantmentStone"], entry.Item);
		Assert.Equal(10, entry.Percentage);
		Assert.Equal(19, entry.MaximumLevel);
	}

	[Fact]
	public void Load_ReadsLevelCosts()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(2, game.LevelCosts.Count);
		Assert.True(game.TryGetLevelCost(2, out var level2));
		Assert.Equal(2000L, level2.Experience);
		Assert.True(game.TryGetLevelCost(3, out var level3));
		Assert.Equal(4000L, level3.Experience);
		Assert.False(game.TryGetLevelCost(4, out _));
	}

	[Fact]
	public void Load_ReadsMoveCosts()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(2, game.MoveCosts.Count);
		Assert.Equal(1, game.GetMoveCost(game.World.GetRoom(1)));
		Assert.Equal(3, game.MoveCosts[RoomType.Woodland].Moves);
	}

	[Fact]
	public void Load_ThrowsWhenRoomTypeHasNoMoveCost()
	{
		File.WriteAllText(
			Path.Combine(_dataDirectory, "areas", "area.json"),
			"""
        {
          "name": "Area",
          "description": "Desc",
          "idRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            { "id": 1, "name": "Start", "description": "Desc.", "type": "water", "exits": {} }
          ]
        }
        """);

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ReadsSkillCosts()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(2, game.SkillCosts.Count);
		Assert.Equal(10L, game.GetSkillCost(0).Gold);
		Assert.Equal(1000L, game.GetSkillCost(100).Gold);
		Assert.Equal(1000L, game.GetSkillCost(150).Gold);
	}

	[Fact]
	public void Load_ReadsPlayerClasses()
	{
		var dir = Path.Combine(_dataDirectory, "playerClasses");
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "warrior.json"), """
			{
			  "id": "warrior",
			  "name": "Warrior",
			  "description": "A disciplined fighter.",
			  "startingHitpoints": 200,
			  "startingMana": 100,
			  "startingMoves": 150,
			  "hitpointsPerLevel": 12,
			  "manaPerLevel": 0,
			  "movesPerLevel": 8
			}
			""");

		var game = new GameLoader(_dataDirectory).Load();

		Assert.True(game.TryGetPlayerClass("warrior", out var warrior));
		Assert.Equal("Warrior", warrior.Name);
	}

	[Fact]
	public void Load_ResolvesPlayerClassToTheLoadedObject()
	{
		var game = new GameLoader(_dataDirectory).Load();

		var player = game.Players["hero"];
		Assert.Same(game.PlayerClasses["warrior"], player.Class);
	}

	[Fact]
	public void Load_ThrowsWhenPlayerClassIsUnknown()
	{
		// Point the player at a class that is not defined.
		var playerJson = """
			{ "name": "Hero", "role": "owner", "class": "nope" }
			""";
		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, "account", "Hero");
		File.WriteAllText(path, playerJson);

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_LinksPlayerToAccountFromDirectory()
	{
		var game = new GameLoader(_dataDirectory).Load();

		var player = game.Players["hero"];
		Assert.Equal("account", player.Account.Name);
		Assert.Equal("account", game.GetAccount(player).Name);
	}

	[Fact]
	public void Load_ReadsMultiplePlayersForOneAccount()
	{
		WritePlayer("account", "Second", Role.Player);

		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(2, game.Players.Count);
		Assert.Single(game.Accounts);
	}

	[Fact]
	public void Load_ReadsAccountsAcrossBuckets()
	{
		WriteAccount("bob", "pw");
		WritePlayer("bob", "Bobby", Role.Player);

		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(2, game.Accounts.Count);
		Assert.Equal(2, game.Players.Count);
	}

	[Fact]
	public void Load_ParsesRoleCaseInsensitive()
	{
		WritePlayer("account", "Hero", Role.Builder);

		var game = new GameLoader(_dataDirectory).Load();

		Assert.Equal(Role.Builder, game.Players["hero"].Role);
	}

	[Fact]
	public void Load_ThrowsWhenSettingsFileMissing()
	{
		File.Delete(Path.Combine(_dataDirectory, "settings.json"));

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicatePlayerNamesAcrossAccounts()
	{
		WriteAccount("second", "pw");
		WritePlayer("second", "Hero", Role.Player);

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicateAccountNameWithDifferentCase()
	{
		WriteAccountAtPath(Path.Combine("a", "account1"), "Account");
		WriteAccountAtPath(Path.Combine("a", "account2"), "ACCOUNT");

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_ThrowsOnDuplicatePlayerNameWithDifferentCase()
	{
		WritePlayerWithRawName("account", "One", "Hero", Role.Player);
		WritePlayerWithRawName("account", "Two", "HERO", Role.Player);

		Assert.Throws<GameDataException>(() => new GameLoader(_dataDirectory).Load());
	}

	[Fact]
	public void Load_NormalizesPaddedPlayerNames()
	{
		WritePlayerWithRawName("account", "Padded", "  Padded  ", Role.Player);

		var game = new GameLoader(_dataDirectory).Load();

		Assert.True(game.TryGetPlayer("padded", out var player));
		Assert.Equal("Padded", player!.Name);
	}

	private void WriteAccountAtPath(string relativePath, string storedName)
	{
		var account = new Account { Name = "placeholder" };
		account.SetPassword("secret");

		var json = GameDataSerializer.SerializeAccount(account)
			.Replace("\"placeholder\"", $"\"{storedName}\"");

		var path = Path.Combine(
			AccountPaths.GetAccountsRoot(_dataDirectory),
			relativePath,
			AccountPaths.AccountFileName);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, json);
	}

	private void WritePlayerWithRawName(
		string accountName,
		string directoryName,
		string storedName,
		Role role)
	{
		var json = $$"""{ "name": "{{storedName}}", "role": "{{role.ToString().ToLowerInvariant()}}", "class": "warrior" }""";

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, accountName, directoryName);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, json);
	}

	private void WriteLocalSettings(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "settings.local.json"), json);

	[Fact]
	public void Load_UsesSettingsJsonWhenNoLocalFile()
	{
		var loader = new GameLoader(_dataDirectory);
		var game = loader.Load();

		Assert.Equal(1, game.Settings.StartingRoom.Id);
		Assert.EndsWith("settings.json", loader.SettingsFileUsed);
	}

	[Fact]
	public void Load_LocalSettingsOverrideSettingsJson()
	{
		WriteLocalSettings("""{ "startingRoomId": 1, "port": 5555 }""");

		var loader = new GameLoader(_dataDirectory);
		var game = loader.Load();

		Assert.Equal(5555, game.Settings.Port);
		Assert.EndsWith("settings.local.json", loader.SettingsFileUsed);
	}

	[Fact]
	public void Load_LocalSettingsOverrideOnlyTheSettingsTheyDefine()
	{
		File.WriteAllText(
			Path.Combine(_dataDirectory, "settings.json"),
			"""{ "startingRoomId": 1, "port": 4000, "fightRoundSeconds": 9 }""");
		WriteLocalSettings("""{ "port": 5555 }""");

		var loader = new GameLoader(_dataDirectory);
		var game = loader.Load();

		Assert.Equal(5555, game.Settings.Port);
		Assert.Equal(9, game.Settings.FightRoundSeconds);
		Assert.Equal(1, game.Settings.StartingRoom.Id);
	}

	[Fact]
	public void Load_IgnoresLocalSettingsWhenAbsent()
	{
		var loader = new GameLoader(_dataDirectory);
		loader.Load();

		Assert.False(File.Exists(Path.Combine(_dataDirectory, "settings.local.json")));
		Assert.EndsWith("settings.json", loader.SettingsFileUsed);
	}
}