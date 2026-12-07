using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class FightRendererTests
{
	private static Player CreatePlayer(string name, Sex sex) =>
		new() { Name = name, Sex = sex, Account = new Account { Name = "acct" } };

	private static MobileInstance CreateMobile(string name, Sex? sex)
	{
		var mobile = new Mobile
		{
			Id = name,
			ShortName = name,
			Description = ".",
			Keywords = { name },
			Level = 1,
			Hitpoints = 10,
			Sex = sex,
			Attacks = { new Attack { AttackType = AttackType.Claw } },
		};
		return new MobileInstance(mobile, new Room { Id = 1, Name = "Room", Description = "." });
	}

	private static FightEvent Hit(Creature attacker, Creature defender) =>
		new(FightEventKind.Hit, attacker, defender, AttackType.Slash, 5);

	[Fact]
	public void MaleAttacker_UsesHis()
	{
		var attacker = CreatePlayer("Conan", Sex.Male);
		var defender = CreatePlayer("Victim", Sex.Female);

		var text = FightRenderer.Render(Hit(attacker, defender), defender, supportsColor: false);

		Assert.Contains("with his slash", text);
	}

	[Fact]
	public void FemaleAttacker_UsesHer()
	{
		var attacker = CreatePlayer("Brienne", Sex.Female);
		var defender = CreatePlayer("Victim", Sex.Male);

		var text = FightRenderer.Render(Hit(attacker, defender), defender, supportsColor: false);

		Assert.Contains("with her slash", text);
	}

	[Fact]
	public void MobileWithoutSex_UsesIts()
	{
		var attacker = CreateMobile("a wolf", sex: null);
		var defender = CreatePlayer("Victim", Sex.Male);

		var text = FightRenderer.Render(Hit(attacker, defender), defender, supportsColor: false);

		Assert.Contains("with its slash", text);
	}

	[Fact]
	public void Onlooker_SeesTheAttackersPronoun()
	{
		var attacker = CreatePlayer("Conan", Sex.Male);
		var defender = CreatePlayer("Victim", Sex.Female);
		var onlooker = CreatePlayer("Watcher", Sex.Male);

		var text = FightRenderer.Render(Hit(attacker, defender), onlooker, supportsColor: false);

		Assert.Contains("with his slash", text);
	}
}
