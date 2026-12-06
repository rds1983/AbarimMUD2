using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Services;

public static class PlayerService
{
	private static readonly object CreationSync = new();

	public static IReadOnlyList<Player> GetPlayers(Account account) => GameContext.Game.GetPlayers(account);

	public static Player CreatePlayer(Account account, string name)
	{
		ArgumentNullException.ThrowIfNull(account);

		if (!NameRules.IsValid(name))
			throw new GameActionException(
				$"Invalid player name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		var trimmed = name.Trim();

		// Serialize the check-then-insert so concurrent creates cannot both claim
		// the same name or race for the Owner role.
		lock (CreationSync)
		{
			if (GameContext.Game.TryGetPlayer(trimmed, out _))
				throw new GameActionException($"A player named '{trimmed}' already exists.");

			var player = new Player
			{
				Name = trimmed,
				AccountName = account.Name,
			};

			GameContext.Game.AddPlayer(player);
			GameContext.Store.SavePlayer(account.Name, player);
			return player;
		}
	}
}
