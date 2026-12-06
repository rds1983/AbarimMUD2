using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class SexParserTests
{
	[Theory]
	[InlineData("m", Sex.Male)]
	[InlineData("M", Sex.Male)]
	[InlineData("male", Sex.Male)]
	[InlineData("Male", Sex.Male)]
	[InlineData("  m  ", Sex.Male)]
	[InlineData("f", Sex.Female)]
	[InlineData("female", Sex.Female)]
	[InlineData("FEMALE", Sex.Female)]
	public void TryParse_AcceptsKnownValues(string input, Sex expected)
	{
		Assert.True(SexParser.TryParse(input, out var sex));
		Assert.Equal(expected, sex);
	}

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	[InlineData("x")]
	[InlineData("other")]
	public void TryParse_RejectsUnknownValues(string input)
	{
		Assert.False(SexParser.TryParse(input, out _));
	}
}
