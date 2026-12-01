using System.Text;
using AbarimMUD.Data;

namespace AbarimMUD.Console;

/// <summary>
/// Appends a player's session transcript (their input and the server's response) to a
/// daily log file under the player's <c>logs</c> directory.
/// </summary>
public sealed class PlayerLog : IDisposable
{
	private readonly string _dataDirectory;
	private readonly string _accountName;
	private readonly string _playerName;
	private readonly object _sync = new();

	private StreamWriter? _writer;
	private DateOnly _writerDate;

	public PlayerLog(string dataDirectory, string accountName, string playerName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
		ArgumentException.ThrowIfNullOrWhiteSpace(playerName);

		_dataDirectory = dataDirectory;
		_accountName = accountName;
		_playerName = playerName;
	}

	public void WriteInput(string text) => Append("> " + text);

	public void WriteOutput(string text) => Append(text);

	public void Dispose()
	{
		lock (_sync)
		{
			_writer?.Dispose();
			_writer = null;
		}
	}

	private void Append(string line)
	{
		lock (_sync)
		{
			try
			{
				var writer = GetWriter();
				writer.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");
				writer.Flush();
			}
			catch (IOException)
			{
				// Logging must never take down a player's session.
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
	}

	private StreamWriter GetWriter()
	{
		var today = DateOnly.FromDateTime(DateTime.Now);

		// Roll over to a new file when the date changes during a long session.
		if (_writer is null || _writerDate != today)
		{
			_writer?.Dispose();

			var path = AccountPaths.GetPlayerLogFilePath(
				_dataDirectory,
				_accountName,
				_playerName,
				today);
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);

			_writer = new StreamWriter(
				new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read),
				Encoding.UTF8);
			_writerDate = today;
		}

		return _writer;
	}
}
