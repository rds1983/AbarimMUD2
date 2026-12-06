using AbarimMUD.Console;
using AbarimMUD.Data;
using AbarimMUD.Model;
using AbarimMUD.Services;

namespace AbarimMUD.Tests;

/// <summary>
/// Drives a <see cref="GameSession"/> synchronously: feed scripted input lines, collect all
/// output. Mirrors how <c>GameServer</c> pumps a session, but on the test thread.
/// </summary>
internal static class SessionRunner
{
	public static string Run(Game game, GameStore store, string dataDirectory, string input, bool supportsColor = false)
	{
		var connection = new ScriptedConnection(SplitLines(input), supportsColor);
		var session = new GameSession(
			game,
			new AccountService(game, store),
			new PlayerService(game, store),
			connection,
			dataDirectory);

		session.Start();

		while (session.IsActive)
		{
			var line = connection.TryTakeLine();
			if (line is null)
				break;

			session.Process(line);
		}

		session.Disconnect();
		return connection.Output;
	}

	private static IEnumerable<string> SplitLines(string input) =>
		input.Replace("\r\n", "\n").Split('\n');
}
