# Second balance round, 15 Dec

With the owner's team (one Rare of every colour) a good player now needs 40 to 43 moves a boss, up from 26 to 31. The
target was 35 to 50. Chains are as long as before. A good player still rarely loses: 0 to 6% of single fights. A careless
one loses most fights on three of the four bosses.

## Method

All fights ran on the C# rules outside Unity, with the default Lab switches. "Before" is commit 7953d71: the loop fix is
in, none of the numbers below are. Moves count won fights only.

- **Player** is the new bot (`Logic/Bots/PlayerBot.cs`). It tries every swap on 8 copies of the fight with made-up
  refills, so it plans for likely chains but cannot see the gems that will really fall. It stands for a good player.
- **Careful** and **Careless** are the old bots, unchanged.
- The table called "The owner's team" in `Heroes.Editor.BalanceMenu.WriteReport` now runs all three bots, at 20 fights a
  row. The tables here used a separate script with more fights, so expect that report to be noisier.

The numbers were tuned and measured on overlapping seeds. Every claim about a person rests on the bot being like one.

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

## Each change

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

| Boss | Health, single | Damage, single | Health, run of three |
|---|---|---|---|
| Hollow Colossus | 9500 to 10500 | 2.3 to 2.6 | 12000 to 11000 |
| Rime Warden | 6400 to 8500 | 3 to 4.2 | 16500 to 14500 |
| Veil Tyrant | 6700 to 8800 | 2.4, unchanged | 18400 to 16000 |
| Cinder Swarm | 7000 to 9500 | 1.7 to 2.2 | not in the run |

Bosses in the run of three also hit twice as hard as before (`Data.RunDmg`).

Two heroes outside the owner's team changed as well. Pyra's Stoke hits for 4x at the cast, was 6x; her cap on extra burn
moves stays at 2, since a cap of 1 made no clear difference. Ione's Night Cut grows by up to 45x, was 60x.

In Hero pieces mode, Vessa's Anvil leaves a blast once per boss attack. Before, it could do so every time she was matched.

Two rules fixes came first. A line of waiting specials leaves no new special, so it runs out. No single move resolves for
more than 80 steps. The longest chain in any table here is 22.

## The owner's team, before and after

400 fights a cell. Lowest health is the least the whole team had at any time, in the median fight.

| Boss | Bot | Win | Moves, median | Moves, 10% to 90% | Lowest health |
|---|---|---|---|---|---|
| Colossus | Player | 100% to 100% | 31 to 43 | 20-48 to 30-68 | 81% to 68% |
| | Careful | 99% to 91% | 49 to 67 | 30-88 to 46-111 | 67% to 53% |
| | Careless | 84% to 62% | 84 to 118 | 51-131 to 75-156 | 43% to 23% |
| Rime | Player | 100% to 94% | 27 to 41 | 18-37 to 27-58 | 73% to 53% |
| | Careful | 96% to 64% | 40 to 62 | 26-61 to 41-88 | 51% to 21% |
| | Careless | 78% to 25% | 61 to 91 | 38-83 to 60-141 | 26% to 0% |
| Veil | Player | 100% to 100% | 28 to 40 | 18-42 to 24-57 | 88% to 80% |
| | Careful | 98% to 80% | 47 to 66 | 28-71 to 43-93 | 68% to 49% |
| | Careless | 64% to 21% | 70 to 89 | 42-96 to 55-121 | 25% to 0% |
| Cinder | Player | 100% to 96% | 26 to 41 | 18-36 to 29-55 | 71% to 48% |
| | Careful | 98% to 61% | 37 to 56 | 26-52 to 38-83 | 56% to 21% |
| | Careless | 71% to 12% | 57 to 77 | 37-92 to 58-115 | 14% to 0% |

**Share of damage and casts per fight, player bot, before to after:**

| Hero | Colossus | Rime | Veil | Cinder | Casts per fight |
|---|---|---|---|---|---|
| Vessa | 40% to 34% | 22% to 19% | 28% to 24% | 30% to 25% | 0.8-1.1 to 0.8-1.2 |
| Mirel | 14% to 13% | 19% to 17% | 17% to 17% | 27% to 26% | 0.7-1.3 to 0.8-1.5 |
| Thorne | 17% to 19% | 27% to 31% | 16% to 17% | 12% to 14% | 0.6-1.3 to 0.8-1.6 |
| Sola | 18% to 19% | 18% to 18% | 17% to 18% | 18% to 19% | 0.6-1.3 to 0.8-1.4 |
| Wren | 12% to 15% | 14% to 15% | 22% to 24% | 13% to 15% | 0.6-1.0 to 0.8-1.2 |

Vessa still leads on the Colossus, where her colour is strong. Elsewhere the boss's weakness decides who leads.

## Other teams

Player bot, 150 fights a cell, single fights. Average moves before to after, then the win rate after.

| Team | Colossus | Rime | Veil | Cinder |
|---|---|---|---|---|
| Pyra, Pell, Moss, Dawn, Vey (Commons) | 28.8 to 36.8, 99% | 24.4 to 32.9, 90% | 25.0 to 32.0, 100% | 22.6 to 32.2, 91% |
| Brann, Pell, Thorne, Garro, Vey | 33.5 to 42.2, 100% | 27.4 to 40.1, 99% | 28.9 to 37.5, 100% | 26.8 to 36.3, 99% |
| Vessa, Pell, Moss, Garro, Ione | 26.2 to 33.4, 100% | 22.7 to 31.7, 95% | 24.9 to 32.2, 99% | 22.0 to 30.1, 95% |
| Pyra, Oska, Lio, Orrin, Quill | 34.3 to 41.0, 92% | 27.2 to 35.3, 85% | 27.8 to 38.6, 100% | 26.2 to 35.1, 85% |
| Vessa, Mirel, Thorne, Orrin, Ione | 39.9 to 48.1, 100% | 28.4 to 40.7, 97% | 29.1 to 40.4, 100% | 27.6 to 41.8, 99% |

The Commons team stays under 35 moves on three bosses, and Vessa, Pell, Moss, Garro, Ione on all four.

**Every hero**, over 43 mixed teams and 688 fights before and after (6 copies a swap). Team win rate was 100% before. These
teams are not all sensible ones. After the round they win 98% on the Colossus, 100% on Rime and the Veil, and 78% on Cinder.

| Hero | Damage share | Casts per fight | Team win rate after |
|---|---|---|---|
| Pyra | 25% to 23% | 1.0 to 1.0 | 92% |
| Vessa | 29% to 24% | 0.9 to 0.9 | 93% |
| Brann | 23% to 24% | 0.9 to 1.2 | 99% |
| Pell | 21% to 21% | 1.0 to 1.2 | 96% |
| Mirel | 19% to 17% | 0.9 to 1.0 | 95% |
| Oska | 21% to 24% | 0.7 to 0.8 | 91% |
| Moss | 16% to 17% | 1.0 to 1.2 | 95% |
| Thorne | 18% to 20% | 1.0 to 1.2 | 95% |
| Lio | 16% to 18% | 0.7 to 0.8 | 91% |
| Dawn | 17% to 18% | 1.0 to 1.2 | 92% |
| Sola | 16% to 16% | 0.8 to 0.9 | 95% |
| Garro | 17% to 17% | 0.9 to 1.0 | 94% |
| Orrin | 15% to 16% | 0.9 to 1.0 | 97% |
| Vey | 22% to 22% | 1.0 to 1.0 | 93% |
| Wren | 16% to 16% | 0.9 to 0.9 | 96% |
| Ione | 29% to 28% | 0.7 to 0.8 | 93% |
| Quill | 18% to 18% | 0.9 to 1.1 | 94% |

Ione is now the top damage dealer. Her cut to 45x barely moved her share.

## Run of three

| Team and bot | Fights | Win | Moves, average | Lowest health |
|---|---|---|---|---|
| Owner's team, player | 150 | 100% to 100% | 121.6 to 152.7 | 90% to 76% |
| Owner's team, careful | 150 | 100% to 93% | 176.5 to 211.2 | 86% to 62% |
| Owner's team, careless | 150 | 85% to 20% | 333.3 to 350.8 | 67% to 0% |

Other teams after the round, player bot, 100 fights each: Commons 96% in 129.8 moves; Brann's team 100% in 151.2; Vessa,
Pell, Moss, Garro, Ione 99% in 123.2; Vessa, Mirel, Thorne, Orrin, Ione 100% in 174.7. Pyra, Oska, Lio, Orrin, Quill win only
**63%**, in 153.6. That team has the least safety, and the doubled boss damage in the run hits it hardest.

## Hero pieces and other switches

Owner's team, player bot, 150 fights a cell (400 for "off", 100 for pieces in the run). Average moves after the round.

| Switches | Colossus | Rime | Veil | Cinder | Run of three |
|---|---|---|---|---|---|
| Hero pieces off | 46.3 | 42.1 | 40.4 | 41.3 | 152.7 |
| Hero pieces on (arrive after the first cast) | 41.7 | 40.1 | 40.1 | 38.9 | 112.6 |
| Hero pieces on, start on the board | 26.4 | 26.4 | 24.9 | 25.0 | 98.1 |
| Hero pieces on, a piece charges only its hero | 43.6 | 41.4 | 40.8 | 38.9 | not run |
| Swap places | 49.1 | 44.1 | 42.1 | 40.5 | not run |
| Banish only blocks new gems | 48.7 | 45.3 | 42.4 | 44.7 | not run |

Single fights with pieces are within 10% of the mode off, inside the aim of 25%. The run of three is 26% shorter, just
outside it: pieces stay for the second and third boss. Starting them on the board makes single fights 37 to 43% shorter, so
that switch is for fun and is not balanced. Anvil was the strongest power in the run: without it, 80 runs took 131 moves
against 88. Its new limit brought the run to about 113.

Wren keeps the Eclipse that clears her colour. With 3 swaps it is worth 2 to 3 moves a fight over the softer version.

## Left over

`ChainGrowTo`, `ChainLateGain`, `ChainChargeMax` and `RunDmg` are plain numbers but live only in `Logic/Data.cs`. The project
keeps such numbers in data assets; adding them to `RulesTuning` needs its asset rebuilt in the same step, inside Unity.

The Echo boost (Lab switch `boosts`) still says "+30% a step instead of +15%". That is right up to link 5; after that it is
10% instead of 5%. The text also lives in `Resources/RulesTuning.asset`, which `BuildAll` does not refresh, so change both
together in Unity.

## Questions for the owner

1. **Is a good player losing often enough?** Losing 4 to 6% on Rime and Cinder is a small risk. More boss damage raises it,
   but the careful bot already loses 36 to 39% there.
2. **Are the bosses too hard for a beginner?** The careless bot loses 38% on the Colossus, 75% on Rime, 79% on the Veil,
   88% on Cinder and 80% of runs. That is more than a fair share. An easy mode may fit better than softer bosses.
3. **Star targets (par) are unchanged**: 70, 62, 67 and 55 moves, and 290 for the run. A good player now beats them easily.
   Should they be tighter?
4. **Abilities go off about once per hero per fight.** Do you want them more often, with smaller hits?
5. **The run of three**: is 63% right for a fragile team, or should the doubled damage come down to 1.5 times?
6. **Ione** deals 28% of her team's damage. Is that fine for a Legendary?
