# Cinder Moth (Lab switch `moth`, dropped 18 Dec)

## Dropped, 18 Dec

The owner dropped it after hearing the swap-first proposal: "eh sounds like its still bad design and going against our design
guidelines, is this moth that important or can we do something different here?", then "Drop it, try spreading embers".

Why it failed: on a 5x5 board with cascades, any one square is cleared by luck so often that random play nearly matches
aiming, in both the column and the square version. The one rule that made aiming count (the swap's own match must hit first)
is a hidden condition the player only learns by failing, which goes against "show facts, never the answer". Taken out in the
commit after ca3a739. Kept from it: `PlayerBot.MegaCare`, the bot pricing lesson in `PlayerBot.Value`, and the all-out against
ignoring test as `MegaStopBotReport` in `Tests/EditMode/TryingNowTests.cs`, for the next idea.

The rest of this page is the record as it stood.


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

## The rule (round 2, 18 Dec)

Round 1 put the moth over a column and failed the luck test (numbers below). The owner chose, 18 Dec: "id go with fix 2, and
maybe the gem cant be the outmost ring of gems". So:

- While the Cinder Swarm charges Wildfire (4 moves), a moth sits on one square of the inner 3x3, never the outer ring.
- After each move it hops to an inner square next to it (up, down, left or right, not straight back). The next square is
  picked a move ahead and shown by a chevron on the edge it will cross.
- It takes 3 hits (`Data.MothHits`), shown as pips. Every link that clears the gem on its square is one hit: matches, blasts
  and chain links. An ability's clear goes through the same step, so it likely counts too; no test covers that yet. Later links of one chain can hit again when new gems land there, so one big
  chain can still kill it in a single move.
- The boss takes all damage as always. Hits are counted by place, not by damage.
- Killed: Wildfire is stopped and the boss is dazed, as with the counter.
- Alive when Wildfire lands: every hero loses half of full health (`Data.MothSweep`), a third less for each hit. A full Daze
  meter only holds Wildfire back while the moth lives.
- Drawn: an orange frame round the square, the painted moth on the gem's top right corner so the gem's colour reads, pips
  along the square's bottom edge, a pale chevron toward the next square, and a faster pulse on the last move. Plate:
  "Moth: N hits left".
- Only the Cinder Swarm. Boss counter still marks squares on the other bosses.

## Reject if

- The bot that ignores the moth stops nearly as many Wildfires as the bot that goes for it (luck, not skill). The bar is Boss
  counter's gap: 75% against 51%, so 24 points.
- The owner, playing it, never changed a move because of the moth.

## Bot numbers, round 2 (18 Dec): it fails the luck test

Cinder Swarm, single fight, owner's team, today's default switches, 30 fights each.

| Hits | Going for it: moths killed | Ignoring it: moths killed | Gap |
|---|---|---|---|
| 3 (the code now) | 87% | 74% | 13 |
| 4 | 72% | 59% | 13 |
| 5 | 60% | 52% | 8 |

Random play lands 2.7 hits a moth over the four moves, nearly as many as aiming (2.8). The inner squares are cleared by
cascades all the time, so more hits only make both bots fail more often.

A bot bug hid part of this, round 1 included: the bot priced a killed moth at the plain mega value, since a dead moth's square
is -1. It was steering away from the last hit. Fixed in `PlayerBot.Value` (it asks `Rules.MothOn`); the round 1 numbers below
were taken with the bug.

**Proposed change, measured but not built:** a move's own match (its first link) has to hit the moth before later links of
the chain can. You still aim it, and one big chain off an aimed swap can still finish it. Measured with a throwaway edit:

| Hits, aimed rule | Going for it | Ignoring it | Gap |
|---|---|---|---|
| 3 | 87% | 58% | 29 |
| 2 | 91% | 69% | 22 |

30 fights an arm is about 50 moths, so each gap above is good to about 15 points either way at 95%. Run again at 100 fights an arm
(about 160 moths, gaps good to about 9 points at 95%):

| 3 hits, 100 fights | Going for it | Ignoring it | Gap |
|---|---|---|---|
| Rule now | 84% | 74% | 10 |
| Aimed rule | 80% | 56% | 24 |

So the rule now clearly fails, and the aimed rule ties Boss counter's gap rather than beating it. It is the best version
measured, and the one to hand the owner. Waiting on the owner's yes.

Open: the moth can sit on a square whose gem cannot be cleared that move (ice, shell or lock, `Rules.FixedCell`). The Swarm
places shells, so it can happen here: a moth on a shell costs the player a move of its 4. A guard (it never sits or hops onto
a fixed square) is a small follow-up.

## Round 1 bot numbers (column, 18 Dec, with the bot bug)

| Moth health | Going for it: moths killed | Ignoring it: moths killed |
|---|---|---|
| 5% | 75% | 74% |
| 10% | 38% | 51% |
| 15% | 29% | 26% |

Almost every link touched the column: a flat match of three covers three of the five columns.

Bot numbers: `MothBotReport` in `Tests/EditMode/TryingNowTests.cs` (run by name) writes `_run/moth-bot.txt`.
