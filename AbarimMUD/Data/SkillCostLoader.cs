using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>Loads skill training gold costs from <c>Data/skillCosts.json</c>.</summary>
public sealed class SkillCostLoader
{
	private const string SkillCostsFileName = "skillCosts.json";

	public SkillCostLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<SkillCost> Load()
	{
		var path = Path.Combine(DataDirectory, SkillCostsFileName);
		if (!File.Exists(path))
			throw new GameDataException($"Data file '{path}' does not exist.");

		var skillCosts = GameDataSerializer.DeserializeSkillCosts(File.ReadAllText(path));
		var spentValues = new HashSet<int>();

		foreach (var skillCost in skillCosts)
		{
			if (skillCost is null)
				throw new GameDataException("Skill costs contain a null entry.");

			skillCost.Validate();

			if (!spentValues.Add(skillCost.PointsSpent))
				throw new GameDataException(
					$"Skill cost for {skillCost.PointsSpent} spent points is defined more than once.");
		}

		return skillCosts;
	}
}
