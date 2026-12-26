using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Services;

public static class PlayerService
{
	private static readonly object CreationSync = new();

	public static IReadOnlyList<Player> GetPlayers(Account account) => GameContext.Game.GetPlayers(account);

	public static Player CreatePlayer(Account account, string name, PlayerClass playerClass, Sex sex)
	{
		ArgumentNullException.ThrowIfNull(account);
		ArgumentNullException.ThrowIfNull(playerClass);

		if (!NameRules.IsValid(name))
			throw new GameActionException(
				$"Invalid player name. Use {NameRules.MinLength}-{NameRules.MaxLength} letters or digits.");

		// The class must be one this game actually knows about.
		if (!GameContext.Game.TryGetPlayerClass(playerClass.Id, out var resolved))
			throw new GameActionException($"Unknown player class '{playerClass.Id}'.");

		if (!Enum.IsDefined(sex))
			throw new GameActionException($"Unknown sex '{sex}'.");

		var trimmed = name.Trim();

		// Serialize the check-then-insert so concurrent creates cannot both claim
		// the same name or race for the Owner role.
		lock (CreationSync)
		{
			if (GameContext.Game.TryGetPlayer(trimmed, out _))
				throw new GameActionException($"A player named '{trimmed}' already exists.");

			var player = new Player
			{
				Name = trimmed,
				Account = account,
				Class = resolved,
				Sex = sex,
				SkillPoints = resolved.StartingSkillPoints,
				Gold = resolved.StartingGold,
				CreationDateTime = DateTime.UtcNow,
			};

			// A new player starts wearing their class's equipment.
			foreach (var item in resolved.StartingEquipment)
				player.Equipment.Equip(new ItemInstance(item));

			// ...and carrying their class's starting inventory.
			foreach (var entry in resolved.StartingInventory.Entries)
				player.Inventory.Add(entry.Item, entry.Quantity);

			// ...and trained in their class's starting skills (at level 1).
			foreach (var skill in resolved.StartingSkills)
				player.Skills.Add(new PlayerSkill(skill, 1));

			GameContext.Game.AddPlayer(player);
			player.Save();
			return player;
		}
	}
}
