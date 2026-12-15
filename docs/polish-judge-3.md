# Polish judge 3: hero art, boss attacks, showcase abilities and feel (15 Dec, after commit b7fd921)

Shots: `_run/p3/shots/` from the last full Unity run, viewed as contact sheets in `_run/p4/` (art_*, b1, b2a, b2b, b3,
b4, tele, b1x, scrb_strike, h1, h3, h5, a2, p10, feel1, feel2, zoom1 to zoom3, weakcrop). Frames named `_code`, `_noplate` and `_noart` were not judged as
the real look. Coordinates follow polish-judge-2: canvas y runs up from the bottom of the 1080 x 2400 screen, screen y
runs down. "From" values were read in `Assets/Heroes/Resources/Tuning/*.asset`, which the game reads instead of the `.cs`
defaults; a builder changes both, the asset through Unity, never by hand.

Routine calls made (nobody to ask):

- Portrait means `Art/Portraits/<slug>.png`; the cut-in was rated too. The `-char`, `-bg` and `-fx` layers of the six
  older heroes were not rated, since the game shows the figure, splash, portrait and cut-in.
- The showcase heroes are the five `p9_h1..h5` casts (Vessa Ember, Mirel Tide, Thorne Grove, Sola Sun, Wren Dusk), one
  per element, so those are the "one ability per element".
- Sampled, not viewed frame by frame: `p10_*` (one frame each of 12 abilities), `a2_*` (one or two frames each), and of
  `scrb_*` only the `scrb_09_strike_*` run and four `scrb_09_sweep_*` frames. Not viewed: the other `scrb_*` screens,
  `menu-*`, `tut_*`, `cutin_*`, `rares_*`, `ab2_*`, `p8_*`, `pieces_*`, `pm_*`, `board_*`, `full-*`.

## What landed since judge 2

Round 3 fixed a lot. A sweep or Wildfire now puts a red silhouette rim on all five heroes a move ahead
(`colossus3_sweep_tele`, `scrb_09_sweep_0`, `part7_cinder_windup`, `p9_b4_wild_sun`). The impact frame shows the struck
hero as a white silhouette (`colossus3_strike_t340`, `p9_b2_slash_streak`, `t5_down_impactframe`). The Cinder knot is
painted moths now, and they read. The Veil drain lands on the charge rows, the "-0.2" and "-1.6" charge losses sit on
the segment row, the mega banner and its name moved off the faces into the boss band, Bark Ward lost its root cage, and
Quickstep uses the painted ray at 10 rays.

What hurts most now: the white cut-out became a salmon cut-out, and the next attack's bubble shows up during the current
attack.

## Verdicts

- **Hollow Colossus: good.** Strike and sweep are warned a move ahead on the right heroes (rim, bubble, "Strike in 2" two
  moves out), the painted fist and vine arm land with weight, and the impact frame shows who got hit. Left: struck heroes
  turn solid salmon (fix 1), the two impact rings spread as flat white ellipses across three heroes
  (`colossus3_strike_t500`, `colossus3_mega_t700`, fix 6), "Slash in 3" sits over Mirel's face right after the strike
  (fix 2), the mega ring still carries white code zigzags (fix 9), and `p9_b1_sweep_travel` shows a pale washed rectangle
  smear where the arm enters at the left. The lock-on-one, hit-on-another worry from judge 2 is the harness: the one
  continuous run, `scrb_09_strike_0..7`, locks Vessa and hits Vessa; the `colossus3_*` frames come from two set-ups.
- **Rime Warden: fair.** Strike, slash and Whiteout warn and land well; the giant lance wind-up is the best frame of the
  boss. Frost still gives no warning on the cells it will freeze (design question, see the end), and on the hit every
  hero goes salmon under three white code ice spikes fanned over each face (`p9_b2_ice_grow`, fix 7). The sweep blanks
  Vessa, Mirel and Thorne to pink (`p9_b2_sweep_wall`, fix 1). The Whiteout hit is a flat thin ring with a white star over
  Thorne and Sola (`p9_b2_whiteout_hit`).
- **Veil Tyrant: fair.** Telegraphs are good, the drain threads and "-30%" on each charge row read well, and the hook now
  looks like a painted chain. But the silence word "SILENCED" lies across the hero's face with the damage number on top
  (`p9_b3_silence_seal`, `p9_b3_mega_plate`, fix 3), Void Verdict leaves Thorne a salmon blob with two "Silenced"
  bubbles stacked and thin yellow straight beams across the screen (`p9_b3_mega_plate`), Mirel goes pale pink at the
  bite (`p9_b3_strike_bite`), and "Silence in 2" sits over Mirel while the strike on her plays (`p9_b3_strike_travel`,
  fix 2).
- **Cinder Swarm: fair.** The strike is now the best-warned attack in the game: a red rim traced round Sola, a bubble,
  painted moths gathering and streaming to her. Wildfire warns all five with an orange rim and the fire wall no longer
  ends in a hard edge. Left: "Strike in 2" over Mirel through the whole Wildfire (`p9_b4_wild_sun`, `_vortex`, `_wall`,
  fix 2), the sweep and the wall wash the struck heroes to pale peach ghosts (`p9_b4_sweep_band`, `p9_b4_wild_wall`, fix
  1), and the pale pink "-9" and "-26" numbers vanish into the fire.
- **Vessa, Kiln Burst (Ember): good.** Launch ring on Vessa, bolt, "896" and a white-hot boss. The flat orange code spikes
  of the burst (`p9_h1_burst`) and the "KILN BURST" caption buried under the fireball are still there.
- **Mirel, Undertow (Tide): fair.** The painted cut-in and wave are strong and the heal numbers read. The stream is pale
  blue code teardrops and the big flat blue crescent blade sweeps across the boss and the "336" (`p9_h2_stream`,
  `p9_h2_wave`, `p9_h2_cut`, fix 12).
- **Thorne, Bark Ward (Grove): fair.** The cage is gone and "All heroes shielded 65" reads. The painted bark swirl now
  covers the strip row and the hp numbers at the hit (`p9_h3_hit`, `_locked`), the shield shows as "135+65" crammed into
  the hp box, and the slab frame draws a flat white ellipse round the strips (`p9_h3_slab`, `_release`).
- **Sola, Quickstep (Sun): good.** Rush rim, clock box, "Strike waits" bubble and "Rush over" all read. The 10 painted rays
  still look like a hard gold star over Thorne (`p9_h4_rays`), acceptable.
- **Wren, Eclipse (Dusk): fair.** Moths and ribbons are pretty; the eclipse is a black disc in a thin code ring. The
  banned gem is a flat code octagon with a slash sitting on Mirel's "Undertow" label (`p9_h5_veil`, `p9_h5_tag`, fix 10),
  and "No Grove gems: 8 swaps" is tiny faint green text at the boss top. `p9_h5_cut` adds rainbow colour fringes.
- **Feel: good.** Pops, thin rings and spark streaks read on 3, 4 and 5 matches; "CHAIN x2/x3" grows on the board corner;
  the swap-fail red circle reads; "54 WEAK" is big and gold. Problems: a 5-match draws a plain white rectangle round the
  row and then two thin white rings as wide as the board (`feel_five_1` to `_4`, fix 11); the charge-full moment turns
  Mirel solid white (`feel_charge_2`, fix 5); the word "WEAK" is cut off at the right screen edge (`feel_weak_1`, fix 8);
  "resist" is grey on dark and the spark triangles in the 5-match are about 10 px, too small to see; the hint frames
  only pale the two gems a little (`feel_hint_3`), which is fine but `feel_hint_1` and `_4` show nothing.

## The 14 fixes, ranked

Owner side in brackets, per AGENTS.md. None touches `Logic/`.

1. **Struck heroes go solid salmon.** [effects `HeroesFx.cs`, game flow `HeroStage.cs`] Shots: `p9_b2_sweep_wall`,
   `colossus3_sweep_t600`, `p9_b4_sweep_band`, `p9_b4_wild_wall`, `p9_b3_mega_plate`, `p9_b2_ice_grow`. Three layers stack
   on the figure: `HeroStage.cs:608` lerps the figure colour 0.7 of the way to `hurtTint`, `HeroesFx.CardHitBlocked`
   (HeroesFx.cs:156) lays `hitTintColour` (alpha 0.5) as a solid silhouette over it, and the white flash (0.55) sits on
   top. Make the red a rim behind the figure instead of a cover:
   `FigureGlow(s, red, tl, p => 1 - Ease.InQuad(p), 1.05f, true, true, 1.2f, 0, true)`, `hitTintColour` alpha 0.5 to 0.8
   (it is now only the rim), and the multiply at HeroStage.cs:608 from 0.7 to 0.4. The face then stays readable through
   the hit, and the shove, rim and number carry the weight. The Cinder peach wash has a fourth layer:
   `CinderSwarm.FigureScorch` (CinderSwarm.cs:442) adds `emberOrange` at `figureScorchAlpha` 0.45 for 0.6 s, additive at
   1.2; set `figureScorchAlpha` 0.45 to 0.2.
2. **No next-attack bubble while an attack plays.** [game flow `HeroStage.cs`] Shots: `p9_b4_wild_sun`, `_vortex`,
   `_wall` ("Strike in 2" through Wildfire), `colossus3_strike_t500` and `colossus3_sweep_t200` ("Slash in 3"),
   `p9_b3_strike_travel` ("Silence in 2"), `scrb_09_strike_1` to `_7` ("Slash in 3" and a red ring on Wren while the
   strike on Vessa plays). The rules already moved on to the next attack while the beat still plays. At
   HeroStage.cs:680 add `&& BossStage.InFlightKind == null` to `canAim` (BossStage.cs:82 already exposes it), so the bubble
   and the red target ring come back once the beat ends.
3. **"SILENCED" off the face.** [effects `VeilTyrantTuning`] Shots: `p9_b3_silence_seal`, `p9_b3_mega_plate`.
   `silencedAt` (0, 110) puts the word at canvas 1672, the face. Set it to (0, -150), canvas 1412, on the ledge just
   above the name strip, and `silencedSize` 44 to 34. The padlock and the "Silenced, 3 moves" bubble already say it on
   the figure.
4. **Bubbles clear the head.** [game flow `HeroStageTuning`] Shots: `colossus3_mega_half`, `paintedrime_mega_cutin`,
   `part7_veil_mega_cutin` ("Mega in 3" across Thorne's forehead), `p9_b2_strike_lock` (Wren's hood). `bubbleLift` 10 to
   40 in `HeroStageTuning` and its asset: heads with no tall hair or hood (Thorne) start right on `headLine`, so the
   bubble's lower half and tail sat on the face.
5. **Charge-full flash: colour, not white.** [effects `HeroesFx.cs`] Shot: `feel_charge_2`. HeroesFx.cs:965 adds a
   figure flash of the element colour lerped 0.3 to white at `readyFigureFlash` (0.22, 0.45), additive at 1.2, on top of
   the ready silhouette; on pale Mirel it goes white. Use `col` with no white lerp and `readyFigureFlash` y 0.45 to 0.22.
6. **Colossus impact rings stay in the struck column.** [effects `Boss/Colossus.cs`] Shots: `colossus3_strike_t500`,
   `colossus3_mega_t700`, `p9_b1_strike_after`. Colossus.cs:809 and 810 grow two `Fx.Ring`s to radius 260 and 330 (420
   and 520 on the mega) with aspect 0.35 and 0.3 (`FxGfx.Ring`: r is a radius, the last argument squashes y), so they are
   flat ellipses 520 to 1040 px wide across three heroes. Set the end radii 260 to 130 and 330 to 170 (mega 420 to 220,
   520 to 280); a column is 200 px wide. `Crater` (Colossus.cs:1116) adds a dark squashed `RingThin` to 0.62 w; leave it.
7. **Rime ice spikes off the faces.** [effects `Boss/RimeWarden.cs`] Shot: `p9_b2_ice_grow`. The frost and sleet hits
   call `IceSpikes` at `CardTop(slot) - 60`, canvas 1674, fanned 40 to 140 degrees, so three white icicles splay over each
   face (RimeWarden.cs:947 and :1203). Start them at `HeroesFx.CardFeet(slot)` plus (0, 10) (the ledge, canvas about 1410),
   angles 65 to 115, and `frostCardSpikes` and `sleetCardSpikes` 3 to 2; the frost glaze on the figure already says cold.
8. **WEAK word inside the screen.** [effects `DamageNumbersTuning`] Shot: `feel_weak_1`, `feel_weak_2`.
   `elementWordOffset` (105, -6) puts the word right of a number that sits at about x 830 to 920, so "WEAK" ends at the
   screen edge with its K clipped. Put it on the left instead, (-115, -6): the column stacks numbers 64 px apart
   vertically, so the left side stays as clear as the right did, and it stays on screen. Give `resistColour` more light, (0.62,
   0.64, 0.7) to (0.78, 0.8, 0.86), so "resist" reads on the dark sky.
9. **Mega ring cracks: no white code zigzag.** [effects `Boss/BossStage.cs`] Shots: `colossus3_mega_half`,
   `p9_b1_mega_lock_hex`, `part7_cinder_windup`. `DrawCracks` (BossStage.cs:1086) draws five pure white jagged lines 3 px
   (5 when hot) over a dark 8 px line. Tint `crackWhite` to `Color.Lerp(View.pal.accent, Color.white, 0.5f)` at alpha 0.8,
   widths 3 and 5 to 2 and 4, and cut the jitter `j` from 5 to 2.5 px so they read as cracks in the ring, not as "ZZ"
   marks.
10. **Eclipse banned gem: painted and off the label.** [effects `Abilities/Ban.cs`] Shots: `p9_h5_veil`, `p9_h5_tag`,
    `full-ban-t2000`. This is the "green octagon with a slash" judge 2 could not place: `Ribbon` (Ban.cs:305) draws the
    banned gem with `FxShape.Gem` at `ribbonX` 415, `edge` 1222 plus `gemOffset` (0, -6), right on the "Undertow" label.
    Use `BoardLook.Gem(c, 0)` as the sprite (the plain painted gem the board shows; sg 1 and 2 are the specials),
    `gemSize` 110 to 64, and `gemOffset` (0, -6) to (0, -20) so it sits on the board's gold frame line and no longer
    covers the label row or the top-row gems. The ban line "No Grove gems: 8 swaps" is a row of the boss plate
    (`BossPlate.cs:305`), small and faint green on the dark sky; give it at least 30 px and a dark outline.
11. **5-match: no white box, smaller rings.** [effects `BoardLook.cs`] Shots: `feel_five_1`, `_2`, `_3`, `_4`. BoardLook.cs:53
    draws a white `Outline` round any group of `outlineAt` 5. Draw it in `glow` instead of `Color.white` at half alpha,
    or set `outlineAt` 5 to 6. `fiveRingTo` 430 to 260 and `fiveRing2To` 340 to 200 so the rings stay round the row
    instead of spanning the board. The five burst (BoardLook.cs:87) sets no spark size, so it gets the default, about
    10 px: add `fiveSizeMin = 18, fiveSizeMax = 30` to `BoardLookTuning` and set `burst.sizeMin`/`sizeMax` from them there.
12. **Undertow: painted water instead of the flat blade.** [effects `Abilities/HealX.cs`] Shots: `p9_h2_stream`, `p9_h2_wave`,
    `p9_h2_cut`. The crescent (HealX.cs:155 to 170) is `FxShape.Slash` in solid `crescentBody` blue with echoes, and it
    crosses the "336". Drop `crescentBodyAlpha` to 0.35 and the echoes `crescentEchoes` to 1 so the foam edge leads, or
    swap the body for the wave painting already used in the wave frame. The stream teardrops (HealX.cs:342, `FxShape.Dot`
    stretched) could use `FxShape.Flake` or the foam sprite at half size.
13. **Bark Ward shield number out of the hp box.** [game flow `HeroStage.cs`] Shots: `p9_h3_hit`, `p9_h3_locked`,
    `p9_h3_after`, `p10_selfshield_slam` ("120+80"). HeroStage.cs:633 appends the shield as "+65" inside the hp text. Draw
    it as its own small gold label right-aligned on the name row, 26 px, so the hp number keeps its width. The painted
    ward swirl that covers the strips at the hit comes from `ShieldSig.Ward` (ShieldSig.cs:366); its lower edge should stop
    at the ledge, canvas 1402.
14. **Kiln Burst flame tongues.** [effects `Abilities/NukeSig.cs`] Shot: `p9_h1_burst`. The orange spikes are
    `FlameTongues` (NukeSig.cs:266), `FxShape.Streak` sprites: `tongueCount` 10, widths 110 to 170, lengths 380 to 720.
    Use the painted `sun-ray` (as FrenzySig does at line 40) tinted heat when it loads, and `tongueCount` 10 to 7. The
    buried "KILN BURST" caption: source not found in Nuke*.cs, so it stays in the list below.

## Not in the list

- Frost still cannot show which cells it will take before it fires; that needs the planned cells from the rules, a
  design choice.
- The "KILN BURST" caption under the fireball (`p9_h1_slam`): find where it is drawn first.
- Sunforge and Temper lay a flat gold half-dome of rays over four heroes and their strips (`p10_forge_strike`,
  `a2_temper_2`); the Hex cast piles "Boss takes 50% more damage", "x1.5", "180", "-630" and "Strike in 4" on Vey's head
  (`p10_hex_hit`). Seen in one frame each, so not ranked.
- The intent box still spills "it" onto a third line on the mega ("428 damage breaks it", `colossus3_mega_half`).
  `HeroesGame.Hud.cs:532`: shorter text, "Mega in 3: 83 on Thorne. Break: 428".
- Stale boss damage numbers ("28", "32", "-60") stack beside Sola and Wren's heads in most boss shots; probably set-up
  damage from the test, but the column reaches down to the head line, so cap it above canvas 1780.
- Small cheap shapes left: the Whiteout ring and star, the eclipse disc's thin ring, the Veil Void Verdict straight
  yellow beams, the Colossus sweep entry smear.

## Hero art

Rated figure, splash, portrait (Portraits/), cut-in for each of the 17 heroes. The painted style is consistent across the
whole roster, every hero keeps the same face and outfit across their pieces, and every cut-in is good. The weak pieces
are a few figures with stiff poses or a dark sticker outline, and splashes where a foreshortened hand, boot or spear tip
eats the frame.

| Hero | Figure | Splash | Portrait | Cut-in |
|---|---|---|---|---|
| brann-ashward | good: lantern crosses the silhouette, warm face | good: lantern raised in a burst of embers | good: lantern and beard fill the frame | good: eyes and lantern glow |
| dawn-kestrel | fair: passive hand on chest, shield held low | good: shield thrust up into the light | good: hand on shield, face clear | good: gold tear marks read |
| garro-sunhammer | good: hammer on shoulder, huge grin | good: hammer slam, molten cracks | good: same grin and hammer | good: fierce grin |
| ione-duskward | fair: head thrown back, face seen from below, hard to read small | good: scythe sweep, dusk sky | good: scythe arc frames the face | good: eyes sharp |
| lio-briarshot | good: vine bow crosses the body | fair: giant foreshortened hand fills a third of the frame | good: smirk, bow and arrow | good: drawing the bow |
| mirel-tidecall | good: conch raised, clear shape | good: wave and moon, conch to lips | good: holding the conch, calm | good: blue eyes, pearl tear |
| moss-tender | good: hugging the can, joyful | fair: giant reaching hand again, crowd faces at the bottom | good: big laugh, can | good: laugh, can spout |
| orrin-stonevow | fair: thick dark sticker outline unlike the rest, stiff front pose | fair: brown on brown, face in shadow | good: shield and tabard, glowing eyes | good: helmet and eyes fill it |
| oska-deepfang | good: axe on shoulder, fang grin | good: lunging claw out of the sea | good: tooth charms, grin | good: glowing eyes |
| pell-shoreling | good: spear crosses, laughing | fair: spear tip and boot fill the frame, face small | good: laugh, spear, splash drops | good: laugh |
| pyra-flint | good: gauntlet forward, grin | fair: boot sole dominates, face small | good: gauntlet up, grin | good: grin and gauntlet |
| quill-marrow | good: quill crosses, sly face | good: quill thrust, library | good: monocle and gem | good: sly smile |
| sola-brightstep | good: dance pose, ribbons | good: full spin, bright and clear | good: laughing, ribbons | good: wink |
| thorne-mossback | good: fist raised, big smile | fair: full body, face small and dim in a busy bark dome | fair: wide squat crop, arms-crossed blob, face small | good: warm smile |
| vessa-coalheart | good: tongs across the body | fair: full body, face small with eyes closed | good: tongs and kiln pauldron | good: smirk in fire |
| vey-duskling | fair: arms crossed, chalk tiny; the mask is by design | good: pointing the chalk, moon sigils | good: chalk raised, eyes | good: eyes over the scarf |
| wren-gloamweaver | fair: dark sticker outline, pale washed purple, low contrast | good: shuttle raised, star web | good: shuttle and thread | good: thread across the face |

Distinct in colour and shape: mostly yes. The Dusk heroes crowd together: Ione and Wren both have long dark purple hair,
pale faces and purple cloaks, and Vey and Quill are purple too. Wren's moth wings and Ione's scythe hold them apart in
the full figure, but at strip size Wren needs more warmth (his gold trim) to stand off Ione.

### Most worth redoing (8)

1. orrin-stonevow, figure: "Orrin Stonevow, hips-up painted figure, stone-block helmet with glowing gold eyes, sandstone
   armour with gold Greek-key trim, teal tabard, holding his tall stone tower shield angled across his body, stepping
   forward with the shield edge crossing his chest, soft painted edges with no dark outline, plain grey background."
2. wren-gloamweaver, figure: "Wren Gloamweaver, hips-up painted figure, same long dark violet hair and purple moth-wing
   hood with feather antennae, gold braided trim, glowing shuttle in one hand and a gold thread pulled tight in the
   other, deeper plum and warm gold contrast, rich darks, no dark outline, plain grey background."
3. thorne-mossback, portrait: "Thorne Mossback, chest-up portrait, same mossy beard, flower crown and bark-plated armour
   with glowing rune lines, one fist raised beside his head and a warm grin, face large in frame, square crop, plain
   grey background."
4. orrin-stonevow, splash: "Orrin Stonevow on a sunlit fortress wall, same stone helmet, sandstone armour, teal tabard
   and tower shield, planting the shield as gold light cracks through it, his face lit from the front, strong
   light-dark contrast, painted splash art."
5. lio-briarshot, splash: "Lio Briarshot drawing his vine bow at full stretch on a berry hillside at sunset, same curly
   blond hair with berries, green jacket with gold thorn trim, arrow aimed past the viewer, face sharp in the centre, no
   foreshortened hand in front, painted splash art."
6. moss-tender, splash: "Moss Tender in her big mossy straw hat and patched green dress, pouring her glowing watering
   can over sprouting flowers, laughing, body turned three-quarters, no hand reaching at the viewer, face large and lit,
   painted splash art."
7. pyra-flint, splash: "Pyra Flint in a forge, same spiky red hair, red scarf and huge riveted gauntlet with the flame
   sign, punching across the frame in a low stance, face and grin in the upper third, no boot sole toward the viewer,
   painted splash art."
8. dawn-kestrel, figure: "Dawn Kestrel, hips-up painted figure, same white hood with gold beak peak, feather mantle and
   gold tear marks, raising her round sun shield high so it crosses her shoulder, a determined look, plain grey
   background."
