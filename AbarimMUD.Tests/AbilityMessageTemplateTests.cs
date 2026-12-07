using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class AbilityMessageTemplateTests
{
	[Fact]
	public void Render_ReplacesTheSupportedTokens()
	{
		var user = new Player { Name = "Aragorn", Sex = Sex.Male };
		var target = new MobileInstance(
			new Mobile
			{
				Id = "guard",
				ShortName = "a guard",
				Description = "A guard.",
				Keywords = { "guard" },
				Sex = Sex.Female,
			},
			new Room { Id = 1, Name = "Room", Description = "A room." });

		var text = AbilityMessageTemplate.Render(
			"{user.Name} hits {target.Name} for {damage}; {target.pronoun} {target.possessive} {user.pronoun} {user.possessive}",
			user,
			target,
			7);

		Assert.DoesNotContain("{", text);
		Assert.Contains(user.Name, text);
		Assert.Contains(target.Name, text);
		Assert.Contains("7", text);
		Assert.Contains("her", text);
		Assert.Contains("his", text);
	}

	[Fact]
	public void Render_EmptyTemplateIsEmpty()
	{
		var user = new Player { Name = "Aragorn" };

		Assert.Equal(string.Empty, AbilityMessageTemplate.Render(null, user, user, 0));
	}
}
