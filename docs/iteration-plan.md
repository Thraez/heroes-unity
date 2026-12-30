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

## Round 4: less waiting, and an easier way to hear from players

Written 22 December, after rounds 1 to 3 landed. No new mechanics, because the owner has yet to play the last ones. Rules
changes sit behind Lab switches, off.

**1. Casts wait for the end of the chain** (`castfinale`). In the logs, chains of 8 links and more take 5.2 s, and about 2.4 s of
that is hero casts that stop the chain. Heroes that fill up during a chain glow and hold, the chain runs through, then they cast one
after another as its finish. Serves anticipation. Measure first how damage, wins and chain length change with the bots. Keep it if a long
chain with casts takes at least 25% less time and wins stay within 3 points. Drop it if it cuts chains that casts used to
extend by more than 5%, or if the finish reads as a queue instead of a finale.

**2. Blast + blast leaves one blast behind** (`fuseleft`). It is the best move on 39% of the boards where it is possible, against 90% and
more for the other two fusions. Keep it if that rises to 55 to 75% and wins stay within 3 points. More than that makes it the only
right answer, and it should then be dropped.

**3. Share play logs from the phone.** A button in Settings opens Android's own share sheet with the logs. The player starts it and picks
where it goes. Nothing is sent by the game itself, and the logs are checked for anything personal first.

**4. Smooth on a phone.** Measure frame time and garbage in the heaviest scenes (a long chain, a prism fusion, a mega, the ice wall smash) and fix
the worst spikes without changing how anything looks. Only a real phone can confirm it.

## Results

Each round writes what was measured, what passed and what was dropped here.

### Round 1, bet 0: is a fusion worth it? (22 December)

Tool: `Tools/fusionworth/`. It replays the six logs with the rules each was played on (the five finished ones replay exactly; the
sixth was cut off after 34 moves and has no end to check). 156 boards had two specials touching; on 154 of them the rules allowed a
fusion. On each, every legal swap was played with 200 different sets of falling gems. The best swap was picked on half of them and
scored on the other half, so luck in the picking does not count.

| Best fusion on the board | Boards | Fusion wins, this move | Damage, fusion / best other | Fusion wins, with the next 3 moves | Damage, fusion / best other |
|---|---|---|---|---|---|
| All | 154 | **71%** | 2284 / 1527 | 43% | 5243 / 5450 |
| Blast + prism | 80 | 95% | 2840 / 1531 | 61% | 5755 / 5645 |
| Prism + prism | 10 | 90% | 1554 / 960 | 40% | 3740 / 3979 |
| Blast + blast | 64 | 39% | 1703 / 1609 | 20% | 4837 / 5437 |

- **Verdict: the fusion is unseen, not weak.** It is the best move of the turn on 71% of the boards, over the "at least half" line.
  Where the owner did something else, that swap did 900 damage on average and the best fusion would have done 2280.
- **It is not free.** A fusion spends two specials that would still be there. Counting the next three moves of a simple player, fusing
  and not fusing come out about even. That is a fair choice, and a good reason not to point at the fusion as the best move.
- **Blast + blast is the weak one.** It loses to another swap on most boards, because two blasts set off one after the other clear
  about as much as the pair does together.
- **Proposed rule change, not made: a blast + blast fusion leaves one blast behind.** Three ideas were run on copies of the rules,
  on the same boards. The owner decides after playing round 1.

| Blast + blast, best fusion on 64 to 68 boards | Wins this move | Wins with the next 3 moves |
|---|---|---|
| Today | 39% | 20% |
| Counts as two links for the combo | 40% | 18% |
| The cross pays double | 75% | 46% |
| **Leaves one blast where they met** | 62% | 49% |

  Paying double works too, but it is one more multiplier, which the guidelines avoid. Leaving a blast keeps something for the next
  move, so it also answers "it is not free" above.
- The simple player takes the swap with the most damage in sight, so "with the next 3 moves" is a rough guide, not a target.

### Round 1, bets 1 to 5: built, filmed and judged (22 December)

All five are kept, two of them after a fix. "Kept" means it passed the tests and the judge pass on film. The owner has not played
them, and the owner's play decides. Everything is off under Lab, "Trying now", except vibration.

| Bet | Verdict | Switch |
|---|---|---|
| 1. Touching specials reach for each other | Kept | "Special gems reach for each other" (`fuselink`) |
| 2. A fusion is an event | Kept, cross and wave redrawn after the judge pass | the same switch |
| 3. Vibration | Kept, not yet felt on a phone | Settings, Sound, "Vibration", on |
| 4. Long chains pick up speed | Kept as built, misses its time target | "Long chains speed up" (`quickchain`) |
| 5. Discoveries | Kept | "Discoveries" (`discoveries`) |

**How to try each**
1. Lab, Trying now, turn on "Special gems reach for each other". Play until two blasts or prisms sit side by side.
   They lean together with a thin arc in their two colours. It goes quiet while gems move.
2. Same switch. Swap the two that touch. Try blast + blast, blast + prism and prism + prism.
   The gems pull together, there is a very short hush, then a cross, a rain of blasts or one wave.
3. On a phone, play a normal fight, then a swap that is refused (a double tick) and one long chain.
   Turn it off under Settings, Sound, "Vibration".
4. Turn on "Long chains speed up" and chain five links or more. The first three keep their pace, later ones come sooner.
   The last one gets its full time, so the end still lands.
5. Turn on "Discoveries" and fight once. A small ribbon shows the first time something new works together.
   Then open the "Discoveries" link under the boss list and tap a found card to see it play.

**What the evidence says**
- **Bet 1.** Films with two, three and four specials out read clearly and do not look like the gold hero links. Only blue, green and
  yellow pairs were filmed. The real test is the plan's own: the owner fuses at least one in four chances, up from one in 26.
- **Bet 2.** 0.72 s from the swap to the fall, under the 1.2 s limit; 0.5 s with Fast effects. Quieter than a broken mega. The judge pass
  sent two back: the cross stood still as a square box in its first frames, and "BOARD CLEAR" covered the wave. The cross now starts as
  four torn arms and the names wait until the light has gone by. The rules wait 1.0 s for a fusion instead of the usual link time, and
  only with the switch on. Effect memory in the worst fight is 36.8 MB of 40 with the switch on, 28.4 MB without. The sound was not listened to.
- **Bet 3.** Six steps, never more than one pulse per 80 ms, long chains rise and then stop rising. A test APK was built and asks for
  VIBRATE as planned. It also has INTERNET, which Unity adds by itself and which was there before.
- **Bet 4.** A chain of 9 links without casts went from 3.03 s to 2.57 s, 15% shorter. A 10 link chain works out at 3.3 s before and
  2.7 s after. The logged chains of 8 links and more take 5.2 s (median), but about 2.4 s of that is two hero casts in the middle, so
  the target of 3.5 s cannot be met by link time alone. On film each link still shows one clear cause. 24 bot fights end exactly the
  same with it on and off.
- **Bet 5.** 13 cards, and bots reached every one. Three of them (the counter, roots and fires) need Lab switches that are off by default.
  Unfound cards show a dark shape and one line, and nothing points at the board.

**Proposal for bet 4, not built.** Casts were left alone on purpose. To reach 3.5 s, casts that a chain sets off could wait and play
together after its last link, so the chain runs in one breath. That changes when a cast lands, so it is a rules change for the owner.

**Clips** (30 pictures a second, not in git): `_run/clips/` holds `reach-*`, `fuse-cross`, `fuse-rain`, `fuse-wave` and `chain-off` and `chain-on`.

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

### Round 3, the first chapter (22 December)

Built behind the Lab switch `chapter`, off by default. How to try it: Lab, "Chapter 1", then the gold button on top of the boss page.
With the switch on, a new player's first launch goes straight into fight 1; the eight step tutorial stays under Practice.

The fights are data (`Resources/Chapter1.asset`, class `ChapterData`; Heroes menu or `HeroesDataMenu.ResetChapter` writes them from
code). Final numbers with the Rare kits on, 200 bot fights a row. "Player" is the smart bot with the five starting heroes, "any team"
gives it a random legal team, "random" swaps without looking. Moves and stars are of the player bot's wins.

| Fight | What is new | Boss (health) | Player | Any team | Random | Moves, median (10% to 90%) | 1/2/3 stars % |
|---|---|---|---|---|---|---|---|
| 1 First Light | matches | Colossus (1,100) | 100% | | 100% | 16 (11 to 21) | 0/23/78 |
| 2 Loose Sparks | blasts | Swarm (2,200) | 100% | | 99% | 17 (12 to 24) | 0/37/64 |
| 3 Glass and Veil | prisms | Tyrant (2,500) | 100% | | 84% | 21 (15 to 28) | 0/53/47 |
| 4 Better Together | fusing two specials | Colossus (3,300) | 100% | | 55% | 23 (15 to 32) | 1/50/50 |
| 5 Faces in the Fire | hero pieces | Swarm (4,800) | 94% | | 81% | 20 (14 to 28) | 0/53/47 |
| 6 Your Five | casts, picking a team | Tyrant (6,400) | 95% | 96% | 36% | 16 (12 to 22) | 4/29/67 |
| 7 Brace | the boss counter | Swarm (7,800) | 99% | 98% | 32% | 17 (11 to 24) | 1/38/61 |
| 8 Deep Roots | roots | Colossus (7,600) | 97% | 79% | 14% | 19 (12 to 30) | 29/18/53 |
| 9 The Long Winter | the ice wall | Warden (7,600) | 90% | 82% | 4% | 17 (12 to 29) | 23/19/58 |
| 10 Stone and Snow, hard | all of it | Colossus (3,700), Warden (4,000) | 74% | 60% | 3% | 22 (16 to 31) | 23/75/2 |

On Easier (boss health -15%) the player bot wins fight 10 in 83%. Today's single fights take it 21 to 24 moves.

**Lost by looping.** In the bot's report this column counts losses where ten moves in a row did no damage. The smart bot sometimes moves
one hero piece to and fro, a swap a piece may make without a match, because it always hopes for a better board next move. No person
would. All 6% lost in fight 5 and 3 of the 5 points in fight 6 are this, so the bot's wins there are a little too low.

**What bots cannot say.** They measure how often a fight is won and how long it is. They say nothing about fun, or how a real beginner
reads the board. The random bot is the nearest thing to a lost beginner: it needs 34 to 44 moves in fights 2 to 4.

**Choices.** The order is the planned one. Pieces can come before casts because no starting hero's piece pays into a charge bar. Elements,
team-up, the daze meter, boss pieces and the Warden's chill stay off in all ten fights, because no fight explains them. A chapter fight
keeps its own stars and never counts as a best score. An Easier win gives one star until the fight is won without it.

### Round 4, item 1: casts wait for the end of the chain (28 December): dropped, not drawn

It saves too little time. The line was 25% less for a long chain with casts, and the best honest reading is 13%. Built in the rules only,
played by bots, and taken out again. The prototype is in commit a31ea29.

**How it worked.** A hero who filled up during a chain waited until nothing was left to match or go off. Then all who waited cast one after
another, each quicker than the one before (0.8 s, 0.65 s, 0.5 s, against 1.2 s for a normal cast). Links that those casts started held nothing
back again, so there was one finale in a move at most (checked in every fight) and the usual limit of 80 links still ended it.

**What must not wait: nothing had to.** The boss hits, and pieces hurt, only after the board is at rest, and a waiting cast always comes before that.
So waiting never costs a hero its health. In 8,400 fights with the switch on, no hit landed while a cast waited. A cast the player fires by
hand only starts on a still board, so it never waits either.

Same seeds, player bot, starting five, 1,000 fights a row. Times are the rules' clock.

| Boss | Won, off / on | Moves | Links a move | Damage a move | Casts a fight | Chains of 8+ links with casts, mean time |
|---|---|---|---|---|---|---|
| Hollow Colossus | 93.2% / 90.8% | 26.9 / 27.4 | 2.12 / 2.17 | 466 / 453 | 10.98 / 10.76 | 5.30 / 4.50 s |
| Rime Warden | 94.6% / 95.2% | 23.3 / 23.4 | 2.19 / 2.27 | 460 / 458 | 9.62 / 9.40 | 5.27 / 4.55 s |
| Veil Tyrant | 97.0% / 96.3% | 24.4 / 24.4 | 2.29 / 2.35 | 473 / 472 | 8.83 / 8.57 | 5.18 / 4.54 s |
| Cinder Swarm | 88.2% / 87.2% | 23.9 / 24.0 | 2.25 / 2.31 | 488 / 484 | 10.01 / 9.77 | 5.22 / 4.58 s |
| **All** | **93.3% / 92.4%** | 24.6 / 24.8 | 2.21 / 2.27 | 472 / 467 | 9.86 / 9.62 | **5.24 / 4.54 s, 13% less** |

| The plan's line | Result |
|---|---|
| Wins within 3 points | Passes: 0.9 lower. With any legal team 91.9% / 91.7%, runs of three 93.5% / 95.8% |
| Does not cut chains that casts used to extend by more than 5% | Passes: those chains get 11% longer (5.27 to 5.83 links, 25,652 moves played both ways from the same board) |
| A long chain with casts takes at least 25% less time | **Fails: 13% less** |

- **Why it cannot reach 25%.** Waiting saves no time by itself. Only the shorter cast does, and the median long chain with casts has one or two of them.
  The chain also grows a little. Moves played both ways from the same board save 6% with one cast, 13% with two and 19% with three or more.
- **Faster casts do not save it.** At 0.6, 0.45 and 0.35 s the same moves take 18% less, at 0.5, 0.4 and 0.3 s 20%, and at 0.4, 0.3 and 0.25 s 23%.
  A cast of under half a second is too short to see who did what, so the finale would be gone before the line was met.
- **"Long chains speed up" does nearly as much alone.** It takes these chains from 5.24 to 4.70 s and changes no result. Both together give 4.02 s, 23% less.
- On screen the first cast of each hero also holds the rules for 1.2 s, which this clock does not see. Shortening that hold for
  casts inside a long chain is a pure pacing change, needs no new rule, and is the better next try.

Tool: `Tools/switchtest/` plays the same seeds with any Lab switch off and on.

### Round 4, item 2: two blasts leave one behind (28 December): kept

Lab switch `fuseleft`, "Two blasts leave one behind", off. A blast + blast fusion leaves one blast on the cell the swap ended on, in that
gem's colour, or on the other cell when a hero piece stands there. It pays nothing by itself.

**On the owner's boards**, measured as in round 1, bet 0: the same six logs, each with the rules it was played on, 200 sets of falling gems.

| Boards where the best fusion is blast + blast | Today | With the switch |
|---|---|---|
| Best move of the turn | 39% of 64 | **62% of 68** (59% on the same 64) |
| Damage, fusion / best other swap | 1703 / 1609 | 2102 / 1582 |
| Best with the next 3 moves counted | 20% | 49% |

That is inside the plan's 55 to 75%. The other two fusions stay at about 90% and more, and over all boards a fusion is the best move on 81%, up from 71%.
Counting the next moves it is close to an even choice, so it is not the only right answer.

**Bot wins**, same seeds off and on, 1,000 fights a boss in each row:

| Fights | Won, off / on | Moves | Damage a move | Fusions a fight |
|---|---|---|---|---|
| Starting five | 93.3% / 94.9% | 24.6 / 23.7 | 472 / 495 | 2.18 / 2.50 |
| Starting five, new seeds | 92.6% / 93.1% | 24.9 / 24.1 | 466 / 482 | 2.19 / 2.49 |
| Any legal team | 91.9% / 92.4% | 24.3 / 24.0 | 478 / 485 | 1.38 / 1.55 |

All within 3 points. No boss moved by more than 3 points.

- **Only 4 in 10 of these blasts are still there when the board rests.** The chain after the fusion sets the others off. So it is as often a bigger
  chain as a gift for the next move. The switch's text says so.
- **On screen.** With "Special gems reach for each other" on, the light the cross came out of draws together into the blast, which sits alone on the
  emptied cells for a moment and then falls with the rest. Without it the blast drops out of the middle of the burst, which is faster and less
  clear, so try the two switches together.
- Films: `_run/clips/fuse-left`, `-corner`, `-fast`, `-calm` and `-plain` (without the fusion scene). One fix after looking: in the top row the
  words "Wide blast!" lay over the blast, so they now stand below it.

### Round 4, item 3: share play logs (28 December): kept

Settings has a new row at the bottom. On Android it is **Share play logs**: it zips cleaned copies of the last 20 fights and opens Android's own share
menu, where the player picks a target or backs out. On a PC it is **Open the play log folder**. What a log holds, field by field, and what is
left out is in `docs/play-logs.md`, "Sharing".

- **What stays home:** the local time (with the UTC time it gives the time zone), the exact time, the exact screen size and dpi, and the log's file
  name. A log with a file path, an e-mail or web address, or the phone's model name in it is left out whole.
- **It is an allowlist.** A new header field stays home until someone lets it in, and a test fails until they decide. A cleaned log still replays the same fight.
- **Tried on the owner's six real logs** (read only): all six go through, and nothing in the zip gives a time, a path or a name. Making it took 2.2 s at first,
  now 0.13 s on a PC. The tap waits for it, so the zip stops at 20 fights.
- **The APK builds** (`Heroes.Editor.HeroesAndroidBuild.Apk`, 0 errors, 149 MB). In the finished file the provider is there, closed to other apps
  except for the one file being shared, and its class is in the code. The permissions are the same as in the APK of 22 December, from before this work:
  vibration and internet, and internet is put there by Unity.
- **Sharing itself was not tested on a phone.** To try it: play a fight, open Settings, tap the row, pick Drive or mail, and open the zip on the other side.

### Round 4, item 4: smooth on a phone (28 December): garbage down, frame time the same on a PC

Tool: `Tests/PlayMode/Smooth.cs` (`-testCategory Smooth`). Each scene plays four times and every frame is the middle of the last three.
`HEROES_SMOOTH=stacks` names who made the garbage, and `HEROES_SMOOTH=film:name` films the scenes to compare pictures.
The garbage column is commit 7556669 against b6093ff, the other columns c004a7a (the same drawing code, with main merged in) against b6093ff
minus its last small edits.

| Scene | The game's own garbage a frame | Worst single frame | Frame time, middle | Slowest frame |
|---|---|---|---|---|
| A still board | 8.4 to **1.6 KB** | 26 to 19 KB | 4.0 / 3.8 ms | 5.3 / 6.3 ms |
| A chain of 10 | 17.3 to **8.0 KB** | 481 to 350 KB | 5.3 / 5.0 ms | 15.6 / 14.3 ms |
| Blast and prism | 22.8 to **12.1 KB** | 927 to 552 KB | 5.0 / 4.9 ms | 21.1 / 20.7 ms |
| A mega lands | 9.9 to **2.9 KB** | 170 to 162 KB | 4.5 / 4.1 ms | 13.6 / 16.0 ms |
| The ice wall falls | 17.3 to **5.6 KB** | 833 to 282 KB | 4.0 / 4.5 ms | 17.3 / 14.6 ms |

- **Frame time did not measurably change.** An earlier pair of runs looked much better, but the PC was busy during the first one. Run one after the other, old
  and new are the same within what two runs of the same code differ. What a player may notice on a phone is fewer pauses to clear garbage.
- **Editor numbers on a PC are only a guide.** A phone is several times slower, and some of this garbage exists only in the Editor. The worst-frame column
  includes about 10 KB a frame from the Editor and the test itself. Only a phone can say whether it is smooth.
- **What was fixed.** The words on the boss plate and the hero strips were put together again 60 times a second, and now only when they change. Edged
  numbers made nine new text objects each and now reuse them. Every outlined label made its own material, which TextMesh Pro never destroyed, so they
  piled up through a fight; now labels with the same outline share one.
- **No picture changed.** All five scenes were filmed before and after without particles, which are random each time. The new frames differ from the old
  no more than two films of the old code differ from each other (at most 0.04% of a frame's pixels). The filmed code is a few small edits older than the last commit, and no scene has a cast in it.
- **What is left.** The slowest frames are the first burst of a blast or prism, which still makes hundreds of small pictures at once. Reusing those in
  `FxStage` is the next step, if a phone shows it matters.

## Round 5: between fights (28 December 2026)

The journey (`docs/journey.md`) is this round's main bet. Beside it, a second look at the two blast games, this time at what happens between
the last move of a level and the first move of the next. The recorded findings say little about it, so parts of it were read from the shipped code.

| Moment | They do | We do |
|---|---|---|
| The win | Toon turns leftover moves into rockets that go off, then waits about 2.5 s. Toy counts them into score, up to 2.8 s, a tap skips | The team cheers for 1.8 s, a tap skips |
| To the next level | Toon goes over the map, Toy too apart from level 1 | "Next fight" goes straight there |
| Losing | An offer to buy more moves, then try again | One tap back into the fight |

**Our gap is already short, so their long celebration is not the thing to copy.** What they do better is show progress moving at the moment of the win.

- **In the journey build:** a tap can no longer cut off the boss's death. A win that brings a hero leads in one line to the next fight. If there is
  room, the results show the won fight stamped and the next one lit.
- **Next bet, after the journey: leftover specials go off** (Lab switch, off). When the boss dies, the blasts and prisms still on the board go off one after another
  before the results. The player made them, so the finish is theirs (pillars 1 and 5). Looks and sound only: no damage and no score, at most 1.5 s, a tap skips it,
  and it stays quieter than the last hit. Drop it if a judge pass on film reads it as damage, or if it hides the boss falling.

**Built, 29 December: leftover specials go off** (`leftovers`, a look setting in the Lab under "Trying now", off).

- Prisms go first, while their colour is still on the board, then the blasts from the last row up. The first starts 0.3 s after the boss begins to fall.
  One to five of them come 0.24 s apart, more come closer together, and all of it fits in 1.5 s. Each one sounds a step higher.
- Beams and rays are the ones from play, thinner and dimmer, with no shake, freeze, word or number. Hero pieces and boss pieces stay on the board.
  With Reduced motion the specials fade out together in 0.35 s.
- The rules are not touched: the same fight with the switch on and off ends in the same state, with the same events. The results wait for the last one through
  `CheerTime`. In the test with six of them they opened on the same frame as without, because the cheer takes 1.8 s anyway.
- Not in the tutorial, not between two bosses. The first chapter does have it.
- **On film** (1, 3 and 6 specials): it does not hide the fall, since nothing leaves the board, and it does not read as damage. The weak spots: the first two go
  off while the boss is still coming apart, so the eye has two places to look; one blast alone is a small moment; and the number of the last hit is still up
  while they go. **Drop it if** players look for the damage it did.

**Halda's two eels.** The painted eel never leaves her shoulders, so the one that flies is now its spirit: see-through, water and light. It comes out of the
lamp in the painted eel's jaw and goes back into it, with a soft light there both times. Her cast and Fang's bite both use it, and the hits land when they
did. No picture was made or changed.

## Round 6: a rule for the last two bosses (29 December 2026)

The Colossus has roots and the Warden has the ice wall. This round gives the Cinder Swarm and the Veil Tyrant one board rule each, behind a Lab switch
of its own, off. Both are built and drawn.

**The Cinder Swarm, "Lure the swarm" (`lure`).** While Wildfire charges, the swarm leaves the boss and flies over the board, and one square holds water.
After every swap it flies one step toward the gems you swapped, slanting too, and leaves fire on the square it was over. Lead it into the water and it
drowns: every fire goes out, the boss is dazed. If it still flies when Wildfire lands, each hero over a column with fire loses 60% of full health.
It comes down three steps from the water, with four moves to go. Falling gems, blasts and casts never move it, so luck cannot do it for you.
It takes the place of Boss counter, Spreading embers and the Swarm's own pieces.

| Bot, 300 fights a row | Swarms drowned |
|---|---|
| Goes for the water | 70% |
| Ignores it | 31% |
| Random swaps | 5% |

**Tried and dropped.** Fire that climbs a row each move: big cascades put it out by themselves, so going for it gained between -3 and +3 points over seven
settings. A long chain with a link for each fire: longer chains are already the best play, so the boss would change nothing. Blasts that blow fire
out: blasts go off all the time. Herding two flames together: too few swaps go the right way.

**How it is drawn.** `Presentation/Boss/LureFx.cs`, numbers in `LureTuning`.

- The swarm answers on the same frame as the swap: a spark on the swapped gems, arrows from the swarm to them, a few moths that dart all the way there, and the rest
  fly one square that way. The square they left catches fire.
- With a held swap on ("Show what a swap does" or "Landing preview") it leans that way before you let go, and one arrow shows its next square.
- The ground under the gem it circles glows red, so it is easy to find again. The tag on the boss plate counts the steps to the water, and only the heroes
  who would burn now wear the red rim.
- Fire and water are two pictures each, one behind the gem and one in front, so the gem stands in them and keeps its colour.
- Drowning is a big splash, a wave that puts out the fires as it reaches them, DROWNED! and then the boss breaks.
- Not drowned: the fire runs up the burning columns and hits only the heroes over them. The others are left alone, in the picture too.

**Card sentence** for a choice between bosses: "The swarm follows your swaps. Lead it into the water."

**Keep it if** you swapped somewhere because of where the swarm would go. **Drop it if** you had to read about it to know that it follows you, or if the
detour to the water felt like a chore.

## Round 6, the Veil Tyrant: dark curtains (29 December 2026)

Lab switch `curtain`, off. **The rule:** while Void Verdict charges, the Tyrant hides and two curtains fall over two columns with two or three
hero pieces behind them; swap each hero sideways out of the dark to stop him, or they are struck and silenced.

- It is a different action from the other three bosses: clear squares, swap across a line, lead with your swaps, and here move your heroes.
- The board can always answer it. Every hero behind a curtain starts one step from an open column, with at most three to bring out in four moves.
- Matching a hero in the dark does not free them. They fall back in behind the same curtain. This is what takes the luck out.
- Coming out needs no match, but costs the move. So it pays: the hero gets a quarter of a full bar, once each time. A swap that also makes a match is better still.
- Each hero left in the dark loses 70% of full health and is silenced. It replaces Boss counter, his board pieces, and stopping the mega with damage.

Big attacks stopped, by a bot that goes for the answer, one that ignores it, and one that swaps at random:

| Rule | Goes for it | Ignores it | Random | Moves that are hero steps while it charges (going for it, ignoring it) |
|---|---|---|---|---|
| Dark curtains, 300 fights | 87% | 33% | 4% | 56%, 29% |
| Tyrant today, with Boss counter, 100 fights | 83% | 82% | 31% | 8%, 9% |

Tried and dropped, 100 fights each:

- **Darkness over the bottom two rows:** 65% against 39%. Gems fall down into it, so heroes slide back in for no reason the player gave. A bottom row alone: 91% against 70%, luck.
- **Darkness over both side columns, a matched hero counts as out:** 78% against 38%. It passed, but a match freed heroes by accident.
- **Two curtains, a matched hero counts as out:** 98% against 95%. All luck.
- **He hides on one square and only a blast finds him:** 86% against 70%. The nicest action, but blasts go off all the time, so he was found by accident.

**The doubt, written down before anyone plays it.** More than half the moves of the bot that goes for it are steps without a match, more than the
43% that shelved the fires. The charge, the light and the arrows are there to make a step feel like a rescue. **Drop it if** it feels like fetching.

## The plain move feels better (29 December 2026)

Swap, match, fall, land: nearly every second of the game. Filmed at 60 pictures a second with `MoveClips` (PlayMode category `Moves`), looks only.

| Moment | Weakness on film | Now |
|---|---|---|
| Touching a gem | Nothing happened until the swap | **It lifts on the next frame**, and stays lifted when picked with a tap |
| Swap and match | The swapped gem burst in its new cell before it had moved | **It slides in, then the match bursts** (0.07 s later) and pushes its neighbours a little |
| Long fall | Gems dropped through the burst in one block, and three cells landed like one | **They hang, drop one after another from the bottom, and land harder the further they fell.** The gem underneath gives a little |
| Refused swap | None: the bump and the red ring read well | Same, plus the lift |
| Match of four | None: already loud enough | Its new blast waits for the burst |
| Hit on the boss | He hardly moves, and the same for a three as for a four | Done the same day: next section |

- **No move takes longer.** The next swap opens after 21 frames for one link and 41 for two, as before, and `MoveClips` fails if that grows.
  The wait, the hang and the stagger are cut short when the last gem would not land inside the rules step.
- The light to the hero leaves with the burst and lands when it always did. A swap that sets off a blast, a fusion or a cast does not wait.
- Fast effects shorten the wait. Reduced motion has no push, and the resting gem does not give.
- A gem sliding right or down is no longer cut off by the tile it leaves.
- Numbers are in `BoardFxTuning`: "The gem under the finger", "The swapped gem arrives" and "Falls have weight".
- **Tried and dropped:** a gem that goes along with the finger. A swipe swaps as soon as the drag starts, so it was never seen. The setting
  for a longer swipe (`HeroesFeel.dragCells`) never had any effect and is gone; swipes feel as before.

**Drop a part if** the wait before the burst feels like lag on a phone (`arrive` to 0), or the one-by-one drop reads as slow (`stagger` to 0).

## The boss takes a plain hit (29 December 2026)

On film no boss moved when a plain match landed, and a five looked like a three. Now each one takes it his own way, a four harder than a three
and a five harder than a four. Films: `BossHitClips` (PlayMode category `BossHits`). Looks only; no move takes longer.

| Boss | What a plain match does to him |
|---|---|
| Hollow Colossus | Pushed down and back, stays there a moment, comes up slowly; chips of bark drop |
| Rime Warden | Rings: quick small swings that die away; chips of ice fly |
| Veil Tyrant | The robe swings under a crown that stays nearly still |
| Cinder Swarm | Moths fly out and gather again, 6 for a three and 17 for a five; the cloud opens and closes |

- **The order of loudness holds:** three, four, five, special, spell. `PlainHitPlay` measures it on every boss and fails if a step is missing.
  A special's own hit used to land as softly as a three, so it now has a step of its own above the five.
- Hidden behind his curtains the Tyrant sways in the dark and nothing shows him. With the Swarm loose over the board no second flock leaves the cloud.
  A boss who is dazed or ready to strike takes three quarters of the motion, one in the middle of a strike a fifth, a fallen one none.
- Reduced motion: one small lean, no swinging. Fast effects: the same motion, a third quicker.
- Sparks fly off the place where the shot lands, more and faster for a bigger match. They were always sent, but never left the spot:
  `FxBurst.drag` grows with the speed in pixels a second, so the 0.08 of `Fx.Sparks` stops a spark within a frame. This hit now sends them without drag.
- Numbers are in `PlainHitTuning`.

**Drop a part if** a boss who moves on every match gets tiring in a long chain (`weight` down).

## Sparks that stood still now fly (29 December 2026)

The brake from the section above sat all over the effects: sparks, leaves, drops and smoke were sent and stopped within a frame. Each place was
filmed and got one of three answers. Films: `SparkClips` (PlayMode category `Sparks`) plus the clips that were already there. Looks only.

| Answer | Where |
|---|---|
| **Flies and settles** | Match of four and five, blasts, fusions, prism, the L bolt, a ready spell, the thorn; nearly every cast; dust under heroes; the hits on Swarm and Colossus; the Warden's entry and his snow |
| **Gone, the painted sheet says it** | The middle of a plain match of three, the sparks behind the chain number (its painted burst stays), Vessa's kiln smoke, the smoke over a fallen boss, bark dust, the Swarm's strike sparks, the Warden's flakes on death, frost and Whiteout |
| **Left alone** | Ione's prop, a hero's strike on a plain match, small smokes and breath, everything that only shows without its painted sheet, the Tyrant's curtain, and four that no film reaches: Pyra's fan, the Stoke jump, the healing foam on a blow, the Swarm's mega break |

- **The one that was a bug to look at:** the smoke of a dying boss could not spread, so it hung over him as a black ball.
- `FxBurst.Settle(k)` is the opt-in. The speed dies evenly, so a spark gets about speed / `k` pixels far, and gravity still pulls it. `drag` is unchanged
  for whoever does not ask. With Reduced motion a burst that settles sends half as many.
- A plain match sends less than before. No move takes longer: 21 frames for one link and 41 for two.
- Numbers are the `...Settle` fields in `BoardLookTuning`, `BoardFxTuning`, `HeroesFxTuning` and `ElementFxTuning`; the casts and bosses keep theirs in the call.

**Drop a part if** the board gets restless in a long chain: raise `fourSettle` and `fiveSettle`, and the sparks stay closer.

## Today's fight (29 December 2026)

The daily was one small button that started a run of three without a word and remembered nothing. Now every date is one boss with his own board
rule and five given heroes, the same on every phone, and it has a page of its own. It answers "why fight the same boss again tomorrow" with
another team, and it is the first place to try a hero you have not won.

| Part | What it does |
|---|---|
| Page | The date, the boss with his question, the best of today, the five heroes with what they do (a tap opens their page), Fight. A hero to come says "Not yours yet" |
| Way in | A slim card with the boss's face: beside the star line of the journey, and above the bosses in Free play, from the fight on where the journey lets you pick a team (chapter 1, fight 6) |
| After the fight | Compared with the best of today, then again or back to the page. No journey stars, no heroes, no Free play bests or feats |
| Leaving | Pause leads back to the page it was opened from. That try ends and is not counted; the next one has the same board |
| Midnight | A fight counts for the day it was started on. Every page turns to the new fight by itself |

- **What decides it:** the date and `DailyTuning`, nothing the player has set (`Data/DailyRecipe.cs`). Two days running share neither the boss nor a hero:
  every other day rolls freely and the days between avoid both neighbours. Team power is 10 to 14. The board is the same on every try, on purpose.
- **What is kept:** the best of one day (`heroes.daily`), nothing older. A fight of an earlier day than the saved one (a clock turned back) is not saved, and an
  update that changes the day's boss, team, health or damage starts that day clean. No streak, no reward, no countdown, nothing lost for a day missed.
- **Phones with different versions** get different fights once a new hero is offered or `DailyTuning` changes.
- **Since 30 December** it has Wounded heroes with 20% harder hits: 91% won in 27 moves, three stars in 50% of the wins. Before that:
- **Bots,** 60 dates from 30 December, 40 boards each: 89% won in 26 moves, 31 of 60 days between 65 and 95%, 26 above it and 3 below
  (47 to 63%): the given team sways a day more than the boss does. The health and hits of the bosses for this fight alone are in `DailyTuning.bosses`;
  `dmg` is the one to turn next. `dotnet jb.dll 40 daily 2026-12-30 60` in `Tools/journeybots` runs it again.

**Drop it if** nobody opens it a second day, or the card on the journey page pulls new players off the path: then keep the one in Free play only.
