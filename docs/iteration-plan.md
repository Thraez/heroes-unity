# Iteration plan: rounds of small bets

Started 22 December 2026. The owner asked for steady development that learns from Toon Blast and Toy Blast and follows
`docs/design-guidelines.md`: find new features, or make the ones we have more elegant, so the game feels as good as those two.
Each round is a few small bets. Each bet names what it serves and what would make us drop it, before it is built.

## What we learned from the two blast games

From the teardowns in `E:/research-data/re-lab/` (static builds, so no win rates), next to the owner's six logged runs.

| They do | We do, measured | So |
|---|---|---|
| Pairing two specials is the big thrill, with a short fixed table of results | Two specials were side by side in 156 of 535 turns. The owner fused them 6 times | **The best move type in the genre is there and unseen. Round 1.** |
| The board takes a new tap fast: a 0.3 s gather, and only cells that still move are blocked | The board resolves in 0.7 s for a middling move, but 3.6 s or more for one move in ten, up to 13 s. About a quarter of play time is waiting | Shorten long chains without hiding them. Round 1 |
| Vibration ships in both, on by default in Toon | None at all | Add it, on the same ladder as shake and sound. Round 1 |
| One new thing at a time over many levels | Everything at once after an eight step tutorial | A short first chapter. Round 3 |
| Difficulty comes from what is on the board, not from longer levels | Same belief, but only the Colossus has its own board rule that passed | A board rule each for the other bosses. Round 2 |

Left out on purpose: hidden difficulty changes, lives, timers that sell, boosters for money, and charge that grows with match size.

## Round 1: special gems want each other

No new rules for what a fusion does. Everything is behind a switch under "Trying now", off, except vibration.

**0. Measure first.** On every logged board where two specials touch, play the fusion and the best other swap on a copy, with
many different falling gems, and compare damage. This decides what is wrong:
- Fusion is best at least half the time: it is unseen, and bets 1 and 2 are the fix.
- It is best less than a third of the time: the payoff is too small. Say so with numbers and propose one rule change. Do not make it.

**1. Touching specials reach for each other** (`fuselink`). Serves the chain. Two specials side by side lean together and a
thin arc of light joins them, in the mix of their colours. It states a fact, like the gold link between hero pieces, and never says
which move is best. Three in a row show two links. Must still read as their gem colours, and go quiet while the board moves.
Keep it if the owner fuses at least one in four chances, up from one in 26. Drop it if it reads as clutter with 4 specials out.

**2. A fusion is an event** (same switch). It is on the "very high" step of the ladder. The two gems pull together, a very short
hush, then one look per kind, simulated in Blender: a wide cross that tears outward, a prism that rains blasts one by one, and a
double prism that empties the board in one wave. Under 1.2 s before gems fall again. Quieter than a mega break or the last hit.

**3. Vibration.** A normal setting beside Sound, on by default, phone only, off with Reduced motion's own row untouched. Six steps
from the ladder in `docs/design-guidelines.md`: swaps are nearly nothing, a refused swap is a double tick, big things are rare and
strong. Never more than one pulse per 80 ms, and long chains rise and then stop rising. No permission beyond VIBRATE.

**4. Long chains pick up speed** (`quickchain`). Links 1 to 3 keep today's pace, later ones shorten step by step to about 60%, and
the last beat gets its full time back so the end still lands. Same results as before, only sooner: a replayed log must end
the same way. Target: 8 links and more go from about 5.1 s to about 3.5 s. Drop it if the judge cannot tell what caused what.

**5. Discoveries.** Serves "things fit together". One page, from the main menu: every fusion, hero team-up and boss break as a card.
Unfound ones are a dark shape with a one line hint, found ones play their picture and say what they do. A small ribbon in the fight
the first time. No rewards, no counters on the menu, nothing to collect for its own sake beyond the page. It never shows a move on the board.

## Round 2: every boss asks its own question

Starts when the Rare heroes are on main, because both touch the rules. The Colossus's roots and the boss counter are liked and stay.
The Rime Warden freezes, the Veil Tyrant hides, the Cinder Swarm spreads. Two tries at the Swarm failed the luck test, so every
idea must first pass this: a bot that goes for the answer stops the attack at least 20 points more often than one that ignores it.
Then choose which switches become the normal game, with boss hits raised to match.

## Round 3: a first chapter

About ten short fights that bring in one thing at a time: matches, blasts, fusions, hero pieces, casts, the counter, then one board
rule per boss. A marked hard fight near the end and stars on each. Built from bosses, health and contracts we already have.

## Results

Each round writes what was measured, what passed and what was dropped here.

### Round 2 prototypes, 22 December

One board rule each for three bosses, rules only, tested by bots and then checked by a sceptic with new seeds (1,000 fights a row).
The share of big attacks stopped, by a bot that goes for the answer and one that ignores it:

| Boss and rule | Goes for it | Ignores it | Gap | The same boss today, with Boss counter |
|---|---|---|---|---|
| Rime Warden, ice wall: swap across the line, each link of that chain breaks one of three layers | 84% | 57% | 27 | 76% and 72% |
| Cinder Swarm, fires: swap a burning gem, a longer chain puts out more | 84% | 44% | 40 | 81% and 75% |
| Veil Tyrant, veils: swap a gem under each of two veils, then hit him | 48% | 10% | 38 | 81% and 75% |

All pass the 20 point line. It also shows how much luck there is in today's rules on these bosses.

**Decision.** Build and draw the ice wall. Always a real match, uses no squares, and a third of the stops come from one big chain. Hold
the other two, because all three rest on "only your own swap counts", and the fires and veils even share the same action. The owner
plays the wall first. If that idea does not read well there, it will not read elsewhere.

**Drawn since 22 Dec**, still off by default (Lab, "Ice wall"). `Presentation/Boss/IceWall.cs` draws it, and the numbers are in
`IceWallTuning`. A swap across it opens a bright breach where the two gems went through, and every link sends light there before a
layer breaks. A chain from any other swap turns the wall dark. `IceWallClips` (PlayMode category `IceWall`) films every beat.

- Fires, before they are built: 43% of the answering swaps are hero pieces stepping without a match, which looks like a chore.
- Veils, before they are built: save the damage dealt while he is veiled so a big combo is never wasted, and charge for 5 moves
  (tested: 78% against 44%). Better still, find him a rule that really hides something.

Prototypes are kept on branches `worktree-wf_790f39a9-95e-1` (4bf1aa8, wall), `-2` (ccaa48c, veils) and `-3` (c38f610, fires).
