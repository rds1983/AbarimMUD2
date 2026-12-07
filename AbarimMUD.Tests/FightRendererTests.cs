using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class FightRendererTests
{
	private static Player CreatePlayer(string name) =>
		new() { Name = name, Account = new Account { Name = "acct" } };

	private static FightEvent Hit(Creature attacker, Creature defender, AttackType type, int damage) =>
		new(FightEventKind.Hit, attacker, defender, type, damage);

	private static FightEvent Miss(Creature attacker, Creature defender, AttackType type) =>
		new(FightEventKind.Miss, attacker, defender, type, 0);

	[Fact]
	public void Hit_AttackerSeesTheVerb()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Hit(attacker, defender, AttackType.Slash, 7), attacker, supportsColor: false);

		Assert.Equal("You slash Victim for 7 damage.", text);
	}

	[Fact]
	public void Hit_DefenderSeesThirdPersonVerb()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Hit(attacker, defender, AttackType.Slash, 7), defender, supportsColor: false);

		Assert.Equal("Conan slashes you for 7 damage.", text);
	}

	[Fact]
	public void Hit_OnlookerSeesThirdPersonVerb()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");
		var onlooker = CreatePlayer("Watcher");

		var text = FightRenderer.Render(Hit(attacker, defender, AttackType.Slash, 7), onlooker, supportsColor: false);

		Assert.Equal("Conan slashes Victim for 7 damage.", text);
	}

	[Fact]
	public void Hit_UsesTheAttackTypeAsTheVerb()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Hit(attacker, defender, AttackType.Bite, 3), attacker, supportsColor: false);

		Assert.Equal("You bite Victim for 3 damage.", text);
	}

	[Fact]
	public void Hit_ConjugatesVerbsEndingInChOrSh()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Hit(attacker, defender, AttackType.Punch, 2), defender, supportsColor: false);

		Assert.Equal("Conan punches you for 2 damage.", text);
	}

	[Fact]
	public void Miss_AttackerSeesMiss()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Miss(attacker, defender, AttackType.Slash), attacker, supportsColor: false);

		Assert.Equal("You miss Victim.", text);
	}

	[Fact]
	public void Miss_DefenderSeesMisses()
	{
		var attacker = CreatePlayer("Conan");
		var defender = CreatePlayer("Victim");

		var text = FightRenderer.Render(Miss(attacker, defender, AttackType.Slash), defender, supportsColor: false);

		Assert.Equal("Conan misses you.", text);
	}
}
