namespace AbarimMUD.Model;

/// <summary>
/// One modifier an ability applies for its duration. A <c>null</c> value means the ability's
/// power is used as the amount.
/// </summary>
public sealed class Affect
{
	public Affect()
	{
	}

	public Affect(ModifierType type, int? value)
	{
		Type = type;
		Value = value;
	}

	public ModifierType Type { get; set; }

	public int? Value { get; set; }
}
