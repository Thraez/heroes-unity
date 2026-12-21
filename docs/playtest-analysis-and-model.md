# Playtest data, Toon Blast and Toy Blast lessons, and the demo-plus-unlock model

Written 21 Dec 2026. Analysis only: no code, data asset or setting was changed. Every proposal at the end waits for the
owner's go.

## 1. Playtest data

### What data exists

Six play logs, all in `_run/playlogs/`, all played in the Editor by the owner. No other logs were found:

- No `.jsonl` play logs under `AppData/LocalLow/Thraez/Heroes` (the Windows build folder).
- No Heroes install on the phone attached by USB (375 packages listed, no `com.thraez.heroes`), so no phone logs.
- Nothing in the other worktrees' `_run/playlogs/`, the sibling notes folders, or elsewhere under the user folder.

The owner's phone holds one more (pulled 21 Dec into `_run/playlogs-phone/`): a run started on 18 Dec at 18:39 with the
five Rares, left paused after 7 moves on the Colossus. Nothing in it changes the numbers below. The APK with the
logger went on the phone on 18 Dec at 16:59 (installed first on 16 Dec), and the logger reached the Editor on 18 Dec at
15:40. Play before those times was never recorded, which is why there is so little. Six runs from one player is
enough to see how the owner plays, and not enough to say which heroes players pick or where people lose.

| Log (time) | Build | Team | Result | Moves (per boss) | Minutes |
|---|---|---|---|---|---|
| 18 Dec 15:48 | `43ea05b` | Vessa, Pell, Lio, Garro, Wren | won | 92 (27, 15, 22, 28) | 8.5 |
| 18 Dec 15:56 | `43ea05b` | same | cut off on boss 3 | 34 (12, 9, 13) | ? |
| 18 Dec 16:04 | `8442612` | same | won | 102 | 10.5 |
| 18 Dec 16:15 | `8442612` | same | won | 85 | 8.0 |
| 20 Dec 00:52 | `80d989d` (today's main) | Quill, Wren, Lio, Garro, Pell | won | 101 | 9.6 |
| 20 Dec 01:01 | `80d989d` | same | won | 121 | 10.5 |

All six are runs of all four bosses. Only the two 20 Dec logs ran on today's numbers (run damage 6, long chains charge
less on by default). The team also changed between the two sets, so the extra falls on 20 Dec can't be credited to run
damage alone. Free picks was on for the 20 Dec runs (two Dusk heroes).

**The owner does not play the default game.** Five Lab switches that are off by default (`Resources/HeroesSettings`)
were on in all six logs: Revive meter, Wounded heroes, Boss counter, Colossus roots and "Show what a swap does". Two of
those are safety nets (a hero at 0 health comes back) and the boss counter makes fights easier (`State.md`, "Lab switch
Boss counter"). The heroes also used Lab abilities, not their defaults: Pell's Cast Net, Vessa's Kiln Pressure, Lio's
Longshot, Quill's Reread and Wren's Afterimage piece. Everything below holds for that setup, not for a new player's.

Method: `python Tools/playlogs/summary.py` for the overview, and a short script over the `move` and `end` lines for the
per-hero and per-move numbers below.

### What the logs show

**The owner never loses.** 5 of 5 finished runs won: 22 boss fights won, plus 2 won and 1 unfinished in the cut-off
run. Bosses took 9 to 40 moves, median about 24. The 15 Dec target for this kind of team was 35 to 50 moves a boss. A
boss got angry (past move 35) once in 23 fights, so `rageAfter` almost never matters for this player. The last run, on
today's main, was the longest (121 moves) and the closest to losing: three heroes went down and came back 6 times.

**Coming back from 0 health is what keeps the owner from losing.** Every run had a hero at 0 health. With Wounded heroes
on, the number of matches that brings a hero back is `woundNeed` (6), not `reviveNeed` (`Rules.RiseNeed`, Rules.cs:83).
The 17 Dec bot test measured how much the Revive meter is worth: with bosses hitting twice as hard, 59% won without it
and 90% with it (`State.md`, "Falling and the Revive meter"). `State.md` already says Wounded heroes should only become a
default together with harder bosses.

**The owner chains far more than the bots the balance was tuned on.** Share of moves with 5 or more links:

| Player | 5+ links | 8+ links |
|---|---|---|
| Owner, 6 logs | 12 to 21% a run | 6.9% of all moves |
| Smart bot (PlayerBot), today's rules, 100 fights a boss | 5.8% | 0.9% |
| Random bot | 1.8% | 0.1% |

Bot rows from `chain-luck.md` (shared notes folder, 18 Dec). The bot's team is different (Vessa, Mirel, Thorne, Sola,
Wren), so treat the gap as a factor of two to three, not an exact number. Even so, it explains why bot-tuned bosses fall
fast to the owner: the planner bot looks one move ahead and never builds a setup, and the owner does.

**A few moves decide each fight.** The top 10% of moves dealt 51% of all damage. With "Long chains charge less" on (4
logs), the biggest single move in each log took 24 to 42% of a boss's full health. With it off (2 logs), the biggest
took 29% in one and 90% in the other: a 17-link move of 9906 against the Colossus's 11000, which ended that fight in
12 moves. Two logs without the taper is too few to say it fixes the first-playtest problem ("just win the game crazy"),
but it hints that way.

**Damage by hero, per run** (share of the team's damage / casts / falls):

| Hero (rarity) | Run 1 | Run 3 | Run 4 | Run 5 | Run 6 |
|---|---|---|---|---|---|
| Vessa (Rare) | 25% / 11 / 0 | 26% / 9 / 0 | 22% / 8 / 0 | | |
| Pell (Common) | 18% / 11 / 0 | 21% / 10 / 1 | 22% / 12 / 0 | 29% / 11 / 2 | 22% / 10 / 5 |
| Lio (Epic) | 20% / 9 / 2 | 19% / 8 / 0 | 23% / 6 / 2 | 26% / 7 / 0 | 23% / 8 / 4 |
| Garro (Legendary) | 23% / 10 / 0 | 19% / 10 / 0 | 20% / 8 / 0 | 20% / 8 / 0 | 26% / 9 / 0 |
| Wren (Rare) | 13% / 6 / 0 | 14% / 7 / 0 | 12% / 4 / 1 | 11% / 5 / 0 | 13% / 4 / 1 |
| Quill (Epic) | | | | 14% / 4 / 2 | 15% / 4 / 0 |

Read across, with care. About 70% of all damage is plain matches, and a hero's match damage mostly follows how often
its colour comes up, so these shares say more about colours than heroes. In runs 5 and 6 Quill and Wren share Dusk,
which halves both. Split by source (bosshit events: `pot` is a match, `fin` the combo's last hit, neither is a cast):

- Pell, a Common, is the only Tide hero in every run. He is 1st or tied 1st in two runs, 2nd, 3rd and 4th in the others,
  and beats Garro, the Legendary, in 3 of 5. He casts the most (10 to 12 a run, about 3 a boss, where the design aim is
  about 2). His own cast damage is only 4 to 6% of the team's; Cast Net pulls Tide gems down, which likely feeds his
  match damage too.
- Vessa's casts (Kiln Pressure) are the biggest cast share of anyone: 7 to 10% of the team's damage.
- Wren is last in four of five runs. Her match share is 7 to 10% even as the only Dusk hero in runs 1 to 4, against 13 to
  15% for the others. She was flagged as too strong on 15 Dec (Eclipse banish); with Afterimage she is now the weakest.
- Quill's casts (Reread) are 2% of the team's damage.
- Lio and Pell hit 0 health the most (8 times each over five runs), mostly to sweeps (5 of 9 first falls).

**Boss megas:** the five finished runs' `end` lines count 9 megas that landed and 24 stopped by the boss counter (73%),
close to the bot's 76%. The owner calls the counter "cool" and "rewarding", so it stays.

**Fight length in time:** a whole run of four bosses takes 8 to 10.5 minutes, about 3.5 seconds a move and about 2.5
minutes a boss. That is a good mobile level length: one boss is a short session, a run is a long one.

**Inputs:** hero pieces were 37% of all 535 swaps, so they are central to how the owner plays. Swap places was off in
every log. Quickstep never came up (no Sola in these teams).

### What the logs can't tell us

Which heroes go unpicked, which teams win, where players lose and how a first-time player does. The owner picked two
teams and won every fight. These need other players, and the logs are the right tool for that: the format already
records team, settings, every move and the end (`docs/play-logs.md`). The missing piece is getting files off testers'
phones, since there is no share button yet.

### Balance and gameplay proposals from the data

Each has its evidence strength: **strong** (logs and bot runs agree), **medium** (consistent in the logs, one player),
**weak** (a hint only).

1. **Before Wounded heroes or the Revive meter becomes a default, make coming back cost more: `woundNeed` 6 to 9**
   (`RulesTuning`; with Wounded off, `reviveNeed` is the same knob). Medium. Coming back is what turns the owner's near
   losses into wins (6 in the last run; 59% to 90% won in the 17 Dec bot test at double damage). 12 was tried for the
   Revive meter and let a stalling team outlast the angry Veil Tyrant, so 9 sits between. Alternative: one comeback per
   hero per boss. No change needed while both stay off by default.
Since 21 Dec the kits are decided in `docs/hero-roster.md` (68292d0): Cast Net, Kiln Pressure, Longshot, Reread and
Afterimage become the defaults, so these logs now describe the default kits for those heroes. Proposals 2 to 4 are
written against that roster.

2. **Pell: Cast Net `need` 9 to 10, or a smaller Cast Net hit, after the bot check the roster already asks for.** Weak to
   medium. A Common that beats the Legendary in 3 of 5 runs and casts about 3 times a boss matters for the demo plan
   (section 3): the free team is the five Commons, and if it is as strong as the paid heroes, the unlock sells less. Now
   that Cast Net is his default, a `need` change on `pell-shoreling.asset` touches only the kit he will ship with.
3. **Wren: the roster's bar 10 to 9 is fine to try, but the logs don't prove she needs it.** Weak. She is last in four
   of five runs, but her value is board control that damage share undercounts, and in two runs she shared Dusk with
   Quill. Let the roster's bot check decide.
4. **Quill: agree with the roster's shorter bar.** Weak to medium. Reread is 2% of team damage and he casts 4 times a
   run against 8 to 12 for the others. Two logs, but the gap is large.
5. **Do not raise boss health or damage across the board.** The owner is an expert and said on 17 Dec fights should be
   "more engaging, not longer". Make difficulty a property of levels instead (Toon Blast's model, section 2): early
   levels at today's numbers, later and "hard" levels with the existing `bosshp` contract (+30% health) and other
   contracts. That gives the owner losing fights without making the first hour harder.
6. **Tune against human play, not only the planner bot.** Strong. The bot chains a third as often as the owner, so
   every bot win rate overstates how hard a fight is for a good player. `PlayReplay` can already replay a log on new
   numbers (`docs/play-logs.md`, "Replay"); a small tool that replays the owner's logs after a balance change and reports
   moves per boss would give a human benchmark. A replay parts ways once the board changes, so it measures the opening
   only; still better than nothing.
7. **Keep "Long chains charge less" on.** Weak, but no reason to undo it: one of the two logs with it off had a one-move
   kill of 90% of a boss.
8. **Add a share button for play logs on Android**, so testers can send files. Needed before any playtest with other
   people can answer the "which heroes, where do people lose" questions.

## 2. What Toon Blast and Toy Blast do that Heroes could use

Source: the re-lab teardowns in `E:/research-data/re-lab/toon-blast/findings/` and `toy-blast/findings/`. Both are
static teardowns of the Android builds: they show what the code and shipped level data do, with no live win rates or
session data. Below, "TB" is the Toon Blast folder and "TY" the Toy Blast folder.

Filtered against the owner's own rules: no preview gems, no pointing before a clear, no new taps or buttons
(`docs/hero-kits-feedback-2.md`), the landing preview rejected on 18 Dec (`State.md`), and charge that does not grow
with chain length (`chainChargeMax` 1).

### Keep

- **Flat move band, difficulty from content.** Toon's median budget is 24 moves across almost 12,000 levels and barely
  moves from level 50 to level 1000; goal types and obstacle kinds per level grow instead (TB/mechanisms.md §17,
  TB/config-tables.md §2). For Heroes: keep a boss at roughly 25 to 35 moves and make later levels harder through boss
  traits, contracts and combinations, not by stretching fights.
- **Hard levels on a schedule, labelled.** Toon grades every level from very easy to super hard; the first hard level is
  30, the first super hard 36, and every 100th is super hard, with about the same move count (TB/mechanisms.md §18).
  The report's lesson is that the label tells players to expect a loss. For Heroes: a "hard" tag on some campaign
  levels, shown on the level card, using contracts.
- **One new thing at a time.** Toon brings in balloons at level 1, crates at 4, both at 7, bubbles at 11 and so on
  (TB/gameplay-six.md §4); Toy does the same (TY/gameplay-six.md §4). For Heroes: the campaign brings in one boss
  mechanic, one switch or one hero kind per few levels: plain matches, then blasts, then hero pieces, then the counter,
  then roots. Today the game shows all of it at once, behind a tutorial of 8 steps.
- **A fixed, learnable combo table.** Toon resolves special pairs in a fixed priority order (TB/gameplay-six.md §2). Heroes
  has special fusion; the lesson is to make its outcomes a short table the player can learn, shown on the help page.
- **Stars per level for replay.** Each Toon level has three score thresholds (TB/config-tables.md §2). Heroes already
  gives stars; tie them to each campaign level and show the total on the map.
- **A visible retry help that is the same for everyone.** The comparison file's own advice (TB/gameplay-six-comparison.md):
  any help after losses must be shown and must not depend on spending. For Heroes: after two losses on a level, offer
  "Easier: boss health -15%" as a plain button, and record that the level was won on easier.

### Leave out

- **Hidden adaptive difficulty.** Toon picks a skill tier from your recent tries and quietly adds or removes up to 10
  moves; a win streak can cut moves; a comeback after a break hides the cuts (TB/decisions.md DC3 to DC8). Toy can arm
  colour help after any purchase (TY/decisions.md DC2). This is the dark pattern in both games. A premium game has no
  reason for it.
- **Lives, timers, continues for coins, booster stock, pass, card collection with a hidden pity counter, bot-filled
  races, welcome-back gifts, shop offers before hard levels** (TB/decisions.md DC12, DC13, DC25, DC26; TY/decisions.md
  DC23, DC24). All exist to sell.
- **Preview before commit** (the digest's top idea, TB/gameplay-six-comparison.md). The owner already turned down the
  landing preview. "Show what a swap does" stays a Lab switch the owner can use.
- **Charge that grows with combo size** (B.E.A.M.'s 1, 3, 5, 7, 9 table). It goes against the decision that a match fills
  a bar the same anywhere in a chain, made because chains were winning fights alone.
- **Ability shots that spare specials.** Toon's B.E.A.M. projectiles skip rockets and bombs while goals still need hits
  (TB/beam-target-eligibility.md). It clashes with the owner's rule that a break sets off blasts and prisms like a blast
  does (`docs/hero-kits-feedback.md`, rule 5).

### Not covered by the reports

Win rates, level and session durations, tutorial text and the pre-level booster list. Heroes' own number for session
length is the one above: about 2.5 minutes a boss.

## 3. The free demo plus one-time unlock

### Start from what exists

The game today is 4 bosses, 17 heroes (20 once the roster in `docs/hero-roster.md` is built) and Lab switches. There is no campaign, no level list, no progress save beyond
best results, and no store code (`Packages/manifest.json` has no `com.unity.purchasing`). A full run of all four bosses
takes about 10 minutes. So "20 to 50 free levels" is content still to build, and the free/paid line has to be drawn on a
game that doesn't exist yet. The plan below says what to build so the line can sit in a sensible place.

Hero roster by rarity, as decided in `docs/hero-roster.md` (21 Dec). Three heroes are still to be made:

| Rarity | Ember | Tide | Grove | Sun | Dusk |
|---|---|---|---|---|---|
| Common | Pyra | Pell | Moss | Dawn | Vey |
| Rare | Vessa | Mirel | Thorne | Sola | Wren |
| Epic | new Fuse hero | Oska | Lio | Orrin (up from Rare) | Quill |
| Legendary | Brann | new Deep hero | new Bloom hero | Garro | Ione |

One hero per colour per rarity, 20 in all. That suits a demo well. The five Commons make a full starting team with no
gaps, and a Rare draft of 1 from 3 can always offer three different colours. One snag from the roster doc affects
gating: without Free picks the team screen offers only the first three heroes of each colour (`Rules.NewGame`,
`TeamPickScreen.HeroesOf`), so the lock has to work on hero identity, not list position, once that is fixed.

### What I agree with

- **One app, free section, one-time unlock, progress kept.** This is the model both stores point to. Apple: "Demos, betas,
  and trial versions of your app don't belong on the App Store", and 4.3(a) says "Don't create multiple Bundle IDs of the
  same app" and suggests one app with in-app purchase (App Review Guidelines 2.2 and 4.3, last updated 16 Oct 2026,
  https://developer.apple.com/app-store/review/guidelines/). Google's spam policy lists "Creating multiple apps with highly
  similar functionality, content, and user experience" (https://support.google.com/googleplay/android-developer/answer/9899034).
  So ChatGPT was right to prefer one app over a separate demo app: a demo app is against Apple's rules and risky on
  Google.
- **The unlock is a non-consumable in-app purchase.** Apple 3.1.1: unlocking features "you must use in-app purchase", and
  you should have "a restore mechanism for any restorable in-app purchases". Google: unlocking content in a free app must
  use Play Billing (Payments policy, https://support.google.com/googleplay/android-developer/answer/9858738), and
  non-consumables are "permanently associated with the user's account", with "unlocking additional game levels" as an
  example (https://developer.android.com/google/play/billing/one-time-products). Google refunds a purchase not
  acknowledged within three days (https://developer.android.com/google/play/billing/integrate; read from a summary of
  that page, not its exact text, so check it when building).
- **A draft of 1 Rare from 3, with a try before you pick.** It fits: the Lab already has a quiet stand-in fight for
  previews, and the owner likes choice. Trying a hero for a short fight before picking is premium-friendly.
- **Written clearance from the employer first.** Strongly agree, and I'd go further below.

### What I disagree with

- **A time-limited trial: don't.** Here I agree with ChatGPT's choice of free content over a 7-day trial. A trial is allowed: Apple lets "Non-subscription apps ... offer a free time-based trial
  period" through a Non-Consumable IAP "at Price Tier 0" named "XX-day Trial", and the app must state the duration, "the
  content or services that will no longer be accessible when the trial ends", and the charges (3.1.1). Google has no
  built-in free trial for one-time products: the purchase options are buy and rent, and the offers are pre-order and
  discount (https://developer.android.com/google/play/billing/one-time-product-multi-purchase-options-offers), so the app
  would have to run the clock itself and document it (Behaviour transparency,
  https://support.google.com/googleplay/android-developer/answer/17006354). It's still the wrong fit. With 4 bosses and
  10-minute runs, 7 days is the whole game. A clock that takes things away is the timer pressure the owner wants out
  of the game. And it doubles the work: two kinds of gating, one per store. A content demo does the same job with one
  rule.
- **Two or three rare picks in the free part: too many.** There are only 5 Rares. Three free picks gives away more than half of them
  and most of the "new hero" feeling the unlock has to sell. One pick, at the end of the free chapter, is the hook: the
  player chooses, tries, keeps it, and sees the other two locked.
- **20 to 50 free levels: too many for the size of the game.** My judgment is that free should be a fifth to a quarter of
  the content, and the two cited games give away less: Super Mario Run's free part is the first three of 24 courses
  ([AppleInsider](https://appleinsider.com/articles/16/12/15/what-the-super-mario-run-in-app-purchase-gets-you-for-999),
  [Mac Observer](https://www.macobserver.com/news/super-mario-run-in-app-purchase/)), and Slice & Dice's mobile demo is
  described as 12 levels with one purchase for the rest
  ([TouchArcade](https://toucharcade.com/2024/04/17/slice-and-dice-iphone-review-ipad-ios-dice-based-roguelike-dungeon-crawler-steam-deck-controller/)).
  Both are press and review sources, not the stores, and may be out of date. If the full game is 4 chapters of about 12
  levels, the free part is chapter 1 plus one more level that ends in the draft. 50 free levels would be more than the
  whole game has today.
- **A free download with an in-app purchase is listed exactly like a free-to-play game.** This is the point the
  clearance has to cover. On both stores the listing says the app is free and offers in-app purchases (Apple 2.3.2
  requires the app to "clearly indicate whether any featured items, levels ... require additional purchases"; Google
  requires the listing to say payment is needed, Payments policy section 6). A lawyer for the employer could read
  "free app with in-app purchases" as free-to-play. Ask for clearance that describes the model in words: one free
  download, one non-consumable unlock at a fixed price, no ads, no consumables, no currencies, no energy. If the
  employer won't sign that, the fallback is a paid app with no free part, which is clearly not free-to-play but sells
  much worse without a demo.

### Where the line should sit

| | Free (demo) | Full game (one unlock) |
|---|---|---|
| Heroes | 5 Commons, plus 1 Rare drafted from 3 at the end of chapter 1 | All 20; the drafted Rare stays |
| Bosses | Hollow Colossus and Rime Warden (the two simplest traits) | All four, plus any new ones |
| Content | Chapter 1, about 12 levels, normal and one "hard" level | Every chapter, hard levels, runs of several bosses |
| Modes | Campaign only | Daily fight, free picks (the Lab is hidden in release builds for everyone) |
| Progress | Saved | Kept as is after the unlock |

Before picking the boss split, read the boss kits: if the Veil Tyrant is a better first impression, swap it in. The
rule is two of four bosses free, not which two.

Unrelated to the model, but it affects it: today Pell (a Common) is one of the strongest heroes (section 1). If the free
team is as strong as the paid one, the unlock has nothing to sell. Balance around rarity before release (owner, 17
Dec: "eventually we will balance power around level rank and rarity").

Family sharing differs by store: Apple supports Family Sharing for non-consumables (App Store Connect help, "Turn on
Family Sharing for in-app purchases", read from a summary, not the exact text); Google Family Library excludes in-app purchases: "You can't share in-app purchases
and apps downloaded at no charge" (https://support.google.com/googleplay/answer/7007852). Not a reason to change the
model, but worth knowing.

### How gating could work in this codebase

Built so the rules (`Logic/`) never know about money, and one check guards every way into a fight.

- **What is free lives in data.** A `DemoTuning` asset (one class in `Presentation/Tuning/`, per the project's tuning
  pattern) lists free heroes, free bosses and free chapters. No hero or boss asset changes; designers move the line
  without code.
- **One entitlement.** A small `Entitlement` class in a new `Presentation/Store/` folder: `bool Full`, set by the Unity
  In-App Purchasing package (to be added) for one non-consumable, cached in `PlayerPrefs`, rechecked at start and from a
  Restore button (Apple expects one). An Editor-only override for testing.
- **Progress apart from the unlock.** A `Progress` store (levels cleared, stars, the drafted Rare) that the unlock never
  touches, so buying keeps everything.
- **One choke point.** `HeroesApp` checks the team and boss against `Entitlement` and `DemoTuning` just before it calls
  `IFightHost.StartWith`. The screens show locks (`TeamPickScreen` cards, `BossSelectScreen` entries), but the real check
  is the choke point, because several paths build teams on their own: the daily fight's `DailyFight.RandomFree`, free
  picks (`HeroesApp.FreeTeam`), and the Lab's ability picks. The Editor Fight Launcher is Editor only and can stay
  open.
- **Hide the Lab and the Dev section in release builds**, or a free player reaches every switch.
- **Tests:** an EditMode test that, with `Full` false, no path (team pick, free picks, daily fight, restart) can start a
  fight with a locked hero or boss.
- **The campaign comes first.** Levels can be built cheaply from what exists: a level is a boss plus contracts (the
  `bosshp` contract already exists), a hero level and rank, and a seed range. That gives many levels from four bosses,
  though four bosses will feel thin across 50 levels. More bosses are the real content cost.

### About the cited examples

Both games ChatGPT cited do use the model: a small free part and one purchase for the rest (sources above). I did not
check their sales, so they show the model is allowed and in use, not that it pays. The store rules above are from
Apple's and Google's own pages, read on 21 Dec 2026.

## Proposed changes, in priority order

Nothing below is done. Each needs the owner's go, and rules changes follow AGENTS.md (one per commit, an EditMode test,
re-record or retire parity recordings).

1. **Employer clearance in writing** for the exact model (one free download, one non-consumable unlock, no ads,
   consumables, currencies or energy). Owner's task, and it blocks everything in the demo list.
2. **Android share button for play logs**, then a playtest with two or three other people. Without it the hero and loss
   questions stay open.
3. **Tool: replay the owner's logs on new numbers** and report moves per boss, as a human benchmark beside the bots.
4. **Balance: `woundNeed` 6 to 9** (medium evidence), only when Wounded heroes or the Revive meter becomes a default.
   One change, with a bot run before and after.
5. **Balance: Pell's Cast Net `need` 9 to 10** (weak to medium), after the roster's bot check; and back the roster's
   shorter bar for Quill.
6. **Gameplay: campaign of levels built from boss plus contracts**, with one new mechanic every few levels, a "hard" tag
   on scheduled levels, and stars per level.
7. **Gameplay: visible "Easier" retry after two losses**, the same for everyone.
8. **Demo gating:** `DemoTuning`, `Entitlement`, `Progress`, the `HeroesApp` choke point, locked cards, the Rare draft with
   a short try fight, Lab hidden in release, and the gating test. After the campaign exists.
9. **Balance before release:** commons weaker than rares, epics and legendaries, so the unlock adds power.
10. **Wait for more data:** Wren (the roster's bar 10 to 9 is for the bots to settle, not these logs).
11. **Not recommended:** a timed trial, a separate demo app, more than one free Rare pick, raising boss numbers across the
    board, ability shots that spare specials.
