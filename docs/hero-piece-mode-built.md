# Hero pieces: what is built (15 Dec)

The design is in `docs/hero-piece-mode.md`. This file says what exists, where it differs and why. The rules half is done:
switch, core, team-up, ten powers, bot, tests. The first drawing pass is in too (see Drawn, near the end). The other seven
powers came on 16 Dec: rules, bots, drawing and shots (see The seven powers of 16 Dec).

**The mode was far too strong as first built** (pieces on the board from the start). With the default team, fights take well under half the moves. See Measured.

## Turn it on

Lab and advanced panel, Lab group, **Hero pieces** (key `heropieces`). It is off by default and not a favourite. The Fight
Launcher lists it too. The row comes from `Data.LabSwitches`, so no asset has to be rebuilt first. With it off, every fight
plays exactly as before: same events, same random draws, `Game.hpc` is null.

## What is built

Code: `Logic/HeroPieces.cs`, with one-line hooks in `Rules.cs`. Tests: `Tests/EditMode/HeroPieceTests.cs`.

- **Start:** a hero's piece comes at the first rest after that hero's first ability (the default since 15 Dec). With
  the Lab switch **Pieces start on the board** (`hpstart`) all five take over random gems of their colours before the
  first move. A benched hero has none.
- **On the board:** it falls and matches like a gem of its colour. It counts as one for abilities that count gems.
- **Cleared** (match, blast, prism, fusion, team-up): it pays as normal, its power fires, and it queues.
- **At rest** each queued piece takes over a plain gem of its colour, picked at random: the gem turns into the piece where
  it lies, so no match can start. With no such gem the piece is one of the next 5 new gems, picked at random
  (`Data.PieceWithin`), and falls in like any gem. Since 16 Dec: coming back on top of its own column was too strong.
- **Swaps:** a hero piece can swap without a match. That costs the move, and a Rush refuses it.
- **Downed hero:** the piece stays until it is cleared, with no power and no team-up, then waits until the hero stands.
- **Protected cells:** boss pieces, Lio's convert and feed, Garro's temper, Quill's stash, Flare and the shuffle leave hero cells alone. A special
  is never born on one. Ice can land on one: it blocks swaps and turns a passive off, but an on-match power still fires.

| Hero | Power (key) | Kind | What it does exactly |
|---|---|---|---|
| Vessa | Anvil (`anvil`) | on-match | Her cell becomes a blast of her colour. It does not go off in that step. Once per boss attack (second balance round, 15 Dec), like Glint. |
| Mirel | Spring (`spring`) | passive | A match touching her heals standing heroes 2%, once per resolve step. Never revives. |
| Thorne | Bark (`bark`) | passive | The hero over his column takes half from plain boss hits. Megas land in full. |
| Sola | Light Feet (`lightfeet`) | passive | Her own no-match swap is free once a move. |
| Wren | Moth (`moth`, since 16 Dec; it was Thread) | on-match | After the fall, sets off the blast gem nearest to where she was. Blasts already going off are skipped; with none left it misses. |
| Pyra | Flare (`flare`) | on-match | The plain gems touching her turn Ember. |
| Pell | Tide Pool (`tidepool`) | passive | The gem on the right wears a Tide glow and counts as Tide (and only Tide) in every match check, whatever lies under it. It refuses nothing, follows the piece, does nothing in the right-hand column. |
| Moss | Watering (`watering`) | on-match | The hero over her column gains 1 charge. |
| Dawn | Glint (`glint`) | on-match | The boss waits 1 more move, once per boss attack. |
| Vey | Shade (`shade`) | passive | Matches touching her deal 1.25 times the damage. |

| Brann | Hearth (`hearth`) | passive | New ice does not take hold beside him. After each counted move ice beside him melts and every Ember gem touching him burns the boss for 3.5 times his attack. |
| Oska | Hook (`hook`) | on-match | The two nearest Tide gems are pulled next to where she was, before the gems fall. |
| Lio | Graft (`graft`) | on-match | The plain gems touching him turn the colour of the hero over his column. |
| Garro | Temper (`temper`) | passive | A blast that goes off in his row or column goes off three wide. |
| Orrin | Stonefall (`stonefall`) | passive | When he falls, he hits the boss for 2.5 times his attack for each row he fell. |
| Ione | Scythe (`scythe`) | on-match | The gems on the two diagonals through her cell are cleared with her. |
| Quill | Ditto (`ditto`) | on-match | The biggest match of this move so far hits the boss again, twice as hard. |

Every hero now has a power: 8 on-match, 9 passive.

**Team-up.** A cleared piece of a standing hero starts a group. On-match pieces touching it are cleared too, and so on from
each of those. Passive pieces and pieces without a power stay, keep working and count. Two or more: each hero gains 0.5 charge,
at most once per hero per move. Three or more: one joint hit for the summed attack, at most once per move.

Names and player text are in `Data.PiecePowers`. The numbers (`PieceTeamCharge`, `SpringHeal`, `BarkTake`, `BarkMegaTake`,
`WaterCharge`, `GlintWait`, `ShadeMul`, `HearthBurn`, `HookPull`, `StoneHit`, `DittoMul`) are in `Data` and tunable in `RulesTuning`.

## Where it differs from the spec

| Spec | Built | Why |
|---|---|---|
| First slice is the five Commons | The default team's five first, then the Commons | Settled in the build notes. |
| HTML game first, JS parity configs | Unity only | Unity leads the rules since 15 Dec. |
| Pieces return to their start cells between bosses | They stay where they are | The next boss arrives in the middle of a cascade. |
| Coming back must leave 3 plays | Must leave 3, or as many as the board had if fewer | A flat 3 would strand pieces on boards that already have fewer. |
| Only an on-match piece starts a group | A cleared passive starts one too | The owner said any two side by side. Only Vessa is on-match in the default team. |
| Bark halves every hit | Plain hits only; megas in full | The spec's own fallback, shipped from the start. |
| `HeroDef.Pp` field | A table looked up by hero name | Hero assets stay untouched. A renamed hero loses its power. |
| Glint text in two sentences | One | Each power has one sentence. |

## Decided without the owner

- Same-colour heroes (Free picks) share the gems of their colour; a piece that finds none left falls in.
- Spikes and embers count as plain hits for Bark. Two Barks in one column do not stack, and neither do two Shades on a match.
- A Rush refuses Sola's free step too. The free step does not count down Wren's ban and does not move the boss clock.
- A free step still brings the board to rest, so a waiting piece gets another try.
- "Once a move" means until the next counted swap. If an ability starts a new cascade first, a piece that came back can be
  cleared and fire again, but its hero gets no second team-up charge.
- A match through Mirel's or Vey's own piece counts as touching her.
- The joint hit uses the colour and slot of the first cleared piece (lowest cell). It is a big hit but not an ability.
- With Swap credit on, team-up charge counts only when the swapped gem's match started the group. The joint hit always lands.
- A piece whose colour is banned from falling still comes back: the ban is about falling gems.
- A hero revived between moves gets the piece back at the next rest, not at once.
- Watering does nothing if the hero over the column is down. Shade is 1.25 because the spec gives no number.
- A painted Tide gem stays Tide after Pell moves on.
- The bot never makes a no-match swap. It adds points for power fires and groups and takes 2 off for clearing a passive.

## The seven powers of 16 Dec

None of them revives, and none adds up over moves: Hearth is capped by the four gems that can touch Brann, Stonefall by the
rows left under Orrin, Ditto by one copy of one match.

Two ideas in the design doc were left out, and two were bent:

- **Stone Guard** (Orrin) was built and measured first. Boss pieces so rarely stand beside him that it went off 0.2 to 0.6
  times a fight and changed nothing, so Stonefall took its place.
- **Ink Swap** (Quill) needs a tap on the board and a second kind of swap, and no bot can play it yet. Ditto is his instead.
- **Temper** first counted only blasts touching Garro. That saved 2 to 3%, so it now reaches along his row and column.
- **Hearth** only melted ice, which does nothing on a boss with no ice. The burn gives a reason to stand him among Ember.

Choices made without the owner:

- Temper changes how wide a blast is when it goes off, not the special itself. A prism, a fusion and the wide blast from a
  fusion are left alone.
- Hearth burns at the end of a counted move, not at every step of a cascade, and not in a Rush. Ice that the boss throws at a
  cell beside him does not take hold. The frost warning can still mark such a cell; that view was not in this work.
- Hook and Graft never move or recolour a hero piece, a special or a boss piece.
- Scythe cuts pay like any cleared gem, and a hero piece on the X is cleared too, with its own power.
  A special on the X is set off, a shell stays.
- Ditto copies the match with the most damage since the swap, from any hero, his own included. It copies damage only, never charge.
- The player bot counts Ember gems beside Brann, blasts in Garro's lines and the rows left under Orrin. The four
  on-match powers need nothing new: the bot tries each move and sees what they do.

**Measured** outside Unity with the player bot, power on against off, same seeds, in moves. The team is the default one with
that hero in place of the default of the colour (Orrin and Quill through Free picks). 150 fights swing by about 3.5 points
either way, so the 2000-fight rows are the ones the numbers were set by;
several of the 150-fight cells fall under 3%. Win rates did not move and no fight locked.

| Power | Fights | Hollow Colossus | Rime Warden | Veil Tyrant | Cinder Swarm | Fires a fight |
|---|---|---|---|---|---|---|
| Hearth | 150 | -11.2% | -0.8% | -2.2% | -2.9% | 4.1 to 6.5 |
| Hearth | 2000 | -9.0% | -2.2% | -4.0% | -3.3% | 4.5 to 6.5 |
| Hook | 150 | -3.4% | -2.1% | -2.7% | -4.4% | 3.9 to 5.6 |
| Hook | 2000 | -4.3% | -4.2% | -3.5% | -4.6% | 3.9 to 5.4 |
| Graft | 150 | -3.7% | -5.7% | -0.8% | -6.0% | 4.1 to 5.3 |
| Graft | 2000 | -5.7% | -5.9% | -3.9% | -3.8% | 4.1 to 5.7 |
| Temper | 150 | -6.8% | -6.1% | -9.3% | -5.6% | 1.9 to 2.5 |
| Temper | 2000 | -6.7% | -6.5% | -5.1% | -6.0% | 1.9 to 2.6 |
| Stonefall | 150 | -7.9% | -1.9% | -5.2% | -5.1% | 5.3 to 7.6 |
| Stonefall | 2000 | -5.5% | -3.9% | -3.9% | -4.2% | 5.7 to 7.7 |
| Scythe | 150 | -10.0% | -7.0% | -6.7% | -9.4% | 3.5 to 5.2 |
| Scythe | 2000 | -8.1% | -7.5% | -5.5% | -8.2% | 3.4 to 5.4 |
| Ditto | 150 | -2.2% | -3.6% | -5.5% | -4.6% | 4.4 to 6.0 |
| Ditto | 2000 | -5.1% | -4.4% | -4.5% | -4.5% | 4.4 to 6.1 |

At 2000 fights every power lands between 3 and 12% on every boss but one: Hearth saves only 2.2% on the Rime Warden. Its
burn is an Ember hit: 0.75 times against that Tide boss and 1.5 times against the Grove Colossus. A burn of 4 gave 2.7% there but 12.4% on the Colossus, so it stays at 3.5. The bot only looks one move
ahead, so a player who places Brann, Garro or Orrin on purpose may get more than this.

## For the drawing side

Read only helpers in `Rules`. A slot is an index into `g.team`; a cell is `row * 5 + column`.

| Helper | Returns |
|---|---|
| `HeroAt(g, j)` | Slot whose piece is in the cell, or -1 |
| `HeroCell(g, slot)` | Cell of that piece, or -1 while it is off the board (`g.hpq` lists those, in order) |
| `HeroPieceOn(g, slot)` | The power works now: on the board, hero standing, a passive not frozen, Glint not yet used for this attack |
| `HeroTouching(g, a, b)` | Both cells hold standing heroes' pieces that are side by side (Thread included) |
| `PieceAuraCells(g, slot)` | Cells a working passive marks: neighbours (Spring, Shade, Hearth), his row and column (Temper), right cell (Tide Pool, the glow cell: `GlowCell`), cells above (Bark), other pieces in the row (Thread). Empty for the rest |
| `FreeStepReady(g)` | Sola's free step can be used now |
| `Data.PiecePowerOf(heroDef or name)` | Key, Name, Text, Passive, or null |

One event type, `hpiece`. Cells are from before the step's `fall` event, except `back`, `step` and `tidepool`, which happen on
a still board.

| `op` | Fields | When |
|---|---|---|
| `clear` | `j, slot` | A piece leaves the board, for any reason. Raised after the step's `match` and `bosshit` events |
| `power` | `j, slot, key` | A power worked. Extra fields: `cells` (flare, tidepool: gems that changed colour), `to` (watering: slot charged). The seven of 16 Dec are in the next table |
| `team` | `cells, slots, n, joint` | A group was paid. `cells` and `slots` match by index. With `joint`, the next `bosshit` is the joint hit |
| `step` | `j, slot, free` | A swap without a match, right after `swap`. `j` is the piece's new cell |
| `bark` | `slot, by` | A hit on `slot` was halved by the hero in `by`, right before `hurt` |
| `back` | `j, slot, old` | A piece came back; `old` is the colour of the gem it replaced |

| `key` | Extra fields on `power` |
|---|---|
| `hearth` | `cells` (Ember gems that burned), `melt` (cells that thawed) |
| `hook` | `cells` (where the gems are now), `from` (where they were), matched by index |
| `graft` | `cells`, `to` (slot whose colour they took) |
| `temper` | `j` is Garro's cell, `at` the blast's. The `blast` event that follows is the wide one |
| `stonefall` | `j` is the cell he landed in, `rows`. Comes after `fall` |
| `scythe` | `cells` (cut), `ks` (their colours), matched by index |
| `ditto` | `c`, `by` (slot of the copied match). The next `bosshit` is the copy |

Order in a resolve step: `blast`, `primed`, `match` and `bosshit` (with `power` for Shade), `power` (Spring), `clear`, `power`
(on-match), `power` (Thread), `team`, joint `bosshit`, `born` (Anvil's blast too), `chain`, `fall`.

Pieces cleared only by the team-up are in no `blast` or `match` event; their `clear` event is the only sign. A pair that was
already paid this move raises no second `team` event, but Thread's `power` event still comes each time she joins a group.

One old quirk shows up here too: when the rules lift a shell that split a line, the line can stand at rest until the next
swap. While it stands, no queued piece comes back. It happens with the switch off as well, and was left alone.

## Where casting by matching would hook in

Not built. The second variant (spec section 2) fits these places:

1. `AddCharge`: hold a full bar, the way the Tap to fire branch does, while the hero's piece is on the board.
2. `ClearHeroPieces`: where the on-match powers fire, queue the hero's cast if the bar is full, instead of a power.
3. `HeroPiecesAtRest`: skip a slot until its hero has cast. `DoSpecial` marks it as cast.
4. `OnMatch`: true for every hero, so a whole group clears together.

## Measured

These numbers are from before the second balance round; `docs/balance-report-15dec-2.md` has the current ones.

Bot fights after merging main at 00d90a2, so with the raised boss health. Lab: elements, teamup, break, pieces, fusion.
Default team Vessa, Mirel, Thorne, Sola, Wren. Careful bot, 100 seeds a row, level 1. No lock and no unfinished fight in
any run here or below.

| Fight | Pieces | Win | Moves | Damage taken | Vessa / Mirel / Thorne / Sola / Wren fires | Team-ups | Joint hits | Longest chain | Rests with a piece waiting |
|---|---|---|---|---|---|---|---|---|---|
| Run of three | off | 100% | 173.1 | 130 |  |  |  | 49 |  |
| Run of three | on, Bark off | 100% | 67.0 | 46 | 40.4 / 41.9 / 0.0 / 0.0 / 30.3 | 50.9 | 28.5 | 38 | 9.2% |
| Run of three | on | 100% | 67.0 | 42 | 40.4 / 41.9 / 1.8 / 0.0 / 30.3 | 50.9 | 28.5 | 38 | 9.2% |
| Hollow Colossus | off | 100% | 54.8 | 284 |  |  |  | 12 |  |
| Hollow Colossus | on, Bark off | 100% | 22.0 | 101 | 11.5 / 12.8 / 0.0 / 0.0 / 8.4 | 15.1 | 7.7 | 11 | 8.4% |
| Hollow Colossus | on | 100% | 22.0 | 91 | 11.5 / 12.8 / 1.2 / 0.0 / 8.4 | 15.1 | 7.7 | 11 | 8.4% |
| Rime Warden | off | 95% | 44.1 | 382 |  |  |  | 12 |  |
| Rime Warden | on, Bark off | 100% | 19.1 | 111 | 9.9 / 10.9 / 0.0 / 0.0 / 7.2 | 12.9 | 7.0 | 11 | 10.3% |
| Rime Warden | on | 100% | 19.1 | 102 | 9.9 / 10.9 / 2.0 / 0.0 / 7.2 | 12.9 | 7.0 | 11 | 10.3% |
| Veil Tyrant | off | 98% | 50.7 | 278 |  |  |  | 10 |  |
| Veil Tyrant | on, Bark off | 100% | 19.5 | 62 | 10.0 / 12.4 / 0.0 / 0.0 / 7.9 | 13.0 | 7.5 | 12 | 10.7% |
| Veil Tyrant | on | 100% | 19.5 | 58 | 10.0 / 12.4 / 0.4 / 0.0 / 7.9 | 13.0 | 7.5 | 12 | 10.7% |
| Cinder Swarm | off | 100% | 42.1 | 371 |  |  |  | 9 |  |
| Cinder Swarm | on, Bark off | 100% | 18.3 | 125 | 9.5 / 11.3 / 0.0 / 0.0 / 7.2 | 12.7 | 7.1 | 11 | 10.4% |
| Cinder Swarm | on | 100% | 18.3 | 116 | 9.5 / 11.3 / 1.9 / 0.0 / 7.2 | 12.7 | 7.1 | 11 | 10.4% |

Fires, team-ups and joint hits are per fight. Team-ups counts paid groups of any size. Sola reads 0 because the bot never
swaps without a match. "Bark off" means both Bark shares at 1.

**Where the strength comes from** (Hollow Colossus, same seeds, one part removed at a time; 54.8 moves with pieces off):

| Version | Moves | Joint hits |
|---|---|---|
| Everything on | 22.0 | 7.7 |
| No Thread | 27.5 | 4.2 |
| No team-up charge | 29.2 | 10.1 |
| No Thread, no team-up charge | 32.5 | 5.0 |
| No Anvil | 39.5 | 8.4 |
| No powers, team-up only | 47.8 | 3.5 |
| No powers, no team-up charge | 61.1 | 3.9 |

Anvil matters most: it leaves a blast about every second move. Pieces came back to the top row then (until 16 Dec), so they tended to sit side by
side there, and Wren's Thread joins them all. The bare pieces are not the problem: with no powers and no team-up charge the
fight is a little longer than with the mode off, because faces take up board space. Bark is fine: it cuts damage taken by 6
to 10%, far from the spec's limit of a third.

**Other runs, 100 seeds each, moves with pieces off and on:**

| Fight | Commons team, careful | Default team, careless | Careless wins |
|---|---|---|---|
| Run of three | 197.0 to 92.4 | 351.1 to 131.2 | 87% to 100% |
| Hollow Colossus | 44.3 to 21.3 | 96.2 to 35.8 | 83% to 100% |
| Rime Warden | 37.3 to 18.7 | 62.3 to 31.0 | 78% to 100% |
| Veil Tyrant | 43.7 to 21.7 | 77.2 to 34.8 | 62% to 100% |
| Cinder Swarm | 33.3 to 19.2 | 63.5 to 31.1 | 72% to 100% |

The Commons team is Pyra, Pell, Moss, Dawn, Vey. On the Colossus their powers work 7.3 / 3.6 / 9.5 / 3.1 / 9.7 times a fight.

Nothing was tuned. If the owner likes the mode, look first at how often Anvil can leave a blast, then at the team-up charge,
Thread and the joint hit, then at where pieces come back. The spec's boss health factor of 1.1 would not be near enough.

## Drawn

Code: `Presentation/HeroesGame.Pieces.cs` (drawn from state), `Presentation/HeroPieceFx.cs` (event effects), numbers in
`Tuning/HeroPieceTuning.cs`. Shots: PlayMode category `PieceMode` writes `_run/fx/pm_*.png`.

- A hero piece shows the hero's bust in a round window with a rim in its colour, on top of its gem. It lives in the
  cell's overlay node, so it falls and swaps with the gem. It darkens while its power is off (hero down, passive
  frozen, Glint spent).
- Two pieces side by side get a gold link. Thread's row joins show as its aura, not as links.
- A working passive puts a faint breathing frame on the cells it marks (`PieceAuraCells`). Sola gets a ring while her
  free step is ready.
- A queued piece shows a small bobbing face over the top of its column, and pops up on the gem it takes over, or falls in with the new gems.
- Power effects: a ghost medallion where a cleared piece stood, a pulse on a passive piece, a mark per power (heal glow
  on the team, guard glow and column light for Bark, coloured cells for Flare, a standing Tide wash over the glow cell for Tide Pool, a mote to the hero or the
  boss for Watering and Glint), and a stronger pulse, link flare and joint ring for a team-up.
- The seven of 16 Dec use paintings the game already had: flames and coals for Hearth, a water stream for Hook, vines and
  blooms for Graft, the hammer for Temper, a crack with dust for Stonefall, two crossed blades for Scythe, a shard and a
  second strike on the boss for Ditto. Strips between cells and Stonefall's timing have numbers in `HeroPieceTuning`.
- Where a power has no painted mark (these seven, for now) the hero list and the boss info panel show the hero's face.
- Their shots: `pm_hearth`, `pm_hook`, `pm_graft`, `pm_temper`, `pm_stonefall`, `pm_scythe`, `pm_ditto`, each with a
  `_before` and a `_late`, plus `pm_pick_faces` and `pm_info_faces`.
- Reduced motion: no growing, bobbing or dropping in; the glows hold still and a pulse only flashes the rim.
- The cast note line says what a power did in one line. An ability's note is never replaced, and a passive speaks once
  per move per hero.

## What comes next

1. Drawing still to do: tutorial hints. The power texts are in the boss info panel (tap the boss), section Hero pieces,
   while the switch is on; a long press on a piece shows nothing yet.
2. A play test, then the balance questions above.
3. Seven painted marks, asked for below.
4. Bot moves that use no-match swaps, so Sola and positioning can be measured.
5. Casting by matching.

## Image briefs: seven power marks

Same style and use as `piece-icons-1` and `piece-icons-2` in `docs/art-requests-1.md`. Save them as
`Assets/Heroes/Resources/UI/piece-icons-3.png` and `piece-icons-4.png`, cut to one even row like the first two. The order
left to right matters, and the game shows them by itself once the files are there: `UiArt.cs` already knows both names.

```
piece-icons-3. Five simple icons in one row with clear gaps, each a bold flat shape with a soft bevel: a stone hearth with a small fire in it, a curved fishing hook with a drop of water, a cut twig bound to a branch with one new leaf, a sun-faced war hammer, a heavy boulder falling with two short lines above it. Wide 3:2. BLACK, WHITE ONLY.

piece-icons-4. Two simple icons side by side with a clear gap, in the same bold flat style with a soft bevel: two crossed scythe blades that make an X, a quill pen with its own fainter copy just behind it. Wide 3:2. BLACK, WHITE ONLY.
```

| File | Where it shows | Why |
|---|---|---|
| `piece-icons-3` | Power marks for Hearth, Hook, Graft, Temper, Stonefall (hero list, boss info panel) | These show the hero's face now |
| `piece-icons-4` | Power marks for Scythe, Ditto | Same |
