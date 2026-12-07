# Player Guide

This guide describes how to log in and move around AbarimMUD.

## Connecting

When you start the game you are shown the welcome menu:

```
== AbarimMUD ==
1) Log in
2) Register
q) Quit
```

- **Register** — create a new account. You choose an account name (2–20 letters or
  digits) and a password (at least 4 characters), then re-enter the password to confirm
  it. If the two entries do not match, registration is cancelled. After registering you
  are logged in automatically.
- **Log in** — enter your account name and password. Enter a blank account name to
  cancel and return to the menu.
- **Quit** — leave the game.

## Main menu

After logging in you see the main menu:

```
== Main menu (yourname) ==
1) Play an existing player
2) Create a new player
q) Log out
```

- **Create a new player** — pick a player name (2–20 letters or digits), choose a sex
  (`m`/`f`) and a class (warrior, rogue, cleric, mage or monk), then confirm the
  summary of your choices (`y`/`n`). Answering `n` cancels creation. Player names are
  unique across the whole game. The first player ever created becomes the game's
  Owner.
- **Play an existing player** — choose one of your players, then enter the world. The
  list marks any player who is already in the game with a yellow `(in game)`.
- **Log out** — go back to the welcome menu.

If the player you choose is already in the game (for example in another window), you are
asked whether to reconnect:

```
Aragorn is already in the game.
Reconnect and disconnect the existing session? (y/n):
```

Answer **y** to take over — the other connection is disconnected and you continue where
the player left off. Answer **n** to leave the other session alone and return to the main
menu.

The first player ever created in the game becomes the **Owner**. Every later player
starts as a regular **Player**.

## Moving around

When you start playing, you are placed in the starting room:

```
Meadow
A wide grassy meadow dotted with wildflowers. A worn path leads east.
a gray wolf growls at you.
Exits: east.

200hp 100ma 150mv ->
```

The room name, description and exits are shown. Any creatures or people present are
listed between the description and the exits. Other players in the room are shown as
"*Name* is here." in bold yellow; creatures appear in yellow. You are not listed among
the room's occupants, since you already know you are there. Output is colorized when
your client supports ANSI colors.

The last line is your **status prompt** — your current hit points, mana and movement
points (here `200hp 100ma 150mv ->`). Each starts full and is spent by abilities such as
`recall`. The number of each is colored by how full it is: red below 25%, bold red below
50%, yellow below 75%, and green when it is nearly or completely full. The prompt is drawn
after every command and after any message that arrives from outside, such as another
player speaking or a staff notice.

Move by typing a direction. Accepted commands (short forms in brackets). You can type just the
start of most commands (for example `sco` for `score` or `inv` for `inventory`); if a prefix
matches more than one command, you are asked which one you meant. Some commands (such as
`quit`) must be typed in full or by their short form:

| Command | Effect |
| --- | --- |
| `north` (`n`) | Move north |
| `south` (`s`) | Move south |
| `east` (`e`) | Move east |
| `west` (`w`) | Move west |
| `up` (`u`) | Move up |
| `down` (`d`) | Move down |
| `look` (`l`) | Show your current room again |
| `score` | Show your character summary: class, level, attributes and regeneration |
| `equipment` (`eq`) | Show what you are wearing and wielding |
| `inventory` (`inv`) | Show what you are carrying |
| `wear <item>` | Wear an item you are carrying |
| `remove <item>` | Take off an item you are wearing |
| `recall` | Return to where your journey began (costs 35 mana) |
| `kill <target>` | Attack a creature present; you cannot move while fighting |
| `consider <target>` | Estimate how likely you are to win a fight against a creature present |
| `look <keyword>` (`l <keyword>`) | Examine a creature or person present by name or the start of a keyword |
| `name <keyword>` | List the keywords you can use for a creature or person present |
| `say <message>` | Speak to everyone in your room |
| `tell <player> <message>` | Send a private message to a player anywhere in the game |
| `gossip <message>` | Speak to everyone in the game |
| `help` (`h`, `?`) | List the available commands |
| `quit` (`q`) | Return to the main menu |

If a room has no exit in that direction you are told so, and you stay put. When you move,
everyone else in the room you leave sees "*name* leaves *direction*.", and everyone in the
room you enter sees "*name* arrives from *direction*." — and you see the same for others
who come and go. Type
`look` with no argument to redraw the room, or `look <keyword>` to examine a creature
or person present (for example `look wolf`). You only need the start of a keyword, so
`look gua` and even `look g` will find a guard. Use `name <keyword>` (for example
`name guard`) to see all the words that refer to that creature.

To talk, use `say` (your room), `tell <player> <message>` (one player, anywhere), or
`gossip` (everyone online) — for example `say hello, room dwellers`, `tell rds how are
you?`, or `gossip hello, MUD`. Type
`help` at any time in the game for a reminder of these commands.

Use `kill <target>` to attack a creature present; you cannot move while fighting. See the
[combat guide](Combat.md) for how attacks resolve.
