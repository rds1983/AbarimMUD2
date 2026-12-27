using AbarimMUD.Model;

namespace AbarimMUD.Data;

/// <summary>
/// Loads ability definitions from <c>Data/abilities/physical/</c> and
/// <c>Data/abilities/spells/</c>, one ability per JSON file named after its id ignoring
/// case (for example <c>potionOfHealing.json</c>). Physical abilities must live in
/// <c>physical</c> and spells in <c>spells</c>.
/// </summary>
public sealed class AbilityLoader
{
	private const string AbilitiesFolderName = "abilities";

	private static readonly (string Folder, AbilityType Type)[] Categories =
	{
		("physical", AbilityType.Physical),
		("spells", AbilityType.Spell),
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
