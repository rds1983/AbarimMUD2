using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class MobileTests
{
	private static Mobile CreateValid() => new()
	{
		Id = "grayWolf",
		ShortName = "a gray wolf",
		LongName = "a gray wolf growls at you.",
		Description = "A lean gray wolf.",
		Keywords = { "wolf", "gray" },
	};

	[Fact]
	public void Validate_AcceptsValidMobile()
	{
		CreateValid().Validate();
	}

	[Fact]
	public void GetRoomDescription_UsesLongNameWhenPresent()
	{
		Assert.Equal("a gray wolf growls at you.", CreateValid().GetRoomDescription());
	}

	[Fact]
	public void GetRoomDescription_FallsBackToShortName()
	{
		var mobile = CreateValid();
		mobile.LongName = null;

		Assert.Equal("a gray wolf is standing here.", mobile.GetRoomDescription());
	}

	[Fact]
	public void GetRoomDescription_TreatsBlankLongNameAsAbsent()
	{
		var mobile = CreateValid();
		mobile.LongName = "   ";

		Assert.Equal("a gray wolf is standing here.", mobile.GetRoomDescription());
	}

	[Theory]
	[InlineData("")]
	[InlineData("walrus rider")]   // space is not allowed in ids
	[InlineData("x")]              // too short
	public void Validate_RejectsBadId(string id)
	{
		var mobile = CreateValid();
		mobile.Id = id;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsMissingShortName()
	{
		var mobile = CreateValid();
		mobile.ShortName = "";

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsMissingDescription()
	{
		var mobile = CreateValid();
		mobile.Description = "";

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsEmptyKeywords()
	{
		var mobile = CreateValid();
		mobile.Keywords.Clear();

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsBlankKeyword()
	{
		var mobile = CreateValid();
		mobile.Keywords.Add("  ");

		Assert.Throws<GameDataException>(mobile.Validate);
	}
}
