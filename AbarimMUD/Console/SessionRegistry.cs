using AbarimMUD.Model;

namespace AbarimMUD.Console;

/// <summary>
/// Which <see cref="GameSession"/> currently controls each player who is in the game.
/// A new session uses this to find and replace a player's existing connection.
/// </summary>
public sealed class SessionRegistry
{
	private readonly Dictionary<string, GameSession> _sessions =
		new(StringComparer.OrdinalIgnoreCase);

	/// <summary>True when the player is currently controlled by some session.</summary>
	public bool IsInGame(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		return _sessions.ContainsKey(player.Name);
	}

	/// <summary>
	/// The session controlling the player, or <c>null</c> when they are not in the game.
	/// </summary>
	public GameSession? FindSession(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		return _sessions.TryGetValue(player.Name, out var session) ? session : null;
	}

	/// <summary>Records that <paramref name="session"/> now controls the player.</summary>
	public void Register(Player player, GameSession session)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(session);

		_sessions[player.Name] = session;
	}

	/// <summary>
	/// Clears the player's session, but only when it is still <paramref name="session"/>
	/// (so a session that has already been replaced does not unregister its successor).
	/// </summary>
	public void Unregister(Player player, GameSession session)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(session);

		if (_sessions.TryGetValue(player.Name, out var current) && ReferenceEquals(current, session))
			_sessions.Remove(player.Name);
	}
}
