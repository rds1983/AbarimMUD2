namespace AbarimMUD.Networking;

public interface IClientConnection
{
	/// <summary>
	/// True when the client understands ANSI color escape sequences.
	/// </summary>
	bool SupportsColor { get; }

	Task<string?> ReadLineAsync(CancellationToken cancellationToken = default);

	Task WriteAsync(string text, CancellationToken cancellationToken = default);

	Task WriteLineAsync(string text = "", CancellationToken cancellationToken = default);
}
