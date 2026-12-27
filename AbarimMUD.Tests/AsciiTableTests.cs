using AbarimMUD.Utility;

namespace AbarimMUD.Tests;

public sealed class AsciiTableTests
{
	[Fact]
	public void ToString_AlignsColumnsToTheirWidestCell()
	{
		var table = new AsciiTable("Name", "Count");
		table.AddRow("a", 1);
		table.AddRow("long", 22);

		Assert.Equal(
			string.Join(
				Environment.NewLine,
				"Name  Count",
				"----  -----",
				"a     1    ",
				"long  22   "),
			table.ToString());
	}

	[Fact]
	public void AlignRight_PadsCellsOnTheLeft()
	{
		var table = new AsciiTable("Name", "Count").AlignRight(1);
		table.AddRow("a", 1);
		table.AddRow("long", 22);

		Assert.Equal(
			string.Join(
				Environment.NewLine,
				"Name  Count",
				"----  -----",
				"a         1",
				"long     22"),
			table.ToString());
	}

	[Fact]
	public void ToLines_ReturnsHeaderUnderlineAndRows()
	{
		var table = new AsciiTable("Name");
		table.AddRow("a");

		Assert.Equal(new[] { "Name", "----", "a   " }, table.ToLines());
	}

	[Fact]
	public void AddRow_RejectsWrongCellCount()
	{
		var table = new AsciiTable("Name", "Count");

		Assert.Throws<ArgumentException>(() => table.AddRow("a"));
	}

	[Fact]
	public void ToString_HasNoTrailingNewline()
	{
		var table = new AsciiTable("Name");
		table.AddRow("a");

		Assert.False(table.ToString().EndsWith('\n'));
	}

	[Fact]
	public void ToString_CanOmitTheUnderline()
	{
		var table = new AsciiTable("Name") { UnderlineCharacter = '\0' };
		table.AddRow("a");

		Assert.Equal(
			"Name" + Environment.NewLine + "a   ",
			table.ToString());
	}
}
