using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Services;

public sealed class PlayerService
{
    private readonly Game _game;
    private readonly GameStore _store;

    public PlayerService(Game game, GameStore store)
    {
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public IReadOnlyList<Player> GetPlayers(Account account) => _game.GetPlayers(account);

    public Player CreatePlayer(Account account, string name)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (!NameRules.IsValid(name))
            throw new GameActionException(
                $"Invalid player name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

        var trimmed = name.Trim();
        if (_game.TryGetPlayer(trimmed, out _))
            throw new GameActionException($"A player named '{trimmed}' already exists.");

        var role = _game.Players.Count == 0 ? Role.Owner : Role.Player;
        var player = new Player
        {
            Name = trimmed,
            AccountName = account.Name,
            Role = role,
        };

        _game.AddPlayer(player);
        _store.SavePlayer(account.Name, player);
        return player;
    }
}
