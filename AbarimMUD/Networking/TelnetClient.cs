namespace AbarimMUD.Networking;

/// <summary>
/// Minimal telnet client stream: strips IAC negotiation, normalizes line endings to
/// CRLF, and provides line editing with backspace support.
/// </summary>
public sealed class TelnetClient : IClientConnection, IAsyncDisposable
{
	private const byte Iac = 255;   // Interpret As Command
	private const byte Dont = 254;
	private const byte Do = 253;
	private const byte Wont = 252;
	private const byte Will = 251;
	private const byte Sb = 250;    // Start of subnegotiation
	private const byte Se = 240;    // End of subnegotiation

	private readonly Stream _stream;
	private readonly byte[] _readBuffer = new byte[1024];
	private int _readOffset;
	private int _readCount;
	private int _pushback = -1;

	public TelnetClient(Stream stream)
	{
		_stream = stream ?? throw new ArgumentNullException(nameof(stream));
	}

	public bool SupportsColor => true;

	/// <summary>
	/// Reads one line of input, or null when the client disconnects.
	/// Carriage returns and line feeds both end a line; echo is handled by the caller.
	/// </summary>
	public async Task<string?> ReadLineAsync(CancellationToken cancellationToken = default)
	{
		var chars = new List<char>();

		while (true)
		{
			var value = await ReadByteAsync(cancellationToken);
			if (value < 0)
				return chars.Count == 0 ? null : new string(chars.ToArray());

			var b = (byte)value;

			switch (b)
			{
				case (byte)'\r':
					// Swallow the LF of a CRLF pair so it does not become an empty line.
					await SkipLineFeedAsync(cancellationToken);
					return new string(chars.ToArray());
				case (byte)'\n':
					return new string(chars.ToArray());
				case 8:      // backspace
				case 127:    // delete
					if (chars.Count > 0)
						chars.RemoveAt(chars.Count - 1);
					break;
				default:
					if (b >= 32)
						chars.Add((char)b);
					break;
			}
		}
	}

	public async Task WriteAsync(string text, CancellationToken cancellationToken = default)
	{
		var normalized = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
		var bytes = System.Text.Encoding.ASCII.GetBytes(normalized);
		await _stream.WriteAsync(bytes, cancellationToken);
		await _stream.FlushAsync(cancellationToken);
	}

	public async Task WriteLineAsync(string text = "", CancellationToken cancellationToken = default) =>
		await WriteAsync(text + "\n", cancellationToken);

	public ValueTask DisposeAsync() => _stream.DisposeAsync();

	private async Task<int> ReadByteAsync(CancellationToken cancellationToken)
	{
		if (_pushback >= 0)
		{
			var pushed = _pushback;
			_pushback = -1;
			return pushed;
		}

		while (true)
		{
			if (_readOffset >= _readCount)
			{
				_readCount = await _stream.ReadAsync(_readBuffer, cancellationToken);
				_readOffset = 0;
				if (_readCount == 0)
					return -1;
			}

			var b = _readBuffer[_readOffset++];

			if (b != Iac)
				return b;

			// Telnet command sequence: skip it entirely.
			var command = await ReadRawByteAsync(cancellationToken);
			if (command < 0)
				return -1;

			switch (command)
			{
				case Iac:
					return Iac; // escaped 255 literal
				case Will:
				case Wont:
				case Do:
				case Dont:
					await ReadRawByteAsync(cancellationToken); // option byte
					break;
				case Sb:
					await SkipSubnegotiationAsync(cancellationToken);
					break;
			}
		}
	}

	private async Task<int> ReadRawByteAsync(CancellationToken cancellationToken)
	{
		if (_readOffset >= _readCount)
		{
			_readCount = await _stream.ReadAsync(_readBuffer, cancellationToken);
			_readOffset = 0;
			if (_readCount == 0)
				return -1;
		}

		return _readBuffer[_readOffset++];
	}

	/// <summary>
	/// After a CR, consumes a following LF (ignoring interleaved telnet commands).
	/// A non-LF byte is pushed back so it is processed as normal input.
	/// </summary>
	private async Task SkipLineFeedAsync(CancellationToken cancellationToken)
	{
		var next = await ReadByteAsync(cancellationToken);
		if (next >= 0 && next != '\n')
			_pushback = next;
	}

	private async Task SkipSubnegotiationAsync(CancellationToken cancellationToken)
	{
		while (true)
		{
			var b = await ReadRawByteAsync(cancellationToken);
			if (b < 0 || b == Se)
				return;
		}
	}
}
