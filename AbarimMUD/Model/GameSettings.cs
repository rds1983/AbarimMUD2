using System.Text.Json.Serialization;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class GameSettings
{
	public const int DefaultPort = 4000;

	/// <summary>Default percentage of each attribute regenerated per minute.</summary>
	public const int DefaultRegenPercentPerMinute = 5;

	/// <summary>Default minimum damage of an unarmed (bare-handed) attack.</summary>
	public const int DefaultUnarmedMinDamage = 1;

	/// <summary>Default maximum damage of an unarmed (bare-handed) attack.</summary>
	public const int DefaultUnarmedMaxDamage = 4;

	/// <summary>Default seconds between fight rounds.</summary>
	public const int DefaultFightRoundSeconds = 3;

	/// <summary>Default for whether players may attack each other.</summary>
	public const bool DefaultEnablePlayerKilling = false;

	/// <summary>Default multiplier applied to regeneration while a creature is not fighting.</summary>
	public const double DefaultPeaceRegenMultiplier = 2;

	/// <summary>Default percentage chance a mobile wanders on each AI activity run.</summary>
	public const int DefaultNpcWanderChance = 15;

	/// <summary>Room where new players appear. Loaded as a stub holding only the id.</summary>
	[JsonPropertyName("startingRoomId")]
	[JsonConverter(typeof(RoomRefConverter))]
	public Room StartingRoom { get; set; } = new();

	public int Port { get; set; } = DefaultPort;

	/// <summary>
	/// Percentage of a creature's natural hit points regenerated per minute, 0–100.
	/// Applied every second as a fraction.
	/// </summary>
	public int HitpointsRegenPercentPerMinute { get; set; } = DefaultRegenPercentPerMinute;

	/// <summary>
	/// Percentage of a creature's natural mana regenerated per minute, 0–100.
	/// Applied every second as a fraction.
	/// </summary>
	public int ManaRegenPercentPerMinute { get; set; } = DefaultRegenPercentPerMinute;

	/// <summary>
	/// Percentage of a creature's natural movement points regenerated per minute, 0–100.
	/// Applied every second as a fraction.
	/// </summary>
	public int MovesRegenPercentPerMinute { get; set; } = DefaultRegenPercentPerMinute;

	/// <summary>Minimum damage of an unarmed (bare-handed) attack.</summary>
	public int UnarmedMinDamage { get; set; } = DefaultUnarmedMinDamage;

	/// <summary>Maximum damage of an unarmed (bare-handed) attack.</summary>
	public int UnarmedMaxDamage { get; set; } = DefaultUnarmedMaxDamage;

	/// <summary>Seconds a fight waits after its last round before running the next one.</summary>
	public int FightRoundSeconds { get; set; } = DefaultFightRoundSeconds;

	/// <summary>
	/// When true, players may attack other players. When false (the default), the
	/// <c>kill</c> command only works on mobiles.
	/// </summary>
	public bool EnablePlayerKilling { get; set; } = DefaultEnablePlayerKilling;

	/// <summary>
	/// Multiplier applied to hit point, mana and move regeneration while a creature is not
	/// fighting, so it recovers faster out of combat. At least 0; <c>1</c> disables the
	/// bonus. Defaults to 2.
	/// </summary>
	public double PeaceRegenMultiplier { get; set; } = DefaultPeaceRegenMultiplier;

	/// <summary>
	/// Percentage chance (0–100) that a non-sentinel mobile wanders on each AI activity run.
	/// </summary>
	public int NpcWanderChance { get; set; } = DefaultNpcWanderChance;

	/// <summary>
	/// When set, a connecting client skips the login and main menus and enters the
	/// game directly as this player. Loaded as a stub holding only the name.
	/// </summary>
	[JsonPropertyName("defaultPlayer")]
	[JsonConverter(typeof(PlayerRefConverter))]
	public Player? DefaultPlayer { get; set; }

	public void Validate()
	{
		if (StartingRoom is null || StartingRoom.Id < 1)
			throw new GameDataException(
				$"Starting room id must be positive but was {StartingRoom?.Id ?? 0}.");

		if (Port is < 1 or > 65535)
			throw new GameDataException(
				$"Port must be between 1 and 65535 but was {Port}.");

		ValidateRegenPercent(HitpointsRegenPercentPerMinute, "hit points");
		ValidateRegenPercent(ManaRegenPercentPerMinute, "mana");
		ValidateRegenPercent(MovesRegenPercentPerMinute, "moves");

		if (UnarmedMinDamage < 1)
			throw new GameDataException(
				$"Unarmed minimum damage must be at least 1 but was {UnarmedMinDamage}.");

		if (UnarmedMaxDamage < UnarmedMinDamage)
			throw new GameDataException(
				$"Unarmed maximum damage must be at least the minimum ({UnarmedMinDamage}) but was {UnarmedMaxDamage}.");

		if (FightRoundSeconds < 1)
			throw new GameDataException(
				$"Fight round interval must be at least 1 second but was {FightRoundSeconds}.");

		if (!double.IsFinite(PeaceRegenMultiplier) || PeaceRegenMultiplier < 0)
			throw new GameDataException(
				$"Peace regen multiplier must be a non-negative number but was {PeaceRegenMultiplier}.");

		if (NpcWanderChance is < 0 or > 100)
			throw new GameDataException(
				$"NPC wander chance must be between 0 and 100 but was {NpcWanderChance}.");

		if (DefaultPlayer is not null && string.IsNullOrWhiteSpace(DefaultPlayer.Name))
			DefaultPlayer = null;
	}

	private static void ValidateRegenPercent(int percent, string attribute)
	{
		if (percent is < 0 or > 100)
			throw new GameDataException(
				$"{attribute} regen percent per minute must be between 0 and 100 but was {percent}.");
	}
}
