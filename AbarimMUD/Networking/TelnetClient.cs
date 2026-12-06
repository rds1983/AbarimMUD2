using System.Collections.Concurrent;
using System.Text;

namespace AbarimMUD.Networking;

/// <summary>
/// Telnet connection over a socket stream. A background read pump parses bytes into
/// complete lines and queues them; the game server drains those lines and periodically
/// flushes queued output. This is the only place that touches the socket asynchronously.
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
	private readonly CancellationTokenSource _readCts = new();
	private readonly Task _readTask;
	private readonly ConcurrentQueue<string> _inputLines = new();
	private readonly StringBuilder _output = new();
	private readonly SemaphoreSlim _writeLock = new(1, 1);
	private readonly byte[] _readBuffer = new byte[1024];

	private int _readOffset;
	private int _readCount;
	private int _pushback = -1;
	private volatile bool _connected = true;

	public TelnetClient(Stream stream)
	{
		_stream = stream ?? throw new ArgumentNullException(nameof(stream));
		_readTask = Task.Run(PumpInputAsync);
	}

	public bool SupportsColor => true;

	public bool IsConnected => _connected;

	public string? TryTakeLine() =>
		_inputLines.TryDequeue(out var line) ? line : null;

	public void Send(string text)
	{
		lock (_output)
			_output.Append(text);
	}

	public void SendLine(string text) => Send(text + "\n");

	/// <summary>
	/// Sends everything queued since the last flush. Called by the server on each pulse.
	/// </summary>
	public async Task FlushAsync()
	{
		string payload;
		lock (_output)
		{
			if (_output.Length == 0)
				return;

			payload = _output.ToString();
			_output.Clear();
		}

		if (!_connected)
			return;

		var normalized = payload.Replace("\r\n", "\n").Replace("\n", "\r\n");
		var bytes = Encoding.ASCII.GetBytes(normalized);

		// Serialize writes so overlapping flushes never interleave on the stream.
		await _writeLock.WaitAsync();
		try
		{
			if (!_connected)
				return;

			await _stream.WriteAsync(bytes);
			await _stream.FlushAsync();
		}
		catch (Exception ex) when (ex is IOException or ObjectDisposedException)
		{
			_connected = false;
		}
		finally
		{
			_writeLock.Release();
		}
	}

	public async ValueTask DisposeAsync()
	{
		_connected = false;
		_readCts.Cancel();

		try
		{
			await _readTask;
		}
		catch (OperationCanceledException)
		{
		}

		_readCts.Dispose();
		await _stream.DisposeAsync();
	}

	private async Task PumpInputAsync()
	{
		try
		{
			var chars = new List<char>();

			while (!_readCts.IsCancellationRequested)
			{
				var value = await ReadByteAsync();
				if (value < 0)
					return;

				var b = (byte)value;

				switch (b)
				{
					case (byte)'\r':
						await SkipLineFeedAsync();
						_inputLines.Enqueue(new string(chars.ToArray()));
						chars.Clear();
						break;
					case (byte)'\n':
						_inputLines.Enqueue(new string(chars.ToArray()));
						chars.Clear();
						break;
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
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex) when (ex is IOException or ObjectDisposedException)
		{
		}
		finally
		{
			_connected = false;
		}
	}

	private async Task<int> ReadByteAsync()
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
				_readCount = await _stream.ReadAsync(_readBuffer, _readCts.Token);
				_readOffset = 0;
				if (_readCount == 0)
					return -1;
			}

			var b = _readBuffer[_readOffset++];

			if (b != Iac)
				return b;

			var command = await ReadRawByteAsync();
			if (command < 0)
				return -1;

			switch (command)
			{
				case Iac:
					return Iac;
				case Will:
				case Wont:
				case Do:
				case Dont:
					await ReadRawByteAsync();
					break;
				case Sb:
					await SkipSubnegotiationAsync();
					break;
			}
		}
	}

	private async Task<int> ReadRawByteAsync()
	{
		if (_readOffset >= _readCount)
		{
			_readCount = await _stream.ReadAsync(_readBuffer, _readCts.Token);
			_readOffset = 0;
			if (_readCount == 0)
				return -1;
		}

		return _readBuffer[_readOffset++];
	}

	private async Task SkipLineFeedAsync()
	{
		var next = await ReadByteAsync();
		if (next >= 0 && next != '\n')
			_pushback = next;
	}

	private async Task SkipSubnegotiationAsync()
	{
		while (true)
		{
			var b = await ReadRawByteAsync();
			if (b < 0 || b == Se)
				return;
		}
	}
}
