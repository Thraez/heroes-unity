# Part 9 judge: hero tracks H1 to H5

Judged from `_run/p9/sheets/` and full-size shots in `_run/p9/shots/` (1080 x 2400). Every track beats the part 8 picture
of white rings and streaks, but none is ready to ship. The same faults recur on several tracks: painted plates show
hard rectangular crop edges, additive white cores blow out the element colour, old white rings stay on top of the new
work, and the code-built shapes are pale or white where they should carry the element colour.

## H1 Vessa, Kiln Burst: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The `-fx` plate slam (p9_h1_slam, p9_h1_burst) is the strongest hero frame of the round and reads as fire at a glance. But the plate shows a hard rectangular edge across board rows 1 and 2, the additive core turns its centre white so the boss and the 992 nearly vanish, and the shards frame is ruled by a lemon-yellow sunburst ring that reads as Sola, not coal. The bolt and its "ember trail" are white-yellow with white dots, and the orange light on the boss never shows. |

Fixes:
1. p9_h1_slam, p9_h1_burst, p9_h1_shards: the plate's bottom and left edges show as a straight line from about (120,880) to (230,1420) to (630,1300). Feather the plate: a radial alpha mask (soft from 0.75 of the radius to 0 at the edge) or a code vignette sprite under it. Also cap the plate so it ends above y 760 (the board top) after the 0.08 s snap.
2. p9_h1_slam: the centre is pure white and the 992 sits on white. Cut fireCoreSize 360 to 200 and fireBodySize 560 to 380, tint the core #FFD08A rather than white, and drop the heat glow from 1300 px to 800 px at alpha 0.5, so the plate's orange stays visible and the number keeps its contrast.
3. p9_h1_shards, p9_h1_noplate_shards: the big ring and sunburst are lemon yellow (about #F4F07A) and cover the boss name and HP bar at y 60 to 110. Recolour the shockwave and ray wedges to coal orange #FF7A1E fading to ember red #B8321A, and stop the shockwave at radius 460, not 640, so it stays inside the boss panel (y 130 to 750).
4. p9_h1_bolt: the bolt reads as a white-yellow blade and the trail is white dots. Make the underlay #FF6A00 at alpha 0.9 and 360 px wide, give ember particles a start colour of #FFB347, cooling to #E0461A, at 14 to 22 px instead of about 10 px white, and colour the card ring at Vessa's card orange #FF8A2A, not yellow.
5. Boss lit orange: no shot shows it (slam is white, cool is plain). Start the additive BossTargets copy after the plate snap (impact + 0.1 s), colour #FF7A1E at alpha 0.55, and hold for 0.35 s before the 0.6 s fade. Add a shot at impact + 18 frames.
6. p9_h1_noplate_burst: the fallback is a flat white disc about 600 px wide with spikes. Use the same orange body and small core as fix 2, so the no-art version still says fire.
7. p9_h1_cool: the shards cool to flat dark-red triangles that look like confetti. Give each shard a 1.6:1 jagged quad shape and a 6 px #FF5A1A edge glow that fades over the last 0.3 s.

## H2 Mirel, Undertow: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The wave over the card row and the blue fill per card say water and heal, and the before and after pairs show a clear step up from white rings. But the painted wave is a hard-edged rectangle, the droplets are small grey specks hidden under the cut-in band at lift time, and the old white circles still sit on every card. White plus glyphs and waterlines crowd the green heal numbers. |

Fixes:
1. p9_h2_wave: the plate crop shows as a box with a hard top edge at y about 1785 and a right edge at x about 705. Feather the crop: alpha ramps 0 to 1 over the top 30% and the leading 15% of the sprite (a code gradient mask), or draw the code WaveBody under it at alpha 0.8 so the edge blends.
2. p9_h2_lift: the band (y 760 to 1700) covers the board, so no droplet is visible. Either start the droplets at 0.5 and draw them on a layer above the band, or move the shot to t 0.66 when the band has gone. As it stands the gather beat is invisible.
3. p9_h2_stream: droplets are about 40 px, grey-white and faint. Grow them to 90 px as planned, colour the body #4FC3FF with a #DFF6FF rim, add a 140 px #2A8CFF halo at alpha 0.5, and make the trail drops at least 30 px.
4. p9_h2_wave, p9_h2_fill: thin white circles (about 230 px across) remain on all five cards. Remove them or recolour them to #7FD4FF at alpha 0.35. They are the part 8 rings the plan called weak.
5. p9_h2_fill: the "+46" to "+54" heal numbers are green on light blue and hard to read, and white plus glyphs and white waterline bars (about 200 x 6 px) cover the names. Drop the plus glyphs to 2 per card at 40 px, make the waterline #BFEFFF at alpha 0.6 and 3 px, and give heal numbers a dark outline (#0B2A40, 4 px) during the fill.
6. p9_h2_cut, p9_h2_stream: the crescent body is near white with a thin blue edge. Body #3FA9F5, foam core #E8FAFF only on the inner 30%, so the cut reads as water and not as a generic slash.
7. p9_h2_noplate_full_wave: the fallback wave is a few white arcs and reads as nothing. Draw WaveBody at alpha 0.85 in #2F7FD8 with the foam crest, the same height as the plate version.

Merge check: healx_t*, rares_hit_mirel_* and rares_hit_thorne_* show nothing lost. healx_t1050 and t1250 now show the wave and fill, and the rares_hit frames are boss strikes that look unchanged.

## H3 Thorne, Bark Ward: rework

| | |
|---|---|
| Verdict | rework |
| Summary | The painted bark ring over the card row (p9_h3_locked) and the moss-to-blue after frame (p9_h3_after) work and should stay. The code-built roots, bark plates and slab do not: they read as flat brown planks with two dots, like fence posts or lolly sticks piled on the cards (p9_h3_release), and the thrown slab looks like a signpost. At the lock, the white-hot sap cover turns every plate into a pure white bar that hides card names and HP (p9_h3_hit), and the painted ring is cut off by a hard top edge through the bottom gem row. |

What to build instead, then the fixes:
1. Replace the plank plates with a bark frame per card: 4 tapered strips along the card's edges (198 x 476 card, 22 px wide at the base to 8 px at the corner), colour #5A3A22 with a #2B1A0E 3 px edge and a #8CC152 moss line on the outer side, drawn with a sine wobble of 3 px so they are not straight. They close from the bottom corners up, 0.06 s per side, in the stagger you already have.
2. Replace the straight roots with 2 curved roots per card side, each a tapered bezier (18 px to 3 px), #4A2E1A, curling over the top corner and ending in one 28 px leaf #7FB24A. Keep the 20 segment build, but bend it at least 40 degrees.
3. Replace the slab with a chunk cut from the painted `-fx` ring (a 260 x 180 sprite from its top arc, as H2 cut its plate), spinning at 540 degrees per second, with a trail of 6 leaves rather than the cream wedge. If no plate, use a jagged 7-point polygon in #6B4428.
4. p9_h3_hit: the sap cover blows out to white bars over the names. Tint it #E8F5B0 at peak alpha 0.45, not white at 1, and keep it off the top 90 px of each card (name and HP).
5. p9_h3_hit, p9_h3_locked: the ring plate has a hard top edge at y about 1690 that slices the bottom gem row. Feather its top 120 px to alpha 0 and keep it below y 1800 (the card row top), or mask it to the card row.
6. p9_h3_locked: the white circles (about 260 px) on every card are the part 8 rings. Remove them or recolour them #8CC152 at alpha 0.3.
7. The boss slab break: p9_h3_hit shows only a white boss silhouette with leaves. Add 10 bark chips at 30 to 50 px in #6B4428, thrown 200 to 400 px, so the boss reaction says wood.

## H4 Sola, Quickstep: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The painted clock slammed over the board at the hit (p9_h4_hit) reads instantly as sun and time, and the rim and end beat exist and work. But the ribbons are drawn as visibly stepped quads with jagged sawtooth edges in lemon yellow, the hit frame bleaches the gems and the whole card row, and the old big white circle and clock hand are still on top. The rim is thin and pale, and the motes are white dots. |

Fixes:
1. p9_h4_rays, p9_h4_hit: ribbon pieces show as separate offset rectangles with stair-step edges. Build each ribbon as one continuous strip mesh (two verts per sample, 48 samples) or overlap pieces by 50% with rounded ends. Colours: gold #FFC23A, coral #FF7A59, amber #FF9F1C. No lemon #F4F07A.
2. p9_h4_hit: gems under the plate centre turn to white blobs and the card row goes cream. Cap the additive plate at alpha 0.55 in its middle 60% (radial falloff), and keep the glint wave to 60 px stars at alpha 0.8 so the gems keep their colour.
3. p9_h4_hit, p9_h4_noart_hit, p9_h4_end: the old 900 px white circle and the white clock hand line are still drawn. Remove the circle, or recolour it #FFD36B at alpha 0.3, and make the hand gold, 8 px.
4. p9_h4_rim: the lit line is 14 px of pale cream and the spent track barely shows. Widen the lit line to 20 px in #FFC23A with a 40 px glow at alpha 0.4, and make the spent track #5A3A10 at alpha 0.8, 24 px.
5. p9_h4_rim, p9_h4_end: the motes are white circles of 18 to 40 px. Colour them #FFD36B to #FFB020 with a 2x soft glow, and lower them to 14 to 28 px so they read as sparks, not bubbles.
6. p9_h4_rim_late: the last 0.8 s rim is a dim brown line; the coral warning is not visible. Make the last-1.5 s colour #FF6A3D at full alpha and pulse its width 20 to 30 px at 4 Hz.
7. p9_h4_end: the end beat ring is white and the frame is pale grey. Use #FFC23A for the ring and frame, and add 12 short gold rays (120 px) from the board corners so the end reads as the sun setting, not a generic pulse.
8. p9_h4_end: a stray blue ellipse (about 150 x 40 px) sits under Mirel's "Undertow" label. Find its owner (it may be left over from another effect) and remove it.

## H5 Wren, Eclipse: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The moon disc sliding over the boss (p9_h5_eclipse) reads as an eclipse, and the veiled gems clearly look dead. But the moths are white bow-tie shapes that read as hourglasses, the mark rings are thin and white, and the veil is a grey slab with a thick white outline rather than violet. Two huge white rings cover the boss panel and HUD, and in the veil shots a second pale copy of the boss name bar sits over the ban tag. |

Fixes:
1. p9_h5_veil, p9_h5_full_veil, p9_h5_noplate_veil: a pale copy of "The Hollow Colossus 6920 / 7200" at y about 180 overlaps "No Grove gems 8 swaps", while the real bar is clipped at y 85. Find which layer draws it (the masked plate on the Impact layer, the dusk rect or the held tag) and remove the copy. This is a regression; before shots do not have it.
2. p9_h5_cut, p9_h5_moths, p9_h5_veil: moths are white two-triangle bow ties about 70 px wide. Draw 4 rounded wings (upper wings 1.3x the lower), 90 px across, body #2A1838, wings #B07CFF fading to #5B2E8C at the tips, with a 120 px #9C6BFF glow at alpha 0.4.
3. p9_h5_veil: veiled gems are grey #8A8798 slabs with a 14 px white outline. Keep the drained silhouette, but tint it #6E5A8A at alpha 0.7, make the outline #B07CFF at 6 px, and add a 1.2x violet halo #7A4FD0 at alpha 0.45.
4. p9_h5_veil, p9_h5_noplate_veil: two white rings (radius about 480 and 270) cover the boss panel and the HUD line at y 780. Recolour them #B07CFF at alpha 0.45 and cap the outer one at radius 380, so it stays inside the boss panel.
5. p9_h5_mark: the warning rings are 2 px white circles about 150 px across, which a player will miss. Make them 6 px #B07CFF, 170 px, pulsing alpha 0.5 to 1 at 3 Hz, plus a 200 px violet glow at alpha 0.35.
6. p9_h5_cut: the crescent cut is a plain white blade. Make the body #1A0F2A with a 6 px #C9A6FF lit edge as the notes describe; right now only the white core shows.
7. p9_h5_veil: the tag ellipse around "No Grove: 8 swaps" runs off the right edge (x 690 to 1110). Shrink it to 330 x 70 px, centred on the tag text.
