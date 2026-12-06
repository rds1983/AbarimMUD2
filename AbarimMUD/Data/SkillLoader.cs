using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads skill definitions from <c>Data/Skills/</c>, one skill per JSON file named after its
/// id (for example <c>melee.json</c>).
/// </summary>
public sealed class SkillLoader
{
	private const string SkillsFolderName = "Skills";

	public SkillLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Skill> Load()
	{
		var skillsDirectory = Path.Combine(DataDirectory, SkillsFolderName);
		if (!Directory.Exists(skillsDirectory))
			return Array.Empty<Skill>();

		var skills = new List<Skill>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var file in Directory.EnumerateFiles(skillsDirectory, "*.json"))
		{
			var skill = GameDataSerializer.DeserializeSkill(File.ReadAllText(file));
			skill.Validate();

			var fileName = Path.GetFileNameWithoutExtension(file);
			if (!string.Equals(fileName, skill.Id, StringComparison.OrdinalIgnoreCase))
				throw new GameDataException(
					$"Skill file '{fileName}.json' defines skill '{skill.Id}'; the file must be named after the id.");

			if (!ids.Add(skill.Id))
				throw new GameDataException($"Skill id '{skill.Id}' is defined more than once.");

			skills.Add(skill);
		}

		return skills;
	}
}
