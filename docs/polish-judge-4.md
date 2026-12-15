# Polish judge 4: round 5 check (15 Dec, after commit 40521cb)

Shots: `_run/p5/shots/`, viewed as contact sheets in `_run/p5/` (`j4_b1`, `j4_b2a` to `j4_b2c`, `j4_b3`, `j4_b4`,
`j4_s1`, `j4_s2`, `j4_feel1`, `j4_feel2`, `j4_h1` to `j4_h5`) and two hero-row crops (`j4_zoom1`, `j4_zoom2`). Frames named
`_code`, `_noplate` and `_noart` were not judged as the real look. Canvas y runs up from the bottom of the 1080 x 2400
screen. Values quoted as "from" were read in `Assets/Heroes/Resources/Tuning/*.asset`; a builder changes the asset
through Unity, never by hand.

Routine calls made (nobody to ask):

- A hero counts as a cut-out when the face is lost under a flat white, salmon, peach, pink or gold wash. A warm rim
  behind the figure, or fire drawn in front of it, is judged separately and named.
- `p9_b2_frost_lock` is staged by the test, which sets the boss kind to frost by hand and never fills `b.Frost`, so it
  cannot show the lock-time outlines even though the game now plans them (`Rules.cs:91`, `RimeWarden.WatchFrostPlan`).
  I judged the warning on `p9_b2_frost_front` and listed the harness gap as a fix.
- The five showcase abilities are the `p9_h1` to `p9_h5` casts: Kiln Burst, Undertow, Bark Ward, Quickstep, Eclipse.

## The six checks

1. **No struck hero as a cut-out: mostly holds.** The figure cover is gone. Strikes keep faces readable through the hit
   (`scrb_09_strike_1` to `_6`, `p9_b1_strike_after`, `p9_b2_slash_streak`, `p9_b2_ice_grow`, `p9_b3_strike_bite`,
   `p9_b4_strike_impact`), and charge-full tints Mirel blue with her face clear (`feel_charge_1` to `_3`). Still failing,
   all from boss attack effects laid over the row, not the hit tint: the Cinder sweep band blows Thorne to a flat gold
   shape and Mirel to a pale ghost (`p9_b4_sweep_band`); the Wildfire wall leaves Mirel, Thorne and Sola as pale shapes
   in the fire with Sola white (`p9_b4_wild_wall`); the Colossus sweep lays a flat green bar across Vessa and Mirel with
   Mirel washed pale (`scrb_09_sweep_3`, `p9_b1_sweep_travel`). Smaller: a salmon rim haloes Sola and Mirel in
   `scrb_09_sweep_4` (faces still readable), and in `p9_b3_mega_plate` Thorne's face sits under the padlock and "-74" while
   Sola goes pink.
2. **Rime frost shows its cells before the hit: holds in play, not shown at lock.** `p9_b2_frost_front` outlines the four
   cells in pale ice before any ice grows, and `p9_b2_ice_grow` then grows ice on those cells. `p9_b2_frost_lock` shows no
   outlines, but that is the test set-up (see above), not the game.
3. **SILENCED off the face, no "X in N" bubble during a hit: holds.** "SILENCED" is now a small tag on the name strip
   (`p9_b3_silence_seal`, `p9_b3_mega_plate`, `p9_b3_mega_code`). No plan bubble shows in `scrb_09_strike_1` to `_6`,
   `p9_b4_wild_sun`, `_vortex`, `_wall`, or `p9_b3_strike_travel`; "Slash in 3" comes back only after the beat
   (`scrb_09_strike_7`). One leftover: the "Silenced, 1 move" bubbles still stack over heads during Void Verdict
   (`p9_b3_mega_plate`).
4. **Hit numbers readable in the Cinder fire, WEAK inside the screen: holds.** The "-26" row in `p9_b4_wild_wall` and
   "-9" in `p9_b4_sweep_band` are red with a dark edge and read on the flames. "WEAK" now sits left of "54", well inside
   the screen (`feel_weak_1` to `_3`).
5. **No flat code shapes, nothing over strip labels: partly.** Bark Ward holds: the shield is a separate "+65" on the name
   row and the labels stay clear (`p9_h3_hit`, `p9_h3_after`); a thin white ellipse at Sola's feet remains in `p9_h3_slab`
   and `_release`. Kiln Burst lost its flat tongues and the fire is painted (`p9_h1_burst`, `p9_h1_slam`), but a thin flat
   ellipse rings the "KILN BURST" caption (`p9_h1_burst`). Eclipse lost the code octagon (banned gems are painted moon
   tokens, `p9_h5_tag`, `p9_h5_full_veil`), but the moon is still a black disc in a hard thin white ring (`p9_h5_eclipse`,
   `p9_h5_mark`, `p9_h5_cut`), and "No Grove gems: 8 swaps" sits in a thin violet ellipse. Undertow fails: the painted wave
   runs over the strip row and hides the Vessa, Mirel and Thorne names and labels (`p9_h2_wave`), water covers the
   Thorne, Sola and Wren strips in `p9_h2_fill`, and a thin cyan code ring circles "336".
6. **5 match and sparks: holds.** No white box; the row lights green, the rings stay inside the board and the green spark
   triangles are big enough to see (`feel_five_2` to `_4`). The 3 match pops fire with clear streaks (`feel_three_1` to
   `_3`). Minor: Thorne flashes mint-white for a frame as his charge lands (`feel_five_4`).

## Ratings

- **Hollow Colossus: good.** Lock rim, bubble, painted fist and readable struck heroes; only the sweep's flat green trail bar is left.
- **Rime Warden: good.** Frost marks its cells, ice spikes are off the faces, and sweep and slash read; the Whiteout ice star still lands on Sola's face.
- **Veil Tyrant: fair.** Silence now reads cleanly, but Void Verdict buries Thorne under padlock, number and two bubbles.
- **Cinder Swarm: fair.** Best strike warning in the game, but the sweep band and Wildfire wall still wash three heroes out.
- **Kiln Burst (Vessa): good.** Painted fire and a big "896"; one flat ellipse round the caption.
- **Undertow (Mirel): fair.** The painted wave is lovely but covers the strip row, and a thin code ring circles the number.
- **Bark Ward (Thorne): good.** Shield number and labels read; one thin white ellipse at the slab.
- **Quickstep (Sola): good.** Rush rim, clock and "Rush over" read; the ray star is still hard but acceptable.
- **Eclipse (Wren): fair.** Painted banned gems now, but the moon is still a black disc in a hard white code ring.

## Fixes for what still fails (10)

Owner side in brackets, per AGENTS.md. None touches `Logic/`.

1. **Cinder sweep band washes Thorne and Mirel.** [effects `Boss/CinderSwarm.cs`, `Band`] Shot: `p9_b4_sweep_band`. The
   underglow is an additive Glow at `Add(2.2f)`, 620 x 180, alpha `bandUnderglowAlpha` 0.6, laid at `bandY` 1560 right over
   the chests, and the front slash uses `Add(k.impactBright)`. Set `bandUnderglowAlpha` 0.6 to 0.25, the underglow
   material `Add(2.2f)` to `Add(1f)`, and cap the front slash at `Add(Mathf.Min(k.impactBright, 1.2f))`.
2. **Wildfire wall over the faces.** [effects `Boss/CinderSwarm.cs`, `Wall`] Shot: `p9_b4_wild_wall`. `wallY` 1560 and
   `wallHeight` 700 put the wall from canvas 1210 to 1910, over every face. Set `wallY` 1560 to 1480 and `wallHeight` 700
   to 520 (top at 1740, chest height), `wallArtBright` 1.2 to 1.0 and `wallAlpha` 0.9 to 0.75. The numbers already read.
3. **Colossus sweep leaves a flat green bar.** [effects `Boss/Colossus.cs`, `Sweep`] Shots: `scrb_09_sweep_3`,
   `p9_b1_sweep_travel`. `Sweep` (line 1180) asks `BarkArm` for fist trail copies while the club is held at a fixed 90
   degrees, so up to `trailCopies` copies at alpha 0.42 lie edge to edge and read as one rectangle. Pass `_ => false` as
   `trailOn` for sweeps; strikes keep theirs.
4. **Undertow wave over the strip row.** [effects `Abilities/HealX.cs`, `BuildWave`] Shots: `p9_h2_wave`, `p9_h2_fill`.
   `waveY` 1560 with `waveSize.y` 620 puts the wave bottom at canvas 1250, below the name strips (ledge at 1402). Set
   `waveY` 1560 to 1700 and `waveSize.y` 620 to 560, so the bottom sits at 1420 and the strips stay clear; the per-card
   heal numbers and spray already show where it lands.
5. **Undertow code ring round the number.** [effects `Abilities/HealX.cs`, `Impact`] Shots: `p9_h2_fill`,
   `p9_h2_noplate_full_wave`. Line 528 grows `Fx.Ring(..., k.sea, 40, 360, 0.35f, 2.5f)` round the boss. End radius 360
   to 200 and pass `Fx.Hdr(k.sea, 0.4f)` instead of `k.sea`, or drop it: the wave already lands the hit.
6. **Eclipse moon in a hard white ring.** [effects `Abilities/Ban.cs`, `Eclipse`] Shots: `p9_h5_eclipse`, `p9_h5_mark`,
   `p9_h5_full_eclipse`, `p9_h5_cut`. The `RingThin` at `coronaRingSize` 360 hugs the 340 px moon and draws with
   `FxMat.Add(3f)` at alpha `k`. Change it to `FxMat.Add(1.2f)` at alpha `0.35f * k * fade`, and `coronaRingSize` 360 to
   420 so it reads as a soft halo off the moon's edge. In the same file, `tagRingAlpha` 0.7 to 0.3 for the ellipse round
   "No Grove gems: 8 swaps".
7. **Kiln Burst caption ellipse.** [effects `Abilities/Nuke.cs`, impact at line 96] Shot: `p9_h1_burst`. The ground ring
   (`groundOffset` (0, -170), `groundTo` 380, `groundFlat` 0.3) is a flat 760 px ellipse round the caption. Set `groundTo`
   380 to 200 and `whiteRingTo` 280 to 200, so both stay inside the fireball.
8. **Whiteout ice star over Sola's face.** [effects `Boss/RimeWarden.cs`, Whiteout land at line 1351 to 1358] Shot:
   `p9_b2_whiteout_hit`. `IceSpikes` starts at `at + (0, -70)` (face height), fanned -20 to 200 degrees, with a 480 px white
   ring on top. Start the spikes at `HeroesFx.CardFeet(HitSlot(target)) + (0, 10)`, angles 60 to 120, `megaSpikes` halved,
   and the first ring end radius 480 to 260, as round 4 did for the frost and sleet spikes.
9. **Silenced bubbles stack during Void Verdict.** [game flow `HeroStage.cs`, line 716] Shot: `p9_b3_mega_plate`. The
   hush bubble ignores `canAim`. Show it only when `hush && BossStage.InFlightKind == null && !Director.HitShowing`; the
   SILENCED tag on the strip says it during the hit.
10. **Frost lock shot cannot show the plan.** [tests `Tests/PlayMode/Part9B2.cs`, `Attack`] Shot: `p9_b2_frost_lock`.
    `Attack` sets `b.Kind = "frost"` but leaves `b.Frost` null, so `WatchFrostPlan` has no cells to outline. When `kind ==
    "frost"`, set `b.Frost` to four free cells (`g.ice[j] == 0`, for example 2, 8, 17, 19) before the 30 lock frames, and
    re-shoot. Then the lock frame proves the warning a move ahead.

## Not in the list

- The salmon rim in `scrb_09_sweep_4` is wide but the faces read; if it still bothers after fix 1 to 3, lower
  `hitTintColour` alpha 0.8 to 0.55 in `HeroesFxTuning`.
- Thorne's face under the padlock and "-74" in `p9_b3_mega_plate`: the padlock and number both land on the face column.
  Worth a look once fix 9 clears the bubbles.
- Bark Ward's thin white ellipse at Sola's feet (`p9_h3_slab`, `_release`), Thorne's mint flash as charge lands
  (`feel_five_4`), Quickstep's hard 10-ray star (`p9_h4_rays`) and the rainbow fringes in `p9_h5_cut`: small, one frame each.
