namespace AbarimMUD.Model;

/// <summary>
/// A timed affect currently active on a creature, backed by an ability and its power.
/// </summary>
public sealed class TemporaryAffect
{
	public TemporaryAffect(AbilityPower abilityPower, DateTime? started = null)
	{
		ArgumentNullException.ThrowIfNull(abilityPower);

		if (abilityPower.Ability is null)
			throw new ArgumentNullException(nameof(abilityPower), "Ability power has no ability.");

		if (abilityPower.Ability.Affects is null)
			throw new ArgumentNullException(nameof(abilityPower), "Ability has no affects.");

		AbilityPower = abilityPower;
		Started = started ?? DateTime.UtcNow;
	}

	public AbilityPower AbilityPower { get; }

	public DateTime Started { get; }

	public bool WarnedAboutToExpire { get; set; }
}
