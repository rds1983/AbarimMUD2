using System.Text;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public class TelnetClientTests
{
	private static TelnetClient CreateClient(string input) =>
		new(new MemoryStream(Encoding.ASCII.GetBytes(input)));

	private static string? ReadNext(TelnetClient client)
	{
		// The read pump runs on the pool; wait briefly for a line to arrive.
		var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
		while (DateTime.UtcNow < deadline)
		{
			var line = client.TryTakeLine();
			if (line is not null)
				return line;

			Thread.Sleep(5);
		}

		return null;
	}

	[Fact]
	public async Task TryTakeLine_ReturnsLineAtNewline()
	{
		await using var client = CreateClient("hello\r\n");

		Assert.Equal("hello", ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_ConsumesCrlfAsSingleLineEnding()
	{
		await using var client = CreateClient("1\r\n2\r\n");

		Assert.Equal("1", ReadNext(client));
		Assert.Equal("2", ReadNext(client));
		Assert.Null(ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_HandlesLfOnly()
	{
		await using var client = CreateClient("first\nsecond\n");

		Assert.Equal("first", ReadNext(client));
		Assert.Equal("second", ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_ReturnsNullWhenNoInput()
	{
		await using var client = CreateClient("");

		Assert.Null(ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_StripsTelnetNegotiation()
	{
		var bytes = new byte[] { 255, 251, 1, (byte)'h', (byte)'i', (byte)'\n' };

		await using var client = new TelnetClient(new MemoryStream(bytes));

		Assert.Equal("hi", ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_SkipsSubnegotiation()
	{
		var bytes = new byte[]
		{
			255, 250, 1, 1, 1, 255, 240,
			(byte)'o', (byte)'k', (byte)'\n',
		};

		await using var client = new TelnetClient(new MemoryStream(bytes));

		Assert.Equal("ok", ReadNext(client));
	}

	[Fact]
	public async Task TryTakeLine_HandlesBackspace()
	{
		// "abc", two backspaces remove "c" and "b", then "d" -> "ad".
		await using var client = CreateClient("abc\b\bd\n");

		Assert.Equal("ad", ReadNext(client));
	}

	[Fact]
	public async Task FlushAsync_WritesQueuedOutputWithCrlf()
	{
		var stream = new MemoryStream();
		await using (var client = new TelnetClient(stream))
		{
			client.SendLine("hello");
			await client.FlushAsync();
		}

		var text = Encoding.ASCII.GetString(stream.ToArray());
		Assert.Equal("hello\r\n", text);
	}
}
