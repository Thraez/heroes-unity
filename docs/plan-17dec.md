# Plan for 17 Dec, 03:20 to 11:20

The owner asked for a plan for eight hours, done slowly, without running out of usage in the middle of a task.

**Pacing.** One piece at a time, each tested, looked at, pushed to main and ticked here before the next starts. Usage is
read before every piece. Above 75% of the 5-hour limit no new piece starts; it waits for the reset at 07:00. Above 60% of
the weekly limit the plan stops. No builds, no new art, no change to what is on by default: anything new is a Lab switch
that starts off, so the game plays the same until the owner turns it on.

| When | Piece | Done when |
|---|---|---|
| now | [x] 1. Boss attack and death effects | full tests pass, on main |
| 07:10 (was 04:40) | [x] 2. Look at the angry boss: the warning, the "Angry" tag, and a glow that grows as it gets angrier | seen in screenshots, on main |
| after 2 | [x] 3. Lab switch "Wounded heroes": a hero at 0 health stays, hits at half strength and cannot cast until healed or until enough gems of their colour are matched; the team loses when all five are wounded | rules tests, bot numbers with it on and off, seen in a clip, on main |
| 08:40 | [x] 4. Lab switch "Light hero pieces": the piece powers that repeat a big ability get smaller, so the ability stays the show | same as above |
| 10:10 | [x] 5. Full test run of everything, State.md, and a short list of what to try first | report to the owner |

## Not in the plan, because they wait on the owner

- Which of the seven Lab abilities stay (they get their own effects after that).
- Whether Brisk hero casts is on by default.
- Painted poses for the last nine heroes: ChatGPT is out of usage.

## Notes as it goes

- 03:27, piece 1: EditMode 319 of 319. The PlayMode run lost the graphics driver halfway (error 887a0005), which failed
  35 tests; all 35 passed in a fresh run. If that error comes back at the same test, look for a cause in the game.
- 04:40, piece 2 not started: usage was at 78% of the 5-hour limit, over the 75% line. It starts at 07:10, after the
  reset, and piece 3 follows once it is on main.
- 07:40, piece 2: seen on all four bosses. The word "ANGRY" with a jolt on the move it turns, then a red glow behind the
  figure that beats faster and grows for 15 moves, with sparks. 80 of 80 boss tests pass in PlayMode.
- 08:20, piece 3: "Wounded heroes" is in the Lab, off. 6 matches of the hero's colour or a heal ability bring it back. One rule
  came from the numbers: once the boss is angry nobody gets back up, because a stalling team otherwise never fell to the
  Veil Tyrant. Bot, the owner's team, off and then on: normal fights won 96% and 100%, bosses hitting twice as hard 65% and
  93%, a boss that cannot be beaten takes the team down around move 78 and 81. Fights stay about 40 moves. So it is the
  kinder rule, and a harder boss would have to come with it. EditMode 326 of 326, seen in a clip.
- 09:05, piece 4: "Light hero pieces" is in the Lab, off. The four powers now feed their hero's ability: Anvil adds 1 charge to
  Vessa, Moth turns the nearest gem Dusk, Graft turns one gem, Scythe breaks its four corners. Bot, the owner's team (so
  Anvil and Moth only), off and then on: fights take 39 and 43 moves, normal fights won 96% and 96%, bosses hitting twice as
  hard 68% and 64% (80 fights a boss, so that gap is within the noise). EditMode 330 of 330, all four seen in screenshots.
- 10:20, piece 5: EditMode 330 of 330, PlayMode 237 passed and 0 failed (62 skipped, nearly all clip recorders), no graphics
  driver loss. What to try first is under "Next" in `State.md`. The plan is finished.
- Afternoon: the owner did not like "Light hero pieces", so piece 4 is taken out again.
