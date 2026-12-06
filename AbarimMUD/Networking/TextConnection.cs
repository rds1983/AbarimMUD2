namespace AbarimMUD.Networking;

/// <summary>
/// Adapts a <see cref="TextReader"/>/<see cref="TextWriter"/> pair (for example an
/// in-memory stream) to <see cref="IClientConnection"/>. Input lines are read lazily by
/// <see cref="TryTakeLine"/>; output is written immediately.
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

	public bool IsConnected { get; private set; } = true;

	public string? TryTakeLine()
	{
		var line = _input.ReadLine();
		if (line is null)
			IsConnected = false;

		return line;
	}

	public void Send(string text) => _output.Write(text);

	public void SendLine(string text) => _output.WriteLine(text);

	public Task FlushAsync()
	{
		_output.Flush();
		return Task.CompletedTask;
	}
}
