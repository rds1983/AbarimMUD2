using AbarimMUD.Model;
using AbarimMUD.Networking;

namespace AbarimMUD.Console.Commands;

/// <summary>
/// State and helpers shared by in-game commands while a player is in the world.
/// </summary>
public sealed class CommandContext
{
	private readonly IClientConnection _connection;

	public CommandContext(
		Game game,
		Player player,
		Room currentRoom,
		string command,
		IClientConnection connection,
		Func<string, Task> writeLineAsync)
	{
		Game = game ?? throw new ArgumentNullException(nameof(game));
		Player = player ?? throw new ArgumentNullException(nameof(player));
		CurrentRoom = currentRoom ?? throw new ArgumentNullException(nameof(currentRoom));
		Command = command ?? throw new ArgumentNullException(nameof(command));
		_connection = connection ?? throw new ArgumentNullException(nameof(connection));
		WriteLineAsync = writeLineAsync ?? throw new ArgumentNullException(nameof(writeLineAsync));
	}

	public Game Game { get; }

	public Player Player { get; }

	/// <summary>The lowercased command word that triggered this command.</summary>
	public string Command { get; }

	/// <summary>The room the player is currently in; movement updates this.</summary>
	public Room CurrentRoom { get; set; }

	/// <summary>Writes a single line to the player, applying logging and stripping.</summary>
	public Func<string, Task> WriteLineAsync { get; }

	/// <summary>Wraps text in an ANSI color when the client supports it.</summary>
	public string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
