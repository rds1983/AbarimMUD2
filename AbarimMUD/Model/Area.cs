using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Area
{
	public string Name { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public IdRange IdRange { get; set; }

	public int RepopPeriodMinutes { get; set; }

	public List<Room> Rooms { get; set; } = new();

	/// <summary>
	/// Area-specific mobile variants, each with a numeric id within <see cref="IdRange"/>.
	/// They are based on (and inherit every stat from) a global mobile.
	/// </summary>
	public List<AreaMobile> Mobiles { get; set; } = new();

	/// <summary>When this area's mobiles were last respawned, if ever.</summary>
	public DateTime? LastRespawn { get; set; }

	/// <summary>How often the area resets its mobiles.</summary>
	public TimeSpan RepopPeriod => TimeSpan.FromMinutes(RepopPeriodMinutes);

	/// <summary>
	/// One spawn slot per declared mobile spawn in the area, in room and declaration
	/// order. Slots are created once and keep their live instance until it is removed.
	/// </summary>
	public IReadOnlyList<MobileSpawnSlot> SpawnSlots { get; private set; } =
		Array.Empty<MobileSpawnSlot>();

	/// <summary>
	/// Builds the area's spawn slots from each room's declared <see cref="Room.MobileSpawns"/>,
	/// tagging each slot with its room. Call after the rooms are in place; any previously
	/// spawned instances are discarded.
	/// </summary>
	public void BuildSpawnSlots()
	{
		var slots = new List<MobileSpawnSlot>();
		foreach (var room in Rooms)
		{
			foreach (var slot in room.MobileSpawns)
			{
				slot.Area = this;
				slot.Room = room;
				slot.Definition = null;
				slot.Instance = null;
				slots.Add(slot);
			}
		}

		SpawnSlots = slots;
	}

	public void Validate()
	{
		if (string.IsNullOrWhiteSpace(Name))
			throw new GameDataException("Area name must not be empty.");

		if (string.IsNullOrWhiteSpace(Description))
			throw new GameDataException($"Area '{Name}' must have a description.");

		if (IdRange.From < 1)
			throw new GameDataException(
				$"Area '{Name}' room id range must start at 1 or greater but was {IdRange.From}.");

		if (IdRange.To < IdRange.From)
			throw new GameDataException(
				$"Area '{Name}' room id range end {IdRange.To} is before its start {IdRange.From}.");

		if (RepopPeriodMinutes <= 0)
			throw new GameDataException(
				$"Area '{Name}' repop period must be positive but was {RepopPeriodMinutes} minutes.");

		if (Rooms is null)
			throw new GameDataException($"Area '{Name}' must define a rooms array.");

		var roomIds = new HashSet<int>();
		foreach (var room in Rooms)
		{
			room.Validate();

			if (!IdRange.Contains(room.Id))
				throw new GameDataException(
					$"Area '{Name}' room {room.Id} is outside the area's room id range " +
					$"{IdRange.From}-{IdRange.To}.");

			if (!roomIds.Add(room.Id))
				throw new GameDataException($"Area '{Name}' defines room id {room.Id} more than once.");
		}

		if (Mobiles is null)
			throw new GameDataException($"Area '{Name}' must define a mobiles array.");

		var mobileIds = new HashSet<int>();
		foreach (var mobile in Mobiles)
		{
			if (mobile is null)
				throw new GameDataException($"Area '{Name}' has a null mobile.");

			mobile.Validate();

			if (!IdRange.Contains(mobile.Id))
				throw new GameDataException(
					$"Area '{Name}' mobile {mobile.Id} is outside the area's id range " +
					$"{IdRange.From}-{IdRange.To}.");

			if (!mobileIds.Add(mobile.Id))
				throw new GameDataException($"Area '{Name}' defines mobile id {mobile.Id} more than once.");
		}
	}
}
