using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public sealed class SkillLoaderTests : IDisposable
{
	private readonly string _dataDirectory =
		Path.Combine(Path.GetTempPath(), "abarim-skill-tests-" + Guid.NewGuid().ToString("N"));

	public SkillLoaderTests()
	{
		Directory.CreateDirectory(Path.Combine(_dataDirectory, "Skills"));
	}

	public void Dispose()
	{
		if (Directory.Exists(_dataDirectory))
			Directory.Delete(_dataDirectory, recursive: true);
	}

	private void WriteSkill(string fileName, string json) =>
		File.WriteAllText(Path.Combine(_dataDirectory, "Skills", fileName), json);

	[Fact]
	public void Load_ReadsOneSkillPerFile()
	{
		WriteSkill("melee.json", """
			{
			  "id": "melee",
			  "name": "Melee",
			  "description": "Melee training.",
			  "class": "warrior",
			  "levels": [
			    { "modifiers": { "weaponAttackBonus": 15, "armorClass": 1, "weaponAttacksCount": 1 } },
			    { "modifiers": { "weaponAttackBonus": 15, "armorClass": 1 } }
			  ]
			}
			""");

		var skills = new SkillLoader(_dataDirectory).Load();

		var melee = Assert.Single(skills);
		Assert.Equal("melee", melee.Id);
		Assert.Equal(2, melee.Levels.Count);
		Assert.Equal(15, melee.Levels[0].Modifiers[ModifierType.WeaponAttackBonus]);
		Assert.Equal(1, melee.Levels[0].Modifiers[ModifierType.WeaponAttacksCount]);
	}

	[Fact]
	public void Load_ReturnsEmptyWhenFolderMissing()
	{
		var empty = Path.Combine(Path.GetTempPath(), "abarim-skill-empty-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(empty);
		try
		{
			Assert.Empty(new SkillLoader(empty).Load());
		}
		finally
		{
			Directory.Delete(empty, recursive: true);
		}
	}

	[Fact]
	public void Load_RejectsFileNameNotMatchingId()
	{
		WriteSkill("wrong.json", """
			{
			  "id": "melee",
			  "name": "Melee",
			  "description": "Melee training.",
			  "class": "warrior",
			  "levels": [ { "modifiers": { "armorClass": 1 } } ]
			}
			""");

		Assert.Throws<GameDataException>(() => new SkillLoader(_dataDirectory).Load());
	}
}
