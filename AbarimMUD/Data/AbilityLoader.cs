using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads ability definitions from <c>Data/Abilities/Physical/</c> and
/// <c>Data/Abilities/Spells/</c>, one ability per JSON file named after its id (for example
/// <c>kick.json</c>). Physical abilities must live in <c>Physical</c> and spells in
/// <c>Spells</c>.
/// </summary>
public sealed class AbilityLoader
{
	private const string AbilitiesFolderName = "Abilities";

	private static readonly (string Folder, AbilityType Type)[] Categories =
	{
		("Physical", AbilityType.Physical),
		("Spells", AbilityType.Spell),
	};

	public AbilityLoader(string dataDirectory)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
		DataDirectory = dataDirectory;
	}

	public string DataDirectory { get; }

	public IReadOnlyList<Ability> Load()
	{
		var abilities = new List<Ability>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var (folder, expectedType) in Categories)
		{
			var directory = Path.Combine(DataDirectory, AbilitiesFolderName, folder);
			if (!Directory.Exists(directory))
				continue;

			foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
			{
				var ability = GameDataSerializer.DeserializeAbility(File.ReadAllText(file));
				ability.Validate();

				var fileName = Path.GetFileNameWithoutExtension(file);
				if (!string.Equals(fileName, ability.Id, StringComparison.OrdinalIgnoreCase))
					throw new GameDataException(
						$"Ability file '{folder}/{fileName}.json' defines ability '{ability.Id}'; the file must be named after the id.");

				if (ability.Type != expectedType)
					throw new GameDataException(
						$"Ability '{ability.Id}' is in the {folder} folder but has type '{ability.Type}'.");

				if (!ids.Add(ability.Id))
					throw new GameDataException($"Ability id '{ability.Id}' is defined more than once.");

				abilities.Add(ability);
			}
		}

		return abilities;
	}
}
