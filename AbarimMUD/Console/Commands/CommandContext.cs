using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// State and helpers shared by in-game commands while a creature is in the world. The
/// same commands run for a player or a mobile; only the actor and its output differ.
/// </summary>
public sealed class CommandContext
{
	private readonly IClientConnection _connection;

	public CommandContext(
		Creature actor,
		string command,
		string argument,
		IClientConnection connection,
		Action<string> writeLine)
	{
		Actor = actor ?? throw new ArgumentNullException(nameof(actor));
		Command = command ?? throw new ArgumentNullException(nameof(command));
		Argument = argument ?? throw new ArgumentNullException(nameof(argument));
		_connection = connection ?? throw new ArgumentNullException(nameof(connection));
		WriteLine = writeLine ?? throw new ArgumentNullException(nameof(writeLine));
	}

	public Game Game => GameContext.Game;

	/// <summary>The creature running the command.</summary>
	public Creature Actor { get; }

	/// <summary>The connection the actor is talking through.</summary>
	public IClientConnection Connection => _connection;

	/// <summary>The lowercased command word that triggered this command.</summary>
	public string Command { get; }

	/// <summary>Everything after the command word, trimmed; empty when none was given.</summary>
	public string Argument { get; }

	/// <summary>The actor's current room; movement updates this.</summary>
	public Room CurrentRoom
	{
		get => Actor.CurrentRoom;
		set => Actor.MoveTo(value);
	}

	/// <summary>Writes a single line to the creature.</summary>
	public Action<string> WriteLine { get; }

	/// <summary>
	/// How long the session should hold the next commands after this one finishes. A command
	/// sets it (for example an ability's cooldown or terrain-based movement lag) and the
	/// dispatcher starts the lag after the command returns.
	/// </summary>
	public TimeSpan CommandLag { get; private set; }

	/// <summary>Asks the dispatcher to hold the next commands for <paramref name="lag"/>.</summary>
	public void DelayNextCommands(TimeSpan lag)
	{
		if (lag > CommandLag)
			CommandLag = lag;
	}

	/// <summary>Asks the dispatcher to hold the next commands for <paramref name="milliseconds"/>.</summary>
	public void DelayNextCommands(int milliseconds) =>
		DelayNextCommands(TimeSpan.FromMilliseconds(milliseconds));

	/// <summary>
	/// Finds a creature in the current room matching <paramref name="keyword"/>, or
	/// <c>null</c> when nothing matches. May return the actor itself; callers that must
	/// exclude it should check for that.
	/// </summary>
	public Creature? FindCreature(string keyword) =>
		Game.GetRoomCreatures(CurrentRoom)
			.FirstOrDefault(c => c.MatchesKeyword(keyword));

	/// <summary>
	/// Sends a line to every other player in <paramref name="room"/>, excluding
	/// <paramref name="except"/>, rendering it with each recipient's own colour support.
	/// Creatures without a session (mobiles) are skipped.
	/// </summary>
	public void TellRoom(Room room, Creature except, Func<bool, string> render)
	{
		ArgumentNullException.ThrowIfNull(room);
		ArgumentNullException.ThrowIfNull(render);

		foreach (var creature in Game.GetRoomCreatures(room))
		{
			if (ReferenceEquals(creature, except))
				continue;
			if (creature is Player player)
				SendTo(player, render);
		}
	}

	/// <summary>
	/// Sends a rendered line to every other player currently in the game, excluding
	/// <paramref name="except"/>.
	/// </summary>
	public void TellGame(Creature except, Func<bool, string> render)
	{
		ArgumentNullException.ThrowIfNull(render);

		foreach (var player in Game.PlayerInstances)
		{
			if (ReferenceEquals(player, except))
				continue;
			SendTo(player, render);
		}
	}

	/// <summary>
	/// Sends a line to <paramref name="player"/>, rendering it with their own colour support.
	/// Does nothing when the player has no session.
	/// </summary>
	public void SendTo(Player player, Func<bool, string> render)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(render);

		if (player.Session is { } session)
			session.SendExternal(render(session.Connection.SupportsColor));
	}

	/// <summary>
	/// Sends <paramref name="line"/> to every other player in <paramref name="room"/>,
	/// excluding <paramref name="except"/>. Creatures without a session (mobiles) are
	/// skipped.
	/// </summary>
	public void TellRoom(Room room, string line, Creature except)
	{
		ArgumentNullException.ThrowIfNull(room);

		foreach (var creature in Game.GetRoomCreatures(room))
		{
			if (ReferenceEquals(creature, except))
				continue;
			if (creature is Player player)
				player.Session?.SendExternal(line);
		}
	}

	/// <summary>
	/// Sends <paramref name="line"/> to every other player currently in the game,
	/// excluding <paramref name="except"/>.
	/// </summary>
	public void TellGame(string line, Creature except)
	{
		foreach (var player in Game.PlayerInstances)
		{
			if (ReferenceEquals(player, except))
				continue;
			player.Session?.SendExternal(line);
		}
	}

	/// <summary>
	/// Finds the player currently in the game whose name starts with
	/// <paramref name="keyword"/>, or <c>null</c> when none matches.
	/// </summary>
	public Player? FindPlayerInGame(string keyword) =>
		Game.PlayerInstances
			.FirstOrDefault(p => p.Name.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>Wraps text in an ANSI color when the client supports it.</summary>
	public string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
