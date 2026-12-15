# Hero pieces: what is built (15 Dec)

The design is in `docs/hero-piece-mode.md`. This file says what exists, where it differs and why. The rules half is done:
switch, core, team-up, ten powers, bot, tests. The first drawing pass is in too (see Drawn, near the end).

**The mode was far too strong as first built** (pieces on the board from the start). With the default team, fights take well under half the moves. See Measured.

## Turn it on

Lab and advanced panel, Lab group, **Hero pieces** (key `heropieces`). It is off by default and not a favourite. The Fight
Launcher lists it too. The row comes from `Data.LabSwitches`, so no asset has to be rebuilt first. With it off, every fight
plays exactly as before: same events, same random draws, `Game.hpc` is null.

## What is built

Code: `Logic/HeroPieces.cs`, with one-line hooks in `Rules.cs`. Tests: `Tests/EditMode/HeroPieceTests.cs`.

- **Start:** a hero's piece drops in at the first rest after that hero's first ability (the default since 15 Dec). With
  the Lab switch **Pieces start on the board** (`hpstart`) all five are in the top row, each in its own column, from the
  first move, as first built. A benched hero has none.
- **On the board:** it falls and matches like a gem of its colour. It counts as one for abilities that count gems.
- **Cleared** (match, blast, prism, fusion, team-up): it pays as normal, its power fires, and it queues.
- **At rest** queued pieces come back in order, in the top cell of their own column or the next columns outwards. A cell is
  refused if it holds a hero, ice, a boss piece or a special, if the piece would make a match, or if it would take plays away.
- **Swaps:** a hero piece can swap without a match. That costs the move, and a Rush refuses it.
- **Downed hero:** the piece stays until it is cleared, with no power and no team-up, then waits until the hero stands.
- **Protected cells:** boss pieces, Lio's convert and feed, Garro's temper, Quill's stash, Flare, Tide Pool and the shuffle leave hero cells alone. A special
  is never born on one. Ice can land on one: it blocks swaps and turns a passive off, but an on-match power still fires.

| Hero | Power (key) | Kind | What it does exactly |
|---|---|---|---|
| Vessa | Anvil (`anvil`) | on-match | Her cell becomes a blast of her colour. It does not go off in that step. Once per boss attack (second balance round, 15 Dec), like Glint. |
| Mirel | Spring (`spring`) | passive | A match touching her heals standing heroes 2%, once per resolve step. Never revives. |
| Thorne | Bark (`bark`) | passive | The hero over his column takes half from plain boss hits. Megas land in full. |
| Sola | Light Feet (`lightfeet`) | passive | Her own no-match swap is free once a move. |
| Wren | Thread (`thread`) | passive | All hero pieces in her row count as touching. |
| Pyra | Flare (`flare`) | on-match | The plain gems touching her turn Ember. |
| Pell | Tide Pool (`tidepool`) | passive | At rest, the gem on the right turns Tide. |
| Moss | Watering (`watering`) | on-match | The hero over her column gains 1 charge. |
| Dawn | Glint (`glint`) | on-match | The boss waits 1 more move, once per boss attack. |
| Vey | Shade (`shade`) | passive | Matches touching her deal 1.25 times the damage. |

Brann, Oska, Lio, Garro, Orrin, Ione and Quill have pieces with no power.

**Team-up.** A cleared piece of a standing hero starts a group. On-match pieces touching it are cleared too, and so on from
each of those. Passive pieces and pieces without a power stay, keep working and count. Two or more: each hero gains 0.5 charge,
at most once per hero per move. Three or more: one joint hit for the summed attack, at most once per move.

Names and player text are in `Data.PiecePowers`. The numbers (`PieceTeamCharge`, `SpringHeal`, `BarkTake`, `BarkMegaTake`,
`WaterCharge`, `GlintWait`, `ShadeMul`) are in `Data` and tunable in `RulesTuning`.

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

- Same-colour heroes (Free picks) start in the top two rows in turn, so five faces are never a line.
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

## For the drawing side

Read only helpers in `Rules`. A slot is an index into `g.team`; a cell is `row * 5 + column`.

| Helper | Returns |
|---|---|
| `HeroAt(g, j)` | Slot whose piece is in the cell, or -1 |
| `HeroCell(g, slot)` | Cell of that piece, or -1 while it is off the board (`g.hpq` lists those, in order) |
| `HeroPieceOn(g, slot)` | The power works now: on the board, hero standing, a passive not frozen, Glint not yet used for this attack |
| `HeroTouching(g, a, b)` | Both cells hold standing heroes' pieces that are side by side (Thread included) |
| `PieceAuraCells(g, slot)` | Cells a working passive marks: neighbours (Spring, Shade), right cell (Tide Pool), cells above (Bark), other pieces in the row (Thread). Empty for the rest |
| `FreeStepReady(g)` | Sola's free step can be used now |
| `Data.PiecePowerOf(heroDef or name)` | Key, Name, Text, Passive, or null |

One event type, `hpiece`. Cells are from before the step's `fall` event, except `back`, `step` and `tidepool`, which happen on
a still board.

| `op` | Fields | When |
|---|---|---|
| `clear` | `j, slot` | A piece leaves the board, for any reason. Raised after the step's `match` and `bosshit` events |
| `power` | `j, slot, key` | A power worked. Extra fields: `cells` (flare, tidepool: gems that changed colour), `to` (watering: slot charged) |
| `team` | `cells, slots, n, joint` | A group was paid. `cells` and `slots` match by index. With `joint`, the next `bosshit` is the joint hit |
| `step` | `j, slot, free` | A swap without a match, right after `swap`. `j` is the piece's new cell |
| `bark` | `slot, by` | A hit on `slot` was halved by the hero in `by`, right before `hurt` |
| `back` | `j, slot, old` | A piece came back; `old` is the colour of the gem it replaced |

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

Anvil matters most: it leaves a blast about every second move. Pieces come back to the top row, so they tend to sit side by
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
- A queued piece shows a small bobbing face over the top of its column, and drops into its cell when it comes back.
- Power effects: a ghost medallion where a cleared piece stood, a pulse on a passive piece, a mark per power (heal glow
  on the team, guard glow and column light for Bark, coloured cells for Flare and Tide Pool, a mote to the hero or the
  boss for Watering and Glint), and a stronger pulse, link flare and joint ring for a team-up.
- Reduced motion: no growing, bobbing or dropping in; the glows hold still and a pulse only flashes the rim.
- The cast note line says what a power did in one line. An ability's note is never replaced, and a passive speaks once
  per move per hero.

## What comes next

1. Drawing still to do: tutorial hints. The power texts are in the boss info panel (tap the boss), section Hero pieces,
   while the switch is on; a long press on a piece shows nothing yet.
2. A play test, then the balance questions above.
3. The other seven powers: Brann, Oska, Lio, Garro, Orrin, Ione, Quill.
4. Bot moves that use no-match swaps, so Sola and positioning can be measured.
5. Casting by matching.
