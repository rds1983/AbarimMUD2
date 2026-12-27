using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class NameRulesTests
{
	[Theory]
	[InlineData("ab")]
	[InlineData("Hero")]
	[InlineData("Hero123")]
	[InlineData("  Hero  ")]
	public void IsValid_AcceptsGoodNames(string name)
	{
		Assert.True(NameRules.IsValid(name));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("a")]
	[InlineData("hello world")]
	[InlineData("hero!")]
	[InlineData("abcdefghijklmnopqrstu")]
	public void IsValid_RejectsBadNames(string? name)
	{
		Assert.False(NameRules.IsValid(name));
	}
}

public class PasswordRulesTests
{
	[Theory]
	[InlineData("abcd")]
	[InlineData("correct horse battery")]
	public void IsValid_AcceptsGoodPasswords(string password)
	{
		Assert.True(PasswordRules.IsValid(password));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("abc")]
	public void IsValid_RejectsBadPasswords(string? password)
	{
		Assert.False(PasswordRules.IsValid(password));
	}
}

public class RandomRulesTests
{
	[Fact]
	public void RollPercentage_ZeroAndHundredAreCertain()
	{
		Assert.False(RandomRules.RollPercentage(0));
		Assert.True(RandomRules.RollPercentage(100));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(101)]
	public void RollPercentage_RejectsOutOfRange(int percentage)
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => RandomRules.RollPercentage(percentage));
	}
}

public class DirectionParserTests
{
	[Theory]
	[InlineData("north", Direction.North)]
	[InlineData("N", Direction.North)]
	[InlineData("South", Direction.South)]
	[InlineData("s", Direction.South)]
	[InlineData("east", Direction.East)]
	[InlineData("W", Direction.West)]
	[InlineData("up", Direction.Up)]
	[InlineData("  down  ", Direction.Down)]
	public void TryParse_RecognizesDirections(string input, Direction expected)
	{
		Assert.True(DirectionParser.TryParse(input, out var direction));
		Assert.Equal(expected, direction);
	}

	[Theory]
	[InlineData("")]
	[InlineData("nowhere")]
	[InlineData("look")]
	public void TryParse_RejectsUnknown(string input)
	{
		Assert.False(DirectionParser.TryParse(input, out _));
	}
}
