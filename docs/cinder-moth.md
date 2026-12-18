# Cinder Moth (Lab switch `moth`, off)

18 December. The owner's ideas for minions, what was taken from each, and what was built.

## The owner's ideas, reviewed

- **Minions between bosses.** A short fight of its own in a run of bosses. It makes a run longer without asking a new
  question, and it needs the run to be worth playing first. Parked until runs get progression.
- **Summoned, and it plays instead of the boss while it lives.** Taken: the Swarm summons the moth when Wildfire starts to
  charge, and while it lives it is the problem on the board. Killing it is how Wildfire is stopped.
- **Minion takes 100% of the damage, the boss 0.** Not taken as it stands. A shield with health adds that health to every
  fight, so fights get longer, and it gives the player no choice: every move feeds it the same. Without the column it is
  also the old "deal enough damage to break the mega" rule with a face on it, which Boss counter replaced.
- **Both take 50%.** Not taken, for the same two reasons: a fixed tax on every move, and fights longer by the minion's health.
- **What was kept from both:** the moth takes the full damage of the links you aim at it, by place (its column), and the
  boss takes that damage too. So the choice is where you match, not how much, and fights do not get longer.

## The rule

- While the Cinder Swarm charges Wildfire (4 moves), a moth hovers over one column. After each move it drifts one column,
  turning back at the sides. An arrow shows where it goes next.
- Every link of a move that clears a gem in its column hits the moth for that link's damage (matches, blasts, chain links;
  not abilities or the combo meter's last hit). The boss takes the same damage as always.
- Its health is 5% of the boss's (`Data.MothHp`). One big chain through its column can kill it in a single move, which keeps
  what the owner liked about Boss counter: breaking a mega with one huge combo when it is hard to pull off.
- Killed: Wildfire is stopped and the boss is dazed, as with the counter.
- Alive when Wildfire lands: every hero loses up to half of full health (`Data.MothSweep`), less for the share of the moth's
  health taken. A full Daze meter only holds Wildfire back while the moth lives.
- Only the Cinder Swarm. Boss counter still marks squares on the other bosses.

## Reject if

- The bot that ignores the moth stops nearly as many Wildfires as the bot that goes for it (luck, not skill).
- The owner, playing it, never changed a move because of the moth.

## Bot numbers, 18 Dec: it fails the luck test

Cinder Swarm, single fight, owner's team, today's default switches, 30 fights each.

| Moth health | Going for it: moths killed | Ignoring it: moths killed |
|---|---|---|
| 5% (the code now) | 75% | 74% |
| 10% | 38% | 51% |
| 15% | 29% | 26% |

Aiming for the moth does not help. Almost every link touches its column: a flat match of three covers three of the five
columns. So the column is too big a target, and whether the moth dies is luck. Without the moth the bot stopped all but 2
Wildfires in 30 fights by damage alone. Ways to make it skill, for the owner to pick: count only the gems cleared in its column
(a vertical match or a blast down the column hits fully, a flat match a third), or have the moth sit on one square that
drifts, like a single counter mark.

Bot numbers: `MothBotReport` in `Tests/EditMode/TryingNowTests.cs` (run by name) writes `_run/moth-bot.txt`.
