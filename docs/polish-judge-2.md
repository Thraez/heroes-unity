# Polish judge 2: boss attacks, showcase abilities and feel (15 Dec, commit d999361)

Shots: `_run/final-shots/` from the last full Unity run. Viewed in order, cropped to the fight area: every Colossus
attack (`colossus3_*`, `scrb_09_strike_0..7`, `scrb_09_sweep_*` sampled), every Rime, Veil and Cinder attack
(`p9_b2_*`, `p9_b3_*`, `p9_b4_*`, `part7_*`, `paintedrime_*`, `rares_hit_*`), the five showcase abilities (`p9_h1..h5_*`,
`rares_cast_*`, `full-nuke-*`, `full-ban-*`), the five new abilities (`a2_*`), and ordinary play (`p9_j1_*`, `p9_j2_*`,
`scrb_boss_*`, `t5_*`, `pm_teamup`). Frames named `_code`, `_noplate` and `_noart` were not judged as the real look.

How to read the numbers:

- **Canvas y** runs up from the bottom of the 1080 x 2400 screen, as every tuning field does. **Screen y** in a shot
  runs down from the top. Screen y = 2400 minus canvas y.
- Layout now: board canvas 222 to 1222; strips (name, hp, charge segments, ability name) canvas about 1240 to 1400, the
  segment row near canvas 1288; ledge top 1402; hero figures stand in a body rect of about column x plus or minus 100,
  canvas 1390 to 1734, head line 1744 (`HeroStageTuning.headLine`); `FightLayout.Body` (chest) is canvas 1562 and
  `BodyTop` 1734. Column x = 140 + 200 x slot. Boss home (540, 1935); trait and intent boxes canvas about 2000 to 2160,
  at x 40 to 375 and 705 to 1040.
- The game reads the saved assets in `Assets/Heroes/Resources/Tuning/`, not the `.cs` defaults. Every "from" value below
  was read in the asset. `Heroes > Data > Create tuning assets` and `BuildAll` only make missing assets; they never
  update an existing one. `Reset to code defaults` resets every field of a class, which would also wipe values tuned by
  hand. So a builder changes the default in the `.cs` and sets the same value in the asset through Unity (the Inspector,
  or a short editor method with `SerializedObject`, then `AssetDatabase.SaveAssets`). AGENTS.md forbids writing the
  asset YAML by hand.

## Verdict

Much of the last judgement landed: painted fist, vine arm, lance, moths, padlock, wave, lantern, reed, can and mirror
are in; the Rush rim sits on the board; the chain counter is on the board corner; the boss lock now puts a red pulsing
rim on the target figure with a "Strike next move" bubble and a dashed aim line, which reads well one move ahead.

What now hurts most, in order:

1. **Every boss hit turns the struck heroes into solid white cut-outs.** The figure flash is on or off at 0.85 alpha
   (`HeroesFx.CardFlash`), with no fade, and a sweep or Wildfire blanks four heroes at once (`colossus3_sweep_t600`,
   `p9_b2_sweep_wall`, `p9_b4_sweep_band`, `p9_b4_wild_wall`, `rares_hit_*_f24`). The hit reads as the art breaking, not
   as weight.
2. **The impact frame hides the hero who is hit.** Boss hits call `Fx.ImpactFrame` with no targets, so the frame is a
   flat dark screen and a white code star (`colossus3_strike_t340`, `colossus3_mega_t500`, `p9_b2_slash_streak`,
   `t5_down_impactframe`). The one frame that should show who got hit shows nobody.
3. **Old card-band leftovers draw on the figures:** Colossus ground cracks and the heavy-hit zigzag cracks lie over chests
   and faces (`colossus3_mega_t700`, `p9_b3_mega_plate`, `p9_b4_wild_wall`), the mega banner text runs across the faces
   (`colossus3_mega_half`, `paintedrime_mega_cutin`, `part7_veil_mega_cutin`), the Veil drain flashes pale bars on the
   chests (`p9_b3_drain_siphon`), the charge loss "-0.2" sits tiny at the waist, and a 4-match draws a green card
   rectangle round the hero (`p9_j2_orbs_f23`).
4. **A sweep has no per-hero warning.** Only the intent text and a thin line under the row say it is coming
   (`colossus3_sweep_tele`).

## Boss attacks

| Boss, attack | Verdict | Shots | What is wrong |
|---|---|---|---|
| Colossus strike | good | `scrb_09_strike_0..7`, `colossus3_strike_tele`, `_t250`, `_t340`, `_t500` | Telegraph is right: red rim, bubble, aim line, intent "Strike on Vessa after this move". Painted fist lands on the right hero. At the hit the figure is a white cut-out (fix 1), the red "-28" sits on the dark fist and is hard to read, "-0.2" is 28 px at the waist (fix 10), the impact frame is dark green with a code star and no hero (fix 2), two big flat ellipses (crater ring and impact ring) spread past both neighbours. |
| Colossus sweep | fair | `colossus3_sweep_tele`, `_t200`, `_t600` | Warning is text only plus a thin line under the row (fix 3). The painted vine arm swing is good. On the hit Thorne, Sola and Wren are solid white blobs (fix 1), with grey crack sticks and dark smudges on every chest (fix 4). |
| Colossus Hollow Crush | fair | `colossus3_mega_half`, `_full`, `_cutin_f10`, `_t350`, `_t500`, `_t700`, `colossus3_megabreak_*` | Charge ring, cracks and "Mega in 3" bubble build well; the painted cut-in is strong. But the ring crosses both trait boxes, the faded italic "Hollow Crush in 3 BREAK 25%" lies across Mirel, Thorne and Sola's faces (fix 5), and the intent line "83 on Thorne, 428 damage breaks it" spills out of its box. Hit frame: purple code crack star on Mirel's chest (fix 4), flat green triangle leaves, shake shows a 35 px black strip at the right edge (fix 15). Break: "BROKEN" over the boss with flat white triangles, no number. In this run the lock marked Thorne while the hit landed on Mirel; the shots come from two test setups, so this may be the harness, but check it. |
| Rime strike | good | `p9_b2_strike_lock`, `_travel`, `rares_hit_*` | Lock and aim line fine, painted lance. White cut-out on the hit (fix 1). |
| Rime sweep | fair | `p9_b2_sweep_wall` | No per-hero warning (fix 3). Vessa and Mirel white cut-outs with holes (fix 1); sleet streaks fine. |
| Rime frost | poor | `p9_b2_frost_lock`, `_front`, `p9_b2_ice_grow` | The lock frame does not show which cells will freeze. The front is still a flat pale rectangle with code stars and a hard white line stopping at the heads; `rime-front` is unused (fix 7). Iced cells read (pale cell, "3"). Wren goes white (fix 1). Line "Frost! 4 gems iced for 3 moves" is good. |
| Rime slash | fair | `p9_b2_slash_streak`, `_cut` | Lance into the frozen cell reads; impact frame shows nobody (fix 2); Sola white cut-out (fix 1). |
| Rime Whiteout | good | `paintedrime_mega_cutin`, `p9_b2_whiteout_windup`, `_hit` | Wind-up builds (fog, giant lance). "-81" is big. Banner text across Thorne's face (fix 5); a code ring and star sit over Sola at the hit. |
| Veil strike | fair | `part7_veil_telegraph`, `p9_b3_strike_travel`, `_bite` | Telegraph good. The hook is a flat yellow code U. Mirel goes fully white at the bite (fix 1); "-1.8" small (fix 10). |
| Veil silence | fair | `p9_b3_silence_seal` | Painted padlock is in and reads. "SILENCED" overlaps the "-15" number. |
| Veil drain | fair | `p9_b3_drain_siphon` | Coloured threads and gems read well. The bar flash is drawn at the chests, as pale bars behind each "-30%" (fix 9); the real charge row is untouched. |
| Veil Void Verdict | fair | `part7_veil_mega_cutin`, `p9_b3_mega_plate`, `_code` | Painted plate is the strongest frame of the set. Banner across faces (fix 5); Thorne is a white blob with dark crack lines over it (fixes 1 and 4). |
| Cinder strike | fair | `p9_b4_strike_windup`, `_travel`, `_impact` | The wind-up knot over Thorne and Sola is a cloud of lemon-yellow code blocks (fix 11). Painted moths in travel are good. Sola white cut-out (fix 1). |
| Cinder sweep | fair | `p9_b4_sweep_band` | Painted moths stream across; three heroes are white blobs (fix 1); no per-hero warning (fix 3). |
| Cinder Wildfire | poor | `part7_cinder_windup`, `part7_cinder_mega_cutin`, `p9_b4_wild_vortex`, `_wall` | Ring and cracks telegraph well, but the knot at its centre is the code block moths (fix 11). The vortex painting ends in a hard horizontal cut across the heads, and the wall plate ends in a hard straight edge across the top gem row (fix 8). Four white cut-outs with crack sticks (fixes 1 and 4) and a white rectangle beside Sola's "-26" (source not found). |

## Showcase abilities

| Hero, ability | Verdict | Shots | What is wrong |
|---|---|---|---|
| Vessa, Kiln Burst | good | `p9_h1_lit`, `_bolt`, `_slam`, `_burst`, `_shards`, `_cool`, `full-nuke-t2000` | Launch ring on her chest, ember bolt to the boss, huge "896" and a white-hot boss silhouette: clear cause and payoff. The burst's flat orange code spikes look cheap next to the painted fire, and the "KILN BURST" caption is buried under the burst. |
| Mirel, Undertow | good | `p9_h2_lift`, `_stream`, `_wave`, `_fill` | Painted wave, "336", heal numbers +46 to +74 per hero. The stream frame uses flat blue code wedges and teardrop blobs; the fill tints the strips as well as the figures. |
| Thorne, Bark Ward | poor | `p9_h3_slab`, `_release`, `_hit`, `_locked` | The painted bark slab is good, but the roots make dark brown arches between and over every figure, a cage (fix 12), and the "+65" shield numbers sit on the hp numbers ("135+65"). |
| Sola, Quickstep | good | `p9_h4_rays`, `_hit`, `_rim`, `_rim_late`, `_end` | The Rush rim wraps the board and turns orange as time runs out, "Rush over" closes it, the Rush box shows the clock and "Then: Strike". The release rays are 14 flat gold code wedges across Thorne (fix 13). |
| Wren, Eclipse | fair | `p9_h5_mark`, `_moths`, `_eclipse`, `_cut`, `_veil`, `_tag`, `full-ban-t2000` | Eclipse disc, moths and banned purple cells read. The ban line "No Grove gems: 8 swaps" is small at the board bottom and faint green at the boss top. A green octagon with a slash sits on the strip near "Undertow" (source not found; `BanTuning.tag` is already (540, 237)). |

## New abilities (a2)

| Ability | Verdict | Shot | What is wrong |
|---|---|---|---|
| Overgrowth (feed) | fair | `a2_feed_1..3` | Vine from boss to board and blooms on converted cells read; "Dusk turns Ember" line good. Flat code arrows (green head, brown shaft) on the board and the boss; white square outlines round the cleared cells. |
| Rekindle | fair | `a2_rekindle_1..3` | Painted lantern, fallen Lio silhouette, gold tint on all figures read. Heal numbers "+48" faint green on gold; no line visible in the shot (`AbilityNotes` has "Team rekindled"; the test may run as a preview). |
| Eclipse shatter | fair | `a2_shatter_1..3` | Cracked dark gems, burst, "Dusk shattered", "168". The burst leaves flat pastel octagons on the cells. |
| Temper | fair | `a2_temper_1..3` | Painted dome rays and forged blast gems read. The hammer is a flat code sun disc with spikes (fix 14); no "3 blasts forged" line in the shot. |
| Wash | good | `a2_wash_1..3` | Flat blue box over the bottom rows as the warning is plain but clear; painted wave; "Bottom 2 rows washed away". Cleared cells turn into the same flat pastel octagons. |

## Feel in ordinary play

Matches pop with rings, streaks and "Blast!"; "CHAIN x6" sits on the board corner; boss damage numbers stack in a
column right of the boss; dazed shows stars and a DAZED box; "DOWN" and blocked hexagons read. Problems: a 4-match
draws a green card rectangle round the hero (`p9_j2_orbs_f23`, `_f30`, fix 6); every bolt landing on the boss draws a
flat thin cyan ring (fix 14 shares the swap); strong shakes show the black screen edge (fix 15). Hit-stop is in on
strikes, megas and big matches (`S.HitStop` in `BossView.Land`, `BoardFx`), so the freeze side is fine.

## The 15 fixes, ranked

Owner side in brackets: [effects] or [game flow] per AGENTS.md. None touches `Logic/`.

1. **Hit flash: fade it and make it lighter.** [game flow `HeroStage.cs`, effects `HeroesFx.cs`] `HeroesFx.CardFlash`
   (HeroesFx.cs:103) sets `w = 1` while `heroFlashT > 0`, so the figure is solid white for `hitMarkLife` and then gone.
   Change it to `w = Mathf.Max(w, Mathf.Clamp01(c.heroFlashT / Mathf.Max(0.01f, tk.hitMarkLife)))`, a linear fade.
   `HeroStageTuning.flashAlpha` 0.85 to 0.55. `HeroesFxTuning.hitMarkLife` 0.15 to 0.12. The red silhouette tint
   (`hitTintColour`, alpha 0.5) then carries the hurt.
2. **Impact frame shows the struck hero.** [effects] `BossView.StrikeFrame` (BossView.cs:330), `RimeWarden.cs:1091` and
   `:1258`, `VeilTyrant.cs:1279`, `Colossus.cs:818`, `CinderSwarm.cs:1197` call `Fx.ImpactFrame(..., null, ...)`. Pass the
   hit hero's figure: `var f = fx.HeroFigure(slot); var tg = f != null ? new[] { f.rectTransform } : null;` and give `tg`
   as targets, so `FxGfx.ImpactFrame` draws that hero as the white silhouette on the dark fill. For these boss-on-hero
   frames pass `fillAlpha` 0.75 instead of the default 0.95.
3. **Sweep lock warns every hero.** [effects `Boss/BossStage.cs`] `UpdateMarker` (BossStage.cs:548) calls `LockRim` only
   when `!row`. Give `LockRim` a row mode: when the locked plan is a sweep (or a row mega), start the same red
   `FigureGlow` rim and strip glow on all five live slots, with `lockRimAlpha` scaled by 0.7 so five rims do not shout.
   Keep the single-target path as it is.
4. **No cracks on the figures.** [effects] `ColossusTuning.crackArtY` (1420, 1700) to (1395, 1445), so `CrackStar` cracks
   run along the ledge at the heroes' feet instead of over their chests (it was the old card-art band). In
   `HeroesFx.CardHitBlocked` (HeroesFx.cs:145) skip `Crack(s)` when `!tk.hitMarkBox`: the zigzag cracks were made for the
   card and now cross the figure.
5. **Mega banner off the faces, ring between the boxes.** [effects `Boss/BossStage.cs`] `BuildMega` (BossStage.cs:902):
   `megaName` anchoredPosition (0, -300) to (0, 250) (canvas 2185, between the boss bar and the box row), sizeDelta
   (800, 70) to (330, 50), fontSize 46 to 32. Ring constants `RingRx` 305 to 190 and `RingRy` 215 to 200 (line 880), so
   at the box row (canvas 2000) the ring spans about x 350 to 730 and stays clear of both boxes.
6. **4-match pulse: a figure rim, not a card rectangle.** [effects] `HeroesFx.CardPulse` (HeroesFx.cs:396 to 417) builds
   four bars round `CardHalf`. Replace them with
   `FigureGlow(s, col, tk.pulseRingLife, p => 1 - Ease.InQuad(p), 1.06f, true, true, 1.2f)` and grow its scale from 1.06
   to 1.14 over the life (set `localScale` in a tick, as `LockRim` does). `pulseRingGrow` 46 and `pulseRingWidth` 10 go
   unused.
7. **Frost front: the painted front onto the board.** [effects `Boss/RimeWarden.cs`] `FrostFront` (RimeWarden.cs:962)
   draws the band with a null sprite. Use `FxArt.Get("rime-front")` (white texture: image colour white, alpha only),
   ice edge leading down, and skip the bright edge quad when the art loads (`frostEdge` 12 to 0). In `FrostCast`
   (line 929) end the fall at `FightLayout.BoardTop` (1222) instead of `HeroesFx.CardTop(0).y`, and set
   `frostFrontAlpha` 0.65 to 0.5 so the figures show through as it passes. Line 935: the pale landing band sits at
   (540, 520), inside the board; move it to (540, 1562), the hero chests.
8. **Wildfire: no hard edges.** [effects `Boss/CinderSwarm.cs`] `Vortex` (CinderSwarm.cs:1075) clips with an
   `Image` plus `Mask`, which cuts straight across the heads. Use a `RectMask2D` on the clip object with
   `softness = new Vector2Int(0, 180)` instead. `PlateWall`: `CinderSwarmTuning.wallY` 1450 to 1560 (its tooltip still
   assumes the old layout, where the bottom fell off screen) and add a `Feather` component to the wall body with edge
   (120, 0) on the painting's x axis, which the -90 degree turn makes the screen's vertical, as `FrostFront` does at
   line 967.
9. **Veil drain hits the charge row.** [effects] `VeilTyrantTuning.barOffset` (0, 65) to (0, -274), so `bar` =
   `Card(slot)` + offset is canvas 1288, the segment row (it was 1627, the chests). `barFlashSize` (168, 30) to (180, 18)
   to match the row. `drainLabelUp` -5 to 130, so "-30%" rises from just above the ledge, not over the hp numbers.
10. **Charge loss on the charge row, bigger.** [effects `DamageNumbers.cs` tuning] `DamageNumbersTuning.barLost.offset`
    (0, -60) to (0, -274) (canvas 1288, the segment row it describes) and `barLost.size` 28 to 36. Today "-0.2" sits at
    the waist in 28 px and no one reads it.
11. **Cinder knot moths: the painted moth.** [effects `Boss/CinderSwarm.cs`] The idle swarm moths (`mothSp`, a code
    sprite built at line 209, used for `moth[i]` and `mothLit[i]` at lines 123 and 124) show as lemon blocks whenever
    they gather (strike knot, Wildfire core). In the swarm update (around line 302), when `MothArt` is true set
    `m.sprite = mothLit[i].sprite = MothFrame(t, phase[i])` and drop the `flap` x scale, since the cells already flap.
    `CinderSwarmTuning.knotMothLight` 0.55 to 0.2, so the lit layer stops washing them yellow.
12. **Bark Ward: drop the cage.** [effects `Abilities/Shield.cs`] The dark arches are the roots: `Tick` calls
    `BuildRoots` for every warded hero (Shield.cs:83), four per hero at `rootSide` 112 px out, curling over the head
    line. `ShieldTuning.rootsPerCard` 4 to 0. The bark frame is already off (`barkFrame` false) and `LockBurst`
    (Shield.cs:226) already lays the sap rim on each figure through `KindsBKit.CardFrame`, a silhouette glow; lengthen
    it there from 0.35 s to 0.6 s so the shield reads after the roots are gone. The painted slab and ward plate stay.
13. **Quickstep rays: painted rays.** [effects `Abilities/FrenzySig.cs`] `SunBurst` (FrenzySig.cs:43) builds each ray from
    `FxShape.Wedge`. Use `FxArt.Get("sun-ray")` when present, additive (`FxMat.Add(1.2f)`), white image colour times
    the fade; `FrenzyTuning.sunRayWidth` 66 to 96, `sunRays` 14 to 10. Keep the wedge as the fallback.
14. **Painted ring and hammer where flat code shapes remain.** [effects] `HeroesFx.BossHit` (HeroesFx.cs:897) draws the
    bolt landing as `LineRing`, a flat thin line in the element colour. When `FxArt.Get("fx-ring")` loads, draw it as one
    additive sprite instead, tinted `core`, size 2 x `boltRingFrom` to 2 x `boltRingTo` (120 to 440), alpha
    1 - InQuad(p), life `boltRingLife` 0.25. In `Forge.Begin` (Forge.cs:50 to 61) hide `rays`, `disc`, `haft` and `cap`
    when `FxArt.Get("prop-hammer")` loads and draw that one sprite (about 220 px tall, pivot at the head) in their place;
    Sunforge and Temper share this hammer.
15. **Shake never shows the screen edge.** [effects `VFX/FxStage.cs`] Tier 5 shakes 46 px and tier 6 52 px
    (`FxFeel.shake`), which shows a black strip (`colossus3_mega_t700`). In `UpdateCamera` set
    `Zoom = 1 + punch + hz + (rm ? 0 : shakeAmp * 2f / size.x)`, so the view scales in by just enough to cover the
    offset while it shakes.

## Not fixed here

- The intent box overflows on a mega ("Mega in 3 moves: 83 on Thorne, 428 damage breaks it" runs to a third line cut by
  the box). The text is built in `HeroesGame.Hud.cs:532`, game-flow side. A shorter form: "Mega in 3: 83 on Thorne.
  Break: 428".
- Frost does not show which cells it will take before it fires. That needs the planned cells from the rules, a design
  question, so it is not in the list.
- Sources not found: the green octagon with a slash on the strip in `p9_h5_veil`, `p9_h5_tag` and `full-ban-t2000`; the
  white rectangle beside Sola's "-26" in `p9_b4_wild_wall`; the flat pastel octagons on cells cleared by Wash and
  Shatter. Each needs a grep through the HUD and the board pop code before anyone moves it.
- Smaller cheap shapes left: the Veil hook (flat yellow U), the Overgrowth arrows (`Feed.cs`), the Kiln Burst orange code
  spikes and its buried caption, the Undertow stream wedges and blobs.
