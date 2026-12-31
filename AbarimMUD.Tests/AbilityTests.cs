using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class AbilityTests
{
	[Fact]
	public void Validate_AcceptsDependOnPowerFlag()
	{
		var ability = new Ability
		{
			Id = "accuracy",
			Name = "Accuracy",
			Description = "Improves accuracy.",
			Type = AbilityType.Spell,
			Flags = AbilityFlags.DependOnPower,
		};

		ability.Validate();
	}
}
