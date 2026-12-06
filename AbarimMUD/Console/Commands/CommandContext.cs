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
	/// Finds a creature in the current room matching <paramref name="keyword"/>, or
	/// <c>null</c> when nothing matches. May return the actor itself; callers that must
	/// exclude it should check for that.
	/// </summary>
	public Creature? FindCreature(string keyword) =>
		Game.GetRoomCreatures(CurrentRoom)
			.FirstOrDefault(c => c.MatchesKeyword(keyword));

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
			if (creature is PlayerInstance player)
				player.Player.Session?.SendExternal(line);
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
			player.Player.Session?.SendExternal(line);
		}
	}

	/// <summary>
	/// Finds the player currently in the game whose name starts with
	/// <paramref name="keyword"/>, or <c>null</c> when none matches.
	/// </summary>
	public PlayerInstance? FindPlayerInGame(string keyword) =>
		Game.PlayerInstances
			.FirstOrDefault(p => p.Player.Name.StartsWith(keyword.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>Wraps text in an ANSI color when the client supports it.</summary>
	public string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
