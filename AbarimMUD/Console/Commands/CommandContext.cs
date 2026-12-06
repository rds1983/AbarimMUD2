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
		string argument,
		IClientConnection connection,
		Action<string> writeLine)
	{
		Game = game ?? throw new ArgumentNullException(nameof(game));
		Player = player ?? throw new ArgumentNullException(nameof(player));
		CurrentRoom = currentRoom ?? throw new ArgumentNullException(nameof(currentRoom));
		Command = command ?? throw new ArgumentNullException(nameof(command));
		Argument = argument ?? throw new ArgumentNullException(nameof(argument));
		_connection = connection ?? throw new ArgumentNullException(nameof(connection));
		WriteLine = writeLine ?? throw new ArgumentNullException(nameof(writeLine));
	}

	public Game Game { get; }

	public Player Player { get; }

	/// <summary>The lowercased command word that triggered this command.</summary>
	public string Command { get; }

	/// <summary>Everything after the command word, trimmed; empty when none was given.</summary>
	public string Argument { get; }

	/// <summary>The room the player is currently in; movement updates this.</summary>
	public Room CurrentRoom { get; set; }

	/// <summary>Writes a single line to the player.</summary>
	public Action<string> WriteLine { get; }

	/// <summary>Wraps text in an ANSI color when the client supports it.</summary>
	public string Color(string text, string color) =>
		_connection.SupportsColor ? Ansi.Wrap(text, color) : text;
}
