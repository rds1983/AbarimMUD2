using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Game
{
	private readonly object _sync = new();
	private readonly Dictionary<string, Account> _accounts = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Player> _players = new(StringComparer.OrdinalIgnoreCase);

	public Game(
		World world,
		GameSettings settings,
		IEnumerable<Account> accounts,
		IEnumerable<Player> players)
	{
		ArgumentNullException.ThrowIfNull(world);
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(accounts);
		ArgumentNullException.ThrowIfNull(players);

		World = world;
		Settings = settings;

		settings.Validate();
		if (!world.TryGetRoom(settings.StartingRoomId, out _))
			throw new GameDataException(
				$"Starting room {settings.StartingRoomId} does not exist.");

		foreach (var account in accounts)
		{
			ArgumentNullException.ThrowIfNull(account);
			account.Validate();

			if (!_accounts.TryAdd(account.Name, account))
				throw new GameDataException(
					$"Account '{account.Name}' is defined more than once.");
		}

		foreach (var player in players)
		{
			ArgumentNullException.ThrowIfNull(player);
			player.Validate();

			if (!_players.TryAdd(player.Name, player))
				throw new GameDataException(
					$"Player '{player.Name}' is defined more than once.");

			EnsureAccountExists(player.AccountName, $"Player '{player.Name}'");
		}

		if (settings.DefaultPlayer is not null && !_players.ContainsKey(settings.DefaultPlayer))
			throw new GameDataException(
				$"Default player '{settings.DefaultPlayer}' does not exist.");
	}

	public World World { get; }

	public GameSettings Settings { get; }

	public IReadOnlyDictionary<string, Account> Accounts
	{
		get
		{
			lock (_sync)
				return new ReadOnlyDictionary<string, Account>(
					new Dictionary<string, Account>(_accounts, StringComparer.OrdinalIgnoreCase));
		}
	}

	public IReadOnlyDictionary<string, Player> Players
	{
		get
		{
			lock (_sync)
				return new ReadOnlyDictionary<string, Player>(
					new Dictionary<string, Player>(_players, StringComparer.OrdinalIgnoreCase));
		}
	}

	public Room GetStartingRoom() => World.GetRoom(Settings.StartingRoomId);

	public bool TryGetAccount(string name, [NotNullWhen(true)] out Account? account)
	{
		account = null;
		if (string.IsNullOrWhiteSpace(name))
			return false;

		lock (_sync)
			return _accounts.TryGetValue(name.Trim(), out account);
	}

	public bool TryGetPlayer(string name, [NotNullWhen(true)] out Player? player)
	{
		player = null;
		if (string.IsNullOrWhiteSpace(name))
			return false;

		lock (_sync)
			return _players.TryGetValue(name.Trim(), out player);
	}

	public IReadOnlyList<Player> GetPlayers(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);

		lock (_sync)
		{
			return _players.Values
				.Where(p => string.Equals(p.AccountName, account.Name, StringComparison.OrdinalIgnoreCase))
				.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
				.ToList();
		}
	}

	public Account GetAccount(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		lock (_sync)
		{
			return _accounts.TryGetValue(player.AccountName, out var account)
				? account
				: throw new GameDataException(
					$"Player '{player.Name}' links to unknown account '{player.AccountName}'.");
		}
	}

	internal void AddAccount(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);
		account.Validate();

		lock (_sync)
		{
			if (!_accounts.TryAdd(account.Name, account))
				throw new GameActionException($"Account '{account.Name}' already exists.");
		}
	}

	internal void AddPlayer(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);
		player.Validate();

		lock (_sync)
		{
			EnsureAccountExists(player.AccountName, $"Player '{player.Name}'");

			if (_players.ContainsKey(player.Name))
				throw new GameActionException($"A player named '{player.Name}' already exists.");

			// The first player ever created owns the game.
			player.Role = _players.Count == 0 ? Role.Owner : Role.Player;

			_players.Add(player.Name, player);
		}
	}

	private void EnsureAccountExists(string accountName, string subject)
	{
		if (!_accounts.ContainsKey(accountName))
			throw new GameDataException($"{subject} links to unknown account '{accountName}'.");
	}
}
