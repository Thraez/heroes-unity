# Flipbook plan: where the moving sheets go

The High and Medium lines below are wired in (16 Dec), and the same hits serve the other twelve heroes, the match shots and
the board blasts. The tables are kept as the reason for each choice; their line numbers are from commit 3cb1764, before the
work, so search for the method name. Paths are under `Assets/Heroes/Presentation/`.

Sheets: `flip-fire-burst`, `flip-fire-stream`, `flip-water-wave`, `flip-dust-puff`, `flip-leaf-swirl`, `flip-light-flash`,
`flip-shadow-wisp`, `flip-ice-shatter`. The ninth, `flip-water-splash`, is deleted: its crown looked like stiff jelly. How to
call them is in `Assets/Heroes/VFX/README.md`.

## What was built

- **One hit for each element**, `Abilities/ElementFx.cs`, numbers in `ElementFxTuning`: fire curls up, water breaks, leaves
  swirl, light flashes, shadow rises in wisps. Heroes (through `BandShot.Mark`), match shots (`HeroesFx`) and board blasts
  (`BoardLook.Blast`) all call it. A glow, smoke or chip burst that stood in for it is drawn only when the sheet is missing.
- **Water** is the painted splash for its first moment, then real drops that arc and fall in one particle system, and a flat
  ring on the ledge (`ElementFx.WaterAt`). Every line below that names `flip-water-splash` uses this.
- **Things that fly** keep their painted core and get a live body (`ElementFx.Body`): a flame or a wisp that streams back, or
  a ribbon that bends. Their particles keep part of the speed and swirl round the path (`ElementFx.Alive`).
- **Cinder's burst** was on the Back layer, where the painted backdrop hides it. It is now on the Impact layer behind the figures.

Not built, and why:

- Rime's slash: there is no painted ring there, and the ice sheet is used only over one.
- `flip-water-wave`: no place draws a wave under twice its cell. It is in the flipbook clip and nowhere else.
- The held lights on Dawn's shield (`Stun.cs`, `StunSig.cs`): they stay lit for a second, and the flash sheet dies in half of one.
- Vessa's longest tongues stay painted, as her table says.
- All the Low lines.

To judge it, run `-testCategory Clips`. `WorstMoment` starts a cast in the middle of a long chain and logs the particle
systems, particles, flipbooks and sheet memory at their peak.

## Do these first

Ranked by how much moves on screen and by how far the sheet is blown up. A cell is 256 px, so anything drawn far wider
than that goes soft. "Drawn" is today's size from `Tuning/`, in canvas pixels.

| | Where | Sheet | Drawn | Blown up |
|---|---|---|---|---|
| 1 | Cinder's burning heroes, `Boss/CinderSwarm.cs:1393` | `flip-fire-stream` | 170 tall | none |
| 2 | Cinder's fire wall, `Boss/CinderSwarm.cs:1026` | `flip-fire-stream` | 390 tall | 1.5 times |
| 3 | Fire hits: Cinder `Boss/CinderSwarm.cs:460`, Vessa `Abilities/NukeSig.cs:374` | `flip-fire-burst` | 380 and 475 | 1.5 and 1.9 |
| 4 | Colossus's dust, `Boss/Colossus.cs:1134` | `flip-dust-puff` | 230, mega 345 | none, 1.3 |
| 5 | Ice hits, `Boss/RimeWarden.cs:936`, over the painted ring | `flip-ice-shatter` | 320 to 640 | 1.0 to 2.0 |

Mirel's band wave is the prettiest swap in the proof video, but the game draws it 1240 px wide: 4.8 times its cell. See her
table before doing it.

## Rules for wiring one in

- Keep the still as the fallback: `Fx.Flip` gives back null when the sheet is missing, so draw the old picture then.
- Drop the old swell, turn and fade. The sheet already opens and dies. Doing both reads as a sticker again.
- Keep the old layer, the old clock (`real`) and the caps. Fire or ice over a hero stays under `HeroesFx.FigureCoverMax`,
  or goes behind the figures with `Behind(...)` or `BehindFigures(...)`.
- Fast effects: pass a shorter `life`. The sheet plays faster and still ends. Reduced motion needs nothing: the sheet
  holds its fullest frame and fades.
- Sizes do not carry over. A sheet's picture fills about 85 percent of its cell at its fullest and starts small, so
  begin 15 to 25 percent wider than the still and look at a clip.
- Loops all start on the same frame. Give neighbours different lives, delays or widths, and mirror every second one.
- Nothing additive brighter than about 1.2 over a figure. The fire and light sheets have white cores already.

## Heroes

### Vessa (nuke)

| Gain | Now | Becomes |
|---|---|---|
| High | `NukeSig.cs:374` Fireball, `ember-burst` that swells, turns and fades | `flip-fire-burst` over `fireBodyLife`. The sheet runs 0.83 s at its own speed and `fireBodyLife` is 0.42, which rushes the curl. Try 0.6 |
| High | `NukeSig.cs:441` to `:459` FlameTongues, stretched `ember-tongue` pictures | `flip-fire-stream`, one per tongue in the forward cone, turned with `turn`. They are 380 to 720 long, so the longest are 2.8 times the cell: keep those painted. Keep the painted tongue for the short ones all round |
| Medium | `NukeSig.cs:63` Bolt, a private ribbon mesh | Looks fine and already bends. Move it to `Fx.Trail` only to delete code |
| Medium | `Nuke.cs:137` smoke after the hit, still puffs | `Fx.Smoke(...)` with `.Flip("flip-dust-puff")` in the same dark colour, fewer and bigger |
| Low | `Nuke.cs:191` band smoke, `fx-smoke` | Leave it. It is behind her, slow and dim |

Stays painted: the plate (`Nuke.cs`, PlateSlam), the contact hook (`NukeSig.cs:240`), the swing stroke `ember-arc`
(`NukeSig.cs:124`) and both kinds of coal. They are quick marks or small solid things, and a sheet adds nothing.

### Mirel (swell, which plays the `HealX` storyboard)

| Gain | Now | Becomes |
|---|---|---|
| High | `Swell.cs:69` Water, the `tide-splash` crown on every pulse, drawn 250 | `flip-water-splash`, pivot at the feet. Only the first pulse of a cascade needs it full size |
| Medium | `HealX.cs:476` the streams land as small drops | One small `flip-water-splash` per hero hit, plus the drops |
| Try it | `HealX.cs:429` Blow, `tide-wave` slides across the band, 1240 x 620 | `flip-water-wave`, same path. It is 4.8 times its cell there, so it will look soft next to the 1024 px painting. Keep the painting unless the clip says otherwise, or make the sheet again with 384 x 192 cells (4 x 6, still under 1536 px), which is 3.2 times |
| Low | `Swell.cs:84` `tide-drop` particles | Leave them. Real particles already |

Stays painted: the crescent blade (`HealX.cs:64`), the ledge wash (`HealX.cs:366`, it already rolls), the teardrops over the
gems. `HealXSig.cs:30` is a feathered copy of `tide-wave` used only as a fallback blade, so leave it. The crown is the
weaker of the two water sheets: it stands taller and more solid than the painting, so look at it on a card before keeping it.

### Thorne (shield)

| Gain | Now | Becomes |
|---|---|---|
| High | `Shield.cs:154` Dust, two `fx-dust` pictures at his feet, 460 wide (1.8 times the cell) | Two `flip-dust-puff` in `k.dust`, one mirrored |
| Medium | `Shield.cs:325` LockBits, single leaves as each ward locks | Add one `flip-leaf-swirl` per warded hero at the hips. Keep the leaf particles but halve them |
| Low | the slab's trail of leaves (BuildSlab) | Leave the leaves. Add an `Fx.Trail` in moss only if the flight reads thin |

Stays painted: the ground ring (`Shield.cs:170`), the bark ridge (`:186`), the ward chips (`:203`) and the badge leaf beside
the hp bar (`ShieldSig.cs:539`). Bark should look solid. A swirl is a cloud of leaves, so it never replaces a single one.

### Sola (frenzy)

| Gain | Now | Becomes |
|---|---|---|
| High | `Frenzy.cs:118` Flare, `sun-flare` at her wrist, 560 wide (2.2 times the cell) | `flip-light-flash`. The sheet is whiter than the painting, so start at intensity 0.9. Spikes show softness most: go back to the painting if it blurs |
| Medium | `FrenzySig.cs:60` Ribbon, a private strip mesh | It bends and twists already. Move it to `Fx.Trail` only if the twist is kept |
| Low | `FrenzySig.cs:244` the Rush rim's glint trail | Leave it |

Stays painted: the ribbon tip with knot and bell (`FrenzySig.cs:77`), the clock plate (`:127`), the beads and the hand. Time
stops here, so things that hold still are the point. `sun-flare` also serves `Stun.cs:32`, `StunSig.cs:167` and
`Sunspot.cs:53`: the same swap works there.

### Wren (banish)

| Gain | Now | Becomes |
|---|---|---|
| Medium | `Banish.cs:52` and `:53` the sweep, two soft glows that cross the board | Add three or four `flip-shadow-wisp` riding the front edge, low alpha, so it reads as shadow and not as a dark bar |
| Medium | `Banish.cs:123` `dusk-shard` pieces on the boss | Keep the shards. Add one `flip-shadow-wisp` rising from the cut |
| Low | `Banish.cs:187` the loose end, a private thread mesh | Leave it. It already bends, and the thread picture is part of it |

Stays painted: the thread (`:547`), the snap (`:82`), the knot (`:223`), the contact arc and its fallback slash (`:159`). Her
ability is a thread, and it already moves. She gains least of the five. `ShatterSig.cs:144` (`dusk-smoke`) could also be a
shadow wisp, but only the Lab plays that variant.

## Bosses

### Colossus

| Attack | Gain | Now | Becomes |
|---|---|---|---|
| Strike, mega | High | `Colossus.cs:1134` DustPuff, three `fx-dust` pictures | Three `flip-dust-puff` in `Dust`, sides mirrored. Change it once and both attacks have it |
| Sweep | Medium | `Colossus.cs:1233` `colossus-sweep-trail`, one picture that slides | Keep it behind the figures and lay a `flip-dust-puff` on the ledge as the fist passes each hero |
| Mega | Low | `Colossus.cs:1188` Crater smoke | Only runs without the dust painting. Leave it |

Stays painted: the arm and fist (`:870`, `:886`, `:1343`), bark pieces (`:1121`), cracks and the mega plate (`:1159`).

### Rime Warden

| Attack | Gain | Now | Becomes |
|---|---|---|---|
| Strike, frost, mega | High | `RimeWarden.cs:936` RimeBurst, a ring that swells and fades | Keep the painted ring and add `flip-ice-shatter` over it at about 80 percent of its size. Together they beat either one |
| Slash | Medium | `RimeWarden.cs:1197` contact arc and shards | Add a small `flip-ice-shatter` where it lands. The arc stays |
| Mega | Medium | `RimeWarden.cs:1508` FrostWake, one stretched streak | `Fx.Trail` that follows the lance, in `Frost` |
| Sweep | Low | `RimeWarden.cs:1280` mist at the feet, soft puffs | `.Flip("flip-dust-puff")` in the same pale blue |

Stays painted: the lance (`:865`), spikes (`:911`), the frost front (`:1084`, `:1288`), the sleet strip (`:1370`, it
already scrolls) and the blizzard plate. A moving frost front would be a good new sheet. None of the eight fits it.

### Veil Tyrant

| Attack | Gain | Now | Becomes |
|---|---|---|---|
| Mega | High | `VeilTyrant.cs:136` BuildVoid, a flat dark disc with a thin ring | Six to eight `flip-shadow-wisp` round the corona, tips outward, while the void is open. Violet is not his colour, so tint toward rose and look |
| Mega, strike | Medium | the glow where the hook bites, in the `S.After(land, ...)` block of each | `flip-light-flash` tinted gold, behind the figure |
| Sweep (Lab only) | Low | `VeilTyrant.cs:1040` and `:1044`, silk and a standing beam cross the row | Leave them. Add a small `flip-light-flash` per hero hit if it reads thin |
| Drain | Low | `VeilTyrant.cs:611` PaintedRibbon, let down straight | `Fx.Trail` would bend, but it has no cloth picture. Leave it |

Stays painted: the beam (`:583`, `:1043`, its light already runs), the silk (`:611`, `:1036`), the seal (`:664`), the padlock
(`:874`), the chains, coins and plate. He is gold and cloth, so he gains least of the bosses. Silence and the veil
wind-up need nothing.

### Cinder Swarm

| Attack | Gain | Now | Becomes |
|---|---|---|---|
| Wildfire | High | `CinderSwarm.cs:1393` BurnTongues, `ember-tongue` pictures that scale and rock | `flip-fire-stream`, two or three per hero in place of the row of tongues. Same split: strong behind, capped in front |
| Wildfire | High | `CinderSwarm.cs:1026` RisingWall, `ember-wall` cut in nine pieces | A row of nine `flip-fire-stream` behind the figures. Keep the painted wall for the low strip in front |
| Strike, sweep, wildfire | High | `CinderSwarm.cs:460` EmberBurst | `flip-fire-burst`. One change covers all three. It stays on the Back layer. `burstLife` is 0.3 s, so try 0.5 |
| All moth streams | Medium | `CinderSwarm.cs:1082` `cinder-trail`, a straight picture turned along the path | `Fx.Trail` that bends with the moth, in the ember colours |
| Strike, wildfire | Low | `CinderSwarm.cs:819` and `:977` smoke | `.Flip("flip-dust-puff")` in the same dark brown |

Stays painted: the moths, the sweep's crescent `ember-arc` (`:853`) and the coals.

### When a mega breaks

`BossStage.cs:298` BreakPieces: add one `flip-ice-shatter` for the Rime Warden and one `flip-dust-puff` for the Colossus
behind the pieces that fly. The gem shards for the other two (`:302` to `:306`) stay.

## What it costs

Each sheet is one draw for one thing on screen. At one byte a pixel (how `Editor/ArtPostprocessor.cs` packs effect
art) a sheet takes 0.8 to 2 MB of memory against 0.25 MB for a 512 px still, and about 12.4 MB for all eight. Two or three sheets in one attack is fine. The first frame
that uses a sheet also loads it, so load the ones a fight needs when the fight starts if a hitch shows.

## Later

Vessa's bolt, Sola's ribbons and Wren's thread are three private ribbon meshes that do the same job as `FxRibbon`.
Folding them into it saves code and changes nothing the player sees, so it is last.

## Second batch

Ten more sheets (16 Dec). They are in `FxArt` and in the `FlipbookShow` clip, and nothing plays them yet. Look at
`heroes-art-raw/flipbooks/batch2.mp4` and `batch2-sheet.png` first. Search for the method names below; the code moves too
often for line numbers. The wiring rules above still hold.

| Sheet | What it is | Tint | Widest |
|---|---|---|---|
| `flip-water-burst` | a blow of water that tears into strings and drops, 0.8 s | no | 512 |
| `flip-lightning-strike` | three strikes on one point and an afterglow, 0.67 s. The point is 84 percent of the way down the cell | yes | 512 |
| `flip-slash-arc` | a crescent that sweeps left to right over the top and tears into wisps, 0.67 s | yes | 512 |
| `flip-heal-bloom` | light rising from a pool, ribbons and motes, loops in 1.5 s. The pool is 86 percent down | yes | 512 |
| `flip-finisher` | flash, shock ring, rolling fire, smoke, 0.89 s, 384 px cells | no | 800 |
| `flip-shadow-burst` | pulls in for a third of a second, then throws curling arms out, 1 s in all | no | 512 |
| `flip-root-burst` | thorny roots shoot up, curl and crumble, 1 s. The ground is 89 percent down | no | 512 |
| `flip-portal-swirl` | a turning vortex with a black middle, loops in 1.1 s, 384 px cells | yes | 800 |
| `flip-ember-swirl` | embers and smoke rising in a loose spiral, loops in 1.5 s | no | 512 |
| `flip-frost-burst` | needles and icy mist, 0.83 s | no | 512 |

Two traps. A grey sheet with no tint comes out white, so always give it one. `flip-shadow-burst` hits on its 11th frame, not
its first: start it 0.33 s before the hit, or it lands late.

Weakest of the ten, so judge them in a clip before relying on them: `flip-ember-swirl` (the spiral hardly reads, it looks
like loose sparks), `flip-water-burst` (it hangs still for a moment in the middle) and `flip-frost-burst` (a little square
as it fades).

### Do these first

| | Where | Sheet | Why |
|---|---|---|---|
| 1 | Every boss's death, `BossStage.Die`, and the broken mega, `BossStage.MegaBreak` | `flip-finisher`, 800 wide, behind the BROKEN plate | The biggest moments of a fight, and the best sheet of the ten |
| 2 | Every water hit, `ElementFx.WaterAt` when it breaks on a body (`ledge` false) | `flip-water-burst` in place of the painted splash, with fewer drops | One change serves Mirel, Pell, Oska, match shots and board blasts. Keep the painted crown and ripple on the ledge |
| 3 | The Veil Tyrant's open void, `VeilTyrant.BuildVoid` | `flip-portal-swirl` as an `ElementFx.Part` under the dark disc, tinted rose, in place of most wisps | It turns, where the disc stands still |
| 4 | Ice hits, `RimeWarden.RimeBurst` | `flip-frost-burst` in place of `flip-ice-shatter`, over the painted ring | Richer and faster. The old sheet stays for small breaks |
| 5 | Healing, `HealX.Wash` and `Rekindle.Impact` | `flip-heal-bloom` at each healed hero's feet, behind the figure | Healing is thin today: a plus sign and a wash |

### Heroes, best gain first

All seventeen already get their element's hit through `BandShot.Mark` (Vessa, Mirel, Thorne, Sola and Wren have their own).
These lines say what to add or swap on top.

| Gain | Hero | Where | Sheet |
|---|---|---|---|
| High | Vessa Coalheart (nuke) | `NukeSig.Fireball` | `flip-finisher` at 700 when the hit is her full one. `flip-fire-burst` for weaker hits and Fast effects |
| High | Ione Duskward (lastx) | `Lastx.Impact`, one for each cut she has earned | `flip-slash-arc` in violet, turned to the cut's angle, 0.06 s apart. At full miss add one `flip-shadow-burst` behind them |
| High | Brann Ashward (rekindle) | `Rekindle.Impact`, on each hero raised | `flip-ember-swirl` round the figure for about 1.2 s, then `flip-heal-bloom` in gold for heroes only healed |
| High | Mirel Tidecall (swell) | `HealX.Wash`, per card, and `Swell.Grow` | `flip-heal-bloom` in sea green behind each healed hero. Her cut on the boss gets `flip-water-burst` |
| High | Lio Briarshot (bloom) | `ConvertSig.BossThorns` | `flip-root-burst` at the boss's foot in place of the drawn thorns. Keep the thorns on the board: the gems must stay readable |
| High | Oska Deepfang (surge) | `Surge.End`, when the built wave lands | `flip-water-burst`, 300 to 512 wide with the gem count. His cast hit comes with the shared change |
| High | Vey Duskling (hex) | `Hex.Impact`, on the brand's spot | `flip-shadow-burst`, started 0.33 s early so it pulls in as the sigil flies and bursts as it brands |
| Medium | Pell Shoreling (siphon) | `Siphon.Impact`, then the healed heroes | `flip-water-burst` on the boss through the shared hit. A small `flip-heal-bloom` where the life lands |
| Medium | Thorne Mossback (shield) | `Shield.LedgeRoots` | Two `flip-root-burst` at 260, one at each front, one mirrored, behind the figures |
| Medium | Garro Sunhammer (temper) | `Temper.Land`, per forged gem | `flip-lightning-strike` in gold, foot on the gem. At most three. 0.45 s, so the gem is clear again at once |
| Medium | Wren Gloamweaver (banish) | `Banish.Snap` | `flip-slash-arc` in violet where the thread snaps, under the painted arc |
| Medium | Pyra Flint (stoke) | `Burn.Impact`, and while the boss burns | One `flip-ember-swirl` behind the tongues on the boss, dimmer as moves run out |
| Medium | Orrin Stonevow (selfshield) | `SelfShield.Impact`, on the boss | `flip-slash-arc` in gold as the glint strikes. The stone wall stays painted |
| Low | Dawn Kestrel (stun) | `Stun.Impact`, at the eyes | `flip-lightning-strike` in pale gold if the flash reads thin. Her power is light, not storm, so try it and be ready to drop it |
| Low | Moss Tender (rally) | `Rally.Splash`, on each watered hero | `flip-heal-bloom` in lime, small, 0.8 s. It must not read as healing, so drop it if it does |
| Low | Quill Marrow (stash) | `Stash.Impact` | The first wisps already fit. `flip-shadow-burst` is too big for a theft |
| None | Sola Brightstep (frenzy) | | Time stops in hers. Add nothing that moves |

### Bosses, best gain first

| Gain | Boss | Where | Sheet |
|---|---|---|---|
| High | All four | `BossStage.Die`, `BossStage.MegaBreak` | `flip-finisher` as above. For the Rime Warden put `flip-frost-burst` at 512 over it |
| High | Veil Tyrant | `VeilTyrant.BuildVoid`, and his rage while `MegaCharge` runs | `flip-portal-swirl`, rose. Scale it with the charge, from 300 to 760 |
| High | Veil Tyrant | `VeilTyrant.Verdict`, the mega landing | `flip-lightning-strike` in gold on the hero it seals, behind the figure |
| High | Rime Warden | `RimeBurst` (strike, frost and mega) | `flip-frost-burst` |
| High | Cinder Swarm | `CinderSwarm.Wildfire`, where the mega lands | `flip-finisher` behind the figures, once, in the middle of the row |
| Medium | Cinder Swarm | `CinderSwarm.MegaCharge` and the swarm's idle below half health | `flip-ember-swirl` round the hive, two of them with different widths, one mirrored |
| Medium | Rime Warden | `RimeWarden.Slash` | `flip-slash-arc` in pale blue along the cut, under the painted arc |
| Medium | Colossus | `Colossus.Aftermath`, strike and mega | `flip-root-burst` breaking out of the ledge beside the fist, behind the figures |
| Medium | All four | The charge of any mega, `BossStage.UpdateMega` | `flip-portal-swirl` in the boss's own colour at low alpha behind the body. Skip it where the line above already uses it |
| Low | Colossus | `Colossus.Sweep` | Dust does this well. `flip-slash-arc` would make a fist look like a blade |

### Board, best gain first

| Gain | Where | Sheet |
|---|---|---|
| High | `BoardLook.Blast`, kind 2 (a prism takes every gem of one colour) | A small `flip-lightning-strike` in that colour, its foot on the gem. Six at most, the rest keep what they have |
| High | `BoardLook.Blast`, kind 4 (two prisms, the whole board) | `flip-portal-swirl` that closes over the board for 0.5 s, then `flip-finisher` at 800 |
| Medium | `BoardLook.Blast`, kind 3 (two blasts) and `BoardFx.Fusion` | `flip-finisher` at 560 in place of the element's sheet |
| Medium | `BoardFx.RootThorns`, a root shell landing | `flip-root-burst`, 200 wide, for its first 0.4 s. The shell outline has to take over, so fade it early |
| Medium | `BoardFx.EmberBoom`, at the hero's chest | `flip-ember-swirl` for half a second after the burst |
| Medium | `BoardLook.Spell`, the square that heals and the L that hits (`BoardLook.Lightning`) | `flip-heal-bloom` on the healed hero. Keep the drawn bolt for the way to the boss and end it on `flip-lightning-strike` |
| Low | `BoardFx.Thaw` and `BoardLook.FrostLand` | `flip-frost-burst` at 160 on a thaw only. A landing must stay clear: the player needs the gem's colour |

### What it costs

The ten take 18.4 MB on a phone at one byte a pixel, if all are loaded at once: 2.4 each for the two big ones, 2.0 for
heal, shadow, root and ember, 1.6 for frost and water, 1.3 for lightning and slash. With the first eight that is
30.8 MB. A fight needs only its own heroes' and boss's sheets, so load those when it starts and let the others go.
