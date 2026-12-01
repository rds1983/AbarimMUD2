using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Game
{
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

        Accounts = new ReadOnlyDictionary<string, Account>(_accounts);
        Players = new ReadOnlyDictionary<string, Player>(_players);
    }

    public World World { get; }

    public GameSettings Settings { get; }

    public IReadOnlyDictionary<string, Account> Accounts { get; }

    public IReadOnlyDictionary<string, Player> Players { get; }

    public Room GetStartingRoom() => World.GetRoom(Settings.StartingRoomId);

    public bool TryGetAccount(string name, [NotNullWhen(true)] out Account? account)
    {
        account = null;
        return !string.IsNullOrWhiteSpace(name) && _accounts.TryGetValue(name.Trim(), out account);
    }

    public bool TryGetPlayer(string name, [NotNullWhen(true)] out Player? player)
    {
        player = null;
        return !string.IsNullOrWhiteSpace(name) && _players.TryGetValue(name.Trim(), out player);
    }

    public IReadOnlyList<Player> GetPlayers(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);

        return _players.Values
            .Where(p => string.Equals(p.AccountName, account.Name, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Account GetAccount(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        return _accounts.TryGetValue(player.AccountName, out var account)
            ? account
            : throw new GameDataException(
                $"Player '{player.Name}' links to unknown account '{player.AccountName}'.");
    }

    internal void AddAccount(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        account.Validate();

        if (!_accounts.TryAdd(account.Name, account))
            throw new GameActionException(
                $"Account '{account.Name}' already exists.");
    }

    internal void AddPlayer(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        player.Validate();
        EnsureAccountExists(player.AccountName, $"Player '{player.Name}'");

        if (!_players.TryAdd(player.Name, player))
            throw new GameActionException(
                $"Player '{player.Name}' already exists.");
    }

    private void EnsureAccountExists(string accountName, string subject)
    {
        if (!_accounts.ContainsKey(accountName))
            throw new GameDataException($"{subject} links to unknown account '{accountName}'.");
    }
}
