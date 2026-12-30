using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AbarimMUD.Combat;
using AbarimMUD.Data;

namespace AbarimMUD.Model;

public sealed class Game
{
	private readonly Dictionary<string, Account> _accounts = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Player> _players = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Mobile> _mobiles = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, PlayerClass> _playerClasses = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Item> _items = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Enchantment> _enchantments = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Skill> _skills = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Ability> _abilities = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<int, LevelCost> _levelCosts = new();
	private readonly Dictionary<int, SkillCost> _skillCosts = new();
	private readonly Dictionary<RoomType, MoveCost> _moveCosts = new();
	private readonly Dictionary<string, Shop> _shops = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<GenericLootEntry> _genericLoot = new();
	private readonly List<MobileInstance> _mobileInstances = new();
	private readonly List<Player> _playerInstances = new();

	public Game(
		World world,
		GameSettings settings,
		IEnumerable<Account> accounts,
		IEnumerable<Player> players,
		IEnumerable<Mobile>? mobiles = null,
		IEnumerable<PlayerClass>? playerClasses = null,
		IEnumerable<Item>? items = null,
		IEnumerable<Skill>? skills = null,
		IEnumerable<Ability>? abilities = null,
		IEnumerable<LevelCost>? levelCosts = null,
		IEnumerable<SkillCost>? skillCosts = null,
		IEnumerable<MoveCost>? moveCosts = null,
		IEnumerable<Shop>? shops = null,
		IEnumerable<Enchantment>? enchantments = null,
		IEnumerable<GenericLootEntry>? genericLoot = null)
	{
		ArgumentNullException.ThrowIfNull(world);
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(accounts);
		ArgumentNullException.ThrowIfNull(players);

		World = world;
		Settings = settings;

		settings.Validate();

		foreach (var account in accounts)
		{
			ArgumentNullException.ThrowIfNull(account);
			account.Validate();

			if (!_accounts.TryAdd(account.Name, account))
				throw new GameDataException(
					$"Account '{account.Name}' is defined more than once.");
		}

		foreach (var mobile in mobiles ?? Array.Empty<Mobile>())
		{
			ArgumentNullException.ThrowIfNull(mobile);
			mobile.Validate();

			if (!_mobiles.TryAdd(mobile.Id, mobile))
				throw new GameDataException(
					$"Mobile id '{mobile.Id}' is defined more than once.");
		}

		foreach (var playerClass in playerClasses ?? Array.Empty<PlayerClass>())
		{
			ArgumentNullException.ThrowIfNull(playerClass);
			playerClass.Validate();

			if (!_playerClasses.TryAdd(playerClass.Id, playerClass))
				throw new GameDataException(
					$"Player class id '{playerClass.Id}' is defined more than once.");
		}

		foreach (var player in players)
		{
			ArgumentNullException.ThrowIfNull(player);
			player.Validate();

			if (!_players.TryAdd(player.Name, player))
				throw new GameDataException(
					$"Player '{player.Name}' is defined more than once.");
		}

		foreach (var item in items ?? Array.Empty<Item>())
		{
			ArgumentNullException.ThrowIfNull(item);
			item.Validate();

			if (!_items.TryAdd(item.Id, item))
				throw new GameDataException(
					$"Item id '{item.Id}' is defined more than once.");
		}

		foreach (var enchantment in enchantments ?? Array.Empty<Enchantment>())
		{
			ArgumentNullException.ThrowIfNull(enchantment);
			enchantment.Validate();

			if (!_enchantments.TryAdd(enchantment.Id, enchantment))
				throw new GameDataException(
					$"Enchantment id '{enchantment.Id}' is defined more than once.");
		}

		foreach (var entry in genericLoot ?? Array.Empty<GenericLootEntry>())
		{
			ArgumentNullException.ThrowIfNull(entry);
			entry.Validate();
			_genericLoot.Add(entry);
		}

		foreach (var skill in skills ?? Array.Empty<Skill>())
		{
			ArgumentNullException.ThrowIfNull(skill);
			skill.Validate();

			if (!_skills.TryAdd(skill.Id, skill))
				throw new GameDataException(
					$"Skill id '{skill.Id}' is defined more than once.");
		}

		foreach (var ability in abilities ?? Array.Empty<Ability>())
		{
			ArgumentNullException.ThrowIfNull(ability);
			ability.Validate();

			if (!_abilities.TryAdd(ability.Id, ability))
				throw new GameDataException(
					$"Ability id '{ability.Id}' is defined more than once.");
		}

		foreach (var levelCost in levelCosts ?? Array.Empty<LevelCost>())
		{
			ArgumentNullException.ThrowIfNull(levelCost);
			levelCost.Validate();

			if (!_levelCosts.TryAdd(levelCost.Level, levelCost))
				throw new GameDataException(
					$"Level cost for level {levelCost.Level} is defined more than once.");
		}

		foreach (var skillCost in skillCosts ?? Array.Empty<SkillCost>())
		{
			ArgumentNullException.ThrowIfNull(skillCost);
			skillCost.Validate();

			if (!_skillCosts.TryAdd(skillCost.PointsSpent, skillCost))
				throw new GameDataException(
					$"Skill cost for {skillCost.PointsSpent} spent points is defined more than once.");
		}

		if (moveCosts is null)
			throw new GameDataException("Move costs are not configured.");

		foreach (var moveCost in moveCosts)
		{
			ArgumentNullException.ThrowIfNull(moveCost);
			moveCost.Validate();

			if (!_moveCosts.TryAdd(moveCost.Type, moveCost))
				throw new GameDataException(
					$"Move cost for room type '{moveCost.Type}' is defined more than once.");
		}

		foreach (var shop in shops ?? Array.Empty<Shop>())
		{
			ArgumentNullException.ThrowIfNull(shop);
			shop.Validate();

			if (!_shops.TryAdd(shop.Id, shop))
				throw new GameDataException($"Shop id '{shop.Id}' is defined more than once.");
		}

		// Phase 2: resolve every symbolic reference to its canonical object.
		ResolveReferences(world, settings);
	}

	/// <summary>
	/// Replaces stubs (objects holding only an id) with the canonical loaded instances.
	/// Throws when any reference cannot be resolved, so the server refuses to start on
	/// broken data.
	/// </summary>
	private void ResolveReferences(World world, GameSettings settings)
	{
		// Settings: starting room and default player.
		if (!world.TryGetRoom(settings.StartingRoom.Id, out var startingRoom))
			throw new GameDataException(
				$"Starting room {settings.StartingRoom.Id} does not exist.");
		settings.StartingRoom = startingRoom;

		// Default player: a missing one is not fatal — connections simply use normal login.
		if (settings.DefaultPlayer is not null)
		{
			settings.DefaultPlayer = _players.TryGetValue(
				settings.DefaultPlayer.Name, out var defaultPlayer)
				? defaultPlayer
				: null;
		}

		// Players: owning account and class.
		foreach (var player in _players.Values)
		{
			if (!_accounts.TryGetValue(player.Account.Name, out var account))
				throw new GameDataException(
					$"Player '{player.Name}' links to unknown account '{player.Account.Name}'.");
			player.Account = account;

			// An absent class (empty id) is only produced by in-memory players in tests;
			// real data must specify one (enforced by the loader).
			if (!string.IsNullOrWhiteSpace(player.Class.Id))
			{
				if (!_playerClasses.TryGetValue(player.Class.Id, out var playerClass))
					throw new GameDataException(
						$"Player '{player.Name}' references unknown class '{player.Class.Id}'.");
				player.Class = playerClass;
			}

			// Resolve the player's worn items to their real definitions and enchantments.
			foreach (var (slot, instance) in player.Equipment.Slots)
				ResolveItemInstance(instance, $"Player '{player.Name}'");

			// Resolve the player's carried items to their real definitions and enchantments.
			foreach (var entry in player.Inventory.Entries)
				ResolveItemInstance(entry.Item, $"Player '{player.Name}'");

			foreach (var playerSkill in player.Skills)
			{
				var id = playerSkill.Skill.Id;
				if (!_skills.TryGetValue(id, out var skill))
					throw new GameDataException(
						$"Player '{player.Name}' has unknown skill '{id}'.");
				playerSkill.Skill = skill;
			}

			if (player.FightSkill is not null)
			{
				var id = player.FightSkill.Id;
				if (!_abilities.TryGetValue(id, out var fightSkill))
					throw new GameDataException(
						$"Player '{player.Name}' has unknown fight skill '{id}'.");
				player.FightSkill = fightSkill;
			}
		}

		// Area mobiles: resolve their base mobile and build the effective definition.
		foreach (var area in world.Areas)
		{
			foreach (var areaMobile in area.Mobiles)
			{
				var baseId = areaMobile.Mobile.Id;
				if (!_mobiles.TryGetValue(baseId, out var baseMobile))
					throw new GameDataException(
						$"Area '{area.Name}' mobile {areaMobile.Id} references unknown mobile '{baseId}'.");
				areaMobile.Mobile = baseMobile;

				if (areaMobile.Class is { } classReference && !string.IsNullOrWhiteSpace(classReference.Id))
				{
					if (!_playerClasses.TryGetValue(classReference.Id, out var trainerClass))
						throw new GameDataException(
							$"Area '{area.Name}' mobile {areaMobile.Id} references unknown class '{classReference.Id}'.");
					areaMobile.Class = trainerClass;
				}
				else
				{
					areaMobile.Class = null;
				}
			}
		}

		// Room mobile spawns: resolve each slot's mobile (global or area), and verify the
		// room's terrain type has a movement cost.
		foreach (var room in world.Rooms.Values)
		{
			if (!_moveCosts.ContainsKey(room.Type))
				throw new GameDataException(
					$"Room {room.Id} has unknown type '{room.Type}'.");

			foreach (var slot in room.MobileSpawns)
				ResolveSpawnDefinition(slot);
		}

		// Items: resolve the ability an item invokes and any crafting components.
		foreach (var item in _items.Values)
		{
			ResolveShopInventory(item.CraftingComponents, $"Item '{item.Id}' crafting components");

			if (item.Ability is null)
				continue;

			var abilityId = item.Ability.Ability.Id;
			if (!_abilities.TryGetValue(abilityId, out var itemAbility))
				throw new GameDataException(
					$"Item '{item.Id}' references unknown ability '{abilityId}'.");

			item.Ability.Ability = itemAbility;
		}

		// Player classes: resolve each starting equipment stub to the real item.
		foreach (var playerClass in _playerClasses.Values)
		{
			for (var i = 0; i < playerClass.StartingEquipment.Count; i++)
			{
				var id = playerClass.StartingEquipment[i].Id;
				if (!_items.TryGetValue(id, out var item))
					throw new GameDataException(
						$"Player class '{playerClass.Id}' lists unknown starting item '{id}'.");
				playerClass.StartingEquipment[i] = item;
			}

			foreach (var entry in playerClass.StartingInventory.Entries)
			{
				var id = entry.Item.Definition.Id;
				if (!_items.TryGetValue(id, out var item))
					throw new GameDataException(
						$"Player class '{playerClass.Id}' lists unknown starting inventory item '{id}'.");
				entry.Item.Definition = item;
			}

			for (var i = 0; i < playerClass.StartingSkills.Count; i++)
			{
				var id = playerClass.StartingSkills[i].Id;
				if (!_skills.TryGetValue(id, out var skill))
					throw new GameDataException(
						$"Player class '{playerClass.Id}' lists unknown starting skill '{id}'.");
				playerClass.StartingSkills[i] = skill;
			}

			if (playerClass.PrimeAbilities.Count > 0)
			{
				var primeAbilities = new Dictionary<Ability, int>();
				foreach (var (abilityStub, power) in playerClass.PrimeAbilities)
				{
					var id = abilityStub.Id;
					if (!_abilities.TryGetValue(id, out var ability))
						throw new GameDataException(
							$"Player class '{playerClass.Id}' lists unknown prime ability '{id}'.");

					primeAbilities[ability] = power;
				}

				playerClass.PrimeAbilities = primeAbilities;
			}
		}

		// Abilities: resolve the player class each prime ability is restricted to.
		foreach (var ability in _abilities.Values)
		{
			if (ability.Class is not { } abilityClass || string.IsNullOrWhiteSpace(abilityClass.Id))
			{
				ability.Class = null;
				continue;
			}

			if (!_playerClasses.TryGetValue(abilityClass.Id, out var resolved))
				throw new GameDataException(
					$"Ability '{ability.Id}' references unknown class '{abilityClass.Id}'.");

			ability.Class = resolved;
		}

		// Skills: resolve the player class each belongs to and the abilities they grant.
		foreach (var skill in _skills.Values)
		{
			var classId = skill.Class.Id;
			if (string.IsNullOrWhiteSpace(classId))
				throw new GameDataException($"Skill '{skill.Id}' must belong to a player class.");

			if (!_playerClasses.TryGetValue(classId, out var skillClass))
				throw new GameDataException(
					$"Skill '{skill.Id}' references unknown class '{classId}'.");

			skill.Class = skillClass;

			foreach (var level in skill.Levels)
			{
				var resolved = new Dictionary<Ability, int>();
				foreach (var (grantedAbility, power) in level.Abilities)
				{
					var abilityId = grantedAbility.Id;
					if (!_abilities.TryGetValue(abilityId, out var ability))
						throw new GameDataException(
							$"Skill '{skill.Id}' references unknown ability '{abilityId}'.");

					resolved[ability] = resolved.GetValueOrDefault(ability) + power;
				}

				level.Abilities = resolved;
			}
		}

		ResolveShopReferences(world);
	}

	private void ResolveShopReferences(World world)
	{
		foreach (var shop in _shops.Values)
		{
			for (var i = 0; i < shop.UnlimitedItems.Count; i++)
				shop.UnlimitedItems[i] = ResolveItemReference(shop.UnlimitedItems[i], $"Shop '{shop.Id}'");

			ResolveShopInventory(shop.LimitedItems, $"Shop '{shop.Id}'");

			for (var i = 0; i < shop.Crafting.Count; i++)
			{
				shop.Crafting[i] = ResolveItemReference(
					shop.Crafting[i],
					$"Shop '{shop.Id}' crafting");
			}
		}

		foreach (var mobile in _mobiles.Values)
		{
			foreach (var loot in mobile.Loot)
				loot.Item = ResolveItemReference(loot.Item, $"Mobile '{mobile.Id}' loot");

			if (mobile.Abilities.Count > 0)
			{
				var abilities = new Dictionary<Ability, int>();
				foreach (var (abilityStub, power) in mobile.Abilities)
				{
					var abilityId = abilityStub.Id;
					if (!_abilities.TryGetValue(abilityId, out var ability))
						throw new GameDataException(
							$"Mobile '{mobile.Id}' references unknown ability '{abilityId}'.");

					abilities[ability] = power;
				}

				mobile.Abilities = abilities;
			}

			ResolveMobileShops(mobile, $"Mobile '{mobile.Id}'");
		}

		foreach (var loot in _genericLoot)
			loot.Item = ResolveItemReference(loot.Item, "Generic loot");

		foreach (var area in world.Areas)
		{
			foreach (var areaMobile in area.Mobiles)
			{
				if (areaMobile.ShopOverride is { } shopReference)
				{
					areaMobile.ShopOverride = ResolveShopRef(
						shopReference,
						$"Area '{area.Name}' mobile {areaMobile.Id}");
				}

				if (areaMobile.LootOverride is not null)
				{
					foreach (var loot in areaMobile.LootOverride)
					{
						loot.Item = ResolveItemReference(
							loot.Item,
							$"Area '{area.Name}' mobile {areaMobile.Id} loot");
					}
				}
			}
		}
	}

	private void ResolveMobileShops(Mobile mobile, string owner)
	{
		if (mobile.Shop is { } shopReference)
			mobile.Shop = ResolveShopRef(shopReference, owner);
	}

	private Item ResolveItemReference(Item? item, string owner)
	{
		if (item is null || string.IsNullOrWhiteSpace(item.Id))
			throw new GameDataException($"{owner} has a blank item reference.");

		if (!_items.TryGetValue(item.Id, out var resolved))
			throw new GameDataException($"{owner} references unknown item '{item.Id}'.");

		return resolved;
	}

	private void ResolveItemInstance(ItemInstance instance, string owner)
	{
		var id = instance.Definition.Id;
		if (!_items.TryGetValue(id, out var item))
			throw new GameDataException($"{owner} references unknown item '{id}'.");

		instance.Definition = item;

		if (instance.Enchantment is not { } enchantmentReference)
			return;

		if (string.IsNullOrWhiteSpace(enchantmentReference.Id))
			throw new GameDataException($"{owner} carries an item with a blank enchantment.");

		if (!_enchantments.TryGetValue(enchantmentReference.Id, out var enchantment))
			throw new GameDataException(
				$"{owner} carries an item with unknown enchantment '{enchantmentReference.Id}'.");

		instance.Enchantment = enchantment;
	}

	private void ResolveShopInventory(Inventory inventory, string owner)
	{
		foreach (var entry in inventory.Entries)
			entry.Item.Definition = ResolveItemReference(entry.Item.Definition, owner);
	}

	private Shop ResolveShopRef(Shop reference, string owner)
	{
		if (string.IsNullOrWhiteSpace(reference.Id))
			throw new GameDataException($"{owner} has a blank shop reference.");

		if (!_shops.TryGetValue(reference.Id, out var resolved))
			throw new GameDataException($"{owner} references unknown shop '{reference.Id}'.");

		return resolved;
	}

	public IReadOnlyDictionary<string, PlayerClass> PlayerClasses
	{
		get
		{
			return new ReadOnlyDictionary<string, PlayerClass>(
				new Dictionary<string, PlayerClass>(_playerClasses, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetPlayerClass(string id, [NotNullWhen(true)] out PlayerClass? playerClass)
	{
		playerClass = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _playerClasses.TryGetValue(id.Trim(), out playerClass);
	}

	public IReadOnlyDictionary<string, Item> Items
	{
		get
		{
			return new ReadOnlyDictionary<string, Item>(
				new Dictionary<string, Item>(_items, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetItem(string id, [NotNullWhen(true)] out Item? item)
	{
		item = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _items.TryGetValue(id.Trim(), out item);
	}

	public IReadOnlyDictionary<string, Enchantment> Enchantments
	{
		get
		{
			return new ReadOnlyDictionary<string, Enchantment>(
				new Dictionary<string, Enchantment>(_enchantments, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetEnchantment(string id, [NotNullWhen(true)] out Enchantment? enchantment)
	{
		enchantment = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _enchantments.TryGetValue(id.Trim(), out enchantment);
	}

	public IReadOnlyDictionary<string, Skill> Skills
	{
		get
		{
			return new ReadOnlyDictionary<string, Skill>(
				new Dictionary<string, Skill>(_skills, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetSkill(string id, [NotNullWhen(true)] out Skill? skill)
	{
		skill = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _skills.TryGetValue(id.Trim(), out skill);
	}

	public IReadOnlyDictionary<string, Ability> Abilities
	{
		get
		{
			return new ReadOnlyDictionary<string, Ability>(
				new Dictionary<string, Ability>(_abilities, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetAbility(string id, [NotNullWhen(true)] out Ability? ability)
	{
		ability = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _abilities.TryGetValue(id.Trim(), out ability);
	}

	public IReadOnlyDictionary<int, LevelCost> LevelCosts
	{
		get
		{
			return new ReadOnlyDictionary<int, LevelCost>(
				new Dictionary<int, LevelCost>(_levelCosts));
		}
	}

	public bool TryGetLevelCost(int level, [NotNullWhen(true)] out LevelCost? levelCost) =>
		_levelCosts.TryGetValue(level, out levelCost);

	public IReadOnlyDictionary<int, SkillCost> SkillCosts
	{
		get
		{
			return new ReadOnlyDictionary<int, SkillCost>(
				new Dictionary<int, SkillCost>(_skillCosts));
		}
	}

	/// <summary>
	/// The gold training cost for a player who has spent <paramref name="pointsSpent"/>
	/// total skill points. Amounts past the highest configured entry use that highest entry.
	/// </summary>
	public SkillCost GetSkillCost(int pointsSpent)
	{
		if (pointsSpent < 0)
			throw new ArgumentOutOfRangeException(nameof(pointsSpent), "Spent skill points must be non-negative.");

		SkillCost? best = null;
		foreach (var cost in _skillCosts.Values)
		{
			if (cost.PointsSpent <= pointsSpent
				&& (best is null || cost.PointsSpent > best.PointsSpent))
			{
				best = cost;
			}
		}

		return best
			?? throw new GameDataException(
				$"No skill cost is defined for {pointsSpent} spent skill points.");
	}

	public bool TryGetMoveCost(RoomType type, [NotNullWhen(true)] out MoveCost? moveCost) =>
		_moveCosts.TryGetValue(type, out moveCost);

	public IReadOnlyDictionary<string, Shop> Shops
	{
		get
		{
			return new ReadOnlyDictionary<string, Shop>(
				new Dictionary<string, Shop>(_shops, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetShop(string id, [NotNullWhen(true)] out Shop? shop)
	{
		shop = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _shops.TryGetValue(id.Trim(), out shop);
	}

	public IReadOnlyDictionary<RoomType, MoveCost> MoveCosts
	{
		get
		{
			return new ReadOnlyDictionary<RoomType, MoveCost>(
				new Dictionary<RoomType, MoveCost>(_moveCosts));
		}
	}

	/// <summary>Loot entries that apply to any mobile whose level is in their range.</summary>
	public IReadOnlyList<GenericLootEntry> GenericLoot => _genericLoot;

	/// <summary>The movement points needed to enter <paramref name="room"/>.</summary>
	public int GetMoveCost(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		if (!_moveCosts.TryGetValue(room.Type, out var moveCost))
			throw new GameDataException($"Room {room.Id} has unknown type '{room.Type}'.");

		return moveCost.Moves;
	}

	public IReadOnlyDictionary<string, Mobile> Mobiles
	{
		get
		{
			return new ReadOnlyDictionary<string, Mobile>(
				new Dictionary<string, Mobile>(_mobiles, StringComparer.OrdinalIgnoreCase));
		}
	}

	public bool TryGetMobile(string id, [NotNullWhen(true)] out Mobile? mobile)
	{
		mobile = null;
		if (string.IsNullOrWhiteSpace(id))
			return false;

		return _mobiles.TryGetValue(id.Trim(), out mobile);
	}

	/// <summary>
	/// Live mobiles currently in a room, in spawn order.
	/// </summary>
	public IReadOnlyList<MobileInstance> GetRoomMobiles(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		return _mobileInstances.Where(m => m.CurrentRoom == room).ToList();
	}

	/// <summary>
	/// Every living creature currently in a room — mobiles first, then players — in the
	/// order they should be shown.
	/// </summary>
	public IReadOnlyList<Creature> GetRoomCreatures(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		var creatures = new List<Creature>();
		creatures.AddRange(_mobileInstances.Where(m => m.CurrentRoom == room));
		creatures.AddRange(_playerInstances.Where(p => p.CurrentRoom == room));
		return creatures;
	}

	/// <summary>
	/// Every live mobile in the world.
	/// </summary>
	public IReadOnlyList<MobileInstance> MobileInstances
	{
		get
		{
			return _mobileInstances.ToList();
		}
	}

	/// <summary>
	/// Live players currently in a room, in join order.
	/// </summary>
	public IReadOnlyList<Player> GetRoomPlayers(Room room)
	{
		ArgumentNullException.ThrowIfNull(room);

		return _playerInstances.Where(p => p.CurrentRoom == room).ToList();
	}

	/// <summary>
	/// Every player currently in the world.
	/// </summary>
	public IReadOnlyList<Player> PlayerInstances
	{
		get
		{
			return _playerInstances.ToList();
		}
	}

	/// <summary>
	/// Every creature currently in the world — mobiles and players together. Used by
	/// activities such as regeneration that act on all living things alike.
	/// </summary>
	public IEnumerable<Creature> AllCreatures =>
		_mobileInstances.Cast<Creature>().Concat(_playerInstances);

	/// <summary>
	/// The live instance of <paramref name="player"/>, or <c>null</c> when they are not
	/// in the world.
	/// </summary>
	public Player? FindPlayerInstance(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		return _playerInstances.FirstOrDefault(p => ReferenceEquals(p, player));
	}

	/// <summary>
	/// Puts a live player into a room so others can see them. Moves the existing entry when
	/// the player is already in the world.
	/// </summary>
	public Player AddPlayerInstance(Player player, Room room)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(room);

		if (_playerInstances.Contains(player))
		{
			player.MoveTo(room);
			return player;
		}

		player.MoveTo(room);
		player.RestoreAll();
		_playerInstances.Add(player);
		return player;
	}

	/// <summary>
	/// Sends <paramref name="message"/> to every builder or higher who is in the game,
	/// excluding <paramref name="except"/> (for example the player it is about).
	/// </summary>
	public void NotifyStaff(string message, Player? except = null)
	{
		ArgumentNullException.ThrowIfNull(message);

		foreach (var staff in _playerInstances)
		{
			if (ReferenceEquals(staff, except))
				continue;

			if (staff.Role < Role.Builder)
				continue;

			staff.Session?.SendExternal(message);
		}
	}

	/// <summary>
	/// Removes a live player from the world (for example when they log out). Returns false
	/// when the player was not in the world.
	/// </summary>
	public bool RemovePlayerInstance(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		player.LeaveWorld();
		return _playerInstances.Remove(player);
	}

	/// <summary>
	/// Moves one instance of a mobile through an exit of its current room. Returns false
	/// when the mobile is not in the world or the room has no exit in that direction.
	/// </summary>
	public bool TryMoveMobile(MobileInstance mobile, Direction direction)
	{
		ArgumentNullException.ThrowIfNull(mobile);

		if (!_mobileInstances.Contains(mobile))
			return false;

		return mobile.TryMove(World, direction);
	}

	/// <summary>
	/// Fills every empty spawn slot in an area with a fresh instance, leaving slots whose
	/// mobile is still alive untouched. This is what a repop does: it only restores mobiles
	/// that were removed (for example killed). <paramref name="now"/> stamps
	/// <see cref="Area.LastRespawn"/> and defaults to the current UTC time.
	/// </summary>
	public IReadOnlyList<MobileInstance> RespawnArea(Area area, DateTime? now = null)
	{
		ArgumentNullException.ThrowIfNull(area);

		var spawned = new List<MobileInstance>();

		foreach (var slot in area.SpawnSlots)
		{
			if (!slot.IsEmpty)
				continue;

			var instance = new MobileInstance(ResolveSpawnDefinition(slot), slot.Room!);
			slot.Instance = instance;
			_mobileInstances.Add(instance);
			spawned.Add(instance);
		}

		area.LastRespawn = now ?? DateTime.UtcNow;

		return spawned;
	}

	/// <summary>Fills every empty spawn slot in every area.</summary>
	public void RespawnAreas(DateTime? now = null)
	{
		foreach (var area in World.Areas)
			RespawnArea(area, now);
	}

	/// <summary>Creates and tracks a live mobile in <paramref name="room"/>.</summary>
	public MobileInstance SpawnMobile(IMobile definition, Room room)
	{
		ArgumentNullException.ThrowIfNull(definition);
		ArgumentNullException.ThrowIfNull(room);

		var instance = new MobileInstance(definition, room);
		_mobileInstances.Add(instance);
		return instance;
	}

	/// <summary>
	/// Resolves the mobile a spawn slot refers to — a global mobile or an area mobile —
	/// caching the effective definition on the slot.
	/// </summary>
	private IMobile ResolveSpawnDefinition(MobileSpawnSlot slot)
	{
		if (slot.Definition is not null)
			return slot.Definition;

		if (!string.IsNullOrWhiteSpace(slot.MobileId))
		{
			if (!_mobiles.TryGetValue(slot.MobileId, out var mobile))
				throw new GameDataException(
					$"Room {slot.Room?.Id} spawns unknown mobile '{slot.MobileId}'.");
			return slot.Definition = mobile;
		}

		if (slot.AreaMobileId is { } areaMobileId)
		{
			var area = slot.Area
				?? throw new GameDataException(
					$"Room {slot.Room?.Id} spawns area mobile {areaMobileId} but has no area.");

			var areaMobile = area.Mobiles.FirstOrDefault(m => m.Id == areaMobileId)
				?? throw new GameDataException(
					$"Room {slot.Room?.Id} spawns unknown area mobile {areaMobileId} in area '{area.Name}'.");

			return slot.Definition = areaMobile;
		}

		throw new GameDataException($"Room {slot.Room?.Id} has a mobile spawn that names no mobile.");
	}

	/// <summary>
	/// Removes a live mobile from the world (for example when it is killed), emptying the
	/// slot it occupied so a later repop can restore it. Returns false when the instance is
	/// not in the world.
	/// </summary>
	public bool RemoveMobile(MobileInstance mobile)
	{
		ArgumentNullException.ThrowIfNull(mobile);

		if (!_mobileInstances.Remove(mobile))
			return false;

		mobile.DetachDefinition();

		foreach (var area in World.Areas)
		{
			foreach (var slot in area.SpawnSlots)
			{
				if (ReferenceEquals(slot.Instance, mobile))
					slot.Instance = null;
			}
		}

		return true;
	}

	private readonly List<Fight> _fights = new();

	/// <summary>Every fight currently in progress.</summary>
	public IReadOnlyList<Fight> Fights => _fights.ToList();

	/// <summary>
	/// Starts a fight, or joins one. Attacking a creature that is already fighting adds the
	/// attacker to the side opposing that creature, so the fight becomes a group battle.
	/// Registers the fight so <see cref="Activities.FightActivity"/> runs the rounds.
	/// </summary>
	public Fight StartFight(Creature attacker, Creature target)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(target);

		if (target.ActiveFight is { } targetFight)
		{
			targetFight.JoinOpposing(attacker, target);
			attacker.ActiveFight = targetFight;
			return targetFight;
		}

		if (attacker.ActiveFight is { } attackerFight)
		{
			attackerFight.JoinOpposing(target, attacker);
			target.ActiveFight = attackerFight;
			return attackerFight;
		}

		var fight = new Fight(attacker, target) { LastRound = DateTime.UtcNow };
		attacker.ActiveFight = fight;
		target.ActiveFight = fight;
		_fights.Add(fight);
		return fight;
	}

	/// <summary>
	/// Takes <paramref name="creature"/> out of its fight (for example when it leaves the
	/// room), ending the fight if that leaves a side empty.
	/// </summary>
	public void LeaveFight(Creature creature)
	{
		ArgumentNullException.ThrowIfNull(creature);

		if (creature.ActiveFight is not { } fight)
			return;

		fight.Remove(creature);
		creature.ActiveFight = null;

		if (fight.IsOver)
			EndFight(fight);
	}

	/// <summary>
	/// Ends <paramref name="fight"/> without running another round, clearing every member's
	/// active fight. Returns false when it was not in progress.
	/// </summary>
	public bool EndFight(Fight fight)
	{
		ArgumentNullException.ThrowIfNull(fight);

		if (!_fights.Remove(fight))
			return false;

		foreach (var creature in fight.Members.ToList())
		{
			if (ReferenceEquals(creature.ActiveFight, fight))
				creature.ActiveFight = null;
		}

		return true;
	}

	public World World { get; }

	public GameSettings Settings { get; }

	public IReadOnlyDictionary<string, Account> Accounts
	{
		get
		{
			return new ReadOnlyDictionary<string, Account>(
				new Dictionary<string, Account>(_accounts, StringComparer.OrdinalIgnoreCase));
		}
	}

	public IReadOnlyDictionary<string, Player> Players
	{
		get
		{
			return new ReadOnlyDictionary<string, Player>(
				new Dictionary<string, Player>(_players, StringComparer.OrdinalIgnoreCase));
		}
	}

	public Room GetStartingRoom() => Settings.StartingRoom;

	public bool TryGetAccount(string name, [NotNullWhen(true)] out Account? account)
	{
		account = null;
		if (string.IsNullOrWhiteSpace(name))
			return false;

		return _accounts.TryGetValue(name.Trim(), out account);
	}

	public bool TryGetPlayer(string name, [NotNullWhen(true)] out Player? player)
	{
		player = null;
		if (string.IsNullOrWhiteSpace(name))
			return false;

		return _players.TryGetValue(name.Trim(), out player);
	}

	public IReadOnlyList<Player> GetPlayers(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);

		return _players.Values
			.Where(p => string.Equals(p.Account.Name, account.Name, StringComparison.OrdinalIgnoreCase))
			.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public Account GetAccount(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);

		return player.Account;
	}

	internal void AddAccount(Account account)
	{
		ArgumentNullException.ThrowIfNull(account);
		account.Validate();

		if (!_accounts.TryAdd(account.Name, account))
			throw new GameActionException($"Account '{account.Name}' already exists.");
	}

	internal void AddPlayer(Player player)
	{
		ArgumentNullException.ThrowIfNull(player);
		player.Validate();

		if (!_accounts.ContainsKey(player.Account.Name))
			throw new GameDataException(
				$"Player '{player.Name}' links to unknown account '{player.Account.Name}'.");

		if (_players.ContainsKey(player.Name))
			throw new GameActionException($"A player named '{player.Name}' already exists.");

		// The first player ever created owns the game.
		player.Role = _players.Count == 0 ? Role.Owner : Role.Player;

		_players.Add(player.Name, player);
	}
}
