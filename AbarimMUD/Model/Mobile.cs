using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// A mobile (non-player creature or NPC) definition. Stored one-per-file under
/// <c>Data/Mobiles/</c>.
/// </summary>
public sealed class Mobile
{
	/// <summary>Symbolic id such as <c>grayWolf</c>; also used as the file name.</summary>
	public string Id { get; set; } = string.Empty;

	/// <summary>Short name used in actions, for example "a gray wolf bites you very hard."</summary>
	public string ShortName { get; set; } = string.Empty;

	/// <summary>
	/// Long name used in the room view, for example "a gray wolf growls at you.".
	/// When absent, the room view falls back to "{ShortName} is standing here.".
	/// </summary>
	public string? LongName { get; set; }

	/// <summary>Description shown when the mobile is examined.</summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>Words a player can use to refer to the mobile.</summary>
	public List<string> Keywords { get; set; } = new();

	/// <summary>The text shown in the room view for this mobile.</summary>
	public string GetRoomDescription() =>
		string.IsNullOrWhiteSpace(LongName)
			? $"{ShortName} is standing here."
			: LongName;

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Id))
			throw new GameDataException("Mobile id must not be empty.");

		if (!NameRules.IsValid(Id))
			throw new GameDataException(
				$"Mobile id '{Id}' must be {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		if (string.IsNullOrWhiteSpace(ShortName))
			throw new GameDataException($"Mobile '{Id}' must have a short name.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Mobile '{Id}' must have a description.");

		if (Keywords is null || Keywords.Count == 0)
			throw new GameDataException($"Mobile '{Id}' must have at least one keyword.");

		foreach (var keyword in Keywords)
		{
			if (string.IsNullOrWhiteSpace(keyword))
				throw new GameDataException($"Mobile '{Id}' has a blank keyword.");
		}
	}
}
