using System.Collections.ObjectModel;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Game
{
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

        var accountMap = new Dictionary<string, Account>(StringComparer.OrdinalIgnoreCase);
        foreach (var account in accounts)
        {
            ArgumentNullException.ThrowIfNull(account);
            account.Validate();

            if (!accountMap.TryAdd(account.Name, account))
                throw new GameDataException(
                    $"Account '{account.Name}' is defined more than once.");
        }

        var playerMap = new Dictionary<string, Player>(StringComparer.OrdinalIgnoreCase);
        foreach (var player in players)
        {
            ArgumentNullException.ThrowIfNull(player);
            player.Validate();

            if (!playerMap.TryAdd(player.Name, player))
                throw new GameDataException(
                    $"Player '{player.Name}' is defined more than once.");

            if (!accountMap.ContainsKey(player.AccountName))
                throw new GameDataException(
                    $"Player '{player.Name}' links to unknown account '{player.AccountName}'.");
        }

        Accounts = new ReadOnlyDictionary<string, Account>(accountMap);
        Players = new ReadOnlyDictionary<string, Player>(playerMap);
    }

    public World World { get; }

    public GameSettings Settings { get; }

    public IReadOnlyDictionary<string, Account> Accounts { get; }

    public IReadOnlyDictionary<string, Player> Players { get; }

    public Room GetStartingRoom() => World.GetRoom(Settings.StartingRoomId);

    public Account GetAccount(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        return Accounts.TryGetValue(player.AccountName, out var account)
            ? account
            : throw new GameDataException(
                $"Player '{player.Name}' links to unknown account '{player.AccountName}'.");
    }
}
