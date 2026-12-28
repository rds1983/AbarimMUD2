namespace AbarimMUD.Model;

/// <summary>
/// Mutable warning progress a protective mobile keeps while it watches a target before
/// attacking.
/// </summary>
public sealed class ProtectiveState
{
	public Player? Target { get; set; }

	public int Warnings { get; set; }

	public int SecondsSinceWarning { get; set; }

	public int EmptySeconds { get; set; }
}
