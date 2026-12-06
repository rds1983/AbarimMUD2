namespace AbarimMUD.Networking;

/// <summary>
/// A client connection. Input is delivered by a background read pump into a line buffer
/// that the game server drains; output is queued and flushed by the server. Only the
/// underlying socket read/write is asynchronous — everything above it is plain calls.
/// </summary>
public interface IClientConnection
{
	/// <summary>True when the client understands ANSI color escape sequences.</summary>
	bool SupportsColor { get; }

	/// <summary>True while the connection is open.</summary>
	bool IsConnected { get; }

	/// <summary>
	/// Returns the next complete input line, or <c>null</c> when none has arrived yet.
	/// Never blocks.
	/// </summary>
	string? TryTakeLine();

	/// <summary>Queues text for the client.</summary>
	void Send(string text);

	/// <summary>Queues a line for the client.</summary>
	void SendLine(string text);

	/// <summary>Sends everything queued since the last flush.</summary>
	Task FlushAsync();
}
