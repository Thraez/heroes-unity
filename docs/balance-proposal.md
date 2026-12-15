# Balance and rules proposal (answer to the 15 Dec design feedback)

Written 15 Dec from a read of `Logic/Data.cs`, `Logic/Rules.cs`, the data assets and their builder. Nothing here is
applied yet. Every proposal is tagged:

- **(a) data**: a number in a data asset, doable today.
- **(b) presentation**: a change outside `Logic/` only.
- **(c) Logic**: needs `Assets/Heroes/Logic/` changed. That means the HTML game is changed first, the C# ported line by
  line, and the parity hashes redone.

## 0. Read this first: data changes are not free either

**How a number reaches the game.** `HeroesCatalog.ApplyAtStart` runs before the first scene in Play mode and in builds.
It copies every `HeroAsset` (`Assets/Heroes/Data/Heroes/<slug>.asset`) and `BossAsset` (`Assets/Heroes/Data/Bosses/<slug>.asset`)
over the matching `Data.Heroes` and `Data.Bosses` entry by name (`HeroAsset.WriteTo`, `BossAsset.WriteTo`). The assets on
disk today equal the code values exactly.

**How to change one.** Edit the field in the Inspector. `Heroes > Data > Build assets from code defaults` (batchmode
`HeroesDataMenu.BuildAll`) keeps a changed field. Each asset stores its `codeBaseline`, and a rebuild only touches fields
still equal to it. `Reset to code defaults` (`ResetAll`) overwrites everything. Never hand-edit the YAML.

**The catch.** `Tests/EditMode/FlowTests.cs` `ParityHoldsAfterCatalogApply` applies the shipped catalog and asserts the
run-of-three hash and the Hollow Colossus hash. The designer guide says the same thing twice: lines 69-70 promise that hero
and boss numbers are "fine to edit", and line 216 tells you to undo any change that fails parity. Both cannot hold. Any (a)
change below fails that test if it touches one of these:

- any hero the bot fingerprint uses. That is every hero except Garro Sunhammer, Orrin Stonevow and Quill Marrow.
- a field of the first three bosses that the fingerprint reads. The Cinder Swarm is not in either asserted hash.

The fingerprint plays with every Lab switch off, and `PlanAttack` only reads `pieceAt` and `pieces` when Boss pieces is
on. So these pass the test today with no sign-off: any `pieceAt` or `pieces` change on any boss, every Cinder Swarm change,
and Garro, Orrin and Quill.

`ParityTests.cs` itself runs on code values, since EditMode never runs `ApplyAtStart`, so it stays green.

**The rule is the problem here, not the tuning.** I would re-scope `ParityHoldsAfterCatalogApply`: assert that a catalog
built from code defaults changes nothing (`CatalogFromCodeDefaultsChangesNothing` already does that), and drop the
shipped-catalog hash. Then fix the two lines in `docs/designer-guide.md`. That is a test and doc edit, not Logic. It does
mean the Unity numbers knowingly drift from `heroes.html`. The owner has to say yes to that once.

**The bot fingerprint (what the parity hashes replay).** `HeroesBot.Fingerprint` plays five fixed teams
(`FpTeams`: picks 11111, 00000, 21100, 02210, 12002). Each runs careful and careless, 8 seeds each, Lab all off, no
contracts, level 1. That makes 80 fights per hash, and there are five hashes: the run of three plus each boss alone.
Because every hash plays all five teams, a Logic change that touches any fingerprint hero in a default-Lab fight moves all
five hashes. `Tools/parity/run-parity.sh` adds four Lab/contract mixes (labA to labD) with full event traces.

A Logic change whose new behaviour is off at the code defaults keeps every hash, for example one gated behind a new Lab
switch or a data field that defaults to 0. It still breaks the port rule unless `heroes.html` gets the same change.

## 1. Every hero does decent damage

### The measure

A hero's colour gets about a fifth of all matches. Per plain 3-match of its colour, a hero deals `atk` and gains 1 charge.
An ability is worth `ability damage / need` per 3-match. So the damage a hero is worth per own 3-match is
`atk + ability damage / need`. This leaves out heals, shields, stuns and other utility on purpose, so the support numbers
look low here by design. Three assumptions: 5 Tide gems on the board for Riptide, 25% team health missing for Night Cut,
and Kindle's burn counted in full. Elements (on by default in Unity) scale a hero by 1.5 or 0.75 against a given boss on
top of this.

### Today (level 1, rank 0)

| Hero | Colour, rarity | HP | atk | need | Ability hit | Ability damage (x atk) | Per own 3-match | Share from matches |
|---|---|---|---|---|---|---|---|---|
| Pyra Flint | Ember, Common | 100 | 28 | 14 | 8 + burn 40 | 1344 (48x) | 124 | 23% |
| Vessa Coalheart | Ember, Rare | 115 | 32 | 16 | 31 | 992 (31x) | 94 | 34% |
| Brann Ashward | Ember, Legendary | 170 | 32 | 17 | 13 | 416 (13x) | 57 | 57% |
| Pell Shoreling | Tide, Common | 120 | 24 | 14 | 16 | 384 (16x) | 51 | 47% |
| Mirel Tidecall | Tide, Rare | 135 | 26 | 16 | 10 | 260 (10x) | 42 | 62% |
| Oska Deepfang | Tide, Epic | 120 | 34 | 16 | 5 per Tide gem | 850 (25x) | 87 | 39% |
| Moss Tender | Grove, Common | 170 | 20 | 14 | 8 | 160 (8x) | 31 | 64% |
| Thorne Mossback | Grove, Rare | 200 | 22 | 16 | 10 | 220 (10x) | 36 | 62% |
| Lio Briarshot | Grove, Epic | 120 | 30 | 17 | 10 | 300 (10x) | 48 | 63% |
| Dawn Kestrel | Sun, Common | 115 | 26 | 14 | 10 | 260 (10x) | 45 | 58% |
| Sola Brightstep | Sun, Rare | 120 | 28 | 16 | 10 | 280 (10x) | 46 | 62% |
| Garro Sunhammer | Sun, Legendary | 160 | 34 | 17 | 18 | 612 (18x) | 70 | 49% |
| Orrin Stonevow | Sun, Rare | 210 | 18 | 16 | 8 | 144 (8x) | 27 | 67% |
| Vey Duskling | Dusk, Common | 115 | 30 | 14 | 10 | 300 (10x) | 51 | 58% |
| Wren Gloamweaver | Dusk, Rare | 125 | 28 | 16 | 10 | 280 (10x) | 46 | 62% |
| Ione Duskward | Dusk, Legendary | 110 | 40 | 17 | 21 + up to 80 | 1640 (41x) | 137 | 29% |
| Quill Marrow | Dusk, Epic | 120 | 28 | 15 | 10 | 280 (10x) | 47 | 60% |

The spread is 27 to 137, five to one. The four heroes the owner means are Orrin (27), Moss (31), Thorne (36) and Mirel
(42). Their match hit of 18 to 26 is also what the player sees on every single match. Two heroes sit far above the rest:
Pyra, whose burn alone is 40x attack (more than Vessa's whole nuke, on a Common), and Ione.

### Proposed

The rule I used: match attack sits in a narrow band of 26 to 36, so every match lands a visible number. Every ability hits
for at least 10x attack, and the pure utility abilities hit for 12x. Tanks pay for the higher attack with some health. The
three outliers come down a little, so team power stays level.

| Hero | HP | atk | Ability change | Per own 3-match | Why |
|---|---|---|---|---|---|
| Pyra Flint | 100 | 28 | burn pow 40 to 32 | 124 to 108 | Still the best Common for damage; no longer above Vessa's nuke |
| Vessa Coalheart | 115 | 32 | hit 31 to 28 | 94 to 88 | The nuke stays the biggest single hit |
| Brann Ashward | 170 | 32 | hit 13 to 14 | 57 to 58 | Revive is the value |
| Pell Shoreling | 120 | 24 to 28 | none | 51 to 60 | Matches visible; siphon heals scale with it |
| Mirel Tidecall | 135 | 26 to 28 | hit 10 to 12 | 42 to 49 | Floor |
| Oska Deepfang | 120 | 34 to 32 | none | 87 to 82 | Band ceiling for an Epic |
| Moss Tender | 170 to 160 | 20 to 26 | hit 8 to 10 | 31 to 45 | Biggest lift; rally stays the point |
| Thorne Mossback | 200 to 185 | 22 to 26 | hit 10 to 12 | 36 to 46 | Floor; health pays for it |
| Lio Briarshot | 120 to 115 | 30 to 34 | hit 10 to 16 | 48 to 66 | See section 2 |
| Dawn Kestrel | 115 | 26 to 28 | hit 10 to 12 | 45 to 52 | Floor |
| Sola Brightstep | 120 | 28 | hit 10 to 12 | 46 to 49 | Rush carries her (section 5) |
| Garro Sunhammer | 160 | 34 to 32 | none | 70 to 66 | Forge +50% already multiplies his team |
| Orrin Stonevow | 210 to 195 | 18 to 26 | hit 8 to 10 | 27 to 42 | Biggest outlier at the bottom |
| Vey Duskling | 115 | 30 | none | 51 | Hex +50% is a team multiplier |
| Wren Gloamweaver | 125 | 28 | hit 10 to 12 | 46 to 49 | Floor |
| Ione Duskward | 110 | 40 to 36 | hit 21 to 18, pow 80 to 60 | 137 to 106 | Still the top Legendary; see also section 6 |
| Quill Marrow | 120 | 28 | hit 10 to 12 | 47 to 50 | Floor |

Spread after: 42 to 108, about 2.5 to 1 instead of 5 to 1.

**Team power and boss health.** Over all 177 legal teams (one hero per colour, picks 0 to 2, cost at most 12), the average
team goes from 312 to 319 (+2.3%). The weakest team goes from 220 to 250 (+13%) and the strongest from 440 to 414 (-6%).
On the five fingerprint teams the change runs from -5% to +11%. A +2% average is inside the error of this measure, so I
would leave boss health alone. If the bot (see "what I would do first") shows faster wins, raise every boss `hp` and
`solo.hp` by the same share, about 2 to 3%.

**Kind: (a).** Fields `hp`, `atk`, `ability.hit` and `ability.pow` on each `HeroAsset`. The ability text updates on its own,
because `#hit` and `#pow` are filled from the numbers. It trips `ParityHoldsAfterCatalogApply` (section 0). No Logic
change.

## 2. Lio Briarshot: Overgrowth turns gems Grove, but only Lio uses Grove

**What it does today.** `DoSpecial`, convert branch (`Rules.cs:325-330`): it finds the most common colour other than Grove,
turns every gem of it into Grove, hits for 10x attack, and starts a resolve. The cascade pays out as Grove matches at Lio's
30 attack. It also takes away that colour's matches from its own hero.

**Why a second Grove hero does not help.** A match splits its damage across the living heroes of that colour
(`Rules.cs:667`, divided by `K`). Two Grove heroes share the same hit, so even with Free picks a second Grove hero adds
no damage. Only Lio's own numbers make the conversion pay.

| Option | What | Kind | Cost |
|---|---|---|---|
| A | Make him a damage hero: atk 30 to 34, hit 10 to 16 (as in section 1) | (a) `lio-briarshot.asset` atk, ability.hit | Trips the catalog parity test |
| B | Cast more often: need 17 to 14 (with Wants on, his Want is chains, which convert makes; Wants is off by default) | (a) `need` | Same |
| C | Convert into a teammate's colour instead of Grove: the living ally with the highest attack, or the hero in the next slot. Text: "Turns the most common colour into your strongest ally's colour" | (c) `DoSpecial` convert branch, about 3 lines | Lio is in fingerprint team 02210, so all five hashes move |
| D | Turn the gems into blasts of their own colour instead of recolouring them. N gems become row-and-column blasts, which feeds section 3 | (c) convert branch, about 3 lines (`g.sg[j] = 1`) | All five hashes move |
| E | The cascade right after Overgrowth pays the hero whose colour was taken, not Lio | (c) a flag on `Res` plus a check in the match payout, about 8 lines | All five hashes move |

I would ship A now. It answers the owner's own words, "unless he has high damage". If the ability still feels flat after
a playtest, C is the fix that turns it into a team ability. D is the flashier one, but it needs section 3 settled first.

## 3. Stacked special gems going off at once

**What happens today.** `ResolveStep` (`Rules.cs:611-720`) fires every special in this step's matches, and every special
those blasts catch, in one breadth-first loop over a single shared `gone` array (`Rules.cs:645-657`). Gravity runs once at
the end. No special is lost unfired: a caught special is always added to the fire list (`Rules.cs:654`). The waste is
overlap. A blast only clears and pays for cells that are not already gone (`hit = cells.Where(i => !gone[i] ...)`, line
653).

On the 5 x 5 board a row-and-column blast covers 9 cells. Two blasts on the same row pay for 9 + 4 = 13 cells, not 18. A
blast caught inside another blast's cross often pays for only 2 or 3 new cells. Each cleared extra cell is worth 0.5x
attack for its colour's hero plus a fifth of a charge (`Rules.cs:690-701`). So the second special is worth roughly a third
of the first.

| Option | What | Kind | Cost |
|---|---|---|---|
| A | Stagger the pops visually only (BoardFx already delays blast pops by distance through `blastReach`) | (b) `BoardFx.cs`, `BoardFxTuning` | No rules change, so the waste stays. Gravity runs in the same step and the next step comes 0.33 s later, which caps how long the stagger can be |
| B | Damage floor: a blast pays for its whole area, counting cells another blast already cleared. The board result stays the same | (c) blast loop in `ResolveStep`, about 4 lines (count `cells` for `per`, not just `hit`) | Moves every fight where two specials fire together: all five hashes |
| C | One at a time: fire only the first pending special per resolve step, then gravity; the rest stay primed and fire on the next steps on a refilled board | (c) `ResolveStep` about 30 lines (a primed list carried through `Gravity`, which already moves `sg`), `FuseCells` and the bot's lookahead about 10 more | All five hashes move, and every run-parity trace with specials changes |

C is what the owner describes. It has two side effects, both good. Each later special hits fresh gems that can start their
own matches. Each step is a chain step, so `ChainMul` rises by 15% per special. The cost is time: 0.33 s per queued
special. It adds no boss pressure, because the boss clock and the timed-mode tick both wait while `g.res` is set. I would
take C to the HTML game. B is the cheap fallback if C feels slow in play.

## 4. Bosses do more on the board and act more often

### Today

| Boss | First attack | Then every | Pattern (normal attacks) | Mega (every 4th attack) | Pieces (with Boss pieces on) |
|---|---|---|---|---|---|
| Hollow Colossus | 5 moves | 4 | strike 15 (on the top dealer of the last 5 moves), strike, sweep 9 each | Hollow Crush, strike x3, 5 moves to charge | slot 1 of the pattern: spike, shell |
| Rime Warden | 4 | 3 | strike 12, frost (2.5 each, ices 4 gems for 5 moves), slash (9 to one hero, freezes its column 3 moves), sweep 7 | Whiteout, strike x3, ices 4 | slot 1: lock, shell, spike |
| Veil Tyrant | 4 | 3 | strike 12, silence (7.2, mutes 3 moves), drain (every bar loses 40%), strike, silence | Void Verdict, strike x3, silences | slot 3: spike, eye |
| Cinder Swarm | 3 | 2 | strike 8, sweep 5 each, strike | Wildfire, sweep x3 | slot 1: spike, eye |

**One finding that changes the picture.** Boss pieces is on by default in Unity (`HeroesSettings.asset`). A placed piece
does not come with an attack: it replaces the pattern entry at `pieceAt` (`PlanAttack` at `Rules.cs:85`, `BossAttack` at
152-156). The real attack only happens when placing fails, which needs 3 pieces already down or no legal cell. So today,
in the default game:

- The Rime Warden almost never casts frost, its main board move, because frost sits at slot 1. This is from reading the
  code, not from a measured fight.
- The Cinder Swarm almost never sweeps, though its card says "strikes and sweeps".
- The Colossus loses its second strike, and the Veil Tyrant its second strike.

Moving `pieceAt` or lengthening `pattern` fixes this with data alone.

Things to know before lowering `turns`:

- Growth (`grow`) compounds per attack, so more attacks means faster growth per move.
- A break pushes the next attack back by `turns` moves, so a smaller `turns` makes a break worth less.
- The Boss acts sooner contract floors the wait at 1. At `turns` 2 that means an attack every move. The Cinder Swarm is
  already there.
- A borrowed kind needs its companion numbers set. Frost with `ice` or `thaw` at 0 ices nothing, and slash with
  `slashThaw` 0 freezes nothing. On the three bosses that do not use them today, these numbers are 0.

In the table below, damage per move is the team total from normal attacks and megas, ignoring growth.

### Options, mild to bold

**Hollow Colossus** (today about 7.1 per move with pieces off and 6.2 with pieces on; an attack every 4.25 moves)

| | Change | Kind | Effect |
|---|---|---|---|
| Mild | `turns` 4 to 3, `first` 5 to 4, `strike` 15 to 12, `sweep` 9 to 7 | (a) `hollow-colossus.asset` | Acts every 3.5 moves; 6.8 / 5.9 per move, about the same pressure |
| Medium | Mild plus `pattern` [strike, slash, sweep], `slash` 10, `slashThaw` 2, `pieceAt` 0 (the piece replaces a strike, not the slash) | (a) data; (b) the Colossus view has no slash, so it plays a strike today (`Colossus.cs:707`) and needs a "root slam" animation | Locks the target's column for 2 moves each cycle; 6.6 / 5.8 per move. A slash ignores the top-dealer rule and picks a random target (`BossTarget`) |
| Bold | A new "root" attack: the strike also puts shells on 2 gems in the struck hero's column | (c) new kind in `BossAttack` and `Aimed`, about 8 lines; presentation `RuleWords` list and an animation | Five hashes move only if the code defaults use it; adding it to a boss through data alone keeps them |

**Rime Warden** (6.2 / 5.6 per move, an attack every 3.5 moves)

| | Change | Kind | Effect |
|---|---|---|---|
| Mild | `pieceAt` 1 to 0, so the piece replaces the strike and frost comes back | (a) `rime-warden.asset` | Same damage; ice actually appears every cycle |
| Medium | Mild plus `turns` 3 to 2, `mega.turns` 5 to 4, damage x0.75 (`strike` 9, `frost` 2, `slash` 7, `sweep` 5, `mega.mul` stays 3), `ice` 4 to 5, `thaw` 5 to 3 | (a) | An attack every 2.5 moves; 6.5 / 5.9 per move. Shorter thaw so more ice does not mean locked boards |
| Bold | Passive chill: on every move the boss does not attack, 1 random gem ices for 2 moves | (c) `Tick`, about 4 lines, reusing `IceRandom` (which already keeps 3 plays open) | Hashes keep if driven by a new boss field that defaults to 0 |

**Veil Tyrant** (4.2 / 3.7 per move; least board play of the four)

| | Change | Kind | Effect |
|---|---|---|---|
| Mild | `pieces` [eye, lock, spike], `pieceAt` 3 to 1 | (a) `veil-tyrant.asset` | Locks add board play. The piece replaces the first silence, not a strike |
| Medium | Mild plus `pattern` [strike, silence, drain, strike], `turns` 3 to 2, `mega.turns` 5 to 4, `strike` 12 to 10, `drainAll` 0.4 to 0.3 | (a) | An attack every 2.5 moves; 5.0 / 4.2 per move. A lighter drain more often feels like pressure, not a reset |
| Bold | A "veil" attack: bans the colour of the hero with the fullest bar for 3 swaps, reusing Wren's `g.ban` | (c) `BossAttack`, about 5 lines; Wren's Eclipse veiled-gem art already draws a ban (b) | Same hash note as above |

**Cinder Swarm** (11.6 / 9.1 per move; already acts every 2.5 moves)

| | Change | Kind | Effect |
|---|---|---|---|
| Mild | `pieceAt` 1 to 2, so sweeps come back and the piece replaces the second strike | (a) `cinder-swarm.asset` | 11.6 / 10.8 per move: its stated identity returns |
| Medium | `pattern` [strike, sweep, strike, strike], `pieceAt` 3, `pieces` [spike, eye, shell], `first` 3 to 2 | (a) | The shell gives the player a piece worth cracking (2 charge); 11.2 / 10.6 per move |
| Bold | "Embers": a sweep also lights 2 gems; an unmatched ember after 2 moves burns its column's hero for a small hit | (c) a new piece kind in `PieceTick` and `PieceHit`, about 8 lines; `PieceMax` 3 to 4 is a const, 1 line | Hash note as above for the kind; changing `PieceMax` moves every pieces trace (labB, labD) |

**Across all bosses (c):** the boss board pieces cap at `PieceMax = 3` (a const). Raising it is one line, but it moves the
pieces traces. A telegraph of the next attack's target already exists in presentation. Showing what the boss will do on the
board next turn is (b) and adds pressure without any rules change.

Changes that pass `ParityHoldsAfterCatalogApply` today: every `pieceAt` and `pieces` change, so all four Mild rows
except the Colossus one, and everything on the Cinder Swarm. `turns`, damage, `pattern` and mega changes on the first
three bosses trip it.

**Two hidden rises in the Medium rows.** The per-move figures above ignore growth.

- `mega.turns` 5 to 4 gives one move less to deal the `megaBreak` 6%. Pair it with `megaBreak` 0.06 to 0.05.
- `turns` 3 to 2 means about 40 attacks per 100 moves instead of 29. At `grow` 1.01 that is x1.49 by move 100 against
  x1.33 today. Pair it with `grow` 1.01 to 1.007, which gives x1.32.

**Card text lives in the same asset.** `line` and `traits` hard-code "every 4 moves", "every 2 moves", "ices four gems",
"for 3 moves" and "takes 40% of every hero's bar". Every option that changes `turns`, `ice`, `slashThaw`, `drainAll` or
the pattern needs its `traits` line rewritten in the same edit, or the boss card lies.

## 5. Rush (Quickstep, Sunforge): longer, and paused during animations

**Where the clock runs.** In `Rules.Step`, `Rules.cs:390-404`:

```
double rdt = g.res != null ? 0 : dt;
g.rush = Math.Max(0, g.rush - rdt); g.rushT += rdt;
```

**What already pauses it, found by reading:**

- Any resolve in flight (`g.res` set: from the swap to the last cascade step, 0.33 s per step).
- An ability cutscene: `Step` returns at line 380 while `g.cine` is set (1.2 s of rules time per cast).
- A hero queued to fire, an open boost offer, and a pending offer: `Step` returns before reaching the rush code (lines 373,
  383-389).
- The cutscene hold: `HeroesGame.Update` skips `Rules.Step` entirely while `CutsceneDirector.HoldRules()` is true. In full
  mode that is the 0.9 s lead-in and the 0.3 s after-hit beat of every cast. In Fast effects mode nothing extra is held.
- The pause menu: `Update` returns when `Paused`.

So cutscenes and cascades already stop the clock.

**What still runs it:**

- The thinking time with a free board. That one is intended.
- The landing tail. The rules clear `g.res` 0.33 s after the last gravity step. The view's fall of a 5-cell drop takes
  about 0.27 s at `gravity` 27400, then a 0.24 s `settle` wobble. So up to about 0.2 s of visible settling runs on the
  clock, every move.
- A refused swap: the lunge and shake (`failOut` 0.08 + `failBack` 0.32 = 0.4 s) has no `g.res`, so it runs fully on the
  clock.
- The ability's impact tail after the rules' cine ends: Quickstep's painted clock and glint wave, in fast mode especially.

None of these tails locks input. `GemSwap` checks only the cine, the swap gate and `BoardFree`, so the player can swap
during the landing settle and the refusal shake. The boss-attack swap gate (`GateHeld`) only runs after a boss attack, and
none happens during Rush. So the lost time is mostly felt, not real, and option B below is polish more than a fix.

**Why presentation cannot just pause it.** AGENTS.md allows exactly one rules hold, the cutscene hold
(`HeroesFx.HoldRules`). Holding `Rules.Step` during the landing tail would be a second one. That rule, not the code, is
what blocks a presentation-only pause.

| Option | What | Kind | Cost |
|---|---|---|---|
| A | Longer: Sola `ability.pow` 6 to 8, Garro 6 to 7 (Garro also adds +50%, so less) | (a) `sola-brightstep.asset`, `garro-sunhammer.asset` | Sola trips the catalog parity test; Garro does not (not in any fingerprint team) |
| A2 | Needed with A: the HUD strip divides by a fixed 6 (`HeroesGame.Hud.cs:623`, `g.rush / 6.0`), so an 8 s rush shows a full bar for 2 s. Divide by the rush's start value | (b) about 3 lines | None. `FrenzySig` and `ForgeSig` already track the start value (`top`) |
| B | Trim the presentation tails during Rush: a shorter landing settle and a softer refused-swap shake while `g.rush > 0` | (b) `BoardFx.cs`, `BoardFxTuning` | None |
| C | Grace after each resolve: the clock waits N seconds after `g.res` clears. Read N from `SpDef.Rest`, which frenzy and forge do not use today and which is 0 in code | (c) `Step` about 3 lines, `DoSpecial` frenzy/forge 1 line each | Parity-neutral at code defaults (0). The asset then sets `ability.rest` to 0.4 |
| D | Count Rush in free swaps (for example 5) instead of seconds | (c) `Step`, `SwapGems`, `PlaceStash`, `SwapPlaces`, about 10 lines; the bot's `rushGap` timing goes | Sola is in fingerprint teams 11111 and 02210: all five hashes move |

D answers "pause during animations" for good, because time stops mattering. It also makes "how long it lasts" easy to show
(5 pips). C is the smallest Logic change that keeps the hashes. I would do A, A2 and B now, and take D to the HTML game.

**Side finding.** `g.frozen` is set true by both rush abilities and never set false (`Rules.cs:308-309`). So the per-second
rush hit (`Rules.cs:397-401`) never fires, and every boss's `rush` field is dead data. The `BossAsset` tooltip ("damage when a
rush ends and the boss hits back") describes something that does not happen. The HUD's "hit every second" branch
(`HeroesGame.Hud.cs:625`) can never show.

## 6. Night Cut with the bench contract

**Confirmed.** `DoSpecial`, lastx branch (`Rules.cs:312`):

```
foreach (var x in g.team) mx += x.Max; foreach (var x in g.team) hp += x.Hp; double miss = 1 - hp / mx;
```

Both sums run over the whole team. The bench contract sets the slot-0 hero's `Hp` to 0 and `Bench = true` at the start
(`Rules.cs:46`), and keeps its `Max`. So the benched hero counts as fully lost health for the whole fight.

Example, team 00002 (Pyra, Pell, Moss, Dawn, Ione) at full health: total max 615, benched Pyra 100. Miss is 0.163, so Night Cut gets
+80 x 0.163 = +13x attack for free. That is 21x becoming 34x (+62%) on a team that has taken no damage at all. With
Brann (170) benched it is +20x.

**Fix (c):** skip benched heroes in both sums, `if (!x.Bench)`. That is one line, it keeps the sum order, and it changes
no random draw. The five Unity hashes stay the same, since the fingerprint uses no contracts. The `run-parity.sh` labD
config (`BOSS=1`, `CON=halfheal,bench`) does change whenever Ione fires there. Team 12002 has her, so that trace must be
re-recorded after the HTML fix. Section 1's pow 80 to 60 shrinks the bonus but does not fix it.

## What needs Logic changes (kind c)

| Item | Function | Size | Parity |
|---|---|---|---|
| Night Cut bench fix | `DoSpecial` lastx | 1 line | 5 hashes keep; labD trace changes |
| Specials one at a time | `ResolveStep`, `FuseCells`, bot lookahead | about 40 lines | All 5 hashes and most traces change |
| Specials damage floor (fallback) | `ResolveStep` blast loop | about 4 lines | All 5 hashes change |
| Overgrowth into an ally's colour, or into blasts, or paying the taken colour | `DoSpecial` convert | 3 to 8 lines | All 5 hashes change (Lio is in team 02210) |
| Rush grace from `SpDef.Rest` | `Step`, `DoSpecial` | about 5 lines | Keeps at code defaults |
| Rush counted in swaps | `Step`, `SwapGems`, `PlaceStash`, `SwapPlaces`, bot | about 10 lines plus bot | All 5 hashes change |
| New boss attacks (root, veil) and passive chill | `BossAttack`, `Aimed`, `Tick` | 4 to 8 lines each | Keep if only data turns them on |
| Ember piece, `PieceMax` 3 to 4 | `PieceTick`, `PieceHit`, const | about 8 lines plus 1 | Pieces traces (labB, labD) change |

For every one: change `heroes.html` first, port, then take the new hashes from `node heroes-bot.cjs fp`. They go into
`ParityTests.cs` (five strings) and `FlowTests.cs` (two copies). Then rerun `sh Tools/parity/run-parity.sh` for the nine
trace configs.

## What I would do first

1. The `pieceAt` fixes (Rime 1 to 0, Cinder 1 to 2, Veil `pieces` and `pieceAt`). They pass every test today and give back
   attacks the bosses are supposed to have.
2. Get the owner's yes to let the Unity numbers drift from the HTML game. Then re-scope `ParityHoldsAfterCatalogApply` and
   fix `docs/designer-guide.md` lines 69-70 and 216. Until then, hero changes (apart from Garro, Orrin and Quill) and
   `turns` or damage changes on the first three bosses fail that test.
3. Add a balance check before tuning: run `HeroesBot` with the shipped catalog applied (all heroes, every boss, Unity's
   default Lab: elements, teamup, break, pieces, fusion) and log win rate, moves and damage per hero. Every change below is
   then measured, not guessed. This is a test or editor tool, not Logic.
4. Section 1 hero numbers and Lio option A, in the hero assets. Then the mild `turns` change for the Colossus, with its
   `traits` text.
5. Rush: Sola pow 8 and Garro pow 7, the HUD divisor fix, and shorter landing and refusal tails during Rush.
6. Take three Logic changes to the HTML game as one batch, so the hashes are redone once: the Night Cut bench fix,
   specials one at a time, and Rush in swaps.
