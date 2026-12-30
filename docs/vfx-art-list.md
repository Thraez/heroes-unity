# Painted effect textures: names, sizes and use

Painted pieces for ability and boss attack effects. Finals live outside the repo in
`C:/Users/pvpro/Documents/heroes-art-raw/vfx/<name>.png`, next to `contact-sheet.png`; the full ChatGPT images are in
`vfx/raw/`. Nothing in the game loads them yet.

Left out of the game since 30 December because nothing draws them (moved to `Assets/Heroes/Art/Unused/`): `dusk-knot-large`,
`fx-star`, `prop-can`, `prop-lantern`, `prop-mirror`, `prop-reed`, `veil-glare`.

How to read the table:

- **Blend.** `add` is a bright shape on pure black for `FxMat.Add`; the black is exactly 0, including every border
  pixel, so no square shows. `alpha` is a cut-out for `FxMat.Alpha`.
- **Tint.** The shader multiplies the texture by the image colour. `white` means the colour is painted in: draw it with
  a white tint and only change the alpha. `element` means the texture is grey: tint it with any element colour.
- **Frames.** A sheet is one row of equal cells. The cells are four different drawings of the same thing, not an
  animation, unless the row says "steps".

| Name | Size px | Blend | Tint | Frames | Use |
|---|---|---|---|---|---|
| `ember-tongue` | 1024 x 512 | add | white | 4 of 256 x 512 | Flame, tip up, base at the bottom. Kindle burn, Rekindle catch, Firestarter gem lick, Cinder wall |
| `ember-coal` | 512 x 128 | add | white | 4 of 128 | Flying ember. Every Ember hit, Rekindle rise, Cinder trails |
| `ember-burst` | 512 x 512 | add | white | 1 | Fire explosion seen from the front. Kindle strike, Kiln Burst, Cinder strike impact |
| `ember-wall` | 1024 x 256 | add | white | 1 | Low wall of fire, base at the bottom. Cinder Wildfire wall, Cinder Sweep |
| `tide-splash` | 1024 x 256 | alpha | white | 4 of 256 | Water crown and splashes. Siphon hit, Riptide hit, Big Catch, Undertow landing |
| `tide-drop` | 512 x 128 | alpha | white | 4 of 128 | Water drops, tip up. All Tide throws and heals |
| `tide-wave` | 1024 x 512 | alpha | white | 1 | Breaking wave from the side, moving right. Riptide, Undertow, Clear Water |
| `tide-foam` | 1024 x 256 | alpha | white | 4 of 256 | Foam clumps. Wave crest, jet head, backwash |
| `grove-leaf` | 1024 x 256 | alpha | white | 4 of 256 | Loose leaves. Rally, Overgrowth, Bark Ward, Colossus hits |
| `grove-vine` | 1024 x 256 | alpha | white | 1 | Leafy vine segment, runs left to right. Overgrowth growth paths |
| `grove-bloom` | 1024 x 256 | alpha | white | 4 steps of 256 | Flower from bud to open. Overgrowth, Rally, Seedlings |
| `grove-thorn` | 512 x 256 | alpha | white | 4 of 128 x 256 | Thorns, tip up. Overgrowth landing ring and arrow head |
| `sun-ray` | 128 x 1024 | add | white | 1 | Light beam, source at the bottom. Glare beam, Forge rays, Veil judgment ray |
| `sun-flare` | 512 x 512 | add | white | 1 | Big painted sunburst. Glare eyes, Forge strike, ready flash |
| `sun-glint` | 512 x 128 | add | white | 4 of 128 | Star glints. Coins, shield shine, Sun sparkles |
| `sun-disc` | 256 x 256 | alpha | white | 1 | Small painted sun. The suns circling a dazed boss, Quickstep |
| `dusk-wisp` | 1024 x 512 | add | white | 4 of 256 x 512 | Ghost flame, tip up. Hex flight, Stash, Night Cut, Weave |
| `dusk-slash` | 1024 x 384 | add | white | 1 | Crescent cut, left to right. Night Cut, Eclipse cut |
| `dusk-smoke` | 1024 x 256 | alpha | white | 4 of 256 | Violet shadow puffs. Stash pocket, Eclipse veil, Hex hit |
| `dusk-sigil` | 512 x 512 | add | white | 1 | Moon curse ring without letters. Shade Mark brand |
| `fx-glow` | 256 x 256 | add | element | 1 | Soft uneven glow. Behind anything |
| `fx-spark` | 1024 x 44 | add | element | 4 of 256 x 44 | Chunky streak, head at the left (redone 15 Dec). Every impact, match sparks |
| `fx-smoke` | 1024 x 256 | alpha | element | 4 of 256 | Smoke puff. Every impact, Cinder, Forge |
| `fx-ring` | 512 x 512 | add | element | 1 | Painted shockwave ring in place of the plain line ring |
| `fx-impact` | 1024 x 256 | add | element | 4 of 256 | Impact bursts. Every hit |
| `fx-dust` | 1024 x 128 | alpha | element | 4 of 256 x 128 | Ground dust clouds, flat base. Slams, Stone Door, fist |
| `fx-crack` | 512 x 512 | add | element | 1 | Cracks pouring white-hot light, bright on black (redone 15 Dec). Slams, fist, Night Cut |
| `fx-star` | 512 x 128 | alpha | white | 4 of 128 | Painted gold stars. Dazed, ready, results |
| `colossus-fist` | 512 x 512 | alpha | white | 1 | Root fist, knuckles down. Colossus strike and Hollow Crush |
| `colossus-arm` | 256 x 1024 | alpha | white | 1 | Twisted root arm, shoulder at the top. Colossus strike, sweep, mega |
| `colossus-debris` | 1024 x 256 | alpha | white | 4 of 256 | Bark and root splinters. All Colossus hits |
| `rime-lance` | 256 x 1024 | alpha | white | 1 | Ice lance, tip down. Rime strike and Whiteout |
| `rime-shard` | 1024 x 256 | alpha | white | 4 of 256 | Ice shards. All Rime hits, ice cells breaking |
| `rime-bloom` | 512 x 512 | alpha | white | 1 | Frost crystals spreading from the centre. Frost on cells, frozen streak, ice landing |
| `rime-sleet` | 1024 x 212 | add | white | 1 | Even band of driving snow and ice, redone 15 Dec; ends blended so it tiles sideways. Rime sweep wall and frost front |
| `veil-ribbon` | 172 x 1024 | alpha | white | 1 | Pale rose silk ribbon with gold trim, hangs down (redone 15 Dec; the drawn call sizes it 120 wide and stretches it). Silence tendril, Drain threads |
| `veil-glare` | 512 x 128 | add | white | 1 | Gold and rose eye glare. Silence, Void Verdict, strike telegraph |
| `veil-lock` | 256 x 256 | alpha | white | 1 | Ornate gold padlock. Silence seal on a card |
| `cinder-moth` | 1024 x 256 | alpha | white | 4 steps of 256 | Coal moths, wings open to folded, with burning wing edges, head up. Cinder strike, sweep, Wildfire |
| `cinder-trail` | 1024 x 256 | add | white | 1 | Ember trail, head at the right. Behind diving moths |
| `rime-front` | 1024 x 320 | add | white | 1 | Frost wall moving down, ice edge at the bottom. Rime frost front |
| `dusk-shard` | 1024 x 256 | alpha | white | 4 of 256 | Broken violet crystal. Eclipse shattered (`shatter`), Night Cut |
| `prop-can` | 256 x 192 | alpha | white | 1 | Moss's watering can, spout to the upper right. Rally |
| `prop-lantern` | 192 x 288 | alpha | white | 1 | Brann's lantern, ring at the top. Rekindle |
| `prop-hammer` | 256 x 384 | alpha | white | 1 | Garro's sun hammer, head at the top. Sunforge |
| `prop-mirror` | 384 x 384 | alpha | white | 1 | Dawn's round brass mirror shield, seen from the front. Glare |
| `prop-reed` | 96 x 512 | alpha | white | 1 | Pell's reed pipe, mouthpiece at the top. Siphon |

All 47 exist. Each file was checked for size, colour mode, clear borders and no empty cells, then looked at on black, on
grey and on the board colour (`contact-sheet.png`). None has been seen in the game.

To change one: edit its line in `vfx/tools/jobs.py`, run `python cut.py <name>` and then `python contact.py` in that folder.

## How to use

### Before any swap (one small code job)

1. Copy the PNGs to `Assets/Heroes/Resources/Vfx/` and let Unity import them. Use sRGB on, alpha is transparency on,
   mip maps off, clamp, no compression or high quality.
2. Add a loader beside `FxTex`: `FxArt.Get(name, cell)` returns a sprite cut from the sheet, or null when the file is
   missing, so every effect keeps its drawn shape as the fallback. Cells run left to right and have equal width.
3. Let particles use a sheet. `FxParticles.Build` has no texture sheet animation and `MatFor` caches by `FxShape` only,
   so `FxBurst` needs an optional art name, the cache key must include it, and the sheet module needs 4 x 1 tiles with a
   random start frame and no playback.
4. Draw `white` textures with a white image colour and change only the alpha. Tinting an orange flame blue turns it
   almost black. Start additive pieces at intensity 1 to 1.5; the current 2.5 to 4 is meant for thin white shapes and
   would burn the painting out to white.

Where the drawn sprite has layers (shade, outline, rim, shine), the painted one replaces all of them. Hide the extra
layers, or they darken the painting. Keep the current motion and timing.

### The five plainest abilities

| Ability | Current shape | Swap in | Notes |
|---|---|---|---|
| Kindle (`BurnSig`) | `Flame()` on the boss | `ember-tongue`, a different cell per flame | 1 to 2 like the drawn 96 x 192. It was alpha blended, the new one is additive. Pivot at the bottom centre |
| | Hit and flying dots | `ember-burst` behind the hit, `ember-coal` for embers, `fx-smoke` tinted dark | |
| Rally (`RallySig`) | `Can`, `CanShade`, `CanOutline`, `CanTrim`, `CanShine` | `prop-can` alone | Same 256 x 192 size, but the spout end is at about x 232, y 35 from the top left, so set the rose offset again or the water starts in the wrong place |
| | `Drop`, `Stem`, `Leaf`, splash dots | `tide-drop`, `grove-leaf`, `grove-bloom` steps 1 to 4 where a bar fills | The leaf base is on the left, as in `Leaf` |
| Siphon (`SiphonSig`) | `Reed` | `prop-reed` | Mouthpiece at the top, as now; proportions are nearly the same |
| | `Foam`, `Drop`, hit | `tide-foam` at the jet head, `tide-drop` along it, `tide-splash` cell 4 on the boss and cell 1 on the cards | Keep the strip mesh for the jet |
| Glare (`StunSig`) | `mirrorSp` | `prop-mirror` | Keep the turn and flash |
| | `burstSp`, `sunSp`, sparkles | `sun-flare` at the eyes, `sun-disc` for the circling suns, `sun-glint` for sparkles | Keep the strip beam. `sun-ray` has a bright ball at its source end; put that end under the mirror if you use it |
| Rekindle (`ReviveSig`) | `Glass` and `Frame` | `prop-lantern` alone | The flame inside is painted, so drop the wick flame; keep the soft glow behind |
| | `Flame`, ember dots | `ember-tongue`, `ember-coal` | Keep the column and the edge glow |

### The four bosses

| Boss | Attack | Current shape | Swap in |
|---|---|---|---|
| Hollow Colossus | Strike, Hollow Crush | `fistSp` box fist, segmented arm (`Seg`) | `colossus-fist` (wrist at the top centre), `colossus-arm` between shoulder and wrist. The arm joins end to end, so repeat it rather than stretching it. Drop `fistGlowSp`, whose outline will not match |
| | Landing, Sweep | Rings and chips | `fx-ring` squashed to 0.35 high, `fx-dust` tinted brown, `colossus-debris`, `grove-leaf`, a short `fx-crack` |
| Rime Warden | Strike, Whiteout | `lanceSp` | `rime-lance`, tip down, then `rime-shard` and `rime-bloom` where it lands |
| | Frost (`FrostFront`) | Flat white rectangle with a hard line | `rime-front`, ice edge leading downward; `rime-bloom` on each frozen cell |
| | Sweep (`sleetWall`) | Straight streaks and a square patch | `rime-sleet`, travelling right (mirror it for left), with `rime-shard` particles |
| Veil Tyrant | Silence | `lockBodySp` and `lockShackleSp` | `veil-lock` as one piece; the shackle can no longer snap shut, so give it a small scale punch instead |
| | Telegraph, Void Verdict | Pink round eye glows | `veil-glare` across both eyes; `sun-ray` under the verdict beam |
| | Drain | Straight thin lines | `veil-ribbon`, top at the Tyrant, fading along its length. Try it on one card first |
| Cinder Swarm | Strike, Sweep, Wildfire dives | `mothSp`, yellow blocks | `cinder-moth`, stepping cells 1, 2, 3, 2 for a flap, head along the flight. It is dark: keep a small orange glow behind it, and do not draw `mothLit` over it |
| | Trail and impact | Dots and glows | `cinder-trail`, head at the moth, and `ember-burst` on the hit |
| | Wildfire (`Wall`) | Painted plate and streaks | `ember-wall`, two copies overlapped by a third at different heights, `ember-tongue` in front |

### Weaker pieces

The four listed here were redone on 15 Dec (see "Added 15 Dec" below) and the weak list in `FxArt` is empty. The old notes
are kept for the record.

- `fx-crack`: thin and dark, hard to see on the board. Put a tinted `fx-glow` under it or skip it.
- `fx-spark`: good, but barely different from `FxShape.Spark` at game size. Swap it last.
- `veil-ribbon`: muted plum that can get lost on the Tyrant's red background.
- `rime-sleet`: shaped like a comet, not an even band. It reads for a fast pass, not for a standing wall.

### New abilities

`dusk-shard` is for Eclipse shattered, `tide-wave` for Undertow washed, `prop-hammer` with `sun-flare` for Sunforge
struck, and `grove-vine` with `grove-bloom` for Overgrowth fed. The painted green cannot be tinted to another ally's
colour, so the fed vine needs its drawn version for non-Grove allies.

## Added 15 Dec: requests 1 and 2

Cut from `heroes-art-raw/requests-1/` and `requests-2/` (briefs: `docs/art-requests-1.md`, end of `docs/vfx-ideas-1.md`).
Effects are in `Assets/Heroes/Resources/VFX/`, icons and interface pieces in `Assets/Heroes/Resources/UI/`. Nothing but
the four redone pieces above is asked for by code yet. Sheets are one row of equal cells, each drawing centred, nothing cut.
`FxArt` knows the sheets, additive and grey lists. Pieces marked "tiles" have equal left and right edges (blended over the
middle 24 percent) and need wrap mode Repeat on the importer to scroll; that is a meta setting, so it is not set here.

| Name | Size px | Blend | Tint | Frames | Brief |
|---|---|---|---|---|---|
| `fx-gemshard` | 1024 x 188 | add | element | 4 of 256 x 188 | Broken gemstone bursts, neutral white and grey |
| `fx-contact-hook` | 512 x 252 | add | element | 1 | Hooked slash mark, splintered tip at the right |
| `fx-contact-wedge` | 512 x 352 | add | element | 1 | Blunt wedge pushed in from the left, chunks thrown right |
| `fx-contact-arc` | 328 x 512 | add | element | 1 | Broken shield arc, bulging right, cracked in three places |
| `cinder-moth-glow` | 512 x 368 | add | white | 1 | Moth-shaped halo, empty body, sparks below |
| `rime-burst` | 512 x 512 | add | white | 1 | Frost ring with long ice spikes, empty centre |
| `colossus-sweep-trail` | 1024 x 476 | add | white | 1 | Moss green limb smear, bright at the right (lime turned toward moss) |
| `ember-arc` | 1024 x 684 | add | white | 1 | Flame crescent with hooked tip (from the chat's `chat-ember-arc`, put on black) |
| `veil-beam` | 1024 x 192 | add | white | 1 | Gold and rose judging beam, tiles |
| `dusk-thread` | 1024 x 80 | add | white | 1 | Straight twisted gold strand, tiles |
| `dusk-snap` | 512 x 188 | add | white | 1 | Gold thread snapping, star between the ends |
| `sun-dome` | 1024 x 316 | add | white | 1 | Low arc of gold rays, base on the bottom edge |
| `tide-bubble` | 1024 x 260 | add | white | 4 of 256 x 260 | Water bubbles, thin rim and highlight |
| `dusk-moon` | 512 x 512 | alpha | white | 1 | Eclipsed moon disc, violet rim |
| `tide-wash` | 1024 x 172 | alpha | white | 1 | Low band of surf with foam top, flat base, tiles |
| `tide-crescent` | 768 x 540 | alpha | white | 1 | Water blade, foam on the outer curve, opens left |
| `tide-stream` | 768 x 260 | alpha | white | 1 | Water jet left to right, foaming head at the right |
| `rime-spike` | 768 x 460 | alpha | white | 4 of 192 x 460 | Ice spikes, tip up |
| `grove-ward-ground` | 1024 x 436 | alpha | white | 1 | Flat oval of roots and moss, empty centre |
| `grove-ward-chip` | 1024 x 364 | alpha | white | 4 of 256 x 364 | Curved bark chips |
| `grove-bark-ridge` | 512 x 240 | alpha | white | 1 | Moss and bark ridge with gold trim (from `chat-bark-ridge`) |
| `ember-coal-heavy` | 1024 x 300 | alpha | white | 4 of 256 x 300 | Lumps of burning coal |
| `veil-seal` | 512 x 512 | alpha | white | 1 | Gold chain ring with a padlock (version b, no roses) |
| `sun-ribbon-tip` | 768 x 312 | alpha | white | 1 | Silk ribbon end with gold bell, tails trailing left |
| `dusk-knot-small` | 256 x 100 | alpha | white | 1 | Simple tight gold knot, readable tiny |
| `dusk-knot-large` | 768 x 420 | alpha | white | 1 | Braided gold knot with a loose end; the cut left end fades out (from `chat-dusk-knot`) |

Interface pieces (`Resources/UI/`, loaded through `UiArt.Get`; icons are white with alpha, tint them in code):

| Name | Size px | Notes |
|---|---|---|
| `piece-icons-1` | 640 x 128 | 5 of 128: anvil, water spring, bark shield, winged boot, needle and thread |
| `piece-icons-2` | 640 x 128 | 5 of 128: flame, pool ripple, watering can, glint star, moon and shadow |
| `piece-frame` | 256 x 256 | Silver-grey medallion ring, open centre |
| `piece-link` | 256 x 96 | Gold clasp with a red gem |
| `piece-aura` | 256 x 256 | White square glow, white with alpha |
| `ui-finger` | 256 x 256 | Gloved pointing hand with a soft light rim so it shows on a dark board |
| `ui-name-brush` | 512 x 128 | Plum brush stroke with thin gold lower edge |
| `ui-chain-burst` | 512 x 184 | White rays round a dim centre, white with alpha |
| `ui-record-laurel` | 256 x 188 | Gold laurel branches with a rose gem |
| `icon-ban-dusk` | 128 x 128 | Hexagon gem with thread spindle |
| `icon-dazed` | 128 x 128 | Cracked eye with spiral |
| `icon-mega-broken` | 128 x 128 | Fist split by a crack |
| `icon-boss-down` | 128 x 128 | Toppled crown |

Left out on purpose: the two hero poses (`chat-wren-thread`, `chat-vessa-tongs`) and the first versions that were redone.
