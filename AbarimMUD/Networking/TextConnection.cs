namespace AbarimMUD.Networking;

/// <summary>
/// Adapts a <see cref="TextReader"/>/<see cref="TextWriter"/> pair (for example a
/// console or an in-memory stream) to <see cref="IClientConnection"/>.
/// </summary>
public sealed class TextConnection : IClientConnection
{
	private readonly TextReader _input;
	private readonly TextWriter _output;

	public TextConnection(TextReader input, TextWriter output, bool supportsColor = false)
	{
		_input = input ?? throw new ArgumentNullException(nameof(input));
		_output = output ?? throw new ArgumentNullException(nameof(output));
		SupportsColor = supportsColor;
	}

	public bool SupportsColor { get; }

	public Task<string?> ReadLineAsync(CancellationToken cancellationToken = default) =>
		Task.FromResult(_input.ReadLine());

	public Task WriteAsync(string text, CancellationToken cancellationToken = default) =>
		_output.WriteAsync(text);

	public async Task WriteLineAsync(string text = "", CancellationToken cancellationToken = default) =>
		await _output.WriteLineAsync(text);
}
