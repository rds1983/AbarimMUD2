using AbarimMUD.Combat;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class CombatEstimatorTests
{
	private static MobileInstance CreateMobile(
		string name,
		int hitpoints,
		int armorClass = 0,
		int damageReduction = 0,
		params Attack[] attacks)
	{
		var mobile = new Mobile
		{
			Id = name,
			ShortName = name,
			Description = "A creature.",
			Level = 1,
			Hitpoints = hitpoints,
			ArmorClass = armorClass,
			DamageReduction = damageReduction,
		};
		mobile.Attacks.AddRange(attacks);

		return new MobileInstance(mobile, new Room { Id = 1, Name = "Room", Description = "A room." });
	}

	private static Attack Strike(int min, int max, int bonus = 0) => new()
	{
		AttackType = AttackType.Hit,
		AttackBonus = bonus,
		MinimumDamage = min,
		MaximumDamage = max,
	};

	[Theory]
	[InlineData(10, 0, 0, false)]
	[InlineData(190, 0, 1000, true)]
	[InlineData(139, 0, 50, false)]
	[InlineData(140, 0, 50, true)]
	public void RollsHit_UsesTheEasierAttackRoll(
		int dice,
		int attackBonus,
		int armorClass,
		bool expected)
	{
		var attack = new Attack { AttackBonus = attackBonus };

		Assert.Equal(expected, Fight.RollsHit(dice, attack, armorClass));
	}

	[Fact]
	public void Estimate_OverwhelmingAttackerWinsAlmostAlways()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(50, 50, bonus: 200));
		var defender = CreateMobile("rat", 10, attacks: Strike(1, 1));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.True(estimate.AttackerCanDamage);
		Assert.True(estimate.DefenderCanDamage);
		Assert.True(estimate.WinChance >= 0.99, $"Expected near-certain win but was {estimate.WinChance}.");
	}

	[Fact]
	public void Estimate_HopelessAttackerLosesAlmostAlways()
	{
		var attacker = CreateMobile("weakling", 5, attacks: Strike(1, 1));
		var defender = CreateMobile("ogre", 1000, attacks: Strike(50, 50, bonus: 200));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.True(estimate.AttackerCanDamage);
		Assert.True(estimate.DefenderCanDamage);
		Assert.True(estimate.WinChance <= 0.01, $"Expected near-certain loss but was {estimate.WinChance}.");
	}

	[Fact]
	public void Estimate_DefenderWithoutAttacksCannotHarmTheAttacker()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(5, 5));
		var defender = CreateMobile("statue", 10);

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.True(estimate.AttackerCanDamage);
		Assert.False(estimate.DefenderCanDamage);
		Assert.Equal(1.0, estimate.WinChance);
	}

	[Fact]
	public void Estimate_AttackerWithoutAttacksCannotHarmTheDefender()
	{
		var attacker = CreateMobile("pacifist", 100);
		var defender = CreateMobile("ogre", 10, attacks: Strike(5, 5));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.False(estimate.AttackerCanDamage);
		Assert.True(estimate.DefenderCanDamage);
		Assert.Equal(0.0, estimate.WinChance);
	}

	[Fact]
	public void Estimate_NeitherCanHarmEachIsEven()
	{
		var attacker = CreateMobile("a", 100);
		var defender = CreateMobile("b", 100);

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.False(estimate.AttackerCanDamage);
		Assert.False(estimate.DefenderCanDamage);
		Assert.Equal(0.5, estimate.WinChance);
	}

	[Fact]
	public void Estimate_FullDamageReductionPreventsAllDamage()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(10, 10));
		var defender = CreateMobile("golem", 100, damageReduction: 100, attacks: Strike(5, 5));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.False(estimate.AttackerCanDamage);
		Assert.True(estimate.DefenderCanDamage);
		Assert.Equal(0.0, estimate.WinChance);
	}

	[Fact]
	public void Estimate_IsDeterministicForTheGivenSeed()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(3, 6));
		var defender = CreateMobile("wolf", 80, attacks: Strike(2, 5));

		var first = CombatEstimator.Estimate(attacker, defender, random: new Random(42));
		var second = CombatEstimator.Estimate(attacker, defender, random: new Random(42));

		Assert.Equal(first.WinChance, second.WinChance);
	}

	[Fact]
	public void Estimate_DefaultsToAStableResult()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(3, 6));
		var defender = CreateMobile("wolf", 80, attacks: Strike(2, 5));

		var first = CombatEstimator.Estimate(attacker, defender);
		var second = CombatEstimator.Estimate(attacker, defender);

		Assert.Equal(first.WinChance, second.WinChance);
	}

	[Fact]
	public void Estimate_EvenlyMatchedFightersAreCloseToEven()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(4, 8, bonus: 20));
		var defender = CreateMobile("rival", 100, attacks: Strike(4, 8, bonus: 20));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(7));

		Assert.InRange(estimate.WinChance, 0.4, 0.7);
	}

	[Fact]
	public void Estimate_OverwhelmingWinKeepsMostHealth()
	{
		var attacker = CreateMobile("hero", 100, attacks: Strike(50, 50, bonus: 200));
		var defender = CreateMobile("rat", 10, attacks: Strike(1, 1));

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(1));

		Assert.True(estimate.AttackerHitpointsFraction >= 0.9,
			$"Expected to finish near full health but was {estimate.AttackerHitpointsFraction:0.00}.");
	}

	[Fact]
	public void Estimate_CostlyWinLeavesLittleHealth()
	{
		// A tanky, well-armed fighter against a hard-hitting wolf: a certain win, but it costs
		// about half the attacker's hit points. Win chance alone should not call this "easy".
		var attacker = CreateMobile(
			"rds", 200, armorClass: 29, damageReduction: 5,
			attacks: new[] { Strike(5, 7, bonus: 15), Strike(5, 7, bonus: 15) });
		var defender = CreateMobile(
			"wolf", 110, armorClass: 10,
			attacks: new[] { Strike(5, 10, bonus: 25), Strike(3, 6, bonus: 25) });

		var estimate = CombatEstimator.Estimate(attacker, defender, random: new Random(0));

		Assert.True(estimate.WinChance >= 0.99, $"Expected a near-certain win but was {estimate.WinChance:0.000}.");
		Assert.True(estimate.AttackerHitpointsFraction < 0.75,
			$"Expected a costly win but remaining health was {estimate.AttackerHitpointsFraction:0.00}.");
	}
}
