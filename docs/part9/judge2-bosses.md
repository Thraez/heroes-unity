# Part 9 judge, round 2: boss tracks B1 to B4

Judged from `_run/p9f/shots/` (full size 1080 x 2400, canvas px below are that frame, y down) and the `p9_b*` sheets.
Round 1 verdicts are in `judge-bosses.md`.

Shared telegraph: the lock state reads at a glance. Brackets on the card, "NEXT STRIKE" under it and "Strike on Thorne
after this move" say who and when, and the aim line is now dim over the board and label (round 1 fix landed). Three
faults remain. The two-moves-out watch state (p9_b1_strike_watch) is only thin grey brackets: no card wash is visible, so
"soon" and "not yet" look almost the same. "NEXT STRIKE" runs off the right edge when the target is Wren
(part7_veil_telegraph, p9_b2_strike_lock). And a small hexagon chip with a left arrow sits on the border between Thorne
and Sola, then bursts as a 240 px white hexagon over Sola's portrait (p9_b1_strike_travel, strike_after).

Painted Veil and Cinder views: nothing lost in the hand merge. veil_idle, cinder_idle and the part7 idle, telegraph and
break shots match round 1 (boss panel mean pixel difference 0.0 to 2.8). The Cinder cut-in band moved up 12 px as asked
and clears the label; a small white charge-ring fragment still shows under the band at about x 570, y 660.

Things that got worse: the Rime slash now draws a 100 px white light pillar down the whole column (p9_b2_slash_cut), and
the Rime frost cast bleaches the boss chest to a white blob (p9_b2_frost_front).

## B1 Colossus and shared telegraph: fix

Most round 1 fixes landed: the white road seam is gone, the arm tapers, the fist has knuckles, the sweep club is now
visible, the gather is violet, the aim line dims. But in p9_b1_strike_after the fist lands on Sola (x 740) while
brackets, label and chip all say Thorne (x 540), which teaches the player the telegraph lies. The arm still reads as a
flat brown pole with stripes, not bark, and the mega lock bleaches the whole Colossus to white.

| # | Fix |
|---|---|
| 1 | p9_b1_strike_after: the fist lands on Sola (x 740) but the strike is marked on Thorne (x 540). Make the test strike the marked card, or if the view aims at a different index than the plan, fix the index. Fist, crack star and ring must centre on the bracketed card. |
| 2 | Shared telegraph, strike_lock and strike_travel: the hex chip with the arrow sits on the card border (x 640, y 2070) and bursts as a 240 px white hexagon over the next card. Put it inside the target card's top-right corner (x card+60, y 1880), 56 px, and drop the burst or make it violet #B060FF at alpha 0.5, 140 px. |
| 3 | p9_b1_strike_watch: the watch state has no visible card wash. Add a violet #B060FF wash over the target card at alpha 0.18 pulsing to 0.32 at 1.6 Hz, and draw the brackets at 0.6 alpha (lock stays 1.0), so watch and lock differ by brightness and speed. |
| 4 | Shared label "NEXT STRIKE" (part7_veil_telegraph, p9_b2_strike_lock): it runs past x 1080 on the fifth card. Clamp the label centre to x 120 to 960. |
| 5 | p9_b1_mega_lock_hex: the mega gather bleaches the Colossus figure to near white. Cap the figure tint at alpha 0.5 in #B060FF with intensity 1; the hex cracks (white, 4 px) should be the only white on the boss. |
| 6 | p9_b1_strike_travel, sweep_travel, mega_travel: the arm is still a flat pole with even stripes. Break the outline: 4 to 6 knots (bulges of +12 px half width at random points), 2 side twigs 40 to 70 px with 3 leaves each, and a darker #4A3220 edge 4 px on the shadow side only. Bark streaks should be broken dashes of 20 to 50 px, not continuous rails. |
| 7 | p9_b1_mega_travel: the mega fist is about 300 x 420 px with a flat moss block on top. Shrink to 240 x 300, keep the moss to the top 25% with a ragged edge, so the knuckles lead. |
| 8 | Shared telegraph, strike_lock: the relocated crack is a thin pink squiggle from x 790 off the right edge at y 1810. Start it at the boss side of the gap (x 1040) and end it at the target card centre, 6 px wide, #B060FF at 0.8, or drop it; at 2 px it reads as a stray hair. |

## B2 Rime Warden: fix

The Whiteout plate edges are now feathered and the hit no longer washes the cards out: those two fixes landed and the
blizzard reads. The frost front is now visible, the sweep wall has its pale band and ice crystals show inside iced cells.
The plain strike lance is still a thin needle, the lock gather is invisible, the slash got worse (a full-column light
pillar), and the windup fog greys the whole screen.

| # | Fix |
|---|---|
| 1 | p9_b2_slash_cut: a white column about 100 px wide runs from the boss to Sola's card through the whole board, and Sola's card is washed white-red. Cut the column to a 20 px blade streak at alpha 0.5, life 0.12 s, and cap the card impact glow at alpha 0.5 in #7FD8FF so the name stays readable. |
| 2 | p9_b2_strike_travel: the lance still reads as a needle (about 50 px at the base, halo barely visible). Draw it at 90 px base and 460 px long, halo 220 px at alpha 0.7 with intensity 1.5, and 3 to 4 frost puffs at 70 px trailing behind the tail. |
| 3 | p9_b2_strike_lock: no gather glow on the Warden at lock. Add a cyan #7FD8FF glow 200 px on the sword hilt (about x 540, y 330) at alpha 0.8, pulsing at the telegraph rate, plus 6 frost motes drifting in. |
| 4 | p9_b2_frost_front: the boss chest blows out to a white blob about 250 px across. Tint that gather #7FD8FF, intensity 1, white core 30% of its size. |
| 5 | p9_b2_whiteout_windup: a grey-white fog covers the whole screen, HUD included, at about alpha 0.3, so every colour is flat. Keep the fog off the HUD and boss hp bar (start at y 760), and cap it at 0.2. |
| 6 | p9_b2_whiteout_windup: the giant lance is a flat three-stripe wedge that reads as a ruler. Give it the strike lance's facets and halo at 1.6x, and taper the tip to a point over its last 30%. |
| 7 | p9_b2_frost_front: the 12 px leading edge runs past the board to the screen edges (x 0 to 1080) and the flakes are thin vertical streaks. Clip the band to the board (x 30 to 1050) and draw the 20 flakes as 6-point stars, not streaks. |
| 8 | p9_b2_ice_grow, whiteout_hit: each iced cell is still a flat white square with a 180 px white ring (likely BoardFx.FrostBasic, J1's file). Ask J1 to tint the square #CFEFFF at alpha 0.35 and drop the ring, so the crystals carry the cell. |

## B3 Veil Tyrant: fix

Still the best boss. The Void Verdict plate is the strongest frame of the run, the strike chain reads, and the silenced
card goes grey with a padlock, which says what was taken. The drain gem icons on each card are a good idea. What still
fails: the plum band under the silence chain is not visible, drain threads still read as pale gold lines, and the shared
white Hush ring and a 40 px white beam sit on the mega.

| # | Fix |
|---|---|
| 1 | p9_b3_mega_code, mega_plate: a white ring about 200 px with a 25 px stroke covers the silenced card (BossStage.Hush, B1's file). Skip that ring when the Veil view draws its own seal, or tint it #8A3A7A at alpha 0.5, 12 px stroke. |
| 2 | p9_b3_mega_code, mega_plate: a solid white beam about 40 px wide runs from the crown to the card behind the chain. Find its owner (BossView.Land or the code chain glow), cut it to 14 px, #FF7AB0 at alpha 0.5. |
| 3 | p9_b3_silence_seal: the plum band is not visible at all, so silence still looks like strike. Raise it to alpha 0.8, intensity 1, and draw it above the board layer; if it still does not show, tint the silence links #B05A9A. |
| 4 | p9_b3_drain_siphon: the dominant lines are the pale gold DrainAll bolts (BossStage, B1's file), so hero colours are lost. Drop those bolts to alpha 0.3 for the Veil, and raise the hero-coloured threads to alpha 0.75 and 10 px wide. |
| 5 | p9_b3_drain_siphon: the beads on the threads are about 20 px. Make them 40 px solid in the hero colour; the gem icons that land on each card are good, keep them. |
| 6 | p9_b3_silence_seal: the stolen gem sits on the "-17" number and "SILENCED" is pink text over the gold loops, unreadable. Move the damage number left 60 px, and draw "SILENCED" white with a 3 px dark outline above the card at y 1760. |
| 7 | p9_b3_strike_travel: the hook still reads as a pink crescent moon about 110 px. Raise it to 150 x 200 visible, gold #E8B040 with a rose edge, and point it down the chain. |
| 8 | p9_b3_mega_plate: Thorne's card stacks red tint, padlock, "SILENCED", "bar -1.0" and the ring. Hold "bar -1.0" until 0.3 s after the padlock fades. |

## B4 Cinder Swarm: fix

The moths are bigger and glow in the sweep, where the band now reads as a swarm crossing the cards, and the vortex no
longer stacks dark squares on the sun. Those landed. The strike still reads as two yellow lines with a few dark bowtie
specks, the Wildfire wall still has the white square and washes four cards, and every impact still has a white core on
the hit card's name. Several of these are shared code; they need the owner, not more work in CinderSwarm.cs.

| # | Fix |
|---|---|
| 1 | p9_b4_wild_wall: the hard white square (about 80 px, x 780, y 1600 to 1680) is still there. It is HeroesFx.Crack (J2's file): set `sizeDelta` to zero and alpha 0 when the segments are created. |
| 2 | p9_b4_strike_travel: only 6 to 8 moths, about 65 px, dark brown with a faint glow, so it reads as two lines and specks. Send 14 to 18 moths per stream, leads 112 px, the glow at alpha 0.85 and intensity 1.5 so the wings read orange #FFB040, not black. |
| 3 | p9_b4_strike_impact, sweep_band: a white core about 120 px still covers the hit card's name (BossView.Land at 320 px, intensity 3, and HeroesFx.CardHitBlocked). Ask B1 and J2 to cap both at alpha 0.5, intensity 1, tinted by boss colour. |
| 4 | p9_b4_wild_wall: cards 1 to 4 are washed pink-white and their names cannot be read. Cap the per-card damage tint at 0.35 and hold the 2-frame white card flash off while the wall is crossing. |
| 5 | p9_b4_wild_vortex: the sun blows out to a white disc about 220 px. Cap the sun glow at intensity 1.5 in #FFB040 with a white core 30% of its size. |
| 6 | p9_b4_strike_windup: the gathered moths are dark specks under the sun. Give them the travel glow (alpha 0.7) so the gather reads as coals, and grow the clump to 220 px. |
| 7 | p9_b4_strike_travel, strike_impact: a 4 px white line runs across the names at y 1910 from x 228 to 760. Not in CinderSwarm by the look of it; find its owner and kill it. |
| 8 | part7_cinder_mega_cutin: a white charge-ring fragment shows under the band at about x 570, y 660. Hide the charge ring while the band is up. |
