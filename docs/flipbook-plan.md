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
