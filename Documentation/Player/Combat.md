# Combat

This guide explains how an attack is resolved: whether it hits, and how much damage it
does. Use `kill <target>` to start a fight; the fight then runs round by round until one
side is dead. Attacks are not one-on-one: if you attack a creature that is already fighting,
you join the side opposing it, so a brawl can grow into a group fight. Attacking another
player only works on servers that have player killing enabled — by default `kill` targets
mobiles. You cannot move while fighting, but `recall` will pull you away and drop you from
the fight. Use `consider <target>` to estimate your odds before committing to a fight.
Defeating a mobile awards its experience reward — and any gold it carries — to the creature
that deals the killing blow, and tells that killer what was gained. Once you have enough
experience for the next level, your level rises, your maximum hit points, mana and moves
increase by your class's per-level gains, and you gain skill points; the game tells you the
new level and the gains.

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

Use `fightskill <ability>` to have a fight-skill ability (such as `kick`) used
automatically each fight round while you are not on command lag and can pay its costs.
`fightskill off` clears it, and `score` shows the current choice.

Rogues learn Backstab. With a stab-capable weapon (such as a dagger), `backstab <target>`
makes up to your backstab count attempts — the first at 95% and each later one 20% less
likely. Each attempt makes a normal attack roll; on a hit it deals several weapon blows.

Circle Stab is a rogue fight skill for stab weapons: `circlestab <target>` makes a normal
attack roll and, on a hit, deals its power in weapon blows.

Monks learn Deathtouch. It works like a backstab but always makes a single attempt and
requires empty hands: `deathtouch <target>`.

Strike is the monk's counterpart to Circle Stab: `strike <target>` is a bare-handed fight
skill that makes a normal attack roll and, on a hit, lands a single precise strike for the
ability's power. It costs nothing to use, though Deathtouch training adds 1 power at
levels 1, 3 and 5.

## What an attack is

Every attack has four offensive values:

| Value | Meaning |
| --- | --- |
| Minimum damage | The least base damage the attack can deal. |
| Maximum damage | The most base damage the attack can deal. |
| Attack bonus | A flat modifier that helps (or hurts) the attack roll. |
| Penetration | How much of the defender's damage reduction the attack ignores. |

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
  attack roll = attack dice + attack bonus - 100
  ```

  The attack is a **hit** if the attack roll is **at least the defender's armor class**.
  Otherwise it is a **miss**.

The very low and very high rolls always decide the outcome on their own: a 10 or less
never hits and a 190 or more never misses, no matter the modifiers.

## Stage 2: damage

A miss deals no damage. A hit goes on to work out damage:

1. Pick a random base damage between the attack's minimum and maximum damage,
   inclusive.
2. Work out the defender's effective reduction:

   ```
   reduction = max(0, damage reduction - penetration)
   ```

   Penetration can cancel out a defender's damage reduction completely, but it never
   turns into extra damage.
3. Reduce the damage by that percentage, then round to the nearest whole number:

   ```
   final damage = round(base damage * (100 - reduction) / 100)
   ```

Because the reduction is a percentage, a defender with enough damage reduction and no
penetration to overcome can take no damage from a hit at all.

## Example

An attacker has attack bonus 20, minimum damage 5 and maximum damage 10. The defender
has armor class 15 and damage reduction 40.

| Attack dice | Result | Why |
| ---: | --- | --- |
| 7 | Miss | 10 or less is always a miss. |
| 50 | Miss | Attack roll = 50 + 20 − 100 = −30, below armor class 15. |
| 100 | Hit | Attack roll = 100 + 20 − 100 = 20, at least armor class 15. |
| 195 | Hit | 190 or more is always a hit. |

On the attack-dice 100 hit, suppose the attack has penetration 10 and rolls 7 base
damage:

```
reduction    = max(0, 40 - 10) = 30
final damage = round(7 * (100 - 30) / 100) = round(4.9) = 5
```

The damage is rounded to the nearest whole number. Exactly halfway values round to the
nearest even number (so 2.5 becomes 2 and 3.5 becomes 4).
