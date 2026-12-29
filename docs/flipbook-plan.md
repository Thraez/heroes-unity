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
| `flip-water-burst` | a blow of water that tears into strings and drops, 0.43 s: it fades from frame 10, and real drops take over | no | 512 |
| `flip-lightning-strike` | three strikes on one point and an afterglow, 0.67 s. The point is 84 percent of the way down the cell | yes | 512 |
| `flip-slash-arc` | a crescent that sweeps left to right over the top and tears into wisps, 0.67 s | yes | 512 |
| `flip-heal-bloom` | light rising from a pool, ribbons and motes, loops in 1.5 s. The pool is 86 percent down | yes | 512 |
| `flip-finisher` | flash, shock ring, rolling fire, smoke, 0.89 s, 384 px cells | no | 800 |
| `flip-shadow-burst` | pulls in for a third of a second, then throws curling arms out, 1 s in all | no | 512 |
| `flip-root-burst` | thorny roots shoot up, curl and crumble, 1 s. The ground is 89 percent down | no | 512 |
| `flip-portal-swirl` | a turning vortex with a black middle, loops in 1.1 s, 384 px cells | yes | 800 |
| `flip-ice-wall` | a piece of the Rime Warden's ice wall, 208 x 128 cells, 5 x 6: grows to frame 7, then loses a layer on 8 to 14, 15 to 21 and 22 to 29. Stepped by hand, loaded only with Lab `icewall`. Made by `Tools/flipbooks/ice_wall_blender.py` and `ice_wall_pack.py` | no | 260 |
| `flip-lure` | the Cinder Swarm's squares, 192 px cells, 8 x 6: four loops of 12, fire behind and in front of a gem, then water behind and in front. Stepped by hand, loaded only with Lab `lure` against the Swarm. Made by `Tools/flipbooks/lure_blender.py` and `lure_pack.py` | no | 260 |
| `flip-frost-burst` | needles and icy mist, 0.43 s: it fades from frame 7, before the mist fills the square | no | 512 |

Two traps. A grey sheet with no tint comes out white, so always give it one. `flip-shadow-burst` hits on its 11th frame, not
its first: start it 0.33 s before the hit, or it lands late.

The embers that rose in a spiral (`flip-ember-swirl`) hardly read as one, so the sheet is gone. Live coal particles do that job.

### Done: heroes and board

Every hero's own hit is one line in `HeroHitTuning` (sheet, tint, size, turn, bits), played by `HeroHits`. The colour's
plain hit in `ElementFx` is left for match shots and as the fallback.

| Hero | On the boss | On heroes or the board |
|---|---|---|
| Vessa | `finisher` 760, the largest fire hit | |
| Pyra | `fire-burst` 420 and coals that rise | |
| Brann | a standing `fire-stream` 320 and ash | raised: live embers. Healed: gold `heal-bloom` |
| Mirel | `water-burst` 512 behind her blade | sea green `heal-bloom` |
| Pell | `water-burst` 350 along his stream, bubbles | small blue `heal-bloom` |
| Oska | sea blue `slash-arc` 460, heavy drops | his wave lands as `water-burst`, up to 512 as it fills |
| Thorne | brown `dust-puff` 400 and bark | two `root-burst` 270 on the ledge, behind the heroes |
| Lio | `root-burst` 430 at the boss's foot | |
| Moss | `leaf-swirl` 350 and flowers | small `leaf-swirl` behind each watered hero |
| Dawn | `light-flash` 460 | |
| Garro | gold `lightning-strike` 400, glints | gold bolt 230 on each forged gem |
| Orrin | gold `slash-arc` 440, stone chips. The stone wall is gone | |
| Sola | two `slash-arc` ribbons, gold and coral, that cross, and glints that hang in the stopped time. Her painted arc is only the first four frames | |
| Wren | a pink violet `slash-arc` 420 along the thread, `shadow-wisp` 360 out of it. Her painted arc is only the first four frames | violet `slash-arc` 250 where the thread parts |
| Ione | a violet `slash-arc` per cut and shards, `shadow-burst` 460 at three | |
| Vey | `shadow-burst` 420, pulled in while the mark flies | |
| Quill | a bright violet `portal-swirl` 500 that closes, a pale `slash-arc`, shards | |

On the board only light sheets play, so no gem is covered. Two at most at once, 0.3 s each (`ElementFx.Gem`). Each colour
has its own blast (`ElementFxTuning.blastSheet`), with bars in its own colour and its own painted bits off every cell:

| Colour | Sheet, 270 on a blast gem, two at 400 on a wide one | Bits |
|---|---|---|
| Ember | `fire-burst` | coals |
| Tide | `slash-arc`, blue, flat | drops |
| Grove | `slash-arc`, green, upright | leaves |
| Sun | `light-flash` | glints |
| Dusk | `shadow-wisp` | shards |

A prism puts a small `lightning-strike` on two of the gems it takes, two prisms get one `light-flash`, and a fusion two
sweeps that close on each other.

The portal and finisher over the whole board and the six prism bolts from the first version of this list were left out:
they hide gems or pass the limit of two.

### Later: bosses, best gain first

Done on 17 Dec in `Boss/BossSheets.cs`. The Warden and the Colossus use frost and roots for their deaths, not the finisher,
because its orange fire looked wrong on them.

Not wired yet. A sheet named here that is not in a fight's list must be added to `FlipLoader.bosses`, or it loads on its first use.

| Gain | Boss | Where | Sheet |
|---|---|---|---|
| High | All four | `BossStage.Die`, `BossStage.MegaBreak` | `flip-finisher` as above. For the Rime Warden put `flip-frost-burst` at 512 over it |
| High | Veil Tyrant | `VeilTyrant.BuildVoid`, and his rage while `MegaCharge` runs | `flip-portal-swirl`, rose. Scale it with the charge, from 300 to 760 |
| High | Veil Tyrant | `VeilTyrant.Verdict`, the mega landing | `flip-lightning-strike` in gold on the hero it seals, behind the figure |
| High | Rime Warden | `RimeBurst` (strike, frost and mega) | `flip-frost-burst` |
| High | Cinder Swarm | `CinderSwarm.Wildfire`, where the mega lands | `flip-finisher` behind the figures, once, in the middle of the row |
| Medium | Cinder Swarm | `CinderSwarm.MegaCharge` and the swarm's idle below half health | Live coals that circle the hive (one particle system) |
| Medium | Rime Warden | `RimeWarden.Slash` | `flip-slash-arc` in pale blue along the cut, under the painted arc |
| Medium | Colossus | `Colossus.Aftermath`, strike and mega | `flip-root-burst` breaking out of the ledge beside the fist, behind the figures |
| Medium | All four | The charge of any mega, `BossStage.UpdateMega` | `flip-portal-swirl` in the boss's own colour at low alpha behind the body. Skip it where the line above already uses it |
| Low | Colossus | `Colossus.Sweep` | Dust does this well. `flip-slash-arc` would make a fist look like a blade |

### Later: board

| Gain | Where | Sheet |
|---|---|---|
| Medium | `BoardFx.RootThorns`, a root shell landing | `flip-root-burst`, 200 wide, for its first 0.4 s. The shell outline has to take over, so fade it early |
| Medium | `BoardFx.EmberBoom`, at the hero's chest | Live coals for half a second after the burst |
| Medium | `BoardLook.Spell`, the square that heals and the L that hits (`BoardLook.Lightning`) | `flip-heal-bloom` on the healed hero. Keep the drawn bolt for the way to the boss and end it on `flip-lightning-strike` |
| Low | `BoardFx.Thaw` and `BoardLook.FrostLand` | `flip-frost-burst` at 160 on a thaw only. A landing must stay clear: the player needs the gem's colour |

### What it costs

Numbers from 28 Dec, with the Epics' own sheets (fifth batch, below). The limit for one fight was 28 MB, then 32, then 36
when round 3 put the mega break and the heal ribbons in every fight, and is 40 since the Rares and the fusion sheets came
together. 40 is the ceiling: from here on a new sheet has to shrink or replace an old one. The owner: "i dont mind the 32mb limit, i dont know
the reason for the limit but i dont mind it being higher either i think".
`FlipLoaderTests.NoTeamNeedsMoreThanFortyMegabytes` fails a fight past it, and logs the numbers here. A fight loads only
its own sheets (`FlipLoader`): a common part that every fight needs (the five elements, the blast sweep, the prism bolt, the
portal behind a charging boss, the gather, the three chain links, two tumbling bits, daze, shield-break, counter-break and
heal-rise), then what the team and the boss add.

| Fight | MB |
|---|---|
| Default team (Vessa, Mirel, Thorne, Sola, Wren) | 25.3 |
| Worst team (Vessa, Mirel, Thorne, Dawn, Vey) against the Rime Warden | 27.1 |

**Packing.** Until 22 Dec every sheet took 1 byte a pixel on a phone (ASTC 4x4) and the worst fight was at 38.9 MB. Now they are
packed at ASTC 5x5, 0.64 bytes a pixel. Held side by side at three times their size, six showed blocks in a soft foot, a thin edge or
a dark blend: `tide-surge`, `tide-crown`, `cast-water`, `water-burst`, `shadow-burst` and `bark-plate`. They keep 4x4. The list is
`FxArt.PhoneBlock`; the importer, the count and the tests read it. After changing it, or for a sheet with old settings, run
Heroes > Art > Repack effect sheets for Android. `SheetPackingTests` (by hand) writes the comparison to `_run/astc/`. The MB in the
tables of the batches below are from the old packing, for the Rares' batch and earlier.

Both count `flip-rise` (Revive meter or Wounded heroes, 0.5 MB) and the three fusion sheets (`fuselink`), which load only
with their switches on. The casts stay at the 288 px game copies. `portal-swirl` has 320 px cells since round 2 (384 before) to make room.

They load when the fight starts or the next boss comes, and go 6 seconds after the fight. A sheet a boss wears for good (the Veil
Tyrant's `shadow-wisp`, 1.9 MB) stays until the next fight starts. A fight left through the pause menu
keeps its sheets until the next one starts. Worked out from the size of the pictures, not yet measured on a phone.

## Third batch: the Blender sheets (17 Dec)

Sixteen sheets made in Blender by ChatGPT (`heroes-art-raw/vfx-2`, prompt `docs/chatgpt-effects-1.md`). The raw sheets are
5 x 5 cells of 384 px, 3.5 MB each on a phone, so the game gets smaller copies from `Tools/flipbooks/pack_vfx2.py`: cells
cut round the picture, empty tails dropped, board sheets with every second frame (they play in 0.3 s and the game blends
frames). The raw files stay as they are; run the script again after a new raw sheet.

| Sheet | Game copy | Where |
|---|---|---|
| `chain-1`, `chain-2`, `chain-3` | 176, 200 and 224 px cells, 8 to 10 frames | `BoardLook.Match`: a link of light on each cascade match, chain 2, 3 and 4, 5 and up, through `ElementFx.Gem`. The glow stays under it |
| `ring` | 336 x 136 px cells | `Colossus` fist landing, a flat ring on the ledge behind the figures |
| `smoke` | 192 px cells | Thorne's brown hit, and Vessa's smoke when her cast sheet is missing (`Nuke.cs`). The Colossus keeps `dust-puff` |
| `cast-fire` | 288 px cells | Vessa's hit on the boss, 640 wide, in place of `finisher` (the bosses keep that) |
| `cast-shadow` | 288 px cells, fades from frame 16 | Ione at three cuts, in place of `shadow-burst` (Vey keeps that) |
| `cast-leaf` | 288 px cells, fades from frame 16 | Lio's hit on the boss, centred, in place of `root-burst` |
| `tumble-shard` | 128 px loop | the prism's flying gem shards on the board |
| `tumble-rock` | 128 px loop | the Colossus's flying bark and stone (`Colossus.Wood`) |
| `tumble-leaf` | 128 px loop | the leaves every grove hit throws (`ElementFx.Throw`) |
| `cast-water` | 288 x 186 px cells, cut round the band of water | Mirel's hit on the boss, 560 wide, in place of `water-burst` (match shots keep that) |
| `cast-light` | 288 px cells | Dawn's hit on the boss, 540 wide, in place of `light-flash` (match shots keep that) |
| `gather` | 256 px cells | `BossStage.Attack` on a mega: draws in behind the boss and snaps on frame 19, timed to land on the hit |
| `ring` again | | under Vessa's cast (`Nuke.cs`): her plate does not show when the cast plays |

Rounds 2 and 3 (`docs/chatgpt-effects-2.md`, 18 Dec) went through the same script:

| Sheet | Game copy | Where |
|---|---|---|
| `shield-break` | 160 px cells, every second frame, 12 frames | `HeroesFx.ShieldBreak`: a hit used up a hero's last shield. Any team, so it is always loaded |
| `daze` | 208 x 128 cells, a loop of 16 | `BossStage.Life`: the stars round a dazed boss's head. Always loaded |
| `counter-break` | 256 px cells, raw frames 2 to 21 as 5 x 4, fades from frame 12 | `BossStage.MegaBreak` through `BossSheets.MegaBreak`, in the boss's accent colour, in place of the boss's own burst (that stays as the fallback and for the Endings setting's off path). "BROKEN" keeps its dark plate over the bright frames. Always loaded |
| `heal-rise` | 168 x 174 cells, every second frame, 12 frames | `HeroesFx.HealRise`, over each card whose health went up (the heal number's moment). Skipped on a card that plays a healer's own `heal-bloom` (Brann, Mirel, Pell) and while a previous one still rises. Always loaded: a heal reaches any team (heal boost, square spell, Rally) |
| `orb` | 180 x 128 cells, a loop of 16 | registered, not played yet: see below |

Left out, and why:

- `orb` is packed and in `FxArt` but nothing plays it, and it is not in `FlipLoader`, so it costs no fight memory. A bolt that
  flies to the boss at 90 px or more for a quarter second or longer is a hero's own storyboard (`HeroShot` uses the gem's
  painted head, the cutscene bolts are built per hero), and the one fallback bolt (`GenericAbility`) is not reached by any
  hero today. Nothing clearly fit, so it waits for a projectile that needs it.
- `tumble-feather` has no use yet. `orb` was rejected in review in round 1 (it read as a plastic toy), then redone in round 3.
- Vessa's smoke after the hit and her plate only play without her cast sheet, so smoke is not loaded for her.
- Gather on hero cast wind-ups: not tried. Only the boss mega has a known hit time to land the snap on.

## Fourth batch: the Rares' own sheets (22 Dec)

Made in Blender by script, so each can be made again: `Tools/flipbooks/blender/`, raw frames in `heroes-art-raw/vfx-3`. What a
kit loads beside the hero's own hit is in the `cast` table of `FlipLoader`.

| Sheet | Cells | MB | Where |
|---|---|---|---|
| `kiln` | 144 x 184, 20 parts, not a film | 0.51 | Vessa, Kiln Pressure: the kiln on the ledge. `KilnProp` lays its body, doors and crown over each other from the rules' state |
| `kiln-jet` | 168 x 224, 12 frames | 0.43 | The fire from its crown to the boss at the end, once more for each kept blast (`KilnPressure.Pour`) |
| `tide-surge` | 432 x 144, 12 frames | 0.71 | Mirel, High Tide: the wave that carries the bottom row up (`BoardFx.Tide`), and the water behind the heroes as they heal (`HighTide`) |
| `tide-crown` | 184 x 108, 12 frames | 0.23 | Mirel's piece Buoy: the splash it sits in (`BuoyWater`) |
| `bark-plate` | 160, 24 frames | 0.59 | Thorne, Gate Slam and Living Wall: a plate grows on frames 0 to 9 and bursts on 10 to 23 (`LivingWall`, `BarkPlates`), and the guard plate of his piece Bark |
| `bark-root` | 104 x 200, 16 frames | 0.32 | One board cell of the root that climbs a column to the hero |
| `sun-step` | 200, 16 frames | 0.61 | Sola, Double Step: the twirl of ribbons on the boss, on both gems of the free swap and under Light Feet (`SolaTwin`) |
| `sun-orbit` | 200 x 100, a loop of 16 | 0.31 | The ribbon round her copy while the next swap is free |
| `corona` | 176, a loop of 12 | 0.35 | Wren, Eclipse: light round the moon, and round its small sign on the boss plate (`EclipseMoon`) |
| `dusk-shatter` | 192, 12 frames | 0.42 | Each Dusk gem cracks (two frames, held) and flies apart (`ShatterSig`) |
| `shade` | 128, a loop of 12 | 0.19 | Wren's piece Afterimage: the shadow on each cell that will be cut (`ShadeCut`) |
| `rise` | 200, 12 frames | 0.46 | Wings of light behind a hero who stands up again, in its colour (`FeatureFx.Revive`) |

Two stills came with them and are not flipbooks, so nothing frees them: `bark-plate.png` (whole, cracked, nearly gone; 0.09 MB,
next to the flipbook `flip-bark-plate`) and `vessa-anvil.png` (anvil and hammer, 0.03 MB).

The older sheets the Rares still play: `cast-fire` and `ring` (Vessa), `cast-water` and `heal-bloom` (Mirel), `smoke` (Thorne),
`slash-arc` (Sola and Wren) and `shadow-wisp` (Wren). `orb` and `water-wave` are still played nowhere in a fight.

## Fifth batch: sheets for the Epics and the new Legendaries (22 to 28 Dec)

Scripts in `Tools/flipbooks/blender/` (the ink in `Tools/flipbooks/ink.py`), raw frames in `heroes-art-raw/vfx-3`. MB as packed for a phone.

| Sheet | Cells | MB | Where |
|---|---|---|---|
| `shield-ram` | 216 px, 10 frames | 0.29 | Orrin, Shield Bash: his stone shield bursts on the boss (`Riposte`) |
| `shield-fall` | 176 px, 12 frames | 0.23 | Orrin's piece Cover: the shield in front of a hero falls to pieces (`OrrinShield`) |
| `oska-shark` | 136 x 256, 12 frames | 0.26 | Oska: the shark of a big Riptide (`Surge`), and of Dive (`DiveShark`), which no menu offers now |
| `pell-net` | 208 px, 12 frames | 0.32 | Pell, Cast Net: the net opens in the air and shuts round the boss (`CastNet`) |
| `pell-bag` | 136 px, 8 frames | 0.09 | The bag round each sunk gem |
| `briar-arrow` | 240 x 80, a loop of 8 | 0.09 | Lio: his arrow, for the boss and down a line that grows (`Longshot`) |
| `briar-snap` | 224 px, 16 frames | 0.49 | Thorns shut round a gem or the boss and burst; Graft too |
| `ink-burst` | 224 px, 16 frames, grey | 0.49 | Quill, Reread and Ditto: ink breaks on the boss, the tint is the copied hero's colour |
| `ink-rise` | 128 x 160, 12 frames, grey | 0.15 | Ink wells up at a hero's feet for a copied heal or shield |
| `bomb` | 160 x 192, 16 parts | 0.30 | Tamsin: the charge and its fuse (`BombProp`) |
| `powder` | 232 px, 10 frames | 0.33 | Tamsin, first pass: the powder blast |
| `fathom-deep` | 240 x 100, a loop of 8 | 0.12 | Halda: black water in the broken floor |
| `fathom-rise` | 232 x 336, 12 frames | 0.57 | Halda: the deep comes up under the boss, pale foam on its top (`FathomDrop`) |
| `fathom-crown` | 384 x 208, 12 frames | 0.59 | Halda: the splash out of the hole when the floor drops in (`FathomPit`) |
| `fang` | 512 x 80, 8 frames | 0.20 | Halda, first pass: her eel |
| `spring-bloom` | 136 px, 20 frames | 0.23 | Linnea: a flower opens, and one stands for each match that will still bloom |
| `spring-burst` | 184 px, 12 frames | 0.25 | Linnea, first pass: petals burst on the boss |
| `spring-twig` | 200 x 56, 8 frames | 0.05 | Linnea, first pass: the twig round the board |
| `seedpod` | 144 x 96, 8 frames | 0.07 | Linnea's piece Seedpod |
| `tumble-petal` | 64 px, a loop of 16 | 0.04 | Linnea: single petals |
| `gate-split` | 208 px, 12 frames | 0.33 | Thorne, Gate Slam: one cell of the split column, bark boards torn open (`GateRift`) |

With it came a still, `thorne-arm.png` (336 x 544, 0.12 MB): his painted forearm, cut from his strike pose by
`Tools/flipbooks/thorne_arm.py`, which comes down on the column (`GateSlam`).

## Fusions (Lab `fuselink`, round 1)

Three sheets, simulated in Blender (`Tools/flipbooks/fuse_sim.py`) and drawn by `fuse_pack.py`: `flip-fuse-cross` (liquid
thrown to one side, one arm of the cross), `flip-fuse-rain` (particles under gravity) and `flip-fuse-wave` (a ring of water
over a wet floor, from above). All are grey light and take the colours of the two gems. `Presentation/FusionFx.cs` plays
them, numbers in `FusionTuning`. They add 3.6 MB and load only in a fight with the switch on.

## Dark curtains (Lab `curtain`, round 6)

One sheet, `flip-dark-curtain`: cloth cut from the Veil Tyrant's robe over one column, 12 by 2 cells of 144 x 672. It falls open on frames 0 to 7, sways on 8
to 15 and tears into strips on 16 to 23. `Tools/flipbooks/curtain_blender.py` makes it and `curtain_pack.py` thins the middle so the gems show.
`Presentation/Boss/DarkCurtain.cs` steps through it, numbers in `DarkCurtainTuning`. It loads only in his fight with the switch on.
