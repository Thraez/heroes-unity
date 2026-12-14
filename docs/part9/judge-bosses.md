# Part 9 judge: boss tracks B1 to B4

Judged from `_run/p9/shots/` (full size 1080 x 2400) and the `ba_` sheets. Canvas px are the 1080 x 2400 frame.

Shared telegraph: the lock state reads. Brackets on the card, the "NEXT STRIKE" chip and "after this move" label say who
and when at a glance. Two faults: the dashed aim line runs straight through the warning label text and over the gems at
full strength, and no shot shows the two-moves-out "watch" state, so that half of B1's work is unchecked.

Painted Veil and Cinder views (part7_veil_*, part7_cinder_*, veil_idle, cinder_idle against `_run/p8/migrate/`): nothing
lost in the hand merge. Figures, backdrops, cut-in bands and break states match. The Cinder cut-in band (420) now hides
the stray charge-ring arc, but its bottom edge touches the "Mega in 3 moves" label.

## B1 Colossus and shared telegraph: fix

All four steps exist now (shoulder glow, fist on an arm, cracks, pull-back), a real gain over the old thin shard. But the
material does not read as bark: the arm is a flat brown pole with a white dashed centre line (it looks like a road), the
fist is a flat brown box with green blobs, and the sweep club is invisible behind a white smear. The wind-up glow is
white, not rot violet. Ground cracks are thin white lines drawn over card names.

| # | Fix |
|---|---|
| 1 | p9_b1_strike_travel, strike_after, sweep_travel: drop the white rot seam on the arm (it reads as a road marking). Replace with a 6 px dark violet #3A1A4A seam at alpha 0.8 plus 2 to 3 lighter bark streaks #8A6A4A, and taper the arm from 58 px at the shoulder to 34 px at the wrist (92 to 56 for the mega). |
| 2 | p9_b1_strike_travel: the fist is a flat rectangle. Give it a silhouette: 3 knuckle bumps on the leading edge (each 70 px circle, darker #4A3220 outline 6 px), a moss cap only on the top third, and a violet rim glow 24 px at alpha 0.5. |
| 3 | p9_b1_strike_after: the fist rests on board row 5 (y about 1700) and the impact sits on the card names. Land the fist centre on the card top third (y about 1900) and draw the ground cracks inside the card art area only (y 2030 to 2280), alpha 0.7, colour #C8A0FF seam, not white, so names and hp stay readable. |
| 4 | p9_b1_sweep_travel: the club is not visible; a white ellipse about 600 x 110 px covers the board bottom and the card names. Cut that arc to alpha 0.35 and tint it moss #9AD27A, and capture the shot 0.03 s earlier so the club itself is mid-row. |
| 5 | p9_b1_strike_lock and mega_lock_hex: the shoulder gather is a white blob. Tint it rot violet #B060FF with a white core only 30% of its size; keep peak alpha 0.9. |
| 6 | p9_b1_strike_lock, strike_travel: a white wavy line runs across Sola and Wren's names (y about 1880, x 640 to 1060). Find its owner (sweep arc or crack left alive) and kill it when no sweep is playing. |
| 7 | Aim line (all locks): fade the line to alpha 0.35 where it crosses the warning label box and the board cells, full strength only in the gap between the board and the card. |
| 8 | Add one shot of the two-moves-out watch state (marker at 1.6 Hz with card wash) so the telegraph ramp can be judged. |

## B2 Rime Warden: fix

Slash and the Whiteout hit are the best frames: the slashed card shows spikes, a red damage tint and a frost cut, and the
Whiteout plate reads as a blizzard. The plain strike lance is still the thin white needle from before (about 30 px wide), the
frost front is a faint grey band, and the sweep "wall" is a few streaks. The Whiteout plate shows hard rectangular edges.

| # | Fix |
|---|---|
| 1 | p9_b2_whiteout_windup, whiteout_hit, ba_rime_mega f13 to f24: the -fx plate has a hard horizontal edge at y about 985 and a vertical edge near x 660. Feather all four plate borders over 120 px (a soft-edge mask or a radial alpha), or scale the plate to 1.5x so the borders sit off-screen. |
| 2 | p9_b2_whiteout_hit: at 0.68 s the plate still washes out Sola's and Wren's cards (names and hp unreadable). Fade the plate to 0 by 0.3 s after the hit instead of 0.45, and cap its alpha at 0.55 over the card row (y over 1830). |
| 3 | p9_b2_whiteout_windup: the giant lance pokes above the boss panel and crosses the boss hp bar text. Clamp its tip below y 160. |
| 4 | p9_b2_strike_travel: the lance is still a thin needle. Make it 70 px wide at the base, 420 px long, with a cyan #7FD8FF halo 160 px at alpha 0.6 and 3 crystal facets; the frost puffs along the path at 60 px, alpha 0.7. |
| 5 | p9_b2_frost_front: the frost front at 0.38 is barely seen. Raise to 0.65, make the band 220 px tall with a bright #E8F8FF leading edge 12 px, and add 20 flakes at 24 to 40 px. |
| 6 | p9_b2_sweep_wall: the sleet wall is scattered streaks, not a wall. Add a solid pale band #CFEFFF at alpha 0.55, 140 px wide and the full card height, moving with the front; keep the needles on top. |
| 7 | Ice crystal growth (ba_rime_frost f30, f45): iced cells look like the old white rings. Grow 5 visible crystals each 50 to 80 px, cyan edged, over 0.3 s, and capture one shot mid-growth. |
| 8 | Lock glow is not captured: add a shot at lock for one attack so the gather glow on the crown or hands can be judged. |

## B3 Veil Tyrant: fix

Closest to ship. The gold chain with its rose hook reads at once as this boss's material, and the Void Verdict plate is the
strongest boss frame in the run: a huge chain, padlock and hook dropping onto the card. Silence crowds too much onto one
card, and drain still reads as pale lines with white rings rather than colour taken from each hero.

| # | Fix |
|---|---|
| 1 | p9_b3_silence_seal: chain loops, padlock, a white ring, the stolen gem, "SILENCED" and "silenced 3 moves" all stack inside one 190 px card. Remove the white ring, drop the loops to alpha 0.6, and lift the stolen gem 60 px higher (above the card top, y about 1780) so it is not on the name. |
| 2 | p9_b3_silence_seal: the dark plum band under the silence chain is not visible, so silence looks like strike. Raise the band to alpha 0.6, #3A0F2E, 160 px wide, or tint the silence chain links plum #8A3A7A instead of gold. |
| 3 | p9_b3_drain_siphon: five white rings about 270 px overlap and cross every card name. Replace them with a 0.25 s fill flash of each hero's colour inside its bar only. |
| 4 | p9_b3_drain_siphon: the beads are too small to see on the pale threads. Make beads 34 px in the hero colour with a 60 px glow at alpha 0.7, and tint each thread the hero colour at alpha 0.5 instead of pale yellow. |
| 5 | p9_b3_drain_siphon: the "-40%" labels sit on the hp bars and barely show. Move them to the charge bar (y about 2015), 40 px bold, white with a dark outline. |
| 6 | p9_b3_mega_plate: the code padlock at 1.25x with its white ring covers Thorne's portrait and labels. Drop the white ring and shrink the padlock to 0.9x; the painted padlock above already says it. |
| 7 | p9_b3_strike_travel, silence_seal: the chain draws over the warning label text. Put the chain under the label, or fade links to 0.4 inside the label box. |
| 8 | p9_b3_strike_travel: the hook is small (about 70 px) next to 46 x 62 links. Raise the hook to 130 x 170 px so the head of the throw leads the eye. |

## B4 Cinder Swarm: fix

The moths now leave the cloud and the Wildfire vortex frames the sun with the painted flames, which looks good. But the
travelling moths are small dark cut-outs (about 60 to 80 px, not 112) with a black stick body, and the stream is a single
white line, so a strike reads as one bolt with a few specks, not a swarm. Impacts blow out to white blobs that hide whole
cards.

| # | Fix |
|---|---|
| 1 | p9_b4_wild_wall: a white blob covers cards 2 and 3 completely, a hard white rectangle sits at about x 750 to 850, y 1990 to 2090, and white zigzag lines run over cards 0 to 2. Cap the per-card fire ring and flare at alpha 0.5 and tint them #FF8A2A, remove the rectangle (find which sprite has no texture), and tint the flame tongues orange instead of white outlines. |
| 2 | p9_b4_sweep_band: a white blob about 300 x 130 px covers Thorne's name and hp. Same fix: cap at 0.5 and tint ember orange. The same blob shows in p9_b1_sweep_travel, so check whether it is a shared card impact before fixing in two files. |
| 3 | p9_b4_strike_travel, wild_wall: moths render about 60 to 80 px and dark brown. Draw lead moths at the planned 112 px and followers at 70 to 90 px, with a #FFB040 additive glow 1.8x their size at alpha 0.7, so they read as burning coal moths. |
| 4 | p9_b4_strike_travel: only one stream is seen and its ribbon is a thin white line. Widen the ribbon to 40 px at the head, colour it #FF7A1A to #FFD060 with only a 10 px white core, and space the 3 streams 120 px apart so the swarm splits visibly. |
| 5 | p9_b4_sweep_band: band moths look like brown confetti. Add the same glow as fix 3 and raise the ember underglow to alpha 0.6, 180 px tall. |
| 6 | p9_b4_wild_vortex: the code moths in the vortex are dark squares stacked on the sun. Fade them out under the plate, or draw them with the glow from fix 3. |
| 7 | p9_b4_strike_impact: the impact flare (440) washes Sola's card to white. Drop the flare alpha to 0.6 and keep its centre on the card top third. |
| 8 | part7_cinder_mega_cutin: the 420 band's bottom edge touches the label box. Move the band up 12 px or make it 400. |
