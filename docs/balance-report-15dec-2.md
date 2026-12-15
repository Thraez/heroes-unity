# Second balance round, 15 Dec

With the owner's team (one Rare of every colour) a good player needs 38 to 41 moves a boss, up from 26 to 31. The target was
35 to 50. Chains are as long as before. Every hero now casts about twice a fight, where it was about once. Beginners win 57
to 72% of single fights.

The round had two passes. The first made fights longer. The second doubled the casts and made the bosses gentler.

## Method

All fights ran on the C# rules outside Unity, with the default Lab switches. "Before" is commit 7953d71: the loop fix is
in, none of the numbers below are. Moves count won fights only. The numbers behind the final tables are the ones in commit
809d57f.

- **Player** is the new bot (`Logic/Bots/PlayerBot.cs`). It tries every swap on 8 copies of the fight with made-up
  refills, so it plans for likely chains but cannot see the gems that will really fall. It stands for a good player.
- **Careful** and **Careless** are the old bots, unchanged.
- The table called "The owner's team" in `Heroes.Editor.BalanceMenu.WriteReport` now runs all three bots, at 20 fights a
  row. The tables here used a separate script with more fights, so expect that report to be noisier.

The final numbers were checked on fights the tuning never saw, except the table of every hero. Win rates from 400 fights can
be off by about 5 points, from 250 by 6. Every claim about a person rests on the bot being like one.

## Does the bot play like the owner?

Owner's numbers against 300 bot fights a boss on the rules of build 3 (a3dac09). The last two columns are the share of
bot fights that were at least as fast as the owner.

| Boss | Owner | Bot, pieces off: median (10% to 90%) | Bot, pieces on: median | As fast, pieces off | As fast, pieces on |
|---|---|---|---|---|---|
| Hollow Colossus | 6 | 30 (20 to 46) | 15 | 0.3% or less | 2% |
| Rime Warden | 25 | 26 (18 to 36) | 14 | 44% | 98% |
| Veil Tyrant | 16 | 28 (18 to 40) | 15 | 6% | 64% |
| Cinder Swarm | 23 | 26 (17 to 36) | 14 | 40% | 99% |

Hero pieces **off** fits best: with them on, the owner would have been oddly slow on Rime and Cinder. The save on this PC
also has no hero pieces entry. "Swap places" moves the bot by a move or less, so these numbers cannot tell whether it was on.

The fit is partial. Two fights match well, the Veil was a fast one, and the bot does not explain 6 moves on the Colossus.
That may have been a very lucky chain or the endless-line bug, which the bot also hit once in 300 fights there. The owner's
numbers are saved bests, so they should sit on the fast side anyway.

## Why fights were short

Most damage comes from links 1 to 4 of a chain. Links 6 and up give about 6%. What made chains win fights was the charge:
each link also multiplied the charge it gave, so a chain paid for the next round of casts. On their own, flat charge added
about 3 to 4 moves, Vessa at 20x added less than 1, and slower growth after link 5 added about 1 or less.

Flat charge starts at link 2, so it reaches further than only the late links. A milder version, charge capped at 1.3 times,
added 2 moves on the Colossus and almost nothing on the other three.

The rule changes were not enough by themselves. Boss health gives 7 to 9 of the 12 to 15 moves gained on Rime, Veil and
Cinder, and 4 of the 14 on the Colossus.

## First pass: longer fights

Some of these numbers moved again in the second pass, below.

Average moves for the player bot, 400 fights a cell. Changes add up from top to bottom.

| Change | Colossus | Rime | Veil | Cinder |
|---|---|---|---|---|
| Before | 32.3 | 27.6 | 29.5 | 26.4 |
| Vessa's Kiln Burst 28x to 20x | 32.4 | 28.1 | 29.9 | 26.9 |
| Mirel's Undertow hit 12x to 6x | 33.1 | 28.2 | 30.2 | 27.3 |
| Wren's banish 6 swaps to 3 | 35.8 | 28.9 | 30.5 | 28.2 |
| A chain no longer multiplies charge | 40.8 | 31.5 | 33.5 | 31.1 |
| Chain damage +15% a link to link 5, then +5% | 41.3 | 31.7 | 33.8 | 31.4 |
| Boss health, single fights | 45.5 | 40.8 | 40.4 | 40.0 |
| Boss damage, single fights | 46.3 | 42.1 | 40.4 | 41.3 |

Pyra's Stoke hit and Ione's Night Cut came down too.

In Hero pieces mode, Vessa's Anvil leaves a blast once per boss attack. Before, it could do so every time she was matched.

Two rules fixes came first. A line of waiting specials leaves no new special, so it runs out. No single move resolves for
more than 80 steps. The longest chain in any table here is 23.

## Second pass: twice the casts, gentler bosses

**Bars are about 60% of what they were, and each cast gives about half.** Halving the bars gave more casts than asked for and
fights of 33 moves. The order between heroes and rarities is kept.

| Hero | Bar | Each cast |
|---|---|---|
| Pyra | 14 to 9 | hit 4x to 2x, burn 24x to 12x |
| Vessa | 16 to 10 | hit 20x to 10x |
| Brann | 17 to 11 | hit 14x to 7x, fallen back at 70% to 45%, heal 40% to 20% |
| Pell | 14 to 9 | hit 16x to 8x |
| Mirel | 16 to 10 | hit 6x to 4x, heal 10% to 5%, 3% to 2% a gem, 10 gems to 8 |
| Oska | 16 to 10 | hit 4x to 2x, 4x to 2x a gem |
| Moss | 14 to 9 | hit 10x to 5x; still fills 30% of each bar, and bars are smaller |
| Thorne | 16 to 10 | hit 12x to 6x, shield 65 to 32 |
| Lio | 18 to 11 | hit 4x to 2x, turns at most 5 gems, was all of them |
| Dawn | 14 to 9 | hit 12x to 6x, boss waits 2 moves to 1 |
| Sola | 16 to 10 | hit 12x to 6x, Rush 8 s to 4 s |
| Garro | 17 to 11 | hit 6x to 3x, blasts 3 to 2 |
| Orrin | 16 to 10 | hit 10x to 6x, shield 80 to 40 |
| Vey | 14 to 9 | hit 10x to 5x, mark 4 moves to 2 |
| Wren | 16 to 10 | hit 8x to 4x, banish 3 swaps to 2 |
| Ione | 17 to 11 | hit 18x to 9x, up to 45x to 22x more |
| Quill | 15 to 9.5 | hit 12x to 6x |

A match of 5 hits for 3x, so Vessa's 10x is worth more than three of them. The old abilities in the Lab got the same cut.

**What goes with it:**

- One cast fills 5% of the Daze meter, was 10%. The boss is dazed about as often as before: 1.3 to 2.3 times a fight, was 1.4
  to 2.0. Half of all dazes come 10 or more moves after the last one, so casts do not chain them.
- The team-up finisher hits for 2x, was 4x. A cracked shell and Watering give 1 charge, was 2. Hero pieces side by side give
  0.5, was 1. The two "wants" that give a fixed charge give 0.6 and 0.9, were 1 and 1.5. In the mode where only pieces charge,
  a match through a piece fills a fifth of the bar, was an eighth.
- The damage needed to break a mega is unchanged. Asking for 20% more did nothing for a good player and cost a beginner up to
  6 points of win rate. Fewer megas land now: 0.3 to 0.8 a fight, was 0.7 to 1.2.

**Bosses.** Twice as many shields, heals and Rushes already helped beginners. Hits now start lower and grow 3% with every
attack, was 0.5 to 0.8%. A quick fight stays safe and a slow one gets dangerous. Health went up a little, 3 to 8%, because the
cheaper casts still made fights 2 to 4 moves shorter. That part is not paid for in the abilities.

| Boss | Health, single | Damage, single | Health, run | Star target |
|---|---|---|---|---|
| Hollow Colossus | 9500 to 10800 | 2.3 to 2.4 | 12000 to 11000 | 70 to 40 |
| Rime Warden | 6400 to 9000 | 3 to 2.9 | 16500 to 14500 | 62 to 38 |
| Veil Tyrant | 6700 to 9500 | 2.4 to 1.95 | 18400 to 16000 | 67 to 40 |
| Cinder Swarm | 7000 to 10000 | 1.7 to 1.65 | not in the run | 55 to 39 |

"From" is the start of the round. Between the passes the damage was 2.6, 4.2, 2.4 and 2.2. The Veil's drain takes 20% of every
bar, was 30%. Damage in the run is 1.4x (`RunDmg`): 1 at the start, 2 after the first pass. The run's star target is 155
moves, was 290.

## The owner's team, before and after

400 fights a cell. Lowest health is the least the whole team had at any time, in the median fight.

| Boss | Bot | Win | Moves, median | Moves, 10% to 90% | Lowest health | Casts per hero |
|---|---|---|---|---|---|---|
| Colossus | Player | 100% to 100% | 31 to 41 | 20-48 to 27-58 | 81% to 83% | 1.2 to 2.4 |
| | Careful | 99% to 100% | 49 to 56 | 30-88 to 38-96 | 67% to 69% | 1.4 to 2.6 |
| | Careless | 84% to 72% | 84 to 99 | 51-131 to 60-142 | 43% to 44% | 1.7 to 3.1 |
| Rime | Player | 100% to 99% | 27 to 38 | 18-37 to 25-52 | 73% to 80% | 0.9 to 2.1 |
| | Careful | 96% to 93% | 40 to 51 | 26-61 to 37-72 | 51% to 63% | 0.9 to 2.1 |
| | Careless | 78% to 57% | 61 to 78 | 38-83 to 56-113 | 26% to 15% | 0.9 to 2.2 |
| Veil | Player | 100% to 100% | 28 to 38 | 18-42 to 26-53 | 88% to 89% | 0.7 to 1.9 |
| | Careful | 98% to 98% | 47 to 55 | 28-71 to 38-76 | 68% to 83% | 0.5 to 1.9 |
| | Careless | 64% to 57% | 70 to 90 | 42-96 to 66-118 | 25% to 16% | 0.4 to 1.6 |
| Cinder | Player | 100% to 100% | 26 to 39 | 18-36 to 29-51 | 71% to 70% | 0.9 to 2.3 |
| | Careful | 98% to 99% | 37 to 52 | 26-52 to 38-66 | 56% to 60% | 1.0 to 2.3 |
| | Careless | 71% to 57% | 57 to 79 | 37-92 to 59-99 | 14% to 24% | 0.9 to 2.3 |

After the first pass alone the careless bot won 62%, 25%, 21% and 12%.

**Share of damage and casts per fight, player bot, before to after:**

| Hero | Colossus | Rime | Veil | Cinder | Casts per fight |
|---|---|---|---|---|---|
| Vessa | 40% to 36% | 22% to 20% | 28% to 25% | 30% to 26% | 0.8-1.1 to 2.0-2.4 |
| Mirel | 14% to 13% | 19% to 18% | 17% to 17% | 27% to 27% | 0.7-1.3 to 1.9-2.6 |
| Thorne | 17% to 18% | 27% to 28% | 16% to 17% | 12% to 14% | 0.6-1.3 to 1.9-2.5 |
| Sola | 18% to 19% | 18% to 19% | 17% to 18% | 18% to 19% | 0.6-1.3 to 1.9-2.5 |
| Wren | 12% to 14% | 14% to 15% | 22% to 22% | 13% to 14% | 0.6-1.0 to 1.6-2.0 |

Wren on the Veil (1.6) and on Rime (1.7) is the only one under 1.8: her own colour is gone after each cast.

**Stars.** The third star needs a win inside the target, the second a win with nobody falling. Share of wins with all three:

| Bot | Colossus | Rime | Veil | Cinder | Run of three |
|---|---|---|---|---|---|
| Player | 50% | 53% | 58% | 54% | 66% |
| Careful | 14% | 14% | 16% | 11% | 5% |

In the run no target fits both bots: half for the good one is 147 moves, a tenth for the careful one about 165.

## Other teams

Player bot, 150 fights a cell, single fights. Average moves before to after, then the win rate after.

| Team | Colossus | Rime | Veil | Cinder |
|---|---|---|---|---|
| Pyra, Pell, Moss, Dawn, Vey (Commons) | 28.8 to 36.7, 99% | 24.4 to 36.8, 98% | 25.0 to 34.0, 100% | 22.6 to 33.3, 100% |
| Brann, Pell, Thorne, Garro, Vey | 33.5 to 42.0, 100% | 27.4 to 37.5, 100% | 28.9 to 36.4, 100% | 26.8 to 38.2, 100% |
| Vessa, Pell, Moss, Garro, Ione | 26.2 to 35.4, 100% | 22.7 to 34.2, 100% | 24.9 to 31.5, 100% | 22.0 to 31.7, 99% |
| Pyra, Oska, Lio, Orrin, Quill | 34.3 to 39.7, 92% | 27.2 to 39.4, 94% | 27.8 to 36.7, 100% | 26.2 to 37.2, 94% |
| Vessa, Mirel, Thorne, Orrin, Ione | 39.9 to 49.7, 100% | 28.4 to 44.3, 100% | 29.1 to 40.2, 100% | 27.6 to 45.0, 98% |

The Commons and the Vessa, Pell, Moss, Garro, Ione team stay a little under 35 moves on two and three bosses. Both have Moss
and Pell, the two fastest heroes to play with.

**Every hero**, over 43 mixed teams and 688 fights before and after (6 copies a swap). Team win rate was 100% before. These
teams are not all sensible ones. After the round they win 100% on three bosses and 93% on Cinder.

| Hero | Damage share | Casts per fight | Team win rate after |
|---|---|---|---|
| Pyra | 25% to 25% | 1.0 to 2.2 | 97% |
| Vessa | 29% to 26% | 0.9 to 2.3 | 99% |
| Brann | 23% to 24% | 0.9 to 2.3 | 100% |
| Pell | 21% to 21% | 1.0 to 2.4 | 98% |
| Mirel | 19% to 18% | 0.9 to 2.3 | 99% |
| Oska | 21% to 25% | 0.7 to 1.9 | 97% |
| Moss | 16% to 17% | 1.0 to 2.3 | 99% |
| Thorne | 18% to 18% | 1.0 to 2.2 | 99% |
| Lio | 16% to 18% | 0.7 to 1.7 | 95% |
| Dawn | 17% to 17% | 1.0 to 2.4 | 97% |
| Sola | 16% to 16% | 0.8 to 1.8 | 99% |
| Garro | 17% to 17% | 0.9 to 1.9 | 99% |
| Orrin | 15% to 16% | 0.9 to 2.2 | 99% |
| Vey | 22% to 21% | 1.0 to 2.1 | 97% |
| Wren | 16% to 15% | 0.9 to 1.8 | 100% |
| Ione | 29% to 27% | 0.7 to 1.7 | 99% |
| Quill | 18% to 19% | 0.9 to 2.1 | 97% |

## Run of three

| Team and bot | Fights after | Win | Moves, average | Lowest health |
|---|---|---|---|---|
| Owner's team, player | 200 | 100% to 100% | 121.6 to 148.4 | 90% to 90% |
| Owner's team, careful | 400 | 100% to 99% | 176.5 to 192.5 | 86% to 82% |
| Owner's team, careless | 400 | 85% to 47% | 333.3 to 330.0 | 67% to 0% |
| Pyra, Oska, Lio, Orrin, Quill, player | 250 | not run, 82% | not run, 150.6 | not run, 40% |

"Before" is 150 fights. The fragile team was at 63% after the first pass. The aims pull against each other: the careless bot
should win 35 to 45% and the fragile team 75% or more. Two batches of 400 gave the careless bot 46% and 47%, two of 250 gave
the fragile team 76% and 82%. Growing hits did most of the work, since the careless bot sits through about 25 attacks a boss and
the fragile team 15. The other four teams win 99 to 100%, in 126 to 176 moves.

Each hero casts 8 to 10 times in a run.

## Hero pieces and other switches

Owner's team, player bot, 150 fights a cell (400 for "off", 200 for "off" in the run). Average moves after the round.

| Switches | Colossus | Rime | Veil | Cinder | Run of three |
|---|---|---|---|---|---|
| Hero pieces off | 42.1 | 38.9 | 39.1 | 39.4 | 148.4 |
| Hero pieces on (arrive after the first cast) | 37.3 | 33.5 | 34.9 | 33.2 | 115.6 |
| Hero pieces on, start on the board | 29.4 | 27.2 | 26.6 | 27.1 | 110.4 |
| Hero pieces on, a piece charges only its hero | 41.9 | 38.9 | 40.0 | 38.7 | not run |
| Swap places | 41.7 | 38.5 | 38.5 | 39.0 | not run |
| Banish only blocks new gems | 48.0 | 43.7 | 42.0 | 43.0 | not run |

With pieces on, single fights are 11 to 16% shorter and the run 22%, all inside the aim of 25%. Pieces arrive sooner now,
because the first cast does. Starting them on the board makes fights 26 to 32% shorter, so that switch is not balanced.

## Decisions

Made on 15 Dec, after the first pass.

1. A good player almost never losing a single fight is fine.
2. Bosses are gentler for a beginner, through lower damage and not lower health.
3. Star targets are tight: a good player gets all three stars in about half the wins.
4. Every hero casts about twice a fight, and each cast gives about half.
5. Damage in the run comes down toward 1.5x. It is 1.4x.
6. Ione's share, 27% across mixed teams, is fine for a Legendary.

`ChainGrowTo`, `ChainLateGain`, `ChainChargeMax` and `RunDmg` are now in `RulesTuning`, with the Daze share of a cast and the
shell's charge. The Echo boost says "Chain damage grows twice as fast", which holds for every link.

## Writing the assets, in Unity

1. `Heroes.Editor.HeroesDataMenu.BuildAll`: heroes, bosses, settings.
2. `Heroes.Editor.HeroesDataMenu.ResetRulesTuning`: new in this round. `BuildAll` keeps an existing `RulesTuning.asset`.
3. `Heroes.Editor.AbilitySetsMenu.UseNew`: Wren. `BuildAll` skips her ability, because her asset was edited by hand.
4. `Heroes.Editor.BalanceMenu.PrintFingerprints`, then the EditMode tests.

`BuildAll` also makes every tuning asset that is missing: `MenuTuning`, `HeroBandTuning`, `BloomTuning`, `HeroPieceTuning`,
`StokeTuning`, `SurgeTuning` and `SwellTuning` in `Resources/Tuning`. This round needs none of them. `MenuTuning` is left out on purpose.
