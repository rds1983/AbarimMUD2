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
		Level = 3,
		Hitpoints = 25,
		ArmorClass = 9,
		DamageReduction = 0,
		Attacks =
		{
			new Attack
			{
				AttackType = AttackType.Bite,
				AttackBonus = 2,
				MinimumDamage = 2,
				MaximumDamage = 5,
			},
		},
	};

	[Fact]
	public void Validate_AcceptsValidMobile()
	{
		CreateValid().Validate();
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

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void Validate_RejectsBadLevel(int level)
	{
		var mobile = CreateValid();
		mobile.Level = level;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_AcceptsBehaviorFlags()
	{
		var mobile = CreateValid();
		mobile.Flags = MobileFlags.Sentinel | MobileFlags.Enchanter | MobileFlags.Healer;

		mobile.Validate();
	}

	[Fact]
	public void Validate_RejectsNegativeMana()
	{
		var mobile = CreateValid();
		mobile.Mana = -1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsBlankAbilityId()
	{
		var mobile = CreateValid();
		mobile.Abilities[new Ability()] = 1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Theory]
	[InlineData(AggroType.None)]
	[InlineData(AggroType.Protective)]
	[InlineData(AggroType.Aggro)]
	public void Validate_AcceptsAggroType(AggroType aggroType)
	{
		var mobile = CreateValid();
		mobile.AggroType = aggroType;

		mobile.Validate();
	}

	[Fact]
	public void Validate_RejectsUnknownAggroType()
	{
		var mobile = CreateValid();
		mobile.AggroType = (AggroType)99;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsUnknownFlags()
	{
		var mobile = CreateValid();
		mobile.Flags = (MobileFlags)8;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsNegativeExperience()
	{
		var mobile = CreateValid();
		mobile.Experience = -1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void CalculateXpAward_UsesExplicitExperience()
	{
		var mobile = CreateValid();
		mobile.Experience = 500;

		Assert.Equal(500, mobile.CalculateXpAward());
	}

	[Fact]
	public void CalculateXpAward_CalculatesFromStatsWhenNull()
	{
		var mobile = CreateValid();
		mobile.Level = 10;
		mobile.Experience = null;
		mobile.Hitpoints = 100;
		mobile.ArmorClass = 50;
		mobile.Attacks = new List<Attack>
		{
			new()
			{
				AttackType = AttackType.Bite,
				AttackBonus = 20,
				MinimumDamage = 6,
				MaximumDamage = 10,
				Count = 2,
			},
		};

		// hp 100 * armor factor 1.5 = 150; average damage 8 * attack factor 1.2 = 9;
		// 150 * 9 / 10 = 135.
		Assert.Equal(135, mobile.CalculateXpAward());
	}

	[Fact]
	public void CalculateXpAward_AppliesArmorAndAttackFactors()
	{
		var mobile = CreateValid();
		mobile.Experience = null;
		mobile.Hitpoints = 10;
		mobile.ArmorClass = 400;
		mobile.Attacks = new List<Attack>
		{
			new()
			{
				AttackType = AttackType.Hit,
				AttackBonus = 400,
				MinimumDamage = 1,
				MaximumDamage = 2,
			},
		};

		// hp 10 * armor factor 5 = 50; damage 1 * attack factor 5 = 5; 50 * 5 / 10 = 25.
		Assert.Equal(25, mobile.CalculateXpAward());
	}

	[Fact]
	public void Validate_RejectsNegativeGold()
	{
		var mobile = CreateValid();
		mobile.Gold = -1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsBadHitpoints()
	{
		var mobile = CreateValid();
		mobile.Hitpoints = 0;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsNegativeArmorClass()
	{
		var mobile = CreateValid();
		mobile.ArmorClass = -1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(101)]
	public void Validate_RejectsDamageReductionOutOfRange(int reduction)
	{
		var mobile = CreateValid();
		mobile.DamageReduction = reduction;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsNoAttacks()
	{
		var mobile = CreateValid();
		mobile.Attacks.Clear();

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsBadAttackCount()
	{
		var mobile = CreateValid();
		mobile.Attacks[0].Count = 0;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsNegativeMinimumDamage()
	{
		var mobile = CreateValid();
		mobile.Attacks[0].MinimumDamage = -1;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void Validate_RejectsMaximumBelowMinimumDamage()
	{
		var mobile = CreateValid();
		mobile.Attacks[0].MinimumDamage = 5;
		mobile.Attacks[0].MaximumDamage = 4;

		Assert.Throws<GameDataException>(mobile.Validate);
	}

	[Fact]
	public void GroupAttacks_MergesIdenticalAttacksAndSumsCount()
	{
		var mobile = CreateValid();
		mobile.Attacks = new List<Attack>
		{
			new()
			{
				AttackType = AttackType.Claw, AttackBonus = 4,
				MinimumDamage = 4, MaximumDamage = 8,
			},
			new()
			{
				AttackType = AttackType.Claw, AttackBonus = 4,
				MinimumDamage = 4, MaximumDamage = 8,
			},
			new()
			{
				AttackType = AttackType.Bite, AttackBonus = 4,
				MinimumDamage = 6, MaximumDamage = 12,
			},
		};

		mobile.GroupAttacks();

		Assert.Equal(2, mobile.Attacks.Count);
		var claw = mobile.Attacks.Single(a => a.AttackType == AttackType.Claw);
		Assert.Equal(2, claw.Count);
		Assert.Equal(1, mobile.Attacks.Single(a => a.AttackType == AttackType.Bite).Count);
	}

	[Fact]
	public void GroupAttacks_KeepsAttacksThatDifferInAnyField()
	{
		var mobile = CreateValid();
		mobile.Attacks = new List<Attack>
		{
			new()
			{
				AttackType = AttackType.Claw, AttackBonus = 4,
				MinimumDamage = 4, MaximumDamage = 8,
			},
			new()
			{
				AttackType = AttackType.Claw, AttackBonus = 5,
				MinimumDamage = 4, MaximumDamage = 8,
			},
		};

		mobile.GroupAttacks();

		Assert.Equal(2, mobile.Attacks.Count);
	}
}
