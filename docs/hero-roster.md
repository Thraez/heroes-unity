# Hero roster: audit, final kits and build order

21 December 2026. The owner asked for an audit of the heroes, the most interesting abilities, and "1 hero of each color and
each rarity, rare, epic, legendary", with Rares finished first, then Epics, then Blender effects and animations for them,
and every newer feature supported. This file is the spec. Where it differs from older docs, it wins.

## The grid

| | Ember | Tide | Grove | Sun | Dusk |
|---|---|---|---|---|---|
| Common | Pyra | Pell | Moss | Dawn | Vey |
| Rare | Vessa | Mirel | Thorne | Sola | Wren |
| Epic | **Tamsin Slowfuse** (new) | Oska | Lio | **Orrin, up from Rare** | Quill |
| Legendary | Brann | **Halda Fathombell** (new) | **Linnea Firstbloom** (new) | Garro | Ione |

Four cells are empty today. Orrin fills one: Sun has two Rares, he already has poses and art, and his kit needs work anyway.
So three new heroes are needed, one Epic and two Legendaries. Their names and looks are below, under "The three new heroes".

**A fault found on the way.** Quill and Orrin sit fourth in their colour, and without Free picks the game only offers the
first three (`Rules.NewGame`, `TeamPickScreen.HeroesOf`). A player with normal settings can never choose them. Every hero
must be pickable for its own colour. Add new heroes at the end of a colour's list, because saves and logs store the position.

## What the play logs say

Six runs of all four bosses, 18 and 20 December. Five finished, all won. Small numbers from one player, so they show taste
better than balance.

| Hero | Kit used | Finished runs | Share of team damage | Casts a run |
|---|---|---|---|---|
| Vessa | Kiln Pressure | 3 | 24% | 8 to 11 |
| Pell | Cast Net | 5 | 22% | 10 to 12 |
| Lio | Longshot | 5 | 22% | 6 to 9 |
| Garro | Sunforge | 5 | 22% | 8 to 10 |
| Quill | Reread | 2 | 15% | 4 and 4 |
| Wren | Eclipse + Afterimage | 5 | 13% | 4 to 7 |

- The owner turned on all seven new Lab options and kept them on in every run. Kiln Pressure, Cast Net, Longshot, Eclipse and
  Afterimage are proven enough to be the defaults.
- Mirel, Thorne, Sola and Oska were never fielded, so Living Wall and Dive are switched on but unplayed.
- Quill casts half as often as the others and hits least per run after Wren. He is the weakest finished kit.
- Wren's low damage is fine: she shapes the board. Her four casts in some runs are not.

## Rares, build first

Damage is in attacks, a plain match of three being 1. All old abilities stay as Lab choices.

| Hero | Main ability | Piece | Work |
|---|---|---|---|
| Vessa | Kiln Pressure | Anvil | Make it the default. Own cutscene. |
| Mirel | High Tide | Buoy | Build both. |
| Thorne | Gate Slam (was Living Wall until 29 Dec) | Bark | Built, see below. |
| Sola | Double Step | Light Feet | Build Double Step. |
| Wren | Eclipse | Afterimage | Make Afterimage the default. Bar 10 to 9 (done 22 Dec). |

Why these: each one changes which move you want. Vessa wants blasts, Mirel wants a bottom row that fits the top, Thorne makes
his own column matter, Sola lets you set up, Wren takes a colour away. Mirel's old heal counted Tide gems, which is Oska's job.
Sola's old Rush is a six second scramble, the opposite of planning; it stays in the Lab.

- **Gate Slam** (`gate`, 29 December): hits for 6 and breaks the column his own gem stands in. The standing hero above that column gets 15
  shield for each gem, on top of what is left of his last slam. Blasts and prisms in the column go off, ice and locks break, shells stay and
  do not count, as with Fathom Drop. His own gem breaks too and comes back at the next rest. While his gem is off the board, it is
  the column under his card. That is also his first cast in a fight without `hpstart`; the journey and Free play have it on, so his gem is there.
  Why: while his bar fills you decide where his gem stands and what to stack there, a blast or a hurt hero above. His piece Bark
  protects the hero above the same column, so both parts of him are about one thing. The owner on Living Wall: "i dont think i like living wall". It paid
  for matches you would have made anyway. Living Wall and Bark Ward stay in the Lab.
  Bots, 400 fights each, same seeds: Gate Slam 96.0% won in 28.4 moves, Living Wall 94.8% and 28.6, Moss in his place 95.8% and 22.6. A slam
  breaks 4.9 gems and gives 73 shield on average. With `hpstart` on, as in the game: 19.5 moves, 20.8 and 15.9, nobody under 99%.
- **High Tide** (`hightide`): hits for 5, heals the team 20%, and the bottom row moves to the top. Everything else drops one
  row, matches it makes resolve as links. Frozen gems, shells and locked columns stay where they are, and so does the rest of
  that column. Specials and hero pieces move with their gem and do not go off by moving. Never raises the fallen.
- **Buoy** (piece): when she reaches the bottom row, heals standing heroes 10%. Once a move. High Tide carrying her off the
  bottom row sets her up to do it again. Starting a fight there does not count.
- **Double Step** (`doublestep`): hits for 6. For your next 3 moves you get two swaps in each: the first does not move the boss
  clock, the anger count or any "for your next moves" timer, the second does. Both must make a match, as usual. The strip shows
  which swap is free. It does not add up with Light Feet's free step into a third free match.
- **Pell** also takes Cast Net as his default now, since it is only a data change and the owner always plays it.

### Measured, 22 December

400 fights a kit with the player bot, level 1, the default team, the owner's switches (revive, elements, break, teamup, pieces,
heropieces, wounded, counter, combo, roots, fusion). Wren's bar was still 10 in this table.

| Team | Moves to win | Win rate |
|---|---|---|
| All new kits | 31.0 | 92.5% |
| Vessa with Kiln Burst | 31.1 | 93.5% |
| Mirel with Undertow and Spring | 30.2 | 94.3% |
| Thorne with Bark Ward | 30.6 | 93.3% |
| Wren with Moth | 31.5 | 93.0% |
| Sola with Quickstep | 37.1 | 95.8% |
| Wren with a bar of 9 | 29.1 | 95.3% |
| Pell for Mirel, bar 9 | 26.7 | 96.8% |
| Pell for Mirel, bar 10 | 27.1 | 95.3% |

Wren went to 9. Pell stays at 9, because 10 hardly changes anything.

**Why Double Step is outside the 15%.** It wins in 16% fewer moves than Quickstep, but not with less play. With Wren at 9, a won fight
takes 35.5 swaps with Double Step and 36.3 with Quickstep. The count differs because the 10.1 swaps a fight made inside a Rush
count as moves and the 4.9 free swaps do not. The boss gets more turns against Double Step, 28.3 to 24.9, so it is not the
stronger kit. It does do its job: with no ability but the hit, the same team needs 35.6 moves and wins 89% instead of 95%.
Each cast leads to 2.2 used free swaps, not 3: a win or a new cast often comes before the window ends. Nothing to fix; three
moves stay.

**For round 2, the bosses.** The Rime Warden is the hardest for every kit (81 to 93% won). The Veil Tyrant never beat the bot
(100% won). Level 10 shows the same order.

## The three new heroes

Named on 22 December, in the style of Vessa Coalheart. The owner said to pick "some cool names" and go on; a name can still change
until the art is in, and in the code it is one word in the data.

| Hero | Who | What to paint |
|---|---|---|
| **Tamsin Slowfuse**, Ember, Epic | A patient bomb maker. She lights it, turns her back and counts. | Short, broad-shouldered, soot on her cheek, copper hair in a stubby braid. Long singed coat with brass timers down the front. In one hand a round iron charge with a slow, glowing fuse; the other hand holds up fingers for the count. Not Vessa: no hammer, no apron, no long loose hair. |
| **Halda Fathombell**, Tide, Legendary | A diver who walks the sea floor and comes back with things that bite. | Tall, grey-braided, calm. Bronze diving armour grown over with coral, the round helmet open, its glass glowing. A long pale eel with a lamp in its jaw coils round her shoulders: that is Fang. Not Mirel: metal and black water, no flowing robes. |
| **Linnea Firstbloom**, Grove, Legendary | Spring itself, a week early. What she touches flowers, then bursts. | Young, dark skin, moss green hair full of closed buds that open when she casts. Bare feet, a cloak of living petals, white and pink over deep green. A long branch in flower as a staff. Not Thorne: light and quick, no bark armour. |

## Epics, build second

**State, 28 December.** Oska, Lio, Orrin and Quill are finished: rules, words, effects of their own, clips judged, tests. Tamsin,
Halda and Linnea have their figures and poses, are in the menus and have finished effects, with sounds of their own (29 December). Bot, 400 fights at level 1, new kit against old: Oska 91% and 27.9 moves (91%, 27.7), Lio 91% and 25.6 (88%,
27.2), Quill 88% and 34.6 (87%, 35.1), Orrin 93% and 36.0 (92%, 35.3); three Epics in one team 70% (67%).

| Hero | Main ability | Piece | Work |
|---|---|---|---|
| Ember, new | Countdown | Short Fuse | New hero, both abilities, full art. |
| Oska | Riptide | Ambush | Ambush is the default, Hook the other choice. |
| Lio | Longshot | Graft | Make Longshot the default. |
| Orrin | Shield Bash, new version | Cover | Move to Epic, build both. |
| Quill | Reread | Ditto | Make Reread the default. Bar 9.5 to 7 (22 Dec): he casts 1.4 times as often as the others in the bot's fights, at the same win rate. |

- **Dive is out, 28 December.** The owner, after playing it: "dive is not that awesome actually, it wasnt fun playing with, its very
  messy". This replaces the earlier "awesome". Ambush took its place as Oska's own piece the same day (rules under
  "Kit changes to try"). No menu offers Dive; its rules and effect stay so that old play logs replay (`Data.NamedPiece`).
- **Countdown**: the boss is marked for 3 moves, then the hardest hit it took lands again, at least 9 and at most 20. Never
  copies a copy. Releases early if it would finish the boss.
  Why: with it running, you save your best chain for the next three moves. It was the owner's "great, this is the kind of gathering I mean".
- **Short Fuse**: when cleared, leaves a blast that goes off after your next swap. Why: you get one move to put it where it counts, and it feeds Countdown.
- **Shield Bash, new version**: hits for 6, plus 2 for each attack he blocked since his last cast, up to 12, then puts up his
  shield. The Lab's `bash` is a different ability and stays.
  Why: being hit becomes something you want, and 6 is still a fair hit when nothing was blocked.
- **Cover**: guards the hero above him from one strike; ready again after his next cast. Why: which column he stands in is a choice you see pay off,
  and each block also feeds the bash.

## Legendaries, build third

| Hero | Main ability | Piece | Work |
|---|---|---|---|
| Brann | Rekindle | Hearth | Keep. Check it does something good when nobody is hurt. |
| Tide, new | Fathom Drop | Fang | New hero, both abilities, full art. |
| Grove, new | Full Bloom | Seedpod | New hero, both abilities, full art. |
| Garro | Sunforge | Temper | Keep. The owner always picks him. |
| Ione | Night Cut | Scythe | Keep. |

- **Fathom Drop** (planned as Deep Dive; renamed so it does not read like Oska's Dive): hits for 8 and breaks the bottom two rows. Each Tide gem there hits for 1 more, the rest only clear. Specials go off.
  Why: for the whole charge you stack the bottom of the board with Tide and blasts, which no other hero asks for.
- **Fang**: bites the boss for 2 and breaks the lowest Tide gem (the bite always lands, so the text is one plain sentence). Why: always does something, and it never picks a gem at random.
- **Full Bloom** (planned as Bloom, which is the name of an old kind of Lio's): hits for 8. Your next three matches of three each leave a blast. Lio's Longshot turns the same threes into fours,
  so note the clash when both are fielded through Free picks.
  Why: the plainest match in the game becomes the best one for three moves.
- **Seedpod**: leaves a seed on its space. From the next move on, a match of any colour through it shields that colour's hero. Why: a target you can see and choose, on any colour.

## Kit changes to try, agreed 28 December

ChatGPT reviewed all 20 heroes and proposed changes; the design session checked them against the rules and the owner's logs. The
owner: "lets try this if you approve", and "also feel free to swap passives and abilities around on different heroes to match their
rairty and power level etc". The design session approved the list below. "Try" is the word: each one is its own Lab switch, off, with
an EditMode test, so the owner can compare it with today's version. Only row 3, Ambush, is a default so far. All seven are built.

| # | Hero | Change | Undo it if |
|---|---|---|---|
| 1 | Pell | Tide Pool adds Tide and the gem keeps its own colour (the owner's idea). Both matches hit and charge, the gem goes once, a blast or prism on it fires once. Its own look stays clear under a blue water ring. | The owner misreads which matches are possible |
| 2 | Pell, Mirel | Cast Net's extra 3% healing per match moves to High Tide, for the matches the rising row makes. Pell keeps his flat 12%. | Mirel still feels like the lesser Pell, or Pell stops feeling good |
| 3 | Oska | Ambush replaces Dive: "When I am cleared, I bite the boss, and much harder again if your next swap makes a match of four or more." 1 attack, then 3. | The second bite is ignored, or Hook is more fun |
| 4 | Tamsin | Short Fuse leaves a bomb once per boss attack, as Vessa's Anvil does. | Bombs get too rare to matter |
| 5 | Tamsin | Countdown remembers the best whole swap, chain and combo bonus included, and repeats a third of it. At least 9, at most 20. | Ordinary swaps reach the cap, or you can't tell which swap it kept |
| 6 | Linnea | Only matches made by the player's own swap use up Full Bloom. | The owner avoids better moves just to spend it |
| 7 | Moss | Rally fills 20%, not 30%. | Setting off several heroes at once stops happening |

### Rows 1, 2, 3 and 7 as built, 28 December

Three Lab switches under "Trying now", all off: `twocolour`, `tideheal`, `rallyless`. Ambush had one too, until it became Oska's own
piece on 28 December. The numbers are in `Logic/KitTrials.cs`. With the three off the recorded fights are unchanged.

**Pell, two colours.** The gem on the right of Pell's gem can be in one match of its own colour and one of Tide in the same step.
- Both matches hit, charge, and count for Riptide, Stoke and Sunspot. The gem is cleared once, so it clears one boss mark and gives one Living Wall shield.
- A blast or prism on it goes off once, in its own colour. Blasts, prisms, fusions, Cast Net and other casts see only its own colour.
- If it is already Tide, there is one match. In a shell it joins nothing. Frozen, it still matches. A frozen or fallen Pell has no water.
- Two matches of four through it leave their specials on two squares. A hero's gem there counts for both and is cleared once.
- The water stays beside Pell's gem when gems fall. Shuffles, the no-moves check, the idle hint and both bots use the same check.
- An ice wall still cracks once per swap across it.

**Mirel, matches heal.** High Tide heals 20% as before, plus 10% for each match its turn makes, counted when the row lands on top.
A match that stood before the wave and only moved down does not count. Standing heroes only. Reread copies what was really healed.

**Oska, Ambush.** Every clearing of his gem while he stands bites for 1 attack and leaves one shark waiting.
- The next swap decides, on its first matches only. A match of four or more, of any colour, brings a bite of 3 attacks. Anything else sends the shark away.
- Falling gems and casts neither bring the bite nor use it up. Swapping two heroes' places does not either.
- A free Double Step swap and a swap in a Rush count as the next swap. Sola's free step without a match does not. A paid move with no match, such as
  dropping Quill's stashed gem, sends the shark away. A fusion counts as the next swap and bites only if it also lines up four.
- Cleared twice, he bites twice and still has one shark. If the swap that brings the big bite also clears him, the big bite lands first and a new shark is laid.
- It is lost when Oska falls and when the next boss arrives. With Free picks, two Oskas have a shark each.
- Hook is the other choice under Abilities. A log made with the old `ambush` switch replays as it was played.
- The fin and the jaws at the boss are painted (`oska-fin`, `oska-jaw-up`, `oska-jaw-low`).

**Moss, smaller Rally.** 20% of every other standing hero's bar.

**Bots.** 400 fights a row, same seeds, the four bosses in turn. A win rate here moves by about 2 points by chance.

| Team and switch | Won | Moves in won fights | Chain | What the switch did |
|---|---|---|---|---|
| Pell's team, off | 98.3% | 14.9 | 2.91 | 3.0 matches through the water and 0.00 doubles a fight; Cast Net heals 15.7%; Rally sets off 1.02 heroes, two or more 26.8% |
| Pell's team, two colours | 98.3% | 14.3 | 2.93 | 3.9 matches through the water and 0.23 doubles a fight; Cast Net heals 15.8%; Rally sets off 0.98 heroes, two or more 26.1% |
| Pell's team, matches heal | 98.0% | 14.8 | 2.91 | 3.0 matches through the water and 0.00 doubles a fight; Cast Net heals 12.0%; Rally sets off 1.02 heroes, two or more 25.9% |
| Pell's team, smaller Rally | 97.3% | 15.5 | 2.90 | 3.2 matches through the water and 0.00 doubles a fight; Cast Net heals 15.8%; Rally sets off 0.68 heroes, two or more 13.2% |
| Pell's team, all four | 97.0% | 14.8 | 2.93 | 4.0 matches through the water and 0.22 doubles a fight; Cast Net heals 12.0%; Rally sets off 0.63 heroes, two or more 11.0% |
| Mirel's team, off | 95.8% | 18.0 | 2.63 | High Tide heals 20.0%; Rally sets off 1.01 heroes, two or more 27.3% |
| Mirel's team, matches heal | 96.5% | 18.1 | 2.63 | High Tide heals 23.3%; Rally sets off 1.02 heroes, two or more 27.1% |
| Mirel's team, smaller Rally | 95.5% | 18.8 | 2.63 | High Tide heals 20.0%; Rally sets off 0.67 heroes, two or more 13.9% |
| Mirel's team, all four | 94.8% | 18.7 | 2.63 | High Tide heals 23.4%; Rally sets off 0.67 heroes, two or more 13.6% |
| Oska's team, off | 92.3% | 16.5 | 2.66 | Rally sets off 1.02 heroes, two or more 27.2% |
| Oska's team, Ambush | 95.5% | 16.4 | 2.61 | 3582 laid, 870 landed (24.3%); Rally sets off 1.04 heroes, two or more 28.0% |
| Oska's team, smaller Rally | 89.8% | 17.1 | 2.65 | Rally sets off 0.70 heroes, two or more 13.5% |
| Oska's team, all four | 92.0% | 17.1 | 2.56 | 3693 laid, 904 landed (24.5%); Rally sets off 0.72 heroes, two or more 16.1% |
| Pell, Mirel, Oska and Moss together, off | 79.8% | 28.6 | 2.24 | 4.5 matches through the water and 0.00 doubles a fight; High Tide heals 20.0%; Cast Net heals 14.9%; Rally sets off 1.03 heroes, two or more 27.6% |
| Pell, Mirel, Oska and Moss together, all four | 80.5% | 26.9 | 2.26 | 4357 laid, 958 landed (22.0%); 5.5 matches through the water and 0.21 doubles a fight; High Tide heals 23.1%; Cast Net heals 12.0%; Rally sets off 0.66 heroes, two or more 12.7% |

A second run of 4000 fights a row gave the same picture: two colours +0.7 points, matches heal +0.4 for Mirel's team, Ambush +1.0, smaller Rally 0.6 to 1.9 points down and about one move longer.

- **Pell:** the gem is in two matches only once in four or five fights. The gain is mostly the extra ways to match, 3.9 against 3.0 matches through the water.
- **Mirel, at 10% a match:** 71% of her waves make no match of their own, 25% make one, 4% make two and 0.3% three or more (a heal of 50%). So her
  heal goes from 20% to 23.3% a cast on average, while Pell's goes from 15.7% to 12%. The bots do not set the bottom row up on purpose; a player who does gets more.
- **Oska:** about a quarter of the ambushes land, hardly more than the 22% of swaps that make four anyway. A match of four was on offer on 39% of the swaps with a shark waiting.
  The two bites are 5% of all damage. So the bots rarely go out of their way for it, and at 3 attacks it may be ignored.
- **Moss:** setting off two or more heroes at once drops from 27% of Rallies to 14%. It halves; it does not stop.

Only play can say whether the matches under the water are read right, whether the second bite feels like the point, and whether Hook is more fun.
The water ring carries a small Tide gem on its corner, for "also Tide"; a gem that is Tide itself has the ring only. The big jaws stay in the free space over the boss (between the two boxes, under the Daze row, over the notice strip) on every boss and screen shape, and `KitJaws` checks it. The fin and jaws are drawn in code until there is painted art. The report is `KitBotReport` in `KitTrialsTests.cs`, the clips are `KitClips`.

### Rows 4, 5 and 6 as built, 28 December

Three more Lab switches under "Trying now", all off: `bombonce`, `countswap`, `bloomown`. The numbers are in `Logic/KitTrials.cs`.
With the three off the recorded fights are unchanged. Tamsin and Linnea are both in the menus.

**Tamsin, one bomb per attack (`bombonce`).** Short Fuse leaves its bomb once per boss attack, by Anvil's own reset rule.
- The count starts over when the boss attacks and when the next boss comes. A spent gem looks spent, like Vessa's.
- Two Tamsins share the one bomb, as two Vessas share one blast. Vessa and Tamsin do not share.
- A bomb already lying there still goes off with the next swap, also after Tamsin falls.

**Tamsin, best whole swap (`countswap`).** Countdown lands a third of the best whole swap of its three moves.
- The 9 and 20 are Tamsin's own attacks (her attack with the fight's bonuses), before the boss's weakness, hex or daze. So a swap has to do
  27 of her attacks to beat the least, and 60 to reach the most. The boss's multipliers count once, when the hit lands.
- A swap is everything the combo meter adds up: matches, falling gems, blasts, hero piece hits and the combo bonus. Ability hits are left out, because the
  meter leaves them out and the "why a third" numbers below are match damage only.
- The swap she casts in is not counted, as its move is not one of her three. The free Double Step swap, each swap in a Rush, Sola's free step and
  Quill's stashed gem are each a swap of their own. Swapping two heroes' places is not.
- Countdown never counts itself, nor another Tamsin's. Two Tamsins each keep the swap. It is lost when she falls and when the next boss comes.
- It goes off early, as before, when it would finish the boss. That is now also checked the moment a swap is kept. Reread copies what really landed.
- The row under the boss says "Countdown, no swap kept yet", then "Countdown 13x (swap 1)", or "Countdown 9x (the least)" while no swap beat the least.
  "Kept 13x" pops up beside the bomb as the swap ends.

**Linnea, own swaps (`bloomown`).** Only a match of three on the first step of the player's own swap blooms and spends a bloom.
- As for Ambush, the free Double Step swap, a swap in a Rush, Quill's stashed gem and a fusion count as own swaps. A fusion spends one only if it also lines up three.
- Two matches of three from one swap spend two. A match of four or five spends none.
- Unspent blooms wait while Linnea is down and stay for the next boss, as today. With two Linneas the first one standing pays. Reread copies her hit and no blooms.

**The first chapter's `noblasts`.** It holds back only what matches of four and five leave. Anvil's blast, Short Fuse's bomb and Fathom Drop all work as usual
with it, so they agree. Fathom Drop leaves no blast of its own. The one fight that has `noblasts` has no hero pieces and no abilities, so it cannot come up there.

**Predictions, written before the bot runs.**

- Row 4: about 4.5 bombs a fight today, about 3 with the switch. Tamsin's team wins about 1 point less.
- Row 5: Countdown lands at 9 in about 65% of casts and at 20 in about 12%. The win rate stays within 2 points, since today's rule also counts ability hits.
- Row 6: about 35% of blooms go to own swaps today, all of them with the switch. Used blooms drop from about 2.9 to 2.5 of the 3 a cast gives. Wins stay within 1 point.

**Bots.** 400 fights a row, same seeds, the four bosses in turn.

| Team and switch | Won | Moves in won fights | What the switch did |
|---|---|---|---|
| Tamsin's team, off | 97.8% | 14.3 | 10.6 bombs a fight, 2.5 for each boss attack; Countdown lands 10.6 attacks on average, at the least 61.8%, at the most 3.5% |
| Tamsin's team, one bomb | 96.0% | 17.2 | 4.5 bombs a fight, 0.9 for each boss attack; Countdown 10.4, at the least 66.8%, at the most 3.7% |
| Tamsin's team, whole swap | 97.8% | 14.3 | 10.7 bombs a fight; Countdown 10.7, at the least 68.1%, at the most 5.7% |
| Tamsin's team, both | 96.3% | 17.1 | 4.5 bombs a fight; Countdown 10.7, at the least 70.2%, at the most 6.7% |
| Linnea's team, off | 95.0% | 20.2 | 4.3 of 4.7 blooms used a fight, 32.1% of them on own swaps |
| Linnea's team, own swaps | 94.3% | 20.1 | 3.7 of 4.7 blooms used a fight, all on own swaps |

A second run of 4000 fights a row gave the same picture: one bomb 2.2 points down and three moves longer, whole swap +0.1, own swaps 0.9 down.

- **One bomb:** the prediction was wrong about today. She leaves 10.6 bombs a fight, not 4.5, because blasts clear her gem too: 72% of her bombs came when no match had taken it. The switch
  cuts that by more than half and is the only one of the three that costs real strength.
- **Whole swap:** ordinary swaps do not reach the cap. The weak side is the other end: about 7 casts in 10 land at the least, so for the bots no swap is usually kept.
  If ability hits counted too, 47.0% would land at the least and 13.3% at the most (same 400 fights, whole swap alone).
- **Own swaps:** one bloom in five goes unused, against one in ten today. The bots do not hold blooms back or chase them, so they cannot say
  whether a player passes up better moves to spend one.

### Details agreed with the table

- **Mirel, 10% a match, 28 December.** At 3% the move did almost nothing: the bots' wave makes 0.33 matches of its own a cast, so she healed 21%
  instead of 20%. Asked "Should Mirel heal 10% more for each match her wave makes?", the owner said "Yes, 10%". Only matches the
  raised row makes itself count, not the chain after them, so setting up the bottom row is what pays. About 23% a cast for the bots, 40% with
  two matches. This replaces the 3% in row 2; Pell keeps his flat 12%.
- **Ambush, details.** Only the player's next swap counts, not falling gems. One ambush waits at a time and the shark can be seen waiting. The
  owner called an older Ambush "clear now, but dull. Drop it unless it becomes more than a double hit", so the second bite must feel like
  the point. Hook stays in the Lab to compare. In the owner's logs a hero piece is cleared about 8 times a boss, and 37% of swaps
  already make a match of four or more. That is why the first bite is 1 attack and not the 3 ChatGPT proposed.
- **Countdown, why a third.** Repeating the whole swap would break it. In the owner's logs (489 windows of three moves, match damage only):

| What it repeats | At the minimum of 9 | At the cap of 20 |
|---|---|---|
| Today, the hardest single hit | 55% | 6% |
| The whole best swap | 33% | 48% |
| Half of it | 48% | 33% |
| **A third of it** | 57% | 20% |

  Tamsin was not in those fights and nobody was saving a chain for her, so play decides the final share. Countdown never counts itself.
- **Next round, after these are played:** Oska's Riptide shown as separate shark bites with a bigger one for a match of four, Pyra's Flashover, Vey's
  Curse of Five (own swaps only, five moves), Quill storing his strongest ally cast, Ione remembering the team's lowest health.
- **No main abilities change hands now.** The finished ones have their own cutscenes, and moving them before they are played throws that away.
- **Rarity, target for later:** Common 100, Rare 105, Epic 110, Legendary 115, measured as the whole contribution to a fight, at the same level and rank.

## The ladder by bots, 29 December

The journey gives a new player five Commons and lets them win rarer heroes, so a hero you just won must not make the team worse. This
measures all 20 the same way. The tool is `Tools/heroladder/` (plain dotnet, no Unity). Only one hero changes, the other four and the
seeds stay the same. The other four are the Commons in half the fights and random heroes in the other half. 3000 fights a cell, the player
bot, level 1. "Normal" is the four single fights with the game's default switches. A gap has a standard error of about 0.3 to 0.8 points in
the normal fights and 0.8 to 1.2 in the journey fights, so 4 points are real everywhere.

Commons show their win rate. The others show points above or below the Common of their colour.

| Hero | Rarity | Colossus | Warden | Tyrant | Swarm | 1.10 | 2.7 | 2.8 | 2.10 | Mean |
|---|---|---|---|---|---|---|---|---|---|---|
| Pyra | Common | 87% | 90% | 98% | 91% | 76% | 77% | 51% | 65% |  |
| Vessa | Rare | +5 | +6 | +1 | +4 | +12 | +8 | +19 | +14 | +9 |
| Tamsin | Epic | +10 | +9 | +2 | +8 | +19 | +17 | +36 | +29 | +16 |
| Brann | Legendary | +12 | +8 | +2 | +8 | +15 | +20 | +21 | +28 | +14 |
| Pell | Common | 92% | 95% | 98% | 95% | 83% | 84% | 64% | 76% |  |
| Mirel | Rare | -6 | -6 | -2 | -10 | -13 | -11 | -18 | -20 | -11 |
| Oska | Epic | -12 | -12 | -1 | -5 | -18 | -11 | -20 | -24 | -13 |
| Halda | Legendary | +1 | -0 | +1 | +2 | +1 | +4 | +0 | -0 | +1 |
| Moss | Common | 91% | 94% | 99% | 94% | 79% | 82% | 60% | 70% |  |
| Thorne | Rare | +1 | -2 | -1 | -4 | +5 | +5 | -5 | +5 | +0 |
| Lio | Epic | -6 | -2 | -1 | -2 | +0 | -3 | -5 | +1 | -2 |
| Linnea | Legendary | +4 | +3 | +0 | +0 | +9 | +10 | +9 | +19 | +7 |
| Dawn | Common | 93% | 95% | 99% | 95% | 83% | 85% | 68% | 76% |  |
| Sola | Rare | -4 | -4 | -1 | -6 | -16 | -11 | -19 | -12 | -9 |
| Orrin | Epic | -8 | -12 | -0 | -8 | -2 | -6 | -24 | -14 | -9 |
| Garro | Legendary | -4 | -6 | -1 | -7 | -10 | -9 | -22 | -10 | -9 |
| Vey | Common | 89% | 92% | 98% | 92% | 76% | 79% | 53% | 67% |  |
| Wren | Rare | +7 | +6 | +1 | +5 | +15 | +14 | +25 | +21 | +12 |
| Quill | Epic | +3 | +4 | +1 | +3 | +9 | +8 | +10 | +14 | +6 |
| Ione | Legendary | +8 | +7 | +1 | +6 | +17 | +14 | +27 | +22 | +13 |

**Below their Common** by more than 5 points in at least 5 of the 8 fights: Mirel (7), Oska, Orrin and Garro (6 each) and Sola (5). Lio is below by
5 in two fights and level in the rest. Vessa, Wren, Tamsin, Quill, Brann, Ione and Linnea are clearly above; Thorne and Halda are about level.
The target of 100, 105, 110 and 115 is not met: rarity says little about strength today.

What the wins look like, as means over the four normal fights and the four journey fights, won fights only (so a hero who wins only the easy ones looks better here):

| Hero | Moves, normal | Boss attacks | Health left | Moves, journey | Boss attacks | Health left |
|---|---|---|---|---|---|---|
| Pyra | 24 | 5.9 | 75% | 26 | 5.3 | 56% |
| Vessa | 22 | 5.1 | 78% | 24 | 4.7 | 61% |
| Tamsin | 18 | 3.9 | 85% | 20 | 3.5 | 74% |
| Brann | 24 | 5.7 | 90% | 25 | 5.1 | 71% |
| Pell | 23 | 5.4 | 82% | 24 | 4.9 | 65% |
| Mirel | 28 | 6.9 | 82% | 29 | 6.5 | 60% |
| Oska | 24 | 5.7 | 62% | 24 | 4.8 | 49% |
| Halda | 21 | 4.8 | 68% | 21 | 4.1 | 57% |
| Moss | 23 | 5.3 | 78% | 24 | 4.7 | 61% |
| Thorne | 28 | 7.0 | 82% | 30 | 6.6 | 62% |
| Lio | 23 | 5.4 | 72% | 24 | 4.5 | 56% |
| Linnea | 24 | 5.9 | 82% | 26 | 5.3 | 64% |
| Dawn | 24 | 5.0 | 80% | 25 | 4.4 | 64% |
| Sola | 19 | 5.7 | 77% | 21 | 5.3 | 57% |
| Orrin | 25 | 7.4 | 78% | 25 | 6.7 | 58% |
| Garro | 21 | 6.1 | 75% | 22 | 5.3 | 57% |
| Vey | 24 | 5.8 | 76% | 26 | 5.3 | 57% |
| Wren | 20 | 4.6 | 86% | 22 | 4.1 | 72% |
| Quill | 24 | 5.6 | 80% | 25 | 5.0 | 63% |
| Ione | 20 | 4.6 | 83% | 22 | 4.1 | 67% |

### Why the Commons are strong

Most of a hero's worth is in the small power of their piece, because it goes off many times a fight while an ability goes off about twice. Wins lost by
taking one thing away, 2000 fights a cell, mean over the four journey fights:

| Taken away | Points |
|---|---|
| Dawn's Glint (the boss waits one more move, once per attack) | -28 |
| Dawn's Glare, her ability, but not its hit | -6 |
| Pell's Tide Pool | -13 |
| Sola's Light Feet, as the bot uses it | -7 |
| Mirel's Buoy | -4 |

Glint is the strongest single thing any Common has. In the normal fights the boss of a Dawn team attacks 5.0 times, and 6.7 times without Glint. Give Sola,
Orrin or Garro Glint instead of their own piece, and each of them is level with her or better. So the three Sun heroes are not weak as such. Dawn sets a very high bar.

### Sola: the bot, not the hero

The bot picks one swap at a time. Light Feet is a swap without a match, so its worth lies in the next swap, which the bot does not look at. It made 2 to 4.5 free steps
a fight. A second version of the bot (`PlayerBot.Pair`, off by default) judges a free swap by the best swap that can follow it. Nothing else changes, and for
a team without Sola nothing changes at all.

| Points against Dawn, 2000 fights a cell | Normal | 1.10 | 2.7 | 2.8 | 2.10 |
|---|---|---|---|---|---|
| The bot as it is | -4 | -16 | -12 | -19 | -12 |
| Bar of 9, as Dawn has | -3 | -13 | -9 | -16 | -8 |
| Plans free matches (Double Step) only | -4 | -16 | -11 | -19 | -10 |
| Plans 1 in 4 of its chances | -2 | -10 | -6 | -14 | -3 |
| Plans half of them | 0 | -7 | -3 | -8 | -2 |
| Plans all free steps (Light Feet) | +2 | -2 | +3 | +4 | +8 |

- **Kit:** Double Step works. The bot uses its free matches, and the fight is 3 to 6 moves shorter than with Dawn. Planning them better adds nothing measurable.
- **Stats:** the one difference is the bar, 10 against 9. It explains 1 to 4 points.
- **Bot:** the rest is Light Feet. All of the gain comes from planning the free step.
- To check that this is not just a cleverer bot, every hero got a bot that plans two moves (800 fights a cell). Dawn gains 1 to 3 points and Sola 5 to 22. The gap is then
  0, 0, -4 and -2 points (Warden, Swarm, 1.10, 2.8; error about 2). Mirel, Oska, Orrin and Garro stay 7 to 23 points below their Common in fight 2.8 or 1.10 or both.

How sure: very sure that the gap is the bot not using Light Feet, and that Double Step is not the fault. Less sure where a person lands. Somebody who uses the free step
about half the time is a few points under Dawn in the hard fights; somebody who never notices it is 10 to 20 under. No fight with her Double Step is in the
owner's logs. **So Sola's numbers stay.** What helps her is a player who knows about the free step, for example a line at her first fight.

### Oska and Mirel: one switch each, off

The rule for who gets a change: more than 5 points under the Common in most fights, also with the bot that plans, largest gap first. That gives Oska,
Mirel, Orrin, then Garro. Numbers were tried one by one on seeds kept apart from the final ones (1000 fights a cell, about 40 tries).

- An ability's own numbers hardly matter for any of them. Oska with a bar of 7 or Riptide at double strength gains 1 to 4 points in every fight, and he lacks up to 24.
- **`oskabite`:** both bites of Ambush three times as hard, 3 and 9 attacks instead of 1 and 3, and 150 health instead of 120. The one to three between the bites
  stays, so the second is still the point. The bites alone leave him 6 to 14 points under. He takes the place of a healer, so his team also has less health left than any other.
- **`mirelbuoy`:** Buoy heals 20% instead of 10%, and High Tide hits for 10 attacks instead of 5. Buoy at 30% alone does the same but makes fights 1 to 4 moves longer.
- **Orrin gets no switch.** Nothing reasonable fixes him: with half as much attack again (40, more than anyone) he is still 5 to 16 points under Dawn in four of the five fights tried, and with a Cover
  that is ready for every attack he gains nothing. The bot also never puts his piece under the hero who is about to be hit, so Cover is partly out of its sight. Play decides.
- **Garro gets no switch.** He is the fourth, and the owner always picks him and wins.
- **The other way round, for the owner:** Glint once every two boss attacks takes 1 to 3 points from Dawn in normal fights and 4 to 8 in the journey. That
  helps all three Sun heroes at once, but the starting team then misses its targets on the hard journey fights, so those would need new numbers. Not built.

**Prediction, written before the final run** (new seeds, 3000 fights a cell):

- Oska: from about -7 to -3 points against Pell in normal fights, from -18 to -6 in the journey.
- Mirel: from about -6 to -4 in normal fights, from -16 to -6 in the journey. Fights stay within one move of today.

**Thrown out if** the mean gap in the journey fights does not shrink by at least half, or he or she ends more than 5 points above Pell in any fight, or more than 8 points above
the others of the same rarity in the same team, or fights get more than 2 moves longer (3 for 2.10).

**Measured**, points against Pell, 3000 fights a cell on new seeds, error about 1 or less:

| | Colossus | Warden | Tyrant | Swarm | 1.10 | 2.7 | 2.8 | 2.10 | Normal | Journey |
|---|---|---|---|---|---|---|---|---|---|---|
| Oska today | -11 | -11 | 0 | -4 | -20 | -12 | -20 | -25 | -7 | -19 |
| Oska, `oskabite` | -2 | -2 | +1 | +2 | -5 | 0 | -10 | -9 | 0 | -6 |
| Mirel today | -6 | -6 | -1 | -9 | -14 | -13 | -18 | -20 | -6 | -16 |
| Mirel, `mirelbuoy` | -2 | -4 | -1 | -5 | -7 | -5 | -9 | -12 | -3 | -8 |

- **`oskabite` passes.** He is level with Pell in normal fights and still behind in the two hardest. Fights get up to 3 moves shorter. His team still ends with less
  health than Pell's (66% against 82% in normal fights), so he stays the risky choice.
- **`mirelbuoy` misses its own rule by a hair.** The journey gap goes from 16.1 to 8.2 points, and half would have been 8.1. The prediction of -6 was too
  hopeful. The miss is far smaller than the error, so it is no proof against the switch, but it did not pass. It helps everywhere and leaves her behind. Fights
  stay within one move. The switch is there to be played, not a recommendation yet.
- **Nobody goes over the top.** With four Rares, Vessa, Thorne, Sola and Wren (1000 fights a cell in this part), the team wins 83% of the journey fights with the new Oska, 82% with the new Mirel, 87% with Pell and
  86% with Halda. With Tamsin, Lio, Orrin and Quill it is 87%, 89%, 90% and 90%. With Brann, Linnea, Dawn and Ione every Tide hero wins 99% or more, today's too, so
  that team is too strong already and says nothing about these two. Against the other Epics, Oska's -3 points to his Common compares with +16 for Tamsin, +6 for
  Quill and -2 for Lio. Mirel's -6 compares with +9 for Vessa and +12 for Wren.

The hero pages show the new numbers too when a switch is on (`AbilityChoices.KitLab`).

## Effects and animation

Heroes stay as the painted 2D figures with poses. Blender makes the moving parts round them: effect sheets and solid props such
as bark plates, water and kiln fire. All Rares and Legendaries that exist have poses; Oska, Lio and Quill and the new
heroes need them.

- Local tools: Blender 5.3 in `C:/Program Files/Blender Foundation/Blender 5.3/`, scripts in `Tools/flipbooks/`, packing in
  `pack_vfx2.py`. Rules and sizes in `docs/flipbook-plan.md`. The owner prefers simulated sheets: "sooo much better than still
  images".
- Each main ability needs a windup on the hero, a release, a payoff that shows what the ability did on the board, and an end.
  The payoff is the part that sells it.
- Effect memory is at 27.1 MB of 40 MB in the worst fight with every switch on, since the sheets are packed smaller on a phone
  (ASTC 5x5, six fine ones at 4x4: `FxArt.PhoneBlock`). 40 MB is the ceiling.

| Rare | What the picture has to say |
|---|---|
| Vessa | A kiln fills in three visible steps, one for each blast, then opens on the boss. Three blasts look far bigger than none. |
| Mirel | Water lifts the bottom row, carries it round and pours it in at the top. |
| Thorne | His fists come down, the column splits gem by gem, and its bark flies up and stands as plates on the hero above. |
| Sola | A light copy of her stands ready for the free swap and steps back into her when it is used. |
| Wren | The shape of her match stays as shadows, and cuts the gems that land in it. |

**Every newer feature must look finished with these heroes.** The owner plays with revive, elements, break meter, team-up, boss
pieces, special fusion, hero pieces, wounded heroes, boss counter, combo meter and Colossus roots on. For each: does it have
its own effect, does it fire at the right moment, does it stay readable while a cast runs, and does it work with Fast effects and
Reduced motion? Fix what is missing.

## Finished means

For each rarity, before the next one starts:

1. The kits above are the defaults, in `Data.cs`, the hero assets, the menu texts and the Lab lists. Every hero can be picked
   without Free picks.
2. One EditMode test per ability, plus frozen gems, shells, a fallen caster and a full bar meanwhile. One rules change a commit.
3. Bot numbers for each new kit against the old: 400 fights, moves to win and win rate. Within 15% of the old kit, or say why.
4. A clip of every cast and piece power, looked at as moving pictures, not stills alone. No ability still on borrowed effects.
5. fxcheck, EditMode, PlayMode and Soak green, with no `error CS`, `Shader error` or `Invalid AABB` in the logs.
