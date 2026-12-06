using System.Text;

namespace AbarimMUD.Tests;

/// <summary>
/// A scripted in-memory connection: supplies pre-set input lines one at a time and records
/// everything the session sends. Run on the test thread, it exercises sessions synchronously.
/// </summary>
internal sealed class ScriptedConnection : AbarimMUD.Networking.IClientConnection
{
	private readonly Queue<string> _input;
	private readonly StringBuilder _output = new();

	public ScriptedConnection(IEnumerable<string> input, bool supportsColor = false)
	{
		_input = new Queue<string>(input);
		SupportsColor = supportsColor;
	}

	public bool SupportsColor { get; }

	public bool IsConnected => true;

	public string Output => _output.ToString();

	public string? TryTakeLine() => _input.Count > 0 ? _input.Dequeue() : null;

	public void Send(string text) => _output.Append(text);

	public void SendLine(string text) => _output.Append(text).Append('\n');

	public Task FlushAsync() => Task.CompletedTask;
}
