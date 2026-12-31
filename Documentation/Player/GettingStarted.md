# Player Guide

A short, practical guide to your first session of AbarimMUD: how to get in, make a
character, find your way around, and win your first fight. It tells you what to type and
why, rather than repeating everything the screen shows. For the full picture see the
[combat guide](Combat.md) and the other pages beside this one.

## 1. Connect

Point a MUD or telnet client at the server your administrator runs. The default TCP port is
`4000`; the exact host and port come from whoever runs the game. Anything you type is sent
on a line and answered on a line. If your client supports ANSI colors the game uses them;
otherwise you get the same text in plain black and white.

## 2. Make an account and a character

The first screen offers **Log in**, **Register** and **Quit**.

1. Choose **Register**. Pick an account name and a password, then type the password again to
   confirm it. You are logged in once it matches. (On later visits, choose **Log in** and
   enter the same details.)
2. You land on the main menu. Choose **Create a new player**.
3. Give the character a name, pick a sex (`m` or `f`), and choose a class — **warrior**,
   **rogue**, **cleric**, **mage** or **monk**. Answer `y` to confirm.

You start in the game's starting room — Freeport's Infirmary — wearing the equipment your
class gives you, carrying your class's starting gold, and at full health. The Infirmary's
healer mends any wounded player there for free after ten seconds and then every ten seconds
after that, so it is a safe place to recover between fights and where `recall` brings you
back. The very first player created
becomes the game's Owner; everyone after that is a regular Player.

To come back later, **Log in**, choose **Play an existing player**, and pick your character.
If that character is still connected elsewhere you'll be asked whether to take over its
session.

## 3. Get your bearings

Above you is the room: its name and description, anything or anyone present, and the exits.
Along the bottom is your **status prompt**, for example `200hp 100ma 150mv ->`: your current
hit points, mana and movement, followed by `->` when the game is ready for your next
command. While you are fighting, a percentage of your opponent's remaining hit points is
shown just before the `->`, for example `200hp 100ma 150mv 63% ->`. The numbers are
coloured by how full they are, from red (low) through yellow to green (nearly full).

Useful first commands:

| Command | What it tells you |
| --- | --- |
| `look` (`l`) | Redraw the room: description, creatures and exits |
| `scan` | Show mobiles in adjacent rooms |
| `score` | Your class, level, experience toward the next level, skill points, gold, hit points/mana/moves, regeneration, armour and attacks |
| `skills` | Your trained skills with their level / maximum level, the level needed for the next rank when it is above your current level, and the next training cost |
| `train` | Ask a guild master which skills they can teach you, or advance one |
| `abilities` | The abilities you know, with power shown only for abilities that use it |
| `equipment` (`eq`) | What you are wearing and wielding, slot by slot |
| `inventory` (`inv`) | What you are carrying |
| `use <item>` | Use a potion from your inventory, for example `use healing` |
| `cast '<spell>' [target]` | Cast a known spell, for example `cast 'cure light wounds'` or `cast 'cure l'` |
| `autoheal '<spell>'` | Automatically heal yourself with a known healing spell while wounded; cannot start when nearly full, requires enough mana for the first cast and is cancelled by any other action, taking damage or running out of mana |
| `options [setting] [value]` | Show or change a simple player setting, such as `fightskill` or `stabweapon` (builders also have `ignoreAggro`) |
| `list` | Show what the local shopkeeper sells |
| `buy <number\|keyword>` | Buy an item from the local shopkeeper |
| `sell <item>` | Sell a carried item to the local shopkeeper |
| `make list\|<number\|item>` | List a shopkeeper's crafting options or craft an item from components and gold |
| `enchant list\|<item> <number\|name>` | List an enchanter's options or enchant a carried item |
| `help` (`h`, `?`) | List every command |

You can abbreviate most commands (`sco`, `inv`, `eq`); if a shortening could mean more than
one command the game asks which you meant. A few, like `quit`, must be typed in full.

New characters start with five novice potions each of healing, mana and moves. Using one
consumes it and grants a one-minute regeneration boost for that attribute; if a keyword
matches more than one potion the game asks which one you mean.

Shopkeepers sell wares with `list` and `buy`, and buy items with `sell` for half their value.
`buy` takes a list number or an item keyword, and `sell` takes an item keyword; if a keyword
matches more than one item the game asks which one you mean. Most shopkeepers only buy the
kinds of items they deal in, while general merchants such as Freeport's second hand shop keeper
buy anything of value; limited stock changes as players buy and sell.

The blacksmith sells basic equipment: body armor, leggings, boots, shields and weapons. Other
equipment such as helmets, gloves, bracers and belts is made to order with gold and crafting
materials — leather skins for leather goods and iron ore for iron goods. Use `make list` at
the blacksmith to see the recipes, then `make <number>` or `make <item keyword>` to craft one.
For example, the alchemist turns harvested rabbit, wolf and deer hearts into novice potions,
while the blacksmith works leather skins and iron ore into equipment.

Enchanters such as Freeport's Magic Shop owner make equipment stronger. `enchant list` shows
their enchantments, then `enchant <item keyword> <number|enchantment>` applies one to a
carried item. You need the matching kind of enchantment stone and the listed gold, and the
item must be eligible for that enchantment; enchanted equipment gains an "of <name>" suffix
and its bonus applies while worn.

When you are in a guild hall with its guild master, typing `train` asks them which skills
they can teach you and how much gold training costs. `train <skill>` spends 1 skill point
and the required gold to learn or advance a skill that master teaches. Higher skill levels
require a higher character level — the first level is open to everyone and the last
requires level 40, with the levels in between spread evenly; skills of your own class have
their requirements halved. Training gets more expensive in gold the more skill points you
have already spent.

## 4. Move around

Walk with the compass: `north` (`n`), `south` (`s`), `east` (`e`), `west` (`w`), `up` (`u`),
`down` (`d`). Only the exits listed for the room work; anything else leaves you where you
are. Other players see you leave and arrive, and crossing into another area announces
the area's name.

Entering a room costs movement points based on its terrain: indoor rooms and city streets
are cheap, while grassland, woodland, highlands and water take more. If you do not have
enough moves left for the step, you cannot move until your moves regenerate; the attempt
costs nothing.

## 5. Find and fight something

Examine anything present with `look <keyword>` — for example `look wolf`. You only need the
start of a word, and `name <keyword>` lists every word that refers to that creature. `look`
on a creature also shows what it is wearing.

Before you commit to a fight, use `consider <target>` for a plain-language estimate of your
chances (from "you would win easily" down to "you would be slaughtered").

Start a fight with `kill <target>`. Combat is automatic from there: rounds run every few
seconds until one side is beaten. You cannot walk away while fighting — but `recall` will
pull you back to the starting room (the Infirmary, where the healer can mend you) and out of
the fight at a cost of 35 mana, and defeating a mobile clears it from the world until the
area repopulates. If you are defeated, the fight ends for you and you recover as you
regenerate. See the [combat guide](Combat.md) for how hits and damage are worked out.

Defeating mobiles earns experience and may yield loot such as alchemical components and
crafting materials. When you have enough experience for the next level — shown in `score` —
your level rises and that level's experience cost is spent, increasing your maximum hit points,
mana and moves by your class's per-level gains and awarding skill points (an extra point on
every 10th level). Any leftover experience carries toward the next level.

## 6. Talk to people

- `say <message>` — everyone in your room.
- `tell <player> <message>` — one player, anywhere in the game.
- `gossip <message>` — everyone online.

## Leaving

`quit` (`q`) returns to the main menu, where you can pick another character or log out and
disconnect.
