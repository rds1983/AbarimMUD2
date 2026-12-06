using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Serialization;

public sealed class GameLoader
{
	private const string SettingsFileName = "Settings.json";
	private const string LocalSettingsFileName = "Settings.local.json";

	public GameLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	/// <summary>
	/// The settings file that was used by the last <see cref="Load"/> call.
	/// </summary>
	public string? SettingsFileUsed { get; private set; }

	public Game Load()
	{
		var world = new WorldLoader(DataDirectory).Load();
		var settings = LoadSettings();
		var mobiles = new MobileLoader(DataDirectory).Load();
		var playerClasses = new PlayerClassLoader(DataDirectory).Load();

		var (accounts, players) = LoadAccounts();

		return new Game(world, settings, accounts, players, mobiles, playerClasses);
	}

	/// <summary>
	/// Loads the game settings, preferring a local <c>Settings.local.json</c> when present.
	/// </summary>
	public GameSettings LoadSettings()
	{
		// A local, uncommitted settings file overrides the shared one when present.
		var localPath = Path.Combine(DataDirectory, LocalSettingsFileName);
		var path = File.Exists(localPath)
			? localPath
			: Path.Combine(DataDirectory, SettingsFileName);

		SettingsFileUsed = path;
		return ReadFile(path, GameDataSerializer.DeserializeSettings);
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
			players.AddRange(LoadPlayers(account.Name, accountDirectory));
		}

		return (accounts, players);
	}

	private static IEnumerable<Player> LoadPlayers(string accountName, string accountDirectory)
	{
		var playerFiles = Directory.EnumerateFiles(
			accountDirectory, AccountPaths.PlayerFileName, SearchOption.AllDirectories);

		foreach (var playerFile in playerFiles)
		{
			var player = ReadFile(playerFile, GameDataSerializer.DeserializePlayer);
			player.AccountName = accountName;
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
