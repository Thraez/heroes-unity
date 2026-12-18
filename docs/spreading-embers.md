# Spreading embers (Lab switch `spread`, off)

The owner, 18 Dec: "Drop it, try spreading embers", then "Build it", then "maybe wildfire spreads twice as fast but each
square is less dangerous". It replaced the Cinder Moth (`docs/cinder-moth.md`). Verdict from the bot: it fails, the other
way round from the moth. The fire goes out by itself.

## The rule as built

- Only the Cinder Swarm (the one boss whose sweeps light embers). Works with or without Boss pieces.
- The first attack of every Wildfire cycle lights `Data.SpreadSeed` (2) embers on random gems, whatever that attack is.
  The sweep's own ember lighting is off under the switch, so this seeding is the only source.
- Every move but the one Wildfire lands on, `Data.SpreadMoves` embers spread to a gem next to them, up to `Data.SpreadCap`.
  Which ones, and where, is picked a move ahead and shown as a chevron (`BoardFx.UpdateSparks`). The spark rides on the
  ember (`Piece.Spark`), so it falls with the gem and goes out with the ember. If the cell it points at is taken by then, it
  takes another free side. One spark per ember at most.
- A match next to an ember puts it out, and so does clearing its gem (blasts, casts). Embers ride on gems as they fall.
  Under the switch embers have no fuse and do not count toward the 3-piece boss cap.
- Wildfire on landing takes `Data.SpreadHit` x embers of every hero's full health, then burns up every ember. With none
  left it fizzles and the swarm is dazed. Damage no longer breaks Wildfire, the boss counter skips the Swarm, and a full
  Daze meter only holds Wildfire back.
- HUD: the plate tag reads "Wildfire: 40%" and drops as embers go out; the intent says "Mega in 3 moves: takes 40% of
  everyone's health. Put out the embers!". Boss info, traits, Lab and settings texts say the same.
- The two arms are data numbers: A spreads 1 a move at 10% each, cap 6. B (the owner's) spreads 2 a move at 5%, cap 12.
  Both top out at 60%, and both get there when nobody answers (EditMode `LeftAloneBothArmsReachSixtyPercent`). The code
  default is A.

## Bot test (`TryingNowTests.MegaStopBotReport`, 100 fights a row, same seeds)

Owner's team, single fight, today's default switches. All out is `PlayerBot.MegaCare` 1 (embers priced on the counter's
scale, a spark half an ember); ignored is 0. Wildfire damage is a share of each hero's full health per Wildfire due, a
stopped one counting 0.

| Case | Stopped | Wildfire damage | Chain | Put out: your match / falling gems / casts |
|---|---|---|---|---|
| Boss counter, all out | 82% (101/123) | 4.6% | 2.40 | |
| Boss counter, ignored | 79% (99/125) | 6.8% | 2.40 | |
| Embers A, all out | 100% (116/116) | 0.0% | 2.39 | 312 / 110 / 4 |
| Embers A, ignored | 99% (111/112) | 0.1% | 2.43 | 357 / 160 / 2 |
| Embers B, all out | 100% (116/116) | 0.0% | 2.37 | 361 / 130 / 6 |
| Embers B, ignored | 97% (113/116) | 0.2% | 2.40 | 429 / 225 / 11 |

Every row won 99 or 100 of 100 in 29 to 30 moves.

## What it means

- Neither arm passes. Going all out cuts Wildfire damage by 0.1 to 0.2 points, against the counter's 2.2. A bot that never
  looks at the embers still puts out 97 to 99% of Wildfires. On a 5x5 board a move with cascades clears about a third of
  the gems, and every cleared gem douses its neighbours, so two embers rarely live long enough to spread. The moth failed
  because a small target gets hit by luck; this fails because a small fire gets put out by luck.
- Chains do not get shorter (2.37 to 2.43 against 2.40), so the rule costs nothing in play. It just does nothing.
- Arm B burns a little longer when ignored (more douses by falling gems, 225 against 160), but it is the same story.
- The counter's own gap is small in this run too (82% against 79%, 4.6% against 6.8% damage), far from the 76/62 read
  earlier at 30 fights. That bar needs re-measuring before it judges the next idea.

## If it is reworked

The douse has to need a choice, not just contact. Ideas, none built: only a match of the ember's own colour puts it out;
an ember needs two douses; or seed enough (4 or more, every ember spreading) that incidental play cannot keep up, then
check the all-out gap again. Firebreaks (clearing the spark's target blocks the spread) would make it even easier, so
leave them out. Also: the ember coal is small and faint on a gem in the shots (`_run/fx/try_spread_*.png`); a threat this
central needs a stronger look.
