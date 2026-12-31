# Combat

This guide explains how an attack is resolved: whether it hits, and how much damage it
does. Use `kill <target>` to start a fight; the fight then runs round by round until one
side is dead. Attacks are not one-on-one: if you attack a creature that is already fighting,
you join the side opposing it, so a brawl can grow into a group fight. Attacking another
player only works on servers that have player killing enabled — by default `kill` targets
mobiles. You cannot move while fighting, but the `recall` ability will pull you away and drop
you from the fight for 35 mana, returning you to Freeport's Infirmary where the healer mends
wounded players for free. Use `consider <target>` to estimate your odds before committing to
a fight.
Defeating a mobile awards its experience reward — and any gold or loot it carries — to the
creature that deals the killing blow (including generic loot based on its level), and tells
that killer what was gained. Other players in the room also see the killer take the gold and
loot from the corpse. Once you have enough
experience for the next level, your level rises, the level's experience cost is spent, and
your maximum hit points, mana and moves increase by your class's per-level gains; you also
gain skill points, and the game tells you the new level and the gains. Any leftover
experience carries toward the next level.

## Abilities

Some abilities are offensive physical techniques granted by skills. `kick` is one: melee
training grants it and adds 2 power per level, and that power is how much damage the kick
does. Use it with `kick <target>` to start a fight, or just `kick` while already fighting
to strike your current opponent.

An offensive ability uses the same hit-or-miss roll as a normal attack (with the attack
bonus of your first attack). On a hit it deals a random amount between its power and
power + 4, cut by the target's damage reduction. These rules apply to every offensive
physical ability.

Using an ability briefly holds your next commands. Anything you type meanwhile is not
dropped — it is queued and runs in order once the lag ends.

Use `options fightskill <ability>` to have a fight-skill ability (such as `kick`) used
automatically each fight round while you are not on command lag and can pay its costs.
`options fightskill off` clears it, and `score` shows the current choice.

Rogues learn Backstab. With a stab-capable weapon (such as a dagger), `backstab <target>`
makes up to your backstab count attempts — the first at 95% and each later one 20% less
likely. Each attempt makes a normal attack roll; on a hit it deals several weapon blows.
If your wielded weapon cannot stab, use `options stabweapon <weapon>` to choose a
stab-capable weapon to switch to temporarily for the backstab and back again afterwards
(`options stabweapon off` clears it); `score` shows the current choice.

Circle Stab is a rogue fight skill for stab weapons: `circlestab <target>` makes a normal
attack roll and, on a hit, deals its power in weapon blows.

Monks learn Deathtouch. It works like a backstab but always makes a single attempt and
requires empty hands: `deathtouch <target>`.

Strike is the monk's counterpart to Circle Stab: `strike <target>` is a bare-handed fight
skill that makes a normal attack roll and, on a hit, lands a single precise strike for the
ability's power. It costs nothing to use, though Deathtouch training adds 1 power at
levels 1, 3 and 5.

Clerics learn Restoration and Wisdom. Restoration grants healing prayers and holy magic:
use `cast '<spell>' [target]` to cast a known spell. The spell name must always be enclosed
in single quotes, and may be shortened as long as it matches one known spell, such as
`cast 'cure l'`; if several spells match, the game asks which one you meant.
`cure light wounds`, `cure serious wounds`, `heal`, `greater heal`
and `restoration` close wounds; `holy bolt <target>` smites a foe with holy damage and can
be chosen with `options fightskill`; `accuracy`, `aegis` and `regeneration` grant temporary
blessings. Wisdom improves healing and mana recovery.

Use `autoheal '<spell>'` (for example `autoheal 'cure l'`) to automatically cast a known
healing spell on yourself while more than 10% below maximum hit points. It cannot start when
you are already within 10% of maximum, needs enough mana for the first cast, and stops once
you are within 10% of maximum, if mana runs out, if you take damage or are attacked, or as
soon as you perform any other action.

## What an attack is

Every attack has three offensive values:

| Value | Meaning |
| --- | --- |
| Minimum damage | The least base damage the attack can deal. |
| Maximum damage | The most base damage the attack can deal. |
| Attack bonus | A flat modifier that helps (or hurts) the attack roll. |

The defender brings two defensive values:

| Value | Meaning |
| --- | --- |
| Armor class | How hard the defender is to hit. |
| Damage reduction | The percentage of incoming damage the defender shrugs off. |

An attack is resolved in two stages: first you find out whether it hits, and only then
is the damage worked out.

## Stage 1: hit or miss

Roll a 200-sided die (1d200). This roll is the **attack dice**.

- If the attack dice is **10 or less**, it is a **miss**.
- If the attack dice is **190 or more**, it is a **hit**.
- Anything in between (11 to 189) is compared against the defender's armor class:

  ```
  attack roll = attack dice + attack bonus - 90
  ```

  The attack is a **hit** if the attack roll is **at least the defender's armor class**.
  Otherwise it is a **miss**.

The very low and very high rolls always decide the outcome on their own: a 10 or less
never hits and a 190 or more never misses, no matter the modifiers.

## Stage 2: damage

A miss deals no damage. A hit goes on to work out damage:

1. Pick a random base damage between the attack's minimum and maximum damage,
   inclusive.
2. Reduce the damage by the defender's damage reduction percentage, then round to the
   nearest whole number:

   ```
   final damage = round(base damage * (100 - damage reduction) / 100)
   ```

## Example

An attacker has attack bonus 20, minimum damage 5 and maximum damage 10. The defender
has armor class 15 and damage reduction 40.

| Attack dice | Result | Why |
| ---: | --- | --- |
| 7 | Miss | 10 or less is always a miss. |
| 50 | Miss | Attack roll = 50 + 20 − 90 = −20, below armor class 15. |
| 100 | Hit | Attack roll = 100 + 20 − 90 = 30, at least armor class 15. |
| 195 | Hit | 190 or more is always a hit. |

On the attack-dice 100 hit, suppose the attack rolls 7 base damage and the defender has
40% damage reduction:

```
final damage = round(7 * (100 - 40) / 100) = round(4.2) = 4
```

The damage is rounded to the nearest whole number. Exactly halfway values round to the
nearest even number (so 2.5 becomes 2 and 3.5 becomes 4).
