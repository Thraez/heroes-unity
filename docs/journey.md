# The journey

Written 28 December 2026. The owner said "Build the journey". Until now every hero and boss was open from the first launch and a win
led to "Fight again". The journey gives the player a next fight and a next hero. No new board rules in it.

## What the player gets

1. The game opens on the journey page: the path of fights, the next one lit, and under it who can be won next.
2. The player starts with the five Commons: Pyra, Pell, Moss, Dawn, Vey.
3. Some fights have a hero on them. Win the fight and the hero joins. Their face stands on the path from the start, so the
   player always sees what is coming.
4. Stars open the five Legendaries, so going back for a third star is worth something.
5. Two chapters of ten fights. "All bosses" becomes "Free play", the page we have today.

## Who joins, and when

| Where | Hero |
|---|---|
| Start | The five Commons |
| Chapter 1, fight 5 | Choose one of three Rares: Vessa, Thorne, Wren. The next fight is the first where the player picks the team, so the choice counts at once |
| Chapter 1, fight 8 | Sola |
| Chapter 1, fight 10 | Mirel |
| Chapter 2, fight 1 | Choose one of the two Rares left over from the first choice |
| Chapter 2, fight 2 | The last Rare |
| Chapter 2, fights 3, 5, 6, 8, 10 | The Epics: Tamsin, Oska, Lio, Quill, Orrin |
| 28, 41, 47, 52, 56 of 60 stars | The Legendaries: Brann, Garro, Ione, Halda, Linnea |

This is data (`joins` on a fight, a list of star steps beside the chapters), so it can move without code. A hero is named by
slug, never by its place in the list. A fight or star step whose hero is still hidden (`Data.NoFigureYet`) is skipped.

Rules for it:
- Everything is shown and fixed. No chance, no currency, no timer, no shop. The three choices are the same for everyone.
- A win on Easier brings the hero too. A player who struggles must not fall behind in heroes.
- A hero once won is never lost, whatever happens to the stars.
- The choice cannot be dismissed by mistake. Closing the game before choosing brings it back at the next start.

## Chapter 2: the rest of the normal game

Chapter 1 teaches the board, casts, the counter, roots and the ice wall. The normal game has more that nothing explains today. Chapter 2
brings these in one at a time. The names and the bots' numbers are at the end.

| Fight | What is new | Boss |
|---|---|---|
| 1 | Elements: a boss is weak to one colour | Colossus |
| 2 | The daze meter | Swarm |
| 3 | The Warden's chill (held back in chapter 1) | Warden |
| 4 | Team-up | Tyrant |
| 5 | Boss pieces. From here on every boss leaves its own | Swarm |
| 6 | A contract: heals do half | Tyrant |
| 7 | Two bosses in a row, with elements that pull the team two ways | Colossus, Swarm |
| 8 | A contract: the boss acts sooner. Marked hard | Warden |
| 9 | Three bosses in a row | Warden, Tyrant, Swarm |
| 10 | All four, each of the eight orders | 63 to 88% | 98 to 100% | | 55 to 66 / 38 to 43 | 0 to 10 / 50 to 65% |

Bosses in one fight keep the order of the boss list. If a switch turns out to teach badly in one line, swap it with another and say so here.

## Difficulty

Chapter 1 was tuned with the five Rares. Its fixed teams become the five Commons, so every fight is measured again.
Bot targets, the player bot, 200 fights a row, with the heroes a player has by then:

- Chapter 1: fights 1 to 4 at 98% or more, 5 to 9 at 88 to 98%, fight 10 at 65 to 78%.
- Chapter 2: normal fights 80 to 93%, hard ones 60 to 75%. Each with the weakest and the strongest legal team the player can own then.
- Moves stay at 15 to 30 a boss. Make a fight harder with hits and rules, not with health that makes it longer.
- Three stars should come to the player bot in 30 to 65% of its wins on normal fights.
- From the bot's stars on a first run through, say which Legendaries a player would have by the end. Target: one or two. The rest need
  replays. Move the star steps if not.

Bots say how often and how long, never whether it is fun.

## Free play and people who already play

- Free play offers the heroes the player has won, and the bosses they have beaten in the journey.
- Today's fight has a given team, whoever is in it. That is a way to try a hero you do not own. It opens with the first fight of the journey
  that lets the player pick a team (`docs/iteration-plan.md`, "Today's fight").
- New Lab switch "Everything open" (`allopen`): every hero and boss in Free play. A device that has played before this version gets
  it on, once. A new install has it off. The journey itself always uses only heroes won there.
- The old saves stay readable: stars from the first chapter count, and heroes for fights already won join at the first start. The choice
  of a Rare is asked then.
- The Lab button leaves the first page for Settings only. The version for players has no Lab at all: `HeroesAndroidBuild.ApkPlayer` writes
  `Builds/HeroesAndroid/Heroes-player.apk` (code: `PlayerVersion`). There, Settings holds sound, music, vibration, Reduced motion, Short cutscenes, Wait for
  boss hits, play logs and sharing them. Every other setting keeps its default, whatever a test build saved on the phone, "Everything open" too.
  A new setting a player should be able to change goes into `PlayerVersion.Rows`.

## Screens

- **Journey page.** The chapter page we have, with two tabs to turn between the chapters. Chapter 2 can be looked at while it is locked, and its
  button says "Locked". A small hero face on a fight that brings one: greyed until won. One line with a bar for the next star hero: "Brann joins at
  28 stars. You have 14." The card of the picked fight says who joins. With three or four bosses it shows their faces and "4 bosses", not the names.
- **A hero joins.** After the results of the winning fight: the hero's painted splash, name, rarity, and the ability in one
  sentence. One button, "Add to team"; a quieter one, "Later". Cheer pose and the hero's own colour, on the "high" step of the loudness
  ladder, under 2 seconds before the button answers. A tap skips ahead. Reduced motion shows it still.
- **Choose a hero.** The three side by side with a tall picture, colour and ability. A tap shows, in the box below, health, attack and charge
  beside the hero whose place they would take, and what their gem does. Only the button decides.
- **Results.** The main button says what comes: "Choose a hero", "Meet Mirel", or "Next fight" when nobody new came. Over it a strip shows the way on: the won fight with a check, the next one lit, and the faces of
  who can be won there. Under the strip the words say who came, what is next and who
  it brings. The next fight's lesson is told there only when no hero came. No strip after a loss or the last fight.
- **Team page in the journey.** Only won heroes can be picked. The rest stand greyed with where they join, so the player has a
  collection to fill. "Pick one of two" counts the won ones. "Thorne takes Moss's place." stands on the newcomer's own tab.
- **Heroes.** A button on the journey page and in Free play opens every hero on one page: a row per colour, a column per rarity. Won heroes stand in
  full. The others are greyed and say how they join ("Win fight 8 of chapter 1", "Choice after fight 5 of chapter 1", "28 stars, you have 14"), in the same
  words as the team page. The next ones to come are in gold. A tap opens one hero, won or not: painting, ability, gem, health, attack and charge.
  Arrows or a swipe turn to the next. A won hero can go into the Free play team from there. Only a plain count, no reward for a full page.
- **Free play.** The same greyed heroes. A boss beaten in the journey but not here says "Won in the journey in 14 moves"; the two records stay apart. A boss not beaten yet stays on the page, darkened, and names the fight to win.

Player words are plain, with no em dashes. All of it reads at 1080 by 2400 and on the two other phone shapes the tests use.

### The win flow, added 29 December

- A tap opens the results only once the team has cheered for 0.6 seconds, so a player who keeps tapping never cuts off the kill. After 4.5 seconds they open anyway.
- One straight line after a win that brings a hero: results, the hero joins (or the choice first), then the team page of the next fight with
  the newcomer seated and a line that says whose place they took. "Later" goes the same way with the old hero seated. The path is not on the way.
- A hero the player chose is seated at the confirm. Their page has one button, "Pick your team", and no "Later".
- After fight 5 that is five taps from the results to the next board: Choose a hero, a hero, the confirm, Pick your team, Fight.
- Resetting the journey takes the won heroes too, and the button says so. Free play with no boss beaten names the fight to win first.

### The one line in a fight of chapter 2, checked in pictures

Each line shows once, when its thing is there, with a ring round it: the boss's colour, the daze meter, an iced gem, two hero bars, a boss piece, a
hurt hero, the box of the next attack. Two of them changed after the first look. The daze meter fills from the boss's weak colour too, not only from
abilities, so the line says both. The ring for the team-up goes round two neighbours, because a ring over three heroes said "two bars".

## Chapter 3: the path forks

Written 29 December 2026. Chapters 1 and 2 teach. Chapter 3 asks what the player does with it: at four steps the path splits, and they
choose which of two bosses to face. It serves the boss ("each boss asks its own question") and the heroes (which team answers it).

| Step | Name | Boss | What is different |
|---|---|---|---|
| 1 | Full Strength | Colossus | Bosses use every attack from here on: its root slam freezes a column |
| 2, fork | Ice or Fire | Warden, or Swarm | Freezes many gems, or hits the whole team |
| 3 | The Quiet | Tyrant | Silences a hero |
| 4, fork | Stone or Shadow | Colossus, or Tyrant | Freezes columns, or drains every bar |
| 5 | Frost and Flame | Warden, then Swarm | Two in a row |
| 6, fork | Flame or Dark | Swarm, or Tyrant | Heals do half, or it acts a move sooner |
| 7 | Behind the Veil | Tyrant | One colour stops falling for a while |
| 8, fork | Root or Frost | Colossus, or Warden | Hits the whole team, or freezes whole columns |
| 9, hard | Stone and Silence | Colossus, then Tyrant | Marked hard |
| 10 | The Way You Came | All four | In the order the player first chose them at the forks; those never chosen come last |

- **A fork is one step.** Both sides have the same star rules and count toward the same three stars: the best result of either side. So a chapter is
  still 30 stars, a page still shows three stars a step, and nobody has to play both sides to fill it. The other side stays open, keeps
  its own best moves, and gets a check when it is beaten.
- **Nothing is picked beforehand.** The button says "Choose a boss" until the player taps one. After a loss the results offer the other boss. Two losses at a
  fork bring the Easier button, whichever sides they were on. A win on either side opens the next step.
- **Fair forks.** For the same teams the bot has to win both sides about equally often, and get three stars about equally often. A side that is
  plainly easier is a mistake.
- **Each boss brings its own rule** (`ChapterBoss.rule`, a Lab key): `roots` for the Colossus, `icewall` for the Warden, `curtain` for the Tyrant, `lure` for the
  Swarm. The rule and the question of each boss stand in one table, `ChapterData.Asks`.
- **Full fights.** One boss here takes the five Commons about 30 to 37 moves (chapter 2: about 20, because it taught). Its health is above the one in Free
  play, because by now the player has stronger heroes and charge, elements and team-up on. That is for length only; how hard a fight is comes from its attacks and hits.
- The side first won at a fork is saved (`ways`). It draws the gold trail and decides the last fight, and playing the other side later does not change it.
- The last fight needs the rules to take bosses in a given order: `GameOptions.InOrder`, off everywhere else.

**Changing a boss's rule.** One line in `ChapterData.Asks`: the Lab key and the question. Then Heroes, Data, Reset journey to code values
(batchmode `HeroesDataMenu.ResetChapter`), and one bot run of the steps with that boss: `sh Tools/journeybots/build.sh _run/jb`, then
`dotnet _run/jb/jb.dll 200 22,25,26,30 commons,best` for the Swarm, `23,24,26,27,29,30` for the Tyrant. If a fork is no longer even, change that side's `dmg`.
With `lure` the Swarm lights no embers and with `curtain` the Tyrant places no pieces, so no card text may promise those.

What the bots measured with Wounded heroes on and the harder hits, 30 December, 200 fights a row (40 for step 10). "Dearest" is the rarest hero in each colour on a first run.

| Step | Boss | Commons | Dearest | Any | Moves, median, Commons / Dearest | Three stars, Commons / Dearest |
|---|---|---|---|---|---|---|
| 1 | Colossus | 98% | 95% | 92% | 29 / 28 | 54 / 34% |
| 2 | Warden | 91% | 95% | 91% | 33 / 29 | 54 / 34% |
| 2 | Swarm | 93% | 91% | 87% | 32 / 29 | 62 / 48% |
| 3 | Tyrant | 70% | 81% | 75% | 34 / 26 | 29 / 25% |
| 4 | Colossus | 96% | 98% | 91% | 31 / 26 | 40 / 34% |
| 4 | Tyrant | 97% | 99% | 96% | 38 / 28 | 22 / 28% |
| 5 | Warden, Swarm | 70% | 92% | 80% | 41 / 27 | 38 / 51% |
| 6 | Swarm | 67% | 88% | 73% | 36 / 25 | 39 / 51% |
| 6 | Tyrant | 66% | 86% | 75% | 40 / 29 | 32 / 26% |
| 7 | Tyrant | 92% | 100% | 95% | 38 / 26 | 23 / 66% |
| 8 | Colossus | 75% | 100% | 73% | 34 / 26 | 39 / 74% |
| 8 | Warden | 73% | 99% | 80% | 35 / 25 | 36 / 71% |
| 9, hard | Colossus, Tyrant | 79% | 96% | 77% | 52 / 34 | 0 / 9% |
| 10 | All four, each of the eight orders | 63 to 88% | 98 to 100% | | 55 to 66 / 38 to 43 | 0 to 10 / 50 to 65% |

- The two ways of a fork are within 8 points of each other in wins for every kind of team. What Wildfire and Void Verdict take is a share of health, so `dmg` does not change it.
- **Wounded heroes helps most in the long fights.** With the old hits step 9 went from 56 to 94% for the Commons, so its hits went up most (10 to 16). It wins 79% now and is easier to win than step 6 (67%), though nobody
  gets three stars there with the Commons. Hits past 16 end it suddenly: at 19 the Commons win 40%.
- The strongest teams win most fights (81 to 100%), and those are 25 to 29 moves long, under the 35 that were asked for. Longer for them would mean about 50
  moves for the Commons.
- The move star of step 10 is hard for the Commons: 54 moves, where their median win takes 55 to 66. Bring stronger heroes.
- In step 10 the order matters for the Commons: the Warden first is 63 to 78%, the Swarm first 80 to 88%.

- All 20 heroes can be won before this, so no hero stands on this path. Its stars count toward the Legendaries still missing. The star steps stay.

## Special levels, added 31 December

One fight beside the path of each chapter, with a twist of its own (`docs/board-sizes.md`). It opens with fight 6 of chapters 1 and 2 and fight 5 of
chapter 3, the way on never needs it, and its three stars count towards the heroes that stars open (the star steps stay). Data:
`ChapterData.special`, `specialAfter`; its place in the journey is `JourneyData.SpecialFrom` plus the chapter. It never shows as a first win of its
boss in Free play. Numbers again: `dotnet _run/jb/jb.dll 200 s1,s2,s3 commons,best,any`.

| Level | Rows | Boss | The question |
|---|---|---|---|
| The Narrow Pass | 4 | Colossus | Few choices: which swap is worth it? |
| The Flood | 6 | Warden, hits very hard | How fast can you end it? |
| The Missing Friend | 5 | Tyrant, with his curtains | One hero is caged and their colour does not fall. Free them first, or hit the boss? |
| The Sealed Vault | 5 | none, a door | Every move is for the next lock or for more moves. Which one now? |

A chapter can have two of them since the vault: `special2`, `special2After`, at `SpecialFrom + SpecialStep` plus the chapter. The vault
opens with fight 3 of chapter 2. Its numbers are `ChapterFight.vault`; its second star is three hourglasses, and Easier gives 3 more moves.

## Out of scope

Buying, hero levels, currencies, boosters, lives, daily rewards, new boss rules, and music. The line between free and paid can later sit
between the two chapters without changing anything here.

## Build notes

- **One check guards every fight.** Random team, free picks, the saved team, Restart and the daily each build a team on their own, so
  greyed cards are not enough. Check the team and bosses against what the player owns in one place in `HeroesApp`, just before the fight
  starts, with an EditMode test that no path gets a hero the player does not own past it. The daily, the tutorial, the Fight Launcher and
  Lab previews are the named exceptions.
- **Owned heroes are worked out, not saved.** Starters, the `joins` of won fights, star steps, and the stored choices. Only the choices are
  saved. Stars never go down, so nothing can be lost and old saves need no conversion.
- `ChapterProgress` starts with the team 1,1,1,1,1, five Rares, and `GoodTeam` only checks that a hero is offered. Both must
  follow ownership, or a new player meets fight 6 with heroes they do not have.
- `allopen` is a menu setting like `chapter`, not a rule. Nothing about ownership goes into `Logic/`.
- "Has played before" is read from a key every played device has (`Heroes.Tutorial.Done`), before anything in this version writes it.
  Test an old device and a new one. The PlayMode tests run with `allopen` on unless they are about ownership.
- Fight ids are unique over both chapters: stars and the shown lines share one table.
- A Common's gem power may fill a charge bar (look at Moss's Watering), and fight 5 holds casts back. Check it, and find new first
  boards for the fights whose team changes.
- `ChapterReport` always plays team 1,1,1,1,1, and its "any team" draws from every hero, hidden ones too. It must draw from what a
  player can own at that fight.
- `Chapter1.asset` and `Chapter2.asset` are written by the Editor's data menu, never by hand.

## What the bots measured, and what changed from the plan

30 December, with Wounded heroes on and the harder hits, the player bot run without Unity, 200 fights a row, all 20 heroes offered. "Commons" is the five starters. "Dearest" is the rarest hero the
player has in each colour on a first run (the bot's own 2.2 stars a fight), one number for each way the first choice of a Rare can go
where that still matters. "Any" is a random hero they have in each colour. Run it again: `sh Tools/journeybots/build.sh _run/jb`, then
`dotnet _run/jb/jb.dll 200 6,7 commons,best,any`.

| Fight | Commons | Dearest | Any | Moves, median, Commons | Three stars, Commons |
|---|---|---|---|---|---|
| 1.1 to 1.4 | 100% | fixed team | | 16 to 23 | 48 to 62% |
| 1.5 Faces in the Fire | 92% | fixed team |  | 23 | 39% |
| 1.6 Your Five | 94% | 98, 93, 99% | 96% | 17 | 40% |
| 1.7 Brace | 96% | 97, 93, 100% | 96% | 19 | 36% |
| 1.8 Deep Roots | 96% | 100, 98, 99% | 98% | 20 | 20% |
| 1.9 The Long Winter | 92% | 91, 83, 95% | 91% | 20 | 39% |
| 1.10 Stone and Snow (hard) | 87% | 93, 81, 95% | 86% | 21 | 3% |
| 2.1 The Weak Spot | 98% | 96, 94, 99% | 96% | 21 | 13% |
| 2.2 Seeing Stars | 93% | 84, 96% | 84% | 19 | 46% |
| 2.3 First Frost | 83% | 97% | 90% | 20 | 43% |
| 2.4 All Together | 91% | 86% | 88% | 18 | 51% |
| 2.5 Hot Coals | 93% | 92% | 90% | 20 | 29% |
| 2.6 Slow to Heal | 94% | 97% | 94% | 19 | 25% |
| 2.7 Fire and Stone | 83% | 97% | 83% | 24 | 28% |
| 2.8 No Time to Lose (hard) | 72% | 62% | 66% | 20 | 34% |
| 2.9 Three in a Row | 86% | 76% | 87% | 30 | 25% |
| 2.10 The Whole Court (hard) | 72% | 73% | 71% | 41 | 14% |

The three numbers in a "Dearest" cell are for Vessa, Thorne and Wren as the first choice, in that order.

Harder hits, fight by fight (30 December). The plan was 20% everywhere, which brings the wins back to where they were. But then one hit fells a healthy hero in some fights, and the "no hero down" star goes: "Hot Coals" fell from 41
to 8% three stars. So each fight has the hardest hits that keep that star in reach, 3 to 23% up in chapters 1 and 2. Not changed: 1.1 to 1.4, where nobody loses, 1.10 and 2.8.

Where the targets are missed, and why:
- **1.10 "Stone and Snow" is 87% and not 65 to 78%.** Its hits stayed at 12 on purpose: the owner lost it three times on 30 December. Hits at 14.4 would give 72%.
- 2.1 (98%), 2.5 and 2.6 (93, 94%) are a little easier than planned, for the star's sake.
- Fights 1.6 to 1.8 go one or two points over 98% with the strongest teams.
- 2.9 with the dearest team is 76%.
- Three stars with the Commons are under 30% in 1.8, 1.10, 2.1, 2.5, 2.6, 2.7, 2.9 and 2.10. Wounded heroes does not soften that star: a fall still counts.
- A player with three stars on everything has all the Legendaries by 2.10. That is the reward for those stars.
- Fights in a row are longer than 30 moves in total (about 10 to 13 a boss). 15 a boss would be 60 moves for four bosses.
- In fight 1.5 the bot loses about 5 of 100 fights by moving one face to and fro for good. No person does that.

Star steps: a first run by the bot ends with about 45 stars (23 in chapter 1, 22 in chapter 2). The first plan (20, 28, 36, 44, 52) would have given
four Legendaries by then. At 28, 41, 47, 52 and 56 it is two, Brann early in chapter 2 and Garro near its end. The other three need better stars.

Other changes from the plan:
- Moss's Watering fills a bar, and fight 1.5 has no bars yet. The water still runs up to the hero, and the line says "Moss watered Pell" and no
  longer speaks of charge.
- Fight 1.5 has a new first board (16), which the bot wins with three stars. The old four still work with the Commons.
- The names of chapter 2: The Weak Spot, Seeing Stars, First Frost, All Together, Hot Coals, Slow to Heal, Fire and Stone, No Time to Lose, Three in
  a Row, The Whole Court. Its bosses only strike and sweep, as in chapter 1, and from fight 5 on leave their
  board pieces, because no line explains the other attacks.
