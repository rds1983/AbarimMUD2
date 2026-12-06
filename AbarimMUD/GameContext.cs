using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD;

/// <summary>
/// Process-wide references to the game singletons. The server and the tests set these once;
/// every other type reads them from here instead of receiving them through constructors.
/// Properties are settable so tests can swap in their own instances.
/// </summary>
public static class GameContext
{
	private static Game? _game;
	private static GameStore? _store;
	private static SessionRegistry? _sessions;

	/// <summary>The loaded game. Set this before creating anything that uses the game.</summary>
	public static Game Game
	{
		get => _game ?? throw new InvalidOperationException(
			"GameContext.Game has not been set.");
		set => _game = value ?? throw new ArgumentNullException(nameof(value));
	}

	/// <summary>The data store rooted at the game's data directory.</summary>
	public static GameStore Store
	{
		get => _store ?? throw new InvalidOperationException(
			"GameContext.Store has not been set.");
		set => _store = value ?? throw new ArgumentNullException(nameof(value));
	}

	/// <summary>Which session currently controls each player who is in the game.</summary>
	public static SessionRegistry Sessions
	{
		get => _sessions ?? throw new InvalidOperationException(
			"GameContext.Sessions has not been set.");
		set => _sessions = value ?? throw new ArgumentNullException(nameof(value));
	}
}
