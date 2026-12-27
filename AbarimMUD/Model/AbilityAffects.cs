using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

/// <summary>
/// The modifiers an ability temporarily grants and how long they last.
/// </summary>
public sealed class AbilityAffects
{
	[JsonConverter(typeof(AffectsJsonConverter))]
	public Dictionary<ModifierType, Affect> Values { get; set; } = new();

	public int DurationInSeconds { get; set; }
}
