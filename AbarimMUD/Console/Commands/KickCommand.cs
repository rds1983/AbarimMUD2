namespace AbarimMUD.Console.Commands;

/// <summary>Uses the <c>kick</c> ability: <c>kick [target]</c>.</summary>
public sealed class KickCommand : OffensiveAbilityCommand
{
	public override IReadOnlyCollection<string> Names { get; } = new[] { "kick" };

	protected override string AbilityId => "kick";
}
