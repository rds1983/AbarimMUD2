using System.Text;
using AbarimMUD.Networking;

namespace AbarimMUD.Tests;

public class TelnetClientTests
{
	private static TelnetClient CreateClient(string input) =>
		new(new MemoryStream(Encoding.ASCII.GetBytes(input)));

	[Fact]
	public async Task ReadLine_ReturnsLineAtNewline()
	{
		await using var client = CreateClient("hello\r\n");

		Assert.Equal("hello", await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_ConsumesCrlfAsSingleLineEnding()
	{
		// A telnet client sends CRLF. The LF must not surface as an empty line.
		await using var client = CreateClient("1\r\n2\r\n");

		Assert.Equal("1", await client.ReadLineAsync());
		Assert.Equal("2", await client.ReadLineAsync());
		Assert.Null(await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_HandlesConsecutiveCrlfLines()
	{
		await using var client = CreateClient("hero\r\nsecret\r\n");

		Assert.Equal("hero", await client.ReadLineAsync());
		Assert.Equal("secret", await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_HandlesLfOnly()
	{
		await using var client = CreateClient("first\nsecond\n");

		Assert.Equal("first", await client.ReadLineAsync());
		Assert.Equal("second", await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_ReturnsNullAtEndOfStream()
	{
		await using var client = CreateClient("");

		Assert.Null(await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_StripsTelnetNegotiation()
	{
		// IAC WILL ECHO, then "hi\n".
		var bytes = new byte[] { 255, 251, 1, (byte)'h', (byte)'i', (byte)'\n' };

		await using var client = new TelnetClient(new MemoryStream(bytes));

		Assert.Equal("hi", await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_SkipsSubnegotiation()
	{
		// IAC SB 1 1 1 IAC SE, then "ok\n".
		var bytes = new byte[]
		{
			255, 250, 1, 1, 1, 255, 240,
			(byte)'o', (byte)'k', (byte)'\n',
		};

		await using var client = new TelnetClient(new MemoryStream(bytes));

		Assert.Equal("ok", await client.ReadLineAsync());
	}

	[Fact]
	public async Task ReadLine_HandlesBackspace()
	{
		// "abc", two backspaces remove "c" and "b", then "d" -> "ad".
		await using var client = CreateClient("abc\b\bd\n");

		Assert.Equal("ad", await client.ReadLineAsync());
	}

	[Fact]
	public async Task WriteLine_UsesCrlf()
	{
		var stream = new MemoryStream();
		await using (var client = new TelnetClient(stream))
			await client.WriteLineAsync("hello");

		var text = Encoding.ASCII.GetString(stream.ToArray());
		Assert.Equal("hello\r\n", text);
	}
}
