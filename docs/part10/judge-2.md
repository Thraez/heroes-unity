# Part 10 judge 2: Hex, Nukex, Convert, Stash

Judged from `_run/p10/sheets/` and full-size shots in `_run/p10/shots/` (1080 x 2400, y counted from the top), held
to the part 9 standard (`_run/p9g/sheets/overview.jpg`). Stash has only two `p10_stash_*` shots, so its `stash_t*`
timing shots were used too. Nothing ships. Hex and Convert are close. Nukex reads as water but is flat and covers the
labels. Stash misses its main beat: the gem never leaves the board, and the ink pocket is drawn on the boss.

Shared, not any one track's: the whole boss turns a flat lilac in `p10_hex_brand`, `p10_convert_wave` and
`stash_t916`/`t950`. That is the shared boss hit flash. Hand it to the BossStage owner, and tint it per element or cap
it at alpha 0.35.

## Hex, Vey Duskling, Shade Mark: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The striped violet crescent reads at once as Dusk and as a moon mark, it flies, brands and stays, and the rune ring pulses on the hit. The problems are placement and leftovers: the mark sits at the boss's hip over the "Boss marked" label, the hit numbers spawn under it, the brand adds pale grey web lines across the boss, and the flight trail is a dark smudge. |

Fixes:
1. p10_hex_held, p10_hex_hit: the held crescent (about 160 x 200 px, centre about (720,545)) covers the end of "Boss marked" at y 632, and its five dots sit on "Strike on Vey in 5 moves" at y 665. Anchor the mark at the boss chest, about (590,400), at 150 px tall, and put the dots in an arc under it no lower than y 560.
2. p10_hex_hit: the pulse ring (r about 120, 8 px) and the crescent hide the "1" of 180 and the x1.5 tag. Draw the mark and ring on the layer under Numbers, and spawn the hit numbers at least 140 px right of the mark centre.
3. p10_hex_held, p10_hex_brand: about 12 straight pale grey lines (4 px, about #C8C0C8) web the boss from the crack, like scratches on glass. Colour them #B07CFF at alpha 0.6, 3 px, with a 10 px #7A4FD0 glow, or drop them after the brand (gone by brand + 0.5 s).
4. p10_hex_brand, p10_hex_full_brand: the brand ring (r about 160, centre (700,555)) covers "Boss marked" at y 660. Centre it on the new anchor (590,400) and cap the radius at 140.
5. p10_hex_flight: the trail is a stack of dark violet discs (about #2A1A40, alpha 0.6, x 150 to 300, y 700 to 1050) that reads as soot over row 1. Make it additive #B07CFF fading from 0.6 to 0, 40 px wide, tapering to 8 px, life 0.25 s.
6. p10_hex_brand: the "x1.5" tag is small lemon text (about 40 px, #D8C860) over the boss. Make it #E0C8FF, 56 px, with a 3 px #3A1A60 outline, so the 50% reads as part of the mark.

## Nukex, Oska Deepfang, Riptide: fix

| | |
|---|---|
| Verdict | fix |
| Summary | Clearly Tide: blue shards rise from the Tide gems, a curling wave builds and tears across the boss with claw slashes, and it is bigger at 13 gems. But the wave is one flat opaque blue cut-out with no foam, clipped hard at the screen and panel edges, and it buries both boss labels. The shards are thin cones with blocky square tails, and the heal on the cards is hard to read. |

Fixes:
1. p10_nukex_tear, p10_nukex_flood_tear: the wave body (sampled RGB about (19,76,145), near opaque) covers "5 Tide gems, healed 20%" (y 645) and "Strike on Oska in 5 moves" (y 705); in flood the "13 Tide gems, healed 52%" line is lost. Draw the boss labels above the wave, or fade the wave to alpha 0.35 below y 600.
2. p10_nukex_gather, p10_nukex_tear: the wave is flat blue with thin concentric ring lines and no crest. Shade it #3FA9F5 at the top to #0E3F7A at the base, alpha 0.85, drop the ring lines, and run a 20 px #E8FAFF foam strip along the curl lip at alpha 0.85 with spray dots 8 to 16 px.
3. p10_nukex_gather, p10_nukex_tear: hard edges. The wave is cut by the screen edge at x 0 (y 230 to 750) and by the boss panel bottom at y 760, and drops spill to y 790. Feather the bottom 80 px and the left 60 px to alpha 0, and keep spray inside the panel.
4. p10_nukex_throw: the shards are straight cones about 45 x 130 px with a white rim, and their tails are stacked flat rectangles with square ends (for example (700 to 750, 720 to 800) and (530 to 570, 1200 to 1260)). Bend them into hooked teeth 70 x 110 px at 1.6:1, #3FA9F5 body with a 3 px #E8FAFF edge, and replace the tails with a tapering additive Glow trail, 30 px to 4 px, life 0.2 s.
5. p10_nukex_heal: the heal numbers (+23, +24, +40, +24, +25) are pale green over the portraits; "+40" on Thorne's green portrait is near invisible. Put them on a #0B2A3A disc 160 x 90 at alpha 0.6, text #DFFFF0 64 px with a 3 px #0E5A4A outline, first 0.8 s.
6. p10_nukex_heal: teal bubble clusters of 6 to 10 dots sit on every card top (y 1800 to 1840), the same frog-spawn look H2 was told to drop in part 9. Use 2 or 3 filled #7FD4FF drops per card, 10 to 16 px, alpha 0.6, kept off the name line.
7. p10_nukex_heal: leftover blue tooth chips (about 30 px) still float over the boss panel and labels (for example (740,680) on "moves", (800,800)). Fade all shards to 0 by tear + 0.3 s.
8. p10_nukex_throw: faint straight grey lines cross the board (for example (170,1420) to (480,1300), (650,1300) to (1030,1260)) and read as scratches. Remove them, or make them #3FA9F5 at alpha 0.3, 4 px.

## Convert, Lio Briarshot, Overgrowth: fix

| | |
|---|---|
| Verdict | fix |
| Summary | The idea lands: an arrow sticks in the board, thorn vines run cell to cell and wrap the Dusk gems, and they bloom outward from the arrow. That is Grove and that is Lio. But the blooms are 260 px pale mint flowers that hide the Grove gem they are meant to reveal and linger into the next cascade, a thorn burst covers the 300 and the label, and the arrow is a thin twig that does not come from Lio. |

Fixes:
1. p10_convert_bloom, p10_convert_wave: each flower is about 260 px against a 200 px cell, petals pale mint (sampled about (176,204,145)), and the new Grove gem under it never shows. Cap the flower at 170 px, petals #4CC764 at the edge to #C8F0A0 at the centre, and fade it to 0 within 0.35 s of the bloom so the green gem is seen in place.
2. p10_convert_after: flowers at (140,900) and (340,900) are still full size during the next cascade. Give each bloom a hard life of 0.6 s.
3. p10_convert_after: wrong moment. It shows the next match (x3 tag, white rings, the hex gem) rather than the converted board. Recapture at the last bloom + 0.35 s, before the cascade starts.
4. p10_convert_wave, p10_convert_fast_wave: a 12-spike thorn burst (spikes about 150 px) sits on the 300 and on "Dusk turns Grove" (y 645), and the main stem climbs from the arrow through rows 1 to 3 and the label. Put the burst under the Numbers layer with spikes capped at 90 px, and fade the stem above the board top (y 800) to alpha 0.4.
5. p10_convert_flight: the arrow is a 10 px brown stick about 300 px long with a small dark green head, and it flies in from the left, not from Lio. Launch it from Lio's card (540,1950), shaft 16 px #6B4428, head 50 px #3FBF5A with a 120 px #7CFF8A Glow at 0.6, and 3 leaves trailing.
6. p10_convert_flight: the telegraph corners on each Dusk gem are dark green triangles (about #2E5A2E) that read as bow-tie clips. Make them #5CD66E at 0.9, or replace them with a thin vine ring 4 px at alpha 0.5.

## Stash, Quill Marrow, Stash: rework

| | |
|---|---|
| Verdict | rework |
| Summary | The quill and the violet circle are right: a lavender feather draws a clean 8 px ring round the gem. Everything after that misses. The gem never floats up; it stays in its cell as a purple copy over the gold gem below, with the gold corners peeking out. The ink pocket with stars is drawn on the boss's belly under the 400, not by Quill's card. Nothing on screen shows a gem being held except the small "Stash held" line. |

Build instead, keeping the quill and circle:
1. stash_t916, stash_t950, p10_stash_circle: the ink pocket (a dark ink blob with stars and a 6 px #9A6CE0 wobbly rim, about 200 px, centre about (580,470)) sits on the boss. Move it beside Quill's card: centre (940,1780), 150 px, ink #1A0F2E at 0.9, a 5 px #B07CFF rim, 4 to 6 #E0C8FF star sparkles, and keep it up for as long as Stash is held.
2. p10_stash_circle, stash_t1250: the gem never leaves (140,1500); the purple copy is drawn over the gold triangle still in the cell. After the circle closes, fly the copy on an arc from the cell to the pocket over 0.45 s, scale 1.0 to 0.6, and dim the cell content to alpha 0.3 inside a dashed #B07CFF ring at 0.4 so the gap shows.
3. Held state: in the pocket, bob the gem 6 px at 1.2 Hz with a 90 px #B07CFF glow at alpha 0.5, so one frame says "held by Quill".
4. stash_t916: the quill flies up onto the boss with the pocket. Keep it on the board, then let it dip into the pocket and fade there (0.3 s).
5. Drop back: when the player places the gem, run the arc in reverse from the pocket to the tapped cell over 0.35 s with a 3-ring #B07CFF splash 120 px, and close the pocket (scale to 0 over 0.25 s).
6. Captures: add p10_stash_lift (circle + 0.25 s), p10_stash_pocket (circle + 0.6 s), p10_stash_held (1.5 s after), and p10_stash_drop (place + 0.15 s). Only two named shots exist now.
