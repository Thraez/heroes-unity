# Part 9 judge, round 2: hero tracks H1 to H5

Judged from `_run/p9f/sheets/` and full-size shots in `_run/p9f/shots/` (1080 x 2400, y counted from the top). Every
round 1 fix landed in some form, and the white blow-out is mostly gone. No track ships yet. H4 is closest. Two things
got worse: H1's shockwave is now a flat opaque orange ellipse, and H3's cut ring plate lost its arch and now covers
the outer two cards.

Merge check (H2, H3): `healx_t*` show the new droplets, wave and fill; `shield_t*` show the bark frames, the plate slab
and the chips. `rares_hit_mirel_*` and `rares_hit_thorne_*` are Rime strikes and look intact. Nothing was lost.

## H1 Vessa, Kiln Burst: fix

| | |
|---|---|
| Verdict | fix |
| Summary | Round 1 fixes landed: the plate is feathered and stays in the boss panel, the colours are orange not lemon, the card ring is orange. But the shockwave became a flat, opaque orange ellipse about 880 x 380 px that reads as a cut-out eye, not a blast. The shards are an orange popcorn cluster above the boss head, and in the cool frame they are dark maroon cookie shapes. The boss never shows the orange light, because the plate hides it while the light is on. |

Fixes:
1. p9_h1_burst, p9_h1_shards, p9_h1_lit: the shockwave is a solid orange band about 110 px thick in an 880 x 380 ellipse, alpha blended, covering the backdrop. Make it a ring 36 px thick with 12 px soft inner and outer edges, alpha 0.85 at start, fading to 0 by radius 460. Keep shockAspect 0.6.
2. p9_h1_shards, p9_h1_cool: the shards bunch in an arc from y 170 to 420 above the boss as flat orange hexagons, then sit as 70 px maroon blobs with a thin rim. Make them 18 to 34 px at 1.8:1, thrown in all directions 250 to 450 px, with gravity 900 so they fall past the boss feet by the cool frame. Colour: #FFE0A0 core to #FF6A1E edge at spawn, cooling to #3A1408 body with the #FF5A1A rim over the last 0.5 s.
3. p9_h1_lit, p9_h1_cool: no orange shows on the boss: in lit the boss is under the plate, and by cool the light is gone. Move the window: litDelay 0.3 s, litHold 0.5 s, litLife 0.6 s, and recapture p9_h1_lit at impact + 36 frames, when the plate has faded.
4. p9_h1_slam, p9_h1_burst, p9_h1_shards: the beige 992 sits on the pale yellow core and is hard to read. Add a backing like H2's NumberBacking: a soft #3A1206 disc 300 x 150 at alpha 0.6, under the Numbers layer, for the number's first 0.6 s.
5. p9_h1_bolt: the underlay shows as a flat orange box with square corners (x 230 to 400, y 1060 to 1200) and the core still reads as a lemon-white blade. Put a 160 px #FF8A2A fireball (Glow texture) on the head, taper the underlay to 40% width at the tail, and tint the core #FFD08A.
6. p9_h1_slam: the ellipse mask leaves a crisp right edge (x 900, y 200 to 700) and the centre is still white for about 300 px. Start the feather at 0.6 of the radius, not 0.75, and cap the core glow at alpha 0.7.
7. p9_h1_noplate_burst: the core is still a white disc about 250 px across. Use the #FFD08A core tint and 200 px size from the plate version.

## H2 Mirel, Undertow: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The best hero track this round. The droplets show over the band in lift, the stream reads as water, the wave top is feathered, and the heal numbers read on their dark backing. What is left is clutter on the cards: thin teal rings and white dots on every card, white plus signs, and bubble clusters that look like frog spawn over the numbers. The boss turns to a flat white silhouette at the cut, so the 260 is lost. |

Fixes:
1. p9_h2_fill, p9_h2_wave, p9_h2_noplate_full_wave: the #7FD4FF land rings (about 200 px) still cross every card name and HP bar, and two small white drop marks sit on each card top (y 1845 and y 1915). Remove the rings, and make the marks #4FC3FF at alpha 0.5 or drop them.
2. p9_h2_fill: the bubbles are stacks of 6 to 10 white outline circles under each number, overlapping it. Make them filled #DFF6FF at alpha 0.6, 8 to 18 px, rising from y 2250 to y 2000 in a 0.05 s stagger, and keep them out of a 180 x 100 box round the number.
3. p9_h2_fill: the plus signs are 50 px white and read as UI. Tint them #7CFFB0 at alpha 0.9.
4. p9_h2_wave: the leading (right) edge of the plate is still a hard vertical line at x about 650 from y 1830 to 2300. Raise featherLead from 0.15 to 0.3 and run a 24 px #E8FAFF foam strip down that edge at alpha 0.8.
5. p9_h2_cut, p9_h2_wave: the boss is a flat white silhouette at the hit and the grey 260 nearly vanishes. If HealX drives that flash, tint it #7FD4FF at alpha 0.6; if it is the shared boss flash, hand it to B1 (BossStage).
6. p9_h2_stream: a long white streak across row 3 (x 80 to 520, y 1250) and three flat pale ellipses about 300 x 30 px (y 1395, 1520, 1640) read as smudges. Colour the streak #3FA9F5 with foam on the inner 30% only, and give the echoes the crescent shape or drop them.
7. p9_h2_noplate_full_wave: the fallback crest is a stair-stepped dotted white line with a hard vertical white leading edge. Draw the crest as one continuous strip (like H4's Strip), 20 px #E8FAFF at 0.85, and slant the leading edge 30 degrees with a 60 px feather.
8. p9_h2_stream, p9_h2_lift: the drop rim is a thick (about 8 px) white outline, cartoon-like. Thin it to 3 px.

## H3 Thorne, Bark Ward: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The rework is in and mostly reads: the thrown slab cut from the plate is a handsome bark chunk with a gold rune, the sap no longer blows out, and the bark frames with a leaf garland say wood. But cutting the ring plate at the card top threw away its arch, the part that read as Thorne, and its side bands now cover Vessa's and Wren's cards. A pale cream ring 720 px wide still circles the boss. The roots read as straight poles. |

Fixes:
1. p9_h3_locked, p9_h3_hit: the plate's side bands cover the outer cards (x 0 to 220 and 860 to 1080): Vessa's and Wren's names, HP and portraits are under painted vines. Scale the plate 1.25x in width so the side bands sit at x below 30 and above 1050, or fade the plate to alpha 0.35 inside the card rectangles.
2. p9_h3_locked: with the arch cut, the "-fx plate pulses once over the team" beat is gone. Show the whole plate, arch included with the top 120 px feathered, for one 0.25 s pulse at the last lock (0.96 to 1.21 s, peak alpha 0.85), then drop to the cut version.
3. p9_h3_hit, p9_h3_locked: a pale cream ring (about 6 px, #E8E2B8, radius about 360) round the boss runs from y 130 into board row 1 at y 790. Recolour it #8CC152 at alpha 0.5 and cap the radius at 300.
4. p9_h3_release: each root is a near-vertical brown pole from below the card row, bending only in its top 40 px. Move the first control point to card mid-height with a 60 px sideways offset, so the curl starts at canvas y 300 and visibly hooks over the corner. Base width 18 to 24 px with a 2 px #2B1A0E edge.
5. p9_h3_hit, p9_h3_locked: the "Shield 65" label on each card (y about 2100) is buried under leaves and sap. Keep leaves out of a 200 x 50 band on that line and halve the leaves over cards.
6. p9_h3_hit, p9_h3_locked: the boss chips are 20 to 30 px brown triangles that mix with the Colossus's own leaf triangles and read as confetti. Use the jagged 7-point #6B4428 polygon from the no-plate slab at 30 to 50 px, as asked in round 1.
7. p9_h3_locked: the frame strips are thin and dark and merge into the card borders. Brighten the bark to #6B4428 and widen the moss line to 4 px.

## H4 Sola, Quickstep: fix

| | |
|---|---|
| Verdict | fix |
| Summary | Close to ship. The ribbons are now smooth gold and coral strips, the rim is a bold gold line with a visible spent track, the late coral warning is unmistakable, and the plate centre keeps the gems' colour. What still hurts: gems under the painted ring's band still turn white, the sun burst core hides Sola's name, and the end ring spills over the card row. |

Fixes:
1. p9_h4_hit: gems under the plate's ring band (for example (120,1110), (960,1110), (750,880), (960,1530)) still blow out to white. Draw the ring band alpha blended at 0.8 rather than additive, or cap it at alpha 0.6.
2. p9_h4_hit, p9_h4_rays: the burst at Sola's card has a white core about 150 px wide that hides "Brightstep" and her HP. Tint it #FFC23A, 90 px, alpha 0.8.
3. p9_h4_end: the gold end ring is about 1100 px across and crosses the card names (Thorne's name is lost at y 1870) and the "Strike on Sola" label. Cap it at radius 480 so it stays inside the board (x 30 to 1050, y 790 to 1810).
4. p9_h4_end: the corner rays are hairline spikes about 8 px wide and read as sparkles, not a setting sun. Make each wedge 28 px at the base and 160 px long, #FFC23A to #FF9F1C, alpha 0.9.
5. p9_h4_end: the blue ellipse under Mirel's "Undertow" is still there. It is RareKit.cs:133 (`tk.rippleAlpha` passed as the aspect). Hand it to the RareKit owner.

## H5 Wren, Eclipse: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The pale boss bar copy is out of the shots, the cut is a dark crescent with a lilac edge, the mark rings are bold violet and the tag ellipse fits. Two things still do not read. The code moths look like purple four-leaf clovers or grape bunches; only the painted butterfly on the plate reads as a moth. And the veiled gems are grey-teal, not violet: the tint is not landing. |

Fixes:
1. p9_h5_moths, p9_h5_veil, p9_h5_cut: the moths are four round purple lobes with no antennae and read as clovers. Cut the butterfly from Wren's `-fx` plate (the pink one near (950,690) in p9_h5_moths) as a sprite, the way H3 cut its slab, tinted #B07CFF. If that fails, reshape: upper wings pointed teardrops at 1.7:1 angled 35 degrees, lower wings 0.6x, 20 px antennae 2 px wide, a #E0C8FF rim 3 px.
2. p9_h5_veil, p9_h5_full_veil: the veiled gems measure about RGB (116,130,133), grey-teal, where #6E5A8A at 0.7 should give about (110,92,135). The tint is probably drawn under the gem copy. Draw it above the copy.
3. p9_h5_veil: the 1.2x #7A4FD0 halo does not show. Raise it to alpha 0.7, or make it additive at 1.4x size.
4. p9_h5_veil: three labels say No Grove at once: the green held tag at y 180 over the boss, the banner at y 630, and the HUD tag at y 770. Fade the held tag out once the tag moth lands (gone by 1.3 s).
5. p9_h5_moths: at the tag hit a white ring about 130 px (x 880 to 1010, y 760 to 890) and a glow moth hide "Grove: 8". Make that ring #B07CFF, 4 px, alpha 0.7, and keep it the size of the tag ellipse.
6. p9_h5_veil: moth trails and a painted butterfly sit on the HP bar text ("Hollow", "6920") at y 60 to 110. Keep moth paths below y 140.
7. Not in the shots, still in real play: the pale hit bar (Cutscene.BuildHitBar) shows over the ban tag from about 1.1 to 1.2 s. Hand it to the Cutscene owner: hide the hit bar once the top letterbox opens.
