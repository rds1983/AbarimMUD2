# Game Data

All game data is stored as JSON under `Data/`. The engine never hardcodes game content;
it is read from these files at startup.

## Loading and object references

JSON only holds *symbolic* references between objects: an exit names a room id, a mobile
spawn names a mobile id, a player names its class id and owning account. These are read in
two phases:

1. **Load.** Each file is deserialized. A reference becomes a *stub* — the target object
   holding only its id/name (for example an exit reads as `new Room { Id = 2 }`, a player's
   `class` reads as `new PlayerClass { Id = "warrior" }`).
2. **Resolve.** The in-memory model only ever holds real object references. `World` turns
   exit stubs into the actual rooms, and `Game` turns player account/class stubs, mobile
   spawn stubs, the starting room and the default player into the loaded instances.

Resolution is strict: if a reference cannot be resolved, loading throws `GameDataException`
and the server refuses to start. No model type keeps a raw id after loading — e.g.
`Player.Account` is an `Account`, `Player.Class` is a `PlayerClass`, `Room.Exits` maps to
`Room` objects, and `Room.MobileSpawns` is a list of `MobileSpawnSlot`s each holding a
`Mobile`.

## Layout

| Path | Contents |
| --- | --- |
| `Data/areas/*.json` | One file per area, including its rooms |
| `Data/mobiles/*.json` | One file per mobile (NPC/creature) |
| `Data/playerClasses/*.json` | One file per player class |
| `Data/items/*.json` | One file per item, named after its id ignoring case (for example `novicePotionOfHealing.json`) |
| `Data/enchantments/*.json` | One file per enchantment, named after its id (for example `accuracy.json`) |
| `Data/shops/*.json` | One file per shop, named after its id (for example `smithy.json`) |
| `Data/skills/*.json` | One file per skill, named after its id (for example `melee.json`) |
| `Data/abilities/physical/*.json` | One file per physical ability, named after its id (for example `kick.json`) |
| `Data/abilities/spells/*.json` | One file per spell, named after its id (for example `fireball.json`) |
| `Data/levelCosts.json` | Experience required for each level, from 2 through 100 |
| `Data/skillCosts.json` | Gold required for training by total skill points spent, from 0 through 100 |
| `Data/moveCosts.json` | Movement points needed to enter a room of each type |
| `Data/genericLoot.json` | Generic loot entries shared by mobiles based on their level |
| `Data/settings.json` | Global game settings |
| `Data/accounts/<letter>/<account>/account.json` | One account |
| `Data/accounts/<letter>/<account>/<player>/player.json` | One player |
| `Data/accounts/<letter>/<account>/<player>/logs/` | Per-player session logs (`<yyyy-MM-dd>.txt`) |

Each `*.json` file in `Data/areas/` is loaded as a single area. File names are free-form;
use lower `kebab-case` (for example `starting-area.json`).

## Area

```json
{
  "name": "Starting Area",
  "description": "A quiet meadow where new adventurers begin their journey.",
  "idRange": { "from": 1, "to": 100 },
  "repopPeriodMinutes": 15,
  "rooms": [ /* ... */ ],
  "mobiles": [ /* area-specific variants, see below */ ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Area name. Required, non-empty. |
| `description` | string | Area description. Required, non-empty. |
| `idRange` | object | Inclusive range of ids owned by the area (`from`, `to`). Both room ids and area-mobile ids must fall inside it. |
| `repopPeriodMinutes` | integer | How often the area repops, in minutes. Must be positive. |
| `rooms` | array | Rooms belonging to the area. |
| `mobiles` | array | Area-specific mobile variants (see [Area mobile](#area-mobile)). Optional, defaults to empty. |

Every room id in an area must fall inside that area's `idRange`, and no two rooms
may share an id. Every area-mobile id must also fall inside `idRange`, and no two area
mobiles may share an id.

## Room

```json
{
  "id": 1,
  "name": "Meadow",
  "description": "A wide grassy meadow dotted with wildflowers. A worn path leads east.",
  "type": "grassland",
  "isSpecial": false,
  "exits": { "east": 2 },
  "mobileSpawns": [ "grayWolf" ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Unique room id, at least 1. |
| `name` | string | Room name. Required, non-empty. |
| `description` | string | Room description. Required, non-empty. |
| `type` | string | Room terrain type: `indoor`, `street`, `grassland`, `woodland`, `highland` or `water`. Optional (default `indoor`). Must match an entry in `Data/moveCosts.json`; moving into the room costs that entry's moves. |
| `isSpecial` | boolean | Optional (default `false`). Marks a room of interest such as a guild, shop or tavern. The map exporter highlights special rooms. |
| `exits` | object | Map of direction to destination room id. |
| `mobileSpawns` | array | Mobile spawns for this room. A **string** names a global mobile (e.g. `grayWolf`); a **number** names an area mobile by its id in the same area. Optional (default empty). Every reference must resolve. |

Each listed id spawns one live `MobileInstance` into the room at startup. Listing the
same id twice spawns two instances. Instances then live in the world during the session
and may move between rooms along exits, so a mobile's room can differ from where it was
declared to spawn.

## Mobile

Each file in `Data/mobiles/` defines one mobile (a creature or NPC). The file name must
match the mobile's id ignoring case; use the id's casing (for example `grayWolf.json`).

```json
{
  "id": "grayWolf",
  "shortName": "a gray wolf",
  "longName": "a gray wolf growls at you.",
  "description": "A lean gray wolf with matted fur and yellow eyes.",
  "keywords": [ "wolf", "gray", "graywolf" ],
  "aggroType": "protective",
  "level": 3,
  "experience": "500",
  "gold": "50",
  "hitpoints": 25,
  "armorClass": 9,
  "damageReduction": 0,
  "attacks": [
    { "attackType": "bite", "attackBonus": 2, "minimumDamage": 2, "maximumDamage": 5, "count": 1 },
    { "attackType": "claw", "attackBonus": 2, "minimumDamage": 1, "maximumDamage": 3, "count": 1 }
  ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–20 letters or digits (for example `grayWolf`). Unique across all mobiles. |
| `shortName` | string | Short name used in actions, e.g. "a gray wolf bites you very hard." Required. |
| `longName` | string? | Room-view sentence, e.g. "a gray wolf growls at you." Optional; when absent the room view uses "*shortName* is standing here." |
| `description` | string | Shown when the mobile is examined. Required. |
| `keywords` | string[] | Words a player can use to refer to the mobile. At least one required. |
| `level` | integer | Mobile level, at least 1. Defaults to 1. |
| `experience` | string? | Optional explicit experience reward for the creature that deals the killing blow. A 64-bit integer formatted with thousands separators (for example `"2,500"`); at least 0. When omitted or `null`, the award is auto-calculated from the mobile's stats. |
| `gold` | string | Gold awarded to the creature that deals the killing blow. A 64-bit integer formatted with thousands separators (for example `"50"`); at least 0. Defaults to 0. Omit it for mobiles that carry no gold. |
| `mana` | integer | Maximum mana, at least 0. Defaults to 0. |
| `abilities` | object? | Optional map of ability ids to their power (for example `{ "cureLightWounds": 0 }`). Ability ids are resolved at load; unknown ids fail loading. Optional, defaults to empty. |
| `hitpoints` | integer | Maximum hit points, at least 1. Defaults to 1. |
| `armorClass` | integer | How hard the mobile is to hit, at least 0. Defaults to 0. |
| `damageReduction` | integer | Percentage of incoming damage the mobile shrugs off, 0–100. Defaults to 0. |
| `flags` | string? | Comma-separated mobile flags: `sentinel` keeps the mobile from wandering, `enchanter` lets it apply enchantments for players, and `healer` lets it heal hurt players in its room. Optional, defaults to none. |
| `aggroType` | string? | How the mobile reacts to players entering its room: `none` (never auto-attacks, the default), `protective` (warns a random player three times before attacking), or `aggro` (attacks immediately). |
| `shop` | string? | Optional id of the shop this mobile keeps, resolved to the loaded `Shop`. When set, players in its room can use `list`, `buy`, and `sell` with it. |
| `loot` | array? | Items that may drop when a player kills this mobile. Each entry is `{ "item": id, "percentage": 0-100 }`; entries roll independently and dropped items go to the player killer's inventory. Item ids are resolved at load; percentages must be between 0 and 100. Optional, defaults to empty. |
| `attacks` | array | Attacks the mobile makes. At least one required. See [Attacks](#attacks). |

When `experience` is omitted or `null`, `Mobile.CalculateXpAward()` uses the same formula
as the original game: start with `max(1, hitpoints)`, multiply by
`1 + min(armorClass, 300) / 100`, then multiply by the sum for every attack of
`floor(max(1, averageDamage) * (1 + min(attackBonus, 300) / 100))`, counting each attack
`count` times. The result is at least 1.

### Attacks

Each attack has the following fields:

| Field | Type | Description |
| --- | --- | --- |
| `attackType` | string | How the attack strikes: `hit`, `bite`, `claw`, `slash`, `chop`, `stab`, `thrust`, `bash`, `punch`, `kick`, `sting`, `gore` or `trample`. |
| `attackBonus` | integer | Flat modifier applied to the attack roll; may be negative. |
| `minimumDamage` | integer | Lower bound of the attack's base damage. At least 0. |
| `maximumDamage` | integer | Upper bound of the attack's base damage. Must be at least `minimumDamage`. |
| `count` | integer | Optional (default `1`). How many times the mobile makes this exact attack each round. |

Attacks that share the same values in every field except `count` are **grouped**:
identical attacks are merged into one entry and their `count` values are summed. This
happens automatically when mobiles are loaded, so two identical `claw` attacks listed
separately become a single `claw` attack with `"count": 2`.

Attack attribute meanings and how an attack resolves are described in the
[combat guide](../Player/Combat.md).

## Area mobile

An area may define its own variants of global mobiles. Each has a numeric id within the
area's `idRange` and wraps a global mobile, inheriting every stat from it. How it *appears*
may be overridden — names, description, keywords, sex and attack type — along with its
behavior `flags` and an optional `class` naming the player class whose skills a guild master
can train.

```json
{
  "id": 5,
  "mobile": "grayWolf",
  "class": "warrior",
  "shortName": "the old gray wolf",
  "longName": "an old gray wolf bares its teeth.",
  "description": "An ancient wolf, grizzled and scarred.",
  "keywords": [ "old", "wolf" ],
  "attackType": "bite"
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer | Area-local id, within the area's `idRange` and unique within the area. |
| `mobile` | string | Id of the global mobile this variant is based on. Required. |
| `class` | string? | Optional. Id of the player class whose skills this guild master can train. Resolved to the real class at load; unknown ids fail loading. |
| `shortName` | string? | Overrides the base short name when set. |
| `longName` | string? | Overrides the base long name when set. |
| `description` | string? | Overrides the base description when set. |
| `keywords` | string[]? | Overrides the base keywords when set (must be non-empty). |
| `sex` | string? | `male` or `female`; overrides the base mobile's sex when set, which drives pronouns. |
| `flags` | string? | Comma-separated mobile flags; overrides the base mobile's flags entirely when set. Freeport's gate guards use an area mobile with `"flags": "sentinel"` based on `cityGuard` so they stay at their gates while other city guards wander. |
| `aggroType` | string? | `none`, `protective` or `aggro`; overrides the base mobile's aggro behavior when set. When omitted, the base mobile's aggro type is inherited. |
| `attackType` | string? | When set, replaces the attack type of every one of the base mobile's attacks. |
| `shop` | string? | Overrides the base mobile's shop id when set. Resolved to the loaded `Shop`; unknown ids fail loading. |
| `loot` | array? | Overrides the base mobile's loot list entirely when set (including an empty list). When omitted, the base mobile's loot is inherited. Item ids are resolved at load. |

Everything else — level, experience reward, gold, hit points, armour class, damage reduction, and
the attacks with their bonus, damage and count — comes from the base mobile.
Spawn an area mobile from a room's `mobileSpawns` by writing its number instead of a string id.

## Generic loot

`Data/genericLoot.json` holds loot entries that apply to every mobile whose level falls
within the entry's range. They are rolled independently after the mobile's own `loot`
list, alongside it, and dropped items go to the player killer's inventory.

```json
[
  {
    "item": "tinyEnchantmentStone",
    "percentage": 10,
    "maximumLevel": 19
  }
]
```

| Field | Type | Description |
| --- | --- | --- |
| `item` | string | Id of the item dropped. Resolved at load; unknown ids fail loading. |
| `percentage` | integer | Percentage chance (0-100) that the item is dropped. Defaults to 100. |
| `minimumLevel` | integer | Optional lowest mobile level the entry applies to, at least 1. Defaults to 1. |
| `maximumLevel` | integer | Optional highest mobile level the entry applies to, inclusive. Must be at least `minimumLevel`. Defaults to no upper limit. |

`Game.GenericLoot` returns the loaded entries.

## Player class

Each file in `Data/playerClasses/` defines one player class. The file name must match the
class id ignoring case; use the id's casing (for example `warrior.json`). The bundled
classes are `warrior`, `rogue`, `cleric`, `mage` and `monk`.

```json
{
  "id": "warrior",
  "name": "Warrior",
  "description": "A disciplined fighter trained in blade and shield.",
  "startingHitpoints": 200,
  "startingMana": 100,
  "startingMoves": 150,
  "startingSkillPoints": 1,
  "startingGold": "1,000",
  "hitpointsPerLevel": 12,
  "manaPerLevel": 0,
  "movesPerLevel": 8,
  "startingEquipment": [ "ironHelm", "ironCuirass", "ironAxe" ],
  "startingInventory": [
    { "item": "novicePotionOfHealing", "quantity": 5 },
    { "item": "novicePotionOfMana", "quantity": 5 },
    { "item": "novicePotionOfMoves", "quantity": 5 }
  ],
  "startingSkills": [ "melee", "strength", "constitution" ],
  "primeModifiers": { "armorClass": 10, "weaponDamage": 2 }
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–20 letters or digits (for example `warrior`). Unique across all classes. |
| `name` | string | Display name, for example "Warrior". Required. |
| `description` | string | Shown when the class is examined. Required. |
| `startingHitpoints` | integer | Hit points a new member starts with. At least 100. |
| `startingMana` | integer | Mana a new member starts with. At least 100. |
| `startingMoves` | integer | Movement points a new member starts with. At least 100. |
| `startingSkillPoints` | integer | Skill points a new member starts with. At least 0. Defaults to 0. |
| `startingGold` | string | Gold a new member starts with. A 64-bit integer formatted with thousands separators (for example `"1,000"`); at least 0. Defaults to 0. |
| `hitpointsPerLevel` | integer | Hit points gained per level. At least 0. |
| `manaPerLevel` | integer | Mana gained per level. At least 0. |
| `movesPerLevel` | integer | Movement points gained per level. At least 0. |
| `startingEquipment` | string[] | Item ids a new member of the class is created wearing. Resolved to real items at load; a new player is seeded with these. |
| `startingInventory` | object[] | Items a new member of the class is created carrying, as `{ "item": id, "quantity": n }` entries. Resolved to real items at load. |
| `startingSkills` | string[] | Skill ids a new member of the class starts trained in at level 1. Resolved to real skills at load. |
| `primeModifiers` | object | Flat `ModifierType` bonuses every member of the class always has, on top of equipment and skills. Optional, defaults to empty. |
| `primeAbilities` | object | Abilities every member of the class always knows, as a map from ability id to power. Their power adds to any power the ability gains from skills. Optional, defaults to empty. |

`Player.CreateStats` adds these prime modifiers (alongside worn and skill modifiers) to
every derived stat. `Player.KnownAbilities` combines prime abilities with the abilities
granted by trained skills. `Game.PlayerClasses` returns the loaded classes and
`Game.TryGetPlayerClass(id)` looks one up by id (case-insensitive).

## Skill

Each file in `Data/skills/` defines one skill. The file name must match the id ignoring case
and use the id's casing (for example `martialArts.json`). A skill has an `id`, `name`,
`description`, a `class` (the id of the player
class it belongs to) and an ordered array of `levels`; each `SkillLevel` holds `modifiers` —
a map from `ModifierType` to integer that the skill grants once that level is reached — and
`abilities`, a map from ability id to the power that level adds to it. Modifiers and ability
power from all reached levels stack. The loader resolves `class` and ability ids to the
canonical objects and refuses an unknown id.

```json
{
  "id": "melee",
  "name": "Melee",
  "description": "Training in hand-to-hand combat.",
  "class": "warrior",
  "levels": [
    {
      "modifiers": { "weaponAttackBonus": 15, "armorClass": 1, "weaponAttacksCount": 1 },
      "abilities": { "kick": 2 }
    },
    {
      "modifiers": { "weaponAttackBonus": 15, "armorClass": 1 },
      "abilities": { "kick": 2 }
    }
  ]
}
```

A player trains skills in `Player.Skills` (a list of `PlayerSkill`, each a skill and the
level reached). `CreatureStats.SumSkillModifiers` sums a modifier across all reached levels;
`Player.CreateStats` adds those to its equipment-derived stats. Adding, removing or changing
a skill's level invalidates the cached stats. A class's `startingSkills` seed a new player
at level 1. `Game.Skills`/`Game.TryGetSkill(id)` expose the loaded skills, and
`Player.KnownAbilities` gives the abilities the player has learned with their summed power.
What a power means is ability-specific (for example, kick damage).

The `train` command requires a guild master area mobile (one with a `class`) in the player's
room. With no argument the guild master tells the player, through the `tell` command, which
skills belong to its class and the player's current/maximum level in each. `train <skill>`
spends 1 skill point to learn one of those skills at level 1 or raise its level by one,
unless it is already at its maximum.

Skill levels also require a minimum character level: the first level is available at any
level, the last requires character level 40, and the intermediate levels are distributed
evenly between them (a five-level skill requires levels 1, 10, 20, 30 and 40). For a skill
belonging to the player's primary class the requirements are halved, rounded up (so that
same five-level skill requires levels 1, 5, 10, 15 and 20).

Training also costs gold. `Data/skillCosts.json` lists an array of
`{ "pointsSpent", "gold" }` pairs for total skill points spent 0 through 100, with gold
stored as a comma-formatted string (for example `"100"`). The cost is looked up using
`Player.SkillPointsSpent`; amounts above 100 use the 100-point entry. The guild master
tells the player the current cost when listing trainable skills, a successful training
deducts the gold and increases `SkillPointsSpent` by 1, and `skills` shows the next
training cost.

## Ability

Abilities live under `Data/abilities/`: physical abilities in `Data/abilities/physical/` and
spells in `Data/abilities/spells/`. Each file defines one ability and must be named after
its id ignoring case; new files should use the id's casing (for example
`potionOfHealing.json`).

```json
{
  "id": "kick",
  "name": "Kick",
  "description": "A quick kick.",
  "type": "physical",
  "flags": "offensive, fightSkill",
  "manaCost": 0,
  "mvCost": 0,
  "commandLagInMs": 3000,
  "missToUser": "[white]You lash out with a boot, but[/white] [yellow]{target.Name}[/yellow] [white]slips aside.[/white]",
  "missToRoom": "[white]{user.Name} lashes out with a boot, but[/white] [yellow]{target.Name}[/yellow] [white]slips aside.[/white]",
  "hitToUser": "[white]Your boot slams into[/white] [yellow]{target.Name}[/yellow] [white]for[/white] [boldgreen]{damage}[/boldgreen] [white]damage.[/white]",
  "hitToRoom": "[white]{user.Name}'s boot slams into[/white] [yellow]{target.Name}[/yellow] [white]for[/white] [red]{damage}[/red] [white]damage.[/white]",
  "killToUser": "[white]Your boot catches[/white] [yellow]{target.Name}[/yellow] [white]square in the chest, and {target.pronoun} drops dead.[/white]",
  "killToRoom": "[white]{user.Name}'s boot catches[/white] [yellow]{target.Name}[/yellow] [white]square in the chest, and {target.pronoun} drops dead.[/white]"
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–32 letters or digits (for example `kick`). Must match the file name ignoring case. |
| `name` | string | Display name, for example "Kick". Required. |
| `description` | string | Shown when the ability is examined. Required. |
| `type` | string | `physical` or `spell`. Must match the folder: abilities in `physical` have type `physical`, abilities in `spells` have type `spell`. |
| `class` | string? | Optional. Player class id. When set the ability is a **prime ability**: only that class may use it. Resolved to the real class at load. |
| `flags` | string | Comma-separated ability flags: `offensive` (the ability attacks a target), `fightSkill` (it can be chosen with `options fightskill`), `targetFullHp` (only usable on a target at full hit points), `notFighting` (only usable on a target that is not fighting), `dependOnPower` (the ability's numeric power changes its effect, so `abilities` displays it) and `stab` (requires a stab-capable weapon and makes a hit roll, then deals the ability's power in weapon blows). Optional, defaults to no flags. |
| `missToUser` / `missToRoom` | string | Message on a miss, shown to the user / to everyone else in the room. Required for offensive abilities. |
| `hitToUser` / `hitToRoom` | string | Message on a hit, shown to the user / to everyone else in the room (for `recall`, the user's recall message and the departure message). For non-offensive spells, `hitToUser` is shown to the spell's target and `hitToRoom` to the other players in the room, while everyone except the caster also sees who cast the spell. Required for offensive abilities and for the `recall` special. |
| `deactivatedToUser` | string? | Optional message shown when a temporary affect granted by this ability expires. |
| `arrivalToRoom` | string? | Optional message shown to everyone else in the destination room when a special ability moves the user there (for example `recall`). |
| `killToUser` / `killToRoom` | string | Message when the strike kills the target, shown to the user / to everyone else in the room. Required for offensive abilities. |
| `special` | string? | Optional hard-coded effect performed when the ability is used: currently `recall`, which returns the player to the starting room. Special abilities do not need to be learned and use the ability's costs and messages. |
| `manaCost` | integer | Mana spent to use the ability. At least 0. Defaults to 0. |
| `mvCost` | integer | Movement points spent to use the ability. At least 0. Defaults to 0. |
| `commandLagInMs` | integer | How long the user's next commands are held after using the ability, in milliseconds. Commands entered meanwhile are queued and run in order. At least 0. Defaults to 0. |
| `affects` | object? | Optional temporary effects. `values` maps a `ModifierType` to a number or `"power"` (use the ability's power), and `durationInSeconds` must be positive. Using the ability adds a temporary affect keyed by its id, replacing any existing one; stats include it until it expires, and `RegenActivity` removes it after its duration. |
| `instantEffects` | array? | Optional immediate effects applied when the ability is used. Each entry is `{ "type": "heal" \| "holyDamage", "power": "min-max" }`, where `power` is an inclusive range. Healing is increased by the caster's `healBonus` percentage and holy damage by `spellBonus`. Optional, defaults to empty. |

For example, the replenishment potion abilities apply a flat regeneration bonus for one
minute:

```json
{
  "id": "potionOfHealing",
  "name": "potion of healing",
  "description": "A restorative draught that gradually mends wounds.",
  "type": "spell",
  "manaCost": 0,
  "mvCost": 0,
  "affects": {
    "values": { "hitpointsRegenAbsolute2": "power" },
    "durationInSeconds": 60
  }
}
```

Items such as potions invoke an ability with `AbilityHelper.UseAbilityNoChecks`, which
applies the ability's affects to the user.

Special abilities perform a built-in effect from `special` and keep their messages in JSON.
The `recall` ability returns the player to the starting room, ending any fight, for its mana
and movement costs:

```json
{
  "id": "recall",
  "name": "Recall",
  "description": "Returns you to where your journey began.",
  "type": "spell",
  "manaCost": 35,
  "mvCost": 0,
  "hitToUser": "The world blurs, and unseen hands draw you back to where your journey began.",
  "hitToRoom": "{user.Name} vanishes in a swirl of mist.",
  "arrivalToRoom": "{user.Name} steps forth from a swirl of mist.",
  "special": "recall"
}
```

The `recall` command uses this ability, so changing its costs or messages in JSON changes
the command; special abilities do not need to be learned.

Combat messages are templates. These tokens are replaced (case-insensitively):
`{user.Name}` / `{target.Name}` (creature name), `{user.pronoun}` / `{target.pronoun}`
(him, her, it), `{user.possessive}` / `{target.possessive}` (his, her, its), and `{damage}`
(the damage dealt; 0 on a miss).

Messages also support a small rich-text markup, `[style]...[/style]`. Styles are `red`,
`green`, `yellow`, `blue`, `magenta`, `cyan`, `white`, `gray`, `bold`, `boldred`,
`boldgreen`, `boldyellow` and `boldcyan`. Tags may nest; clients without colour get them
stripped.

`Game.Abilities` returns the loaded abilities and `Game.TryGetAbility(id)` looks one up by
id (case-insensitive). Abilities are learned through skill levels (see [Skill](#skill)),
which also add power to them; power means whatever the ability defines it to mean.
Abilities that depend on power carry the `dependOnPower` flag, and the `abilities` command
only displays power for those abilities.

## Item

Each file in `Data/items/` defines one item. The file name must match the item id ignoring
case; new files should use the id's casing (for example `novicePotionOfHealing.json`).

```json
{
  "id": "shortSword",
  "shortName": "a short sword",
  "description": "A plain short sword with a well-worn leather grip.",
  "keywords": [ "sword", "shortsword", "blade" ],
  "type": "equipmentWeapon",
  "price": 800,
  "attackType": "slash",
  "damageRange": "3-7",
  "flags": "stab",
  "wornAffects": { "attackBonus": 2, "damage": 1 }
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–32 letters or digits. Also the file name. Unique across all items. |
| `shortName` | string | Name shown to players, for example "a short sword". Required. |
| `description` | string | Shown when the item is examined. Required. |
| `keywords` | string[] | Words a player can use to refer to the item. At least one required. |
| `type` | string | One of `equipmentLight`, `equipmentFinger`, `equipmentNeck`, `equipmentHead`, `equipmentCloak`, `equipmentBody`, `equipmentLegs`, `equipmentFeet`, `equipmentArms`, `equipmentHands`, `equipmentWaist`, `equipmentWeapon`, `equipmentShield`, `potion`, `scroll`, `alchemicalComponent`, `craftingMaterial`, `enchant1`, `enchant2`, `enchant3`, `enchant4`, `enchant5`. |
| `material` | string? | Optional material of equipment (for example `iron` or `leather`). Some enchantments only apply to items made of particular materials. Forbidden on non-equipment. |
| `enchantmentTier` | integer? | Optional enchantment tier from 1 to 5. Only equipment with a tier can be enchanted; the tier selects which stone item type (`enchant1` through `enchant5`) is consumed. Forbidden on non-equipment. |
| `price` | integer | Base value in gold. Shops sell at this price and buy at 50% of it. At least 0. Defaults to 100. |
| `attackType` | string? | How the weapon strikes. Required for `equipmentWeapon`, forbidden otherwise. One of `hit`, `bite`, `claw`, `slash`, `chop`, `stab`, `thrust`, `bash`, `punch`, `kick`, `sting`, `gore`, `trample`. |
| `damageRange` | string? | The weapon's damage as a `"min-max"` string (for example `"3-7"`, both integers, `0 <= min <= max`). Required for `equipmentWeapon`, forbidden otherwise. |
| `flags` | string? | Comma-separated item flags. Currently only `stab`, meaning the weapon can be used to stab; only allowed on weapons. Optional. |
| `wornAffects` | object | Flat bonuses the item grants while worn, as a map from modifier to integer (may be negative). Keys: `hitpoints`, `mana`, `moves`, `armorClass`, `damageReduction`, `attackBonus`, `damage`, `attacksCount`, `backstabCount` (always apply); `weaponAttackBonus`, `weaponDamage`, `weaponAttacksCount` (only while wielding a weapon); `martialArtsAttackBonus`, `martialArtsDamage`, `martialArtsAttacksCount` (only while unarmed); `martialArtsMinimumDamage`, `martialArtsMaximumDamage` (only while unarmed; the largest of these and the configured bare-handed damage is used rather than adding); `hitpointsRegenPercent`, `manaRegenPercent`, `movesRegenPercent`, `hitpointsRegenAbsolute`, `manaRegenAbsolute`, `movesRegenAbsolute`, `hitpointsRegenAbsolute2`, `manaRegenAbsolute2`, `movesRegenAbsolute2`, `spellBonus`, `healBonus`. Only allowed for equipment; each value must be non-zero. Omit or leave empty for none. |
| `ability` | string? | Optional ability the item invokes when used, in the form `"abilityId:power"` (for example `"potionOfHealing:60"`). The ability must exist and the power must be at least 0. `use` consumes potions and applies their ability affects. |
| `craftingComponents` | inventory? | Items consumed when a shopkeeper crafts this item, as `{ "item": id, "quantity": n }` entries. Item ids are resolved on load. Optional, defaults to empty. |
| `craftingPrice` | integer | Gold charged by the shopkeeper in addition to the components. At least 0. Defaults to 0. |

`ValueRange` is written as a compact `"min-max"` string (for example `"3-7"`). `Game.Items`
returns the loaded items and `Game.TryGetItem(id)` looks one up by id (case-insensitive).

### Item instances and equipment

An `Item` is a shared definition. An `ItemInstance` wraps one definition (`Definition`,
`Name`, `Type`, `MatchesKeyword`) and represents the individual object a creature carries
or wears. It may also hold an `Enchantment`; while enchanted its `Name` is the item's
`shortName` followed by `of <enchantment name>`, and that enchantment's affects are added to
the creature's stats while the item is worn.

`Equipment` holds one slot per equipment item type (`Light`, `Finger`, `Neck`, `Head`,
`Cloak`, `Body`, `Legs`, `Feet`, `Arms`, `Hands`, `Waist`, `Weapon`, `Shield`). Assign an
`ItemInstance` to a slot property, or `null` to clear it; `Get(slot)`/`Set(slot, item)`
do the same by `ItemType`. `Equip(item)` wears an item in the slot matching its type.
Wearing an item whose type does not match the slot throws a `GameActionException`, and
potions/scrolls have no slot. `WornItems` lists everything worn.

Every `Creature` (players and mobiles alike) has its own `Equipment`, and it is persisted
per creature: `EquipmentJsonConverter` writes it as a map of slot name to item id (for
example `{ "head": "ironHelm", "weapon": "ironAxe" }`). An enchanted worn item is written as
`{ "item": id, "enchantment": enchantmentId }`; the enchantment id is resolved on load. A new
player is seeded with their class's `startingEquipment` at creation, and those ids are
resolved to real items when the game loads.

### Inventory

`Inventory` is what a creature carries. It keeps one `InventoryEntry` (an `ItemInstance`
and a `Quantity`) per distinct item, so `Add(item, quantity)` (quantity may be negative)
changes an existing line's quantity instead of adding a duplicate; a line that reaches
zero is removed. Items are grouped by `ItemInstance.IsSameAs`, which compares both their
definitions and their enchantments (unenchanted and enchanted copies of the same item stay
on separate lines, while copies with the same enchantment stack). `GetQuantity` reports how
many of an item are held, and `Entries` lists every line.

It is persisted per creature as a list of `{ "item": id, "quantity": n }` entries, with an
optional `"enchantment": id` on enchanted items; item and enchantment ids are resolved on
load. A new player is seeded with their class's `startingInventory` at creation.

## Shops

Each file in `Data/shops/` defines one shop, named after its id (for example `smithy.json`).
A mobile or area mobile references a shop by id with its `shop` field; in that mobile's room
players can use `list`, `buy`, and `sell`.

```json
{
  "id": "smithy",
  "unlimitedItems": [ "ironSword", "ironShield" ],
  "limitedItems": [
    { "item": "ironDagger", "quantity": 2 }
  ],
  "itemTypes": [ "equipmentWeapon", "equipmentShield", "equipmentBody", "potion" ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–20 letters or digits. Also the file name. Unique across shops. |
| `unlimitedItems` | string[]? | Item ids the shop always has for sale. Optional, defaults to empty. |
| `limitedItems` | inventory | Initial stock of limited items as `{ "item": id, "quantity": n }` entries. Each shopkeeper instance copies this stock and changes it as players buy and sell. Optional, defaults to empty. |
| `itemTypes` | string[]? | `ItemType`s the shopkeeper will buy from players (for example `potion`, `equipmentWeapon`). Optional: when omitted or `null`, the shopkeeper buys any item type; an empty array buys none. |
| `crafting` | string[]? | Item ids the shopkeeper can craft through `make`. Each result item supplies the consumed components (`craftingComponents`) and gold fee (`craftingPrice`) from its own file. Item ids are resolved at load. Optional, defaults to empty. |

A shopkeeper's live limited stock is `MobileInstance.ShopInventory`; buying decrements it and
selling adds to it. Items listed in `unlimitedItems` never run out and are ignored when sold
back. `sell` pays 50% of the item's `price` (integer division). `buy` accepts a 1-based list
number or an item keyword; `sell` accepts an item keyword. If a keyword matches more than one
shop item or carried item, the command reports the ambiguity and changes nothing. `buy` and
`sell` save the player after a successful transaction.

`make list` lists the shopkeeper's crafting options with their numbered results, required
components and gold price. `make <number>` or `make <item keyword>` checks that the player has
every required component from the result item's `craftingComponents` and enough gold for its
`craftingPrice`, then consumes the components, charges the gold and adds the result to the
player's inventory. If the components or gold are missing, nothing is consumed; an ambiguous
keyword reports the matching options.

## Enchantments

Each file in `Data/enchantments/` defines one enchantment. The file name must match the id
ignoring case (for example `accuracy.json`). A mobile with the `enchanter` flag applies
enchantments to items players carry:

```json
{
  "id": "accuracy",
  "name": "accuracy",
  "keywords": [ "accuracy" ],
  "enchantmentStones": 4,
  "price": 1000,
  "affects": { "attackBonus": 10 },
  "slotTypes": [],
  "materials": [ "leather" ]
}
```

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | Symbolic id, 2–32 letters or digits. Also the file name. Unique across enchantments. |
| `name` | string | Name appended to enchanted items as "<item> of <name>". Required. |
| `keywords` | string[] | Words a player can use to choose the enchantment. At least one required. |
| `enchantmentStones` | integer | Number of stones consumed when applying; at least 0. Defaults to 4. |
| `price` | integer | Gold charged in addition to the stones; at least 0. Defaults to 1000. |
| `affects` | object | Map from `ModifierType` to integer added while an item bearing this enchantment is worn. At least one, values non-zero. |
| `slotTypes` | string[]? | Equipment `ItemType`s the enchantment may be applied to. Optional; empty means any equipment slot. |
| `materials` | string[]? | Item materials the enchantment may be applied to. Optional; empty means any material (including items with no `material`). |

`enchant list` shows every enchantment, numbered in id order. `enchant <item keyword>
<number|enchantment keyword>` checks that the item is carried, not already enchanted, is
equipment with an `enchantmentTier`, passes the enchantment's slot and material filters, and
that the player has enough of the matching stone item type plus the gold. Success consumes
the stones and gold, adds the enchantment to one copy of the item, changes its name, and
saves the player. Missing stones/gold, invalid slots/materials, unknown names and ambiguous
keywords change nothing.

## Live mobiles

The JSON under `Data/mobiles/` defines mobile *types*. Each area keeps a list of
`MobileSpawnSlot`s, one per id in every room's `mobileSpawns`. A slot holds the live
`MobileInstance` while that mobile is present; when the mobile is removed (for example
killed) the slot becomes empty and is refilled by a repop.

`MobileInstance` pairs an `IMobile` definition — a global `Mobile` or an `AreaMobile` — with
the room it currently occupies, so mobiles can leave their spawn room and wander. An instance
listens to the definition's `StatsChanged` event and discards its cached `CreatureStats` when
those stats change; the subscription is removed when the instance is taken out of the world
(for example when it dies).

- `Game.SpawnMobile(definition, room)` creates and tracks a live mobile in a room; the
  builder command `spawn mobile <mobileId>` uses it for global and area mobiles.
- `Game.GetRoomMobiles(room)` returns the instances currently in a room.
- `Game.MobileInstances` returns every instance in the world.
- `Game.TryMoveMobile(instance, direction)` moves an instance through an exit of its
  current room and returns `false` (leaving it in place) when there is no exit that way.
- `Game.RemoveMobile(instance)` takes a mobile out of the world and empties its slot.
- `Game.RespawnArea(area)` fills only that area's *empty* slots, so mobiles still alive
  are left alone. `Area.LastRespawn` records when it last ran.

Room display uses the instances, so mobiles are listed wherever they currently are, not
where they were declared to spawn.

## Live players

Whereas mobiles exist only in the world, players connect and disconnect. A `Player` *is*
a `Creature` (there is no separate instance type): it is offline (its `CurrentRoom` is
`null`) while logged out, and `Game` keeps the ones currently in the world:

- `Game.AddPlayerInstance(player, room)` puts a logged-in player into the world at a room.
- `Game.RemovePlayerInstance(player)` takes them out of the world (clearing `CurrentRoom`).
- `Game.GetRoomPlayers(room)` returns the players currently in a room.
- `Game.PlayerInstances` returns every player in the world.

A `GameSession` calls these from `EnterGameplay` (after choosing a room), from `MoveTo`
on every move, and from `EndGameplay` on logout, so the room view lists everyone present
except the viewer. While a player is in the game, `Player.Session` points at the
`GameSession` controlling them (it is `null` when offline), so the session can be reached
directly without a lookup.

`Player` computes its maximum hit points, mana and moves from class and level
(`MaxHitpoints`, `MaxMana`, `MaxMoves`) and tracks the current values
(`CurrentHitpoints`, `CurrentMana`, `CurrentMoves`). `Game.AddPlayerInstance` fills the
current values to their maximum via `RestoreAll`; abilities spend them, for example
`TrySpendMana`. `GameSession.Prompt` renders the current values as the status line
(`PromptRenderer`) and is called on entering the world and after external messages
(`GameSession.SendExternal`) so the prompt always ends a batch of output. While the player
is fighting a living opponent, `PromptRenderer` also appends that opponent's remaining hit
points as a percentage before the `->`, coloured on the same scale as the player's own
values. Commands do not
prompt themselves: `BaseCommand.Execute` runs the command's `InternalExecute`, then applies
the command lag the command asked for (`context.DelayNextCommands`) and draws the prompt for
the actor's session, so a command behaves the same whether it was typed, used automatically
by the fight skill, or forced. The prompt has no trailing newline; the next
`Send`/`SendLine` starts a fresh line first.

## Creatures

`Player` and `MobileInstance` both derive from `Creature` (in
`AbarimMUD/Model/Creature.cs`). The base owns the room a living thing occupies and its
movement:

- `Creature.CurrentRoom` — the room it is in, or `null` when it is not in the world.
- `Creature.MoveTo(room)` / `Creature.LeaveWorld()` — enter or leave the world.
- `Creature.TryMove(world, direction)` — move through an exit, returning `false` when
  there is no exit that way.
- `Creature.Name` and `Creature.GetRoomDescription()` — filled in per subtype.
- `Creature.Equipment` — what the creature wears; persisted per creature (see items).
- `Creature.CreatureStats` — the derived combat stats (`NaturalHitpoints`, `NaturalMana`,
  `NaturalMoves`, `MaxHitpoints`, `MaxMana`, `MaxMoves`, `ArmorClass`, `DamageReduction`,
  `Attacks`), computed lazily by an abstract `CreateStats()`. The `Natural*` values are the
  unmodified bases (a player's class and level, or a mobile's definition); the `Max*` values
  add worn and skill modifiers. Any change that affects them (`Equip`, `Remove`, a level up,
  ...) calls `InvalidateStats` so the next read recomputes. `Creature.MaxHitpoints`/`MaxMana`/
  `MaxMoves` read from it, and regeneration uses the natural values.
- `Creature.CurrentHitpoints` / `CurrentMana` / `CurrentMoves` — the current values, each
  with a fractional remainder `...Frac`. `RestoreAll` fills them to the maximum;
  `TrySpendMana` spends mana; `Regenerate(hp, mana, moves)` adds the per-second amounts,
  carrying whole points from the fractions into the attributes up to the maximum.

Because both are creatures, the same in-game commands run for either. `CommandContext`
targets a `Creature` actor (its `Actor` property) rather than a `Player`, and
`Game.GetRoomCreatures(room)` returns mobiles and players together for the room view.
`Game.AllCreatures` yields every player and mobile in the world.

When a creature moves, everyone else in the rooms it leaves and enters is told (for
example "guard leaves south." and "guard arrives from south."). `CommandContext.TellRoom`
delivers such messages to the other players present, skipping the mover.

## Activities

Background work runs through `BaseActivity` (in `AbarimMUD/Activities`, namespace
`AbarimMUD.Activities`). An activity exposes a `Period`, a nullable `LastRun`, an
`Enabled` flag (default `true`) and a `Run()` method. `ActivityScheduler` (created from
the `Game`) owns the activities; the server calls its `Tick()` every pulse, and it runs
each enabled activity that is due, synchronously on the pulse thread. `Enabled` is
checked every tick, so activities can be paused and resumed at runtime, and
`AddActivity` registers new ones at runtime.

`RespawnActivity` runs once a minute. For each area it checks `Area.LastRespawn` against
the area's `repopPeriodMinutes`; when the period has elapsed it calls
`Game.RespawnArea`, restoring only mobiles that have been removed, and logs the area
name and how many mobiles it spawned.

`RegenActivity` runs once a second. For every creature in the world (`Game.AllCreatures`)
it regenerates hit points, mana and moves at a per-minute rate made of a percentage of the
natural attribute plus a flat amount. The percentage is the configured base
(`HitpointsRegenPercentPerMinute`, `ManaRegenPercentPerMinute` and
`MovesRegenPercentPerMinute`, 5% by default) plus any `hitpointsRegenPercent`,
`manaRegenPercent` or `movesRegenPercent` modifiers from skills and gear; the flat part is
the `hitpointsRegenAbsolute`, `manaRegenAbsolute` or `movesRegenAbsolute` modifiers. The
separate `hitpointsRegenAbsolute2`, `manaRegenAbsolute2` or `movesRegenAbsolute2` modifiers
are added after the peace multiplier, so temporary boosts such as replenishment potions
recover the same amount whether fighting or at peace. `Player` and `MobileInstance` fold
all of these into `CreatureStats`, so callers just apply the rate; temporary affects are
also included and cached stats are invalidated when one is added or removed. `RegenActivity`
expires temporary affects after their ability's `durationInSeconds`, warning one minute
before a long effect ends and announcing when it wears off. `score` lists active affects
with their remaining time. So 100 natural hit points at 5%/min recovers 5/60 each second; the fraction is
kept in `CurrentHitpointsFrac` and carried into `CurrentHitpoints` once it reaches 1. Using
the natural maximum (not an equipment boost) keeps the percentage independent of gear. A
creature that is not fighting regenerates faster by `PeaceRegenMultiplier` (default 2; `1`
disables the bonus), which scales the whole rate — percentage and flat amount alike. Dead
creatures still regenerate, so a defeated player recovers over time; a dead mobile has
already been removed from the world, so it is not in this loop.

`FightActivity` runs once a second and advances every active fight. Each fight waits
`FightRoundSeconds` (default 3) after its last round, then runs a round in three phases: the
attacker side makes one opening attack per living member, then the defender side makes all of
its attacks, then the attacker side makes its remaining attacks (each retargeting as foes
fall). See Fighting below.

`PlayerUtilityActivity` runs once a second and makes one pass over the players in the world.
The `autoheal` command refuses to start while hit points are within 10% of maximum. For each
player with `Player.AutoHealSpell` set it casts that healing spell on the player while hit
points are more than 10% below maximum, stopping once within 10% of maximum or when mana runs
out; finishing or being interrupted tells the player that auto-heal stopped (and
why, when interrupted). Auto-heal is also cleared by any player command other than
`autoheal`, or when the player is attacked or takes damage. Otherwise, if the player is
fighting, it uses their
chosen fight skill (physical commands `kick`, `circlestab` and `strike`, or an offensive spell
cast as `cast '<spell>'`).

`MobileAIActivity` runs every second. On each run every mobile chooses one action: a healer
reacts first when it sees a hurt player, then its aggro behavior acts when it has a
reaction, and otherwise an idle mobile may wander.

For each live, non-fighting mobile with the `healer` flag, it finds the first living player
in its room below maximum hit points and casts its `cureLightWounds` ability on them, spending
the ability's mana. When it first sees a wounded player it waits ten seconds before casting,
and it waits ten seconds between casts after that. The healer at Freeport's Infirmary is such
a mobile.

For each live, non-fighting mobile with `aggroType: "aggro"`, it finds the first eligible
living player in the room (players with `ignoreAggro` are skipped). It announces the attack
to that player and the rest of the room, then runs the normal `kill` command for the mobile
against them, so the fight and its opening round follow the usual combat rules.

If the mobile has no aggro or protective action, it may wander when it does not have the
`sentinel` flag and is not fighting: it rolls `NpcWanderChance` (0–100, default 15), picks a
random direction, and if the current room has an exit in that direction leading to another
room in the same area, walks through it using the normal move command, so players in both
rooms see it leave and arrive. Mobiles never wander into another area or leave their current
room, and area-mobile flag overrides can make specific guild, shop or gate guards sentinels.

A `protective` mobile starts peaceful. When eligible players enter its room it picks one at
random, gives a first warning, and repeats a stronger warning every four seconds (second
warning at four seconds, third and final warning at eight seconds). If the target remains
after four more seconds it attacks with the same `kill` process. If an eligible player in the
room is already fighting, the protective mobile skips warnings and attacks that player
immediately. A target leaving the room makes the mobile pick another eligible player at
random and restart the warning sequence. If all eligible players have been gone for four
seconds, the warning state is cleared and the mobile is peaceful again.

## Fighting

A fight (`Fight`) is a battle between two groups. `kill <target>` starts one, and attacking a
creature that is already fighting joins the side opposing it, so bystanders can pile in and
the fight becomes a group melee. `Game.StartFight` registers the fight; `Game.Fights` holds
the active fights; `Creature.ActiveFight`/`Creature.IsFighting` mark the participants (and a
fighting creature cannot move). Leaving the room — for example by `recall` — drops the
creature from its fight (`Game.LeaveFight`), ending the fight only if that empties a side.
Attacking another player is refused for player attackers unless `GameSettings.EnablePlayerKilling`
is on; by default `kill` only targets mobiles for players, while aggro mobiles can still
attack players.

Each attack resolves per [the combat rules](../Player/Combat.md): a 1d200 hit roll (10 or
less misses, 190 or more hits, otherwise `dice + attack bonus - 90` vs armor class), then a
damage roll reduced by the defender's damage reduction. `FightActivity`
runs the rounds: in each round every living member of one side attacks the other (retargeting
a new foe when one falls), then the other side retaliates. Each round's lines are sent as one
batch, so a recipient sees a single status prompt after the whole round.

`Creature.HealthDescription` words how wounded a creature is ("in excellent condition",
"scratched", "wounded", "badly wounded", "near death", "dead") from its current fraction of
its maximum hit points; `look` shows it.

A fight is over once a side has no living member left in the world. A defeated mobile is
removed from the world (an area repop restores it) and buried, and its `experience` reward
is granted to the player who dealt the killing blow, who is told the amount gained; a
defeated player stays in the world but is out of the fight. `FightActivity` ends fights
whose sides have collapsed. In the room view a fighting creature is shown as "X is fighting
Y" (listing its living opponents) instead of its usual idle description.

`CombatEstimator` predicts a fight without running it: it plays many duels with the same
rules as `Fight` (seeded, so a given match-up is stable) and returns a `CombatEstimate` with
the fraction the attacker wins, the average share of its hit points it has left afterwards,
and whether each side can hurt the other. The `consider` command renders that as a
plain-language verdict — a win that costs most of your health reads as a hard fight.

## Exits and directions

The world is six-way. Valid exit directions are:

`east`, `west`, `north`, `south`, `up`, `down`

Direction keys are case-insensitive when loading, but are always written in lowercase.
Each direction may appear at most once per room. Exit targets are room ids and are
resolved after all areas are loaded, so an exit may point at a room in another area.

## Validation

Data is validated when loaded. Loading fails with a `GameDataException` when, for
example:

- an area or room is missing its name or description;
- a room id lies outside its area's `idRange`, or is duplicated within the area;
- the same room id appears in more than one area;
- `repopPeriodMinutes` is not positive;
- an exit names an unknown direction, repeats a direction, or points at a room that
  does not exist;
- a room has an unknown `type`, or a `type` has no entry in `Data/moveCosts.json`;
- a mobile is missing its short name, description or keywords, or has a level or
  hitpoints below 1, a negative `experience` or `gold` reward, a negative armor class, a
  `damageReduction` outside 0–100, no attacks, an unknown `attackType`, a non-positive
  `count`, a negative `minimumDamage`, or a `maximumDamage` below its
  `minimumDamage`.

## Level costs

`Data/levelCosts.json` lists the experience cost to advance to each level, as an array of
`{ "level", "experience" }` pairs covering levels 2 through 100, from 250 at level 2 to
100,000,000 at level 100. Each value is the cost of that level up: a level-1 character
needs 250 to reach level 2, a level-2 character needs 400 more for level 3, and so on.
When the player has enough current experience, that level's cost is subtracted; any
remainder carries over toward the next level. The `score` command shows the player's
current experience followed by the next level's requirement (for example `200/400`); at
the highest configured level only the current experience is shown. Experience is stored as
a comma-formatted string (for example `"2,000"`) because JSON numbers cannot contain
thousands separators. The same `LongJsonConverter` reads and writes every 64-bit value,
including mobile experience and gold rewards, player experience and gold, and skill costs.

When a player earns enough experience to meet the next level's cost, `Player.GainExperience`
subtracts the cost, raises their level — possibly more than once — and invalidates cached stats so maximum
attributes recompute from the class and new level (`hitpointsPerLevel`, `manaPerLevel` and
`movesPerLevel`); current attributes stay unchanged. Each level up also awards one skill
point, plus one extra skill point when the new level is a multiple of 10. Each level up
returns a `LevelUpGain` (including the skill points gained) and emits a killer-only `LevelUp`
fight event reporting the new level, attribute gains and skill points. Every experience gain
also calls `Player.Save()`, which writes through `GameContext.Store` when a store is
configured.

## Move costs

`Data/moveCosts.json` lists the movement points a player spends when moving into a room
of each type, as an array of `{ "type", "moves" }` pairs:

```json
[
  { "type": "indoor", "moves": 1 },
  { "type": "street", "moves": 1 },
  { "type": "grassland", "moves": 2 },
  { "type": "woodland", "moves": 3 },
  { "type": "highland", "moves": 4 },
  { "type": "water", "moves": 4 }
]
```

`type` must be unique and `moves` must be at least 1. Every room's `type` must have an
entry here. When a player moves, the cost is the `moves` value for the destination room's
type; the player must have enough current moves, and that amount is subtracted on success.
If they do not have enough, the move is refused and no moves are spent. Mobiles move
without spending movement points.

## Game settings

`Data/settings.json` holds global settings.

```json
{ "startingRoomId": 1, "port": 4000, "defaultPlayer": null }
```

If `Data/settings.local.json` exists, it is merged on top: each setting it defines
overrides the same setting from `settings.json`, and omitted settings keep the
`settings.json` value. That file is git-ignored for per-machine overrides.
`GameLoader.SettingsFileUsed` reports the file that supplied the final values.

| Field | Type | Description |
| --- | --- | --- |
| `startingRoomId` | integer | Room where new players appear. Must reference an existing room. |
| `port` | integer | TCP port the server listens on. Must be between 1 and 65535. Defaults to 4000. |
| `defaultPlayer` | string? | Optional. When set, every connecting client skips login and the main menu and enters the game directly as this player. A name that matches no player is ignored (clients use normal login). |
| `npcWanderChance` | integer | Percentage chance (0–100) that each eligible mobile wanders on a `MobileAIActivity` run. Defaults to 15. |

## Accounts

Each account lives in its own directory, bucketed by the first letter of its name:

```
Data/accounts/a/admin/account.json
```

An account is an authentication identity; one account can own several players.

```json
{
  "name": "admin",
  "passwordHash": "pbkdf2-sha256$100000$...$...",
  "creationDateTime": "2026-12-06T12:00:00Z",
  "lastLoginDateTime": "2026-12-06T12:34:56Z"
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Unique account name (case-insensitive). |
| `passwordHash` | string | PBKDF2 hash of the password, see below. |
| `creationDateTime` | string | UTC timestamp when the account was registered. |
| `lastLoginDateTime` | string? | UTC timestamp of the last successful login. Null until the first login. |

Passwords are never stored in plaintext. The hash format is
`pbkdf2-sha256$<iterations>$<base64 salt>$<base64 hash>`. Produce one with
`Account.SetPassword` (or `PasswordHasher.Hash`) and verify with
`Account.VerifyPassword`. Hand-editing a hash is error-prone; prefer a tool or a
short helper that calls `Account.SetPassword` and serializes the result.

## Players

Each player lives in a directory named after the player, nested under its owning
account:

```
Data/accounts/a/admin/hero/player.json
Data/accounts/a/admin/hero/logs/
```

```json
{
  "name": "Hero",
  "role": "owner",
  "sex": "male",
  "level": 1,
  "experience": "12,500",
  "skillPoints": 1,
  "skillPointsSpent": 0,
  "gold": "50",
  "class": "warrior",
  "creationDateTime": "2026-12-06T12:00:00Z",
  "lastLoginDateTime": "2026-12-06T12:34:56Z"
}
```

| Field | Type | Description |
| --- | --- | --- |
| `name` | string | Unique player name (case-insensitive). |
| `role` | string | One of `player`, `builder`, `admin`, `owner`. Defaults to `player`. |
| `sex` | string | `male` or `female`. Defaults to `male`. |
| `level` | integer | Player level, at least 1. Defaults to 1. |
| `experience` | string | Current experience points toward the next level. A 64-bit integer formatted with thousands separators (for example `"12,500"`); at least 0. Defaults to 0. Level-up costs are subtracted as levels are gained. |
| `skillPoints` | integer | Unspent skill points. At least 0. Defaults to 0. |
| `skillPointsSpent` | integer | Total skill points spent on training. At least 0. Defaults to 0. |
| `gold` | string | Gold carried. A 64-bit integer formatted with thousands separators (for example `"50"`); at least 0. Defaults to 0. |
| `creationDateTime` | string | UTC timestamp when the player was created. |
| `lastLoginDateTime` | string? | UTC timestamp when the player last entered the game. Null until first played. |
| `class` | string | Id of the player's class (see [Player class](#player-class)), for example `warrior`. Required; the server refuses to start if it is missing or unknown. |
| `description` | string? | Optional. Shown when another player examines this one with `look <name>`; when absent, `look` reports that there is nothing special about them. |
| `fightSkill` | string? | Optional. Id of the ability used automatically in fights; set in game with `options fightskill`. |
| `stabWeapon` | string? | Optional. Keyword of the stab-capable weapon `backstab` switches to when the wielded weapon cannot stab; set in game with `options stabweapon`. Empty when unset. |
| `ignoreAggro` | boolean? | Optional. When `true`, aggro mobiles do not attack this player; builders and higher are otherwise attacked like ordinary players. Set by builders and higher with `options ignoreAggro on|off`. Defaults to `false`. |

The directory path is the source of truth for ownership: a player belongs to the
account whose directory contains it, and `account.json` next to it defines that
account. The owning account name is therefore not stored in `player.json`. Player
log files are written to the `logs/` directory beside `player.json`.

Paths are managed by `AccountPaths`, which buckets accounts by the lowercased first
letter of the account name and lowercases account and player directory names.

Roles, in increasing order of privilege:

| Role | Purpose |
| --- | --- |
| `player` | Regular player. |
| `builder` | Can create and edit areas, rooms and other content. |
| `admin` | Administrative powers. |
| `owner` | Full control of the game. |

Role values are case-insensitive when loaded and written in lowercase. Enums are
serialized as strings throughout the data files.

