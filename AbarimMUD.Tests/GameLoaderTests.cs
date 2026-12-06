using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Serialization;

namespace AbarimMUD.Tests;

public class GameLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-game-tests-" + Guid.NewGuid().ToString("N"));

	public GameLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "Areas"));
		WriteArea();
		WriteSettings();
		WriteAccount("account", "secret");
		WritePlayer("account", "Hero", Role.Owner);
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteArea() => File.WriteAllText(
		Path.Combine(_dataDirectory, "Areas", "area.json"),
		"""
        {
          "name": "Area",
          "description": "Desc",
          "roomIdRange": { "from": 1, "to": 10 },
          "repopPeriodMinutes": 5,
          "rooms": [
            { "id": 1, "name": "Start", "description": "Desc.", "exits": {} }
          ]
        }
        """);

	private void WriteSettings() =>
		File.WriteAllText(
			Path.Combine(_dataDirectory, "Settings.json"),
			"""{ "startingRoomId": 1 }""");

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
		var player = new Player { Name = playerName, AccountName = accountName, Role = role };

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, accountName, playerName);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, GameDataSerializer.SerializePlayer(player));
	}

	[Fact]
	public void Load_BuildsGameFromDirectoryTree()
	{
		var game = new GameLoader(_dataDirectory).Load();

		Assert.Single(game.World.Rooms);
		Assert.Equal(1, game.Settings.StartingRoomId);
		Assert.Single(game.Accounts);
		Assert.True(game.Accounts["account"].VerifyPassword("secret"));
		Assert.Equal(Role.Owner, game.Players["hero"].Role);
	}

	[Fact]
	public void Load_ReadsPlayerClasses()
	{
		var dir = Path.Combine(_dataDirectory, "PlayerClasses");
		Directory.CreateDirectory(dir);
		File.WriteAllText(Path.Combine(dir, "warrior.json"), """
			{
			  "id": "warrior",
			  "name": "Warrior",
			  "description": "A disciplined fighter.",
			  "startingHitpoints": 30,
			  "startingMana": 0,
			  "startingMoves": 90,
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
	public void Load_LinksPlayerToAccountFromDirectory()
	{
		var game = new GameLoader(_dataDirectory).Load();

		var player = game.Players["hero"];
		Assert.Equal("account", player.AccountName);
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
		File.Delete(Path.Combine(_dataDirectory, "Settings.json"));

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
		var json = $$"""{ "name": "{{storedName}}", "role": "{{role.ToString().ToLowerInvariant()}}" }""";

		var path = AccountPaths.GetPlayerFilePath(_dataDirectory, accountName, directoryName);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, json);
	}

	private void WriteLocalSettings(string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "Settings.local.json"), json);

	[Fact]
	public void Load_UsesSettingsJsonWhenNoLocalFile()
	{
		var loader = new GameLoader(_dataDirectory);
		var game = loader.Load();

		Assert.Equal(1, game.Settings.StartingRoomId);
		Assert.EndsWith("Settings.json", loader.SettingsFileUsed);
	}

	[Fact]
	public void Load_LocalSettingsOverrideSettingsJson()
	{
		WriteLocalSettings("""{ "startingRoomId": 1, "port": 5555 }""");

		var loader = new GameLoader(_dataDirectory);
		var game = loader.Load();

		Assert.Equal(5555, game.Settings.Port);
		Assert.EndsWith("Settings.local.json", loader.SettingsFileUsed);
	}

	[Fact]
	public void Load_IgnoresLocalSettingsWhenAbsent()
	{
		var loader = new GameLoader(_dataDirectory);
		loader.Load();

		Assert.False(File.Exists(Path.Combine(_dataDirectory, "Settings.local.json")));
		Assert.EndsWith("Settings.json", loader.SettingsFileUsed);
	}
}
