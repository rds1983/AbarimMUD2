using AbarimMUD.Console;

namespace AbarimMUD.Tests;

public sealed class RichTextTests
{
	[Fact]
	public void Render_StripsKnownTagsWhenColourIsUnsupported()
	{
		var text = RichText.Render("[red]hello[/red]", supportsColor: false);

		Assert.Equal("hello", text);
	}

	[Fact]
	public void Render_AddsAnsiWhenColourIsSupported()
	{
		var text = RichText.Render("[red]hello[/red]", supportsColor: true);

		Assert.Contains(Ansi.Red, text);
		Assert.Contains("hello", text);
		Assert.DoesNotContain("[red]", text);
	}

	[Fact]
	public void Render_LeavesUnknownTagsAlone()
	{
		var text = RichText.Render("[nope]hi[/nope]", supportsColor: true);

		Assert.Contains("[nope]", text);
		Assert.Contains("hi", text);
	}

	[Fact]
	public void Render_HandlesNestedStyles()
	{
		var text = RichText.Render("[red]a[bold]b[/bold]c[/red]", supportsColor: true);

		Assert.Contains(Ansi.Red, text);
		Assert.Contains(Ansi.Bold, text);
		Assert.DoesNotContain("[red]", text);
		Assert.DoesNotContain("[bold]", text);
		Assert.Equal("abc", RichText.Render("[red]a[bold]b[/bold]c[/red]", supportsColor: false));
	}
}
