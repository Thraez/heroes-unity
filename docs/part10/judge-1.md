# Part 10 judge 1: Burn, Siphon, Rally, Stun

Judged from `_run/p10/sheets/` and full-size shots in `_run/p10/shots/` (1080 x 2400, y counted from the top), against
the part 9 finish in `_run/p9g/sheets/overview.jpg`. None ships. Siphon is closest. Stun has no shots at all: both
Part10Stun tests failed before the first capture, so it could not be judged.

## Burn: Pyra Flint, Kindle

| | |
|---|---|
| Verdict | fix |
| Summary | The fire reads as fire, but it is emoji clip art: flat teardrop flames with a pale inner copy of the same shape, sitting in a row across the boss feet and covering both labels. Pyra never shows. There is no gauntlet, and the strike is a flat pale-orange blob clipped by the bottom-left screen edge over the card row. The ember is a flat map pin. The burn tick is only an orange 28 among the damage numbers. |

Fixes:
1. p10_burn_blaze, p10_burn_tick: about 9 flat flames, 90 to 200 px, near alpha 1, fill y 470 to 720 and cover "Boss burning" (y 630) and the next-attack line (y 692). Move them onto the boss body, y 300 to 560. Use at most 6 tongues, 60 to 120 px wide and 140 to 220 px tall, alpha 0.8, kept out of y 600 to 720 (or drawn under the banner layer). Flicker scale y 0.85 to 1.15 at about 6 Hz with a random phase per tongue.
2. p10_burn_blaze, p10_burn_tick: the flame shape is an icon (outlined teardrop with an inner teardrop). Use a flame-tongue sprite with a curled, split tip. Gradient #FFE08A at the base, #FF7A1E in the middle, #C8321A at the tip, fading to alpha 0 at the tip. Alpha blend the body, with only a small additive #FFE6A0 core at the base.
3. p10_burn_strike, p10_burn_ember: no gauntlet appears, so nothing says Pyra. Draw her flint gauntlet as a 160 px fist (#5A3A28 body, #FFB040 knuckle edge) rising from her card (x 116, y 2100) to y 1800 over 0.15 s, and strike it: 20 to 30 spark streaks, 4 x 30 px, #FFD27A to #FF6A1E, in a 70 degree cone toward the boss, life 0.35 s.
4. p10_burn_strike: the strike burst is a flat pale-orange spiky blob about 370 x 380 px at x 0 to 370, y 1600 to 1990. It is cut by the screen edge and covers Mirel's name. Remove the blob. The sparks from fix 3 are the strike. Keep everything above y 1880 so the card names stay clear.
5. p10_burn_strike, p10_burn_ember: the ember is a flat orange map pin, about 90 px with an outline, trailing pale blobs. Make it a glowing coal: #FFE6A0 core 30 px, #FF6A1E body 70 px, #FF5A1A Glow halo 120 px at alpha 0.5. Give it a trail of 8 sparks, 6 to 10 px, each fading over 0.25 s.
6. p10_burn_tick: the tick is a plain orange "28" at (880, 480). There is no flame beat, so a player cannot tell the burn ticked. On each tick, flare the flames from fix 1 to 1.4x for 0.2 s and pop the tick number at the boss's left (x 300, y 450) in #FF7A2A, scaling 1.3 to 1 over 0.15 s. The 264 and 640 printed on top of each other at (870, 545) is a DamageNumbers stacking fault: hand it to that owner.
7. p10_burn_catch: the catch burst is centred at y 520 and covers "Boss burning" (y 600 to 650). Centre it at y 420 on the boss chest, radius at most 150 px. The thin dark-red board slashes (4 x 40 px, alpha about 0.5, rows 1 to 5) read as scratches. Make them #FFB040 sparks, 6 x 18 px, life 0.3 s, within 250 px of the ember path.
8. p10_burn_ember: this frame looks nearly the same as strike, with the coal still at row 2. Recapture when the coal is between the board top and the boss (coal y about 800), so it shows in flight.

## Siphon: Pell Shoreling, Siphon

| | |
|---|---|
| Verdict | fix |
| Summary | The best of the four. The reed pipe reads as Pell's. Five blue-to-mint ribbons running from the boss to each card read as life flowing back, and the +38 on every card is clear in p10_siphon_heal. The weak parts are the hit and the jet: the hit splash is a flat blue paint splat with spokes, not water, and the jet in its own shot stops at the board top. |

Fixes:
1. p10_siphon_hit, p10_siphon_ribbons: the splash is a flat #3F8FE0 splat about 600 x 500 px with spokes and round dots. It reads as ink, and it covers "Team siphons" (y 600 to 700). Replace it with a water crown: 14 to 20 teardrop droplets, 20 to 40 px, #3FA9F5 body and #DFF6FF highlight, thrown out 150 to 300 px with gravity 900. Add one #7FD4FF ring growing to radius 260, thinning from 18 to 4 px, alpha 0.6 to 0. Keep it all out of y 600 to 720.
2. p10_siphon_jet, p10_siphon_full_jet: the jet head is a pin-shaped cap at (475, 790), the board top, and it never reaches the boss in this frame. Recapture at the moment the head reaches the boss chest (y about 450), or speed the jet up so it gets there by the current capture time. Replace the pin cap with a 60 px #DFF6FF foam head.
3. p10_siphon_jet, p10_siphon_hit: the jet is about 30 px wide, thin for a phone. Make it 48 px: #2E8FE0 edges, a 14 px #9FE3FF core, and foam flecks every 60 px.
4. p10_siphon_hit: the jet is doubled by a second pale parallel stroke (x 330 to 480, y 560 to 1000). Remove it, or turn it into a mist of 8 px droplets at alpha 0.4.
5. p10_siphon_ribbons: the ribbons start inside the label band and run at full alpha through "Team siphons" and "Strike on Pell in 5 moves" (y 600 to 720), cutting the text. Start them at the boss's feet (y 730), or drop them to alpha 0.3 inside y 600 to 720.
6. p10_siphon_heal, p10_siphon_ribbons: each healed card gets a hard 4 px teal rectangle outline (x 40 to 1040, y 1830 to 2315) that looks like selection UI. Use a soft inner glow instead: 30 px wide, #5FE0C0, alpha 0.45, fading over 0.5 s.
7. p10_siphon_ribbons: the motes along the ribbons are 6 to 8 px and hard to see, so the direction of flow (boss to cards) only reads in motion. Make 4 motes per ribbon, 16 px, #CFFFEA, running boss to card in 0.4 s.

## Rally: Moss Tender, Rally

| | |
|---|---|
| Verdict | fix |
| Summary | Grove lime is right, and the watering can says Moss. But the pour is not an arc over the cards. A column of big drops falls straight down from the board top, unconnected to the can, which sits flat in the board centre. The sprouts are big clip-art seedlings with soil mounds that cover every portrait and stay there. The lime gain segment covers the bar numbers it is meant to show. |

Fixes:
1. p10_rally_pour, p10_rally_full_pour: the drops fall straight down at x 520, y 690 to 1150, far from the spout at (650, 1610). Throw the drops from the spout on parabolas to each of the four other cards: apex about 250 px above the card tops (y about 1600), 6 to 8 drops per card, launched 0.05 s apart, landing on the card top edge (y 1850).
2. p10_rally_can: the can is flat clip art, about 250 x 190 px, in the board centre (x 410 to 660, y 1430 to 1620), and this frame is taken under the name card banner. Put the can above Moss's card (x 540, y 1720), tilt it 35 degrees as it pours, and shade it: #4E8A3A body, #2F5A22 shadow side, #E8C25A bands. Recapture after the banner has left.
3. p10_rally_fill, p10_rally_filled: each sprout is about 200 x 190 px with a soil mound, at alpha 1. It covers the whole portrait (y 2040 to 2230), the element icon and the pips, and it is still there in the late frame. Make sprouts 90 px with no soil, placed at the right end of the ability bar (bar y about 2015). Pop them in with scale 0 to 1.2 to 1 over 0.25 s and fade them out by 1.2 s.
4. p10_rally_filled: the lime gain segment draws over the bar text, so "8/16" on Vessa and "12/16" on Mirel are unreadable and READY on Sola is half covered. Draw the segment under the text, at alpha 0.85, and run one 0.3 s #EFFFC0 glint along the gained part so the 30% visibly fills.
5. p10_rally_fill: a plain white ring about 300 px across circles Sola's READY card and covers her name and HP. If Rally drives it, make it a #B8F04A ring, 8 px, alpha 0.7, radius 120. If it is the shared Ready pulse, hand it to the HUD owner.
6. p10_rally_fill: a ghost of the can at about alpha 0.15 stays mid-board (x 440 to 670, y 1480 to 1640) as a dark smudge. Fade it to 0 within 0.25 s after the pour ends.
7. p10_rally_fill: a second faded boss bar ("The Hollow Colossus 7040 / 7200") sits at y 153 under the real one. This is the shared shake or flash copy: hand it to the HUD or BossStage owner.
8. p10_rally_pour, p10_rally_can: the drops are all the same flat lime teardrop. Vary them from 14 to 36 px, add a 2 px #6FA02A rim, and burst a ring of 3 or 4 small droplets where each one lands.

## Stun: Dawn Kestrel, Glare

| | |
|---|---|
| Verdict | fix |
| Summary | Not judged, because there are no p10_stun_* shots. In _run/p10-play.xml, Part10Stun.Full and Part10Stun.Fast both fail with "Unhandled log message: '[Assert] Invalid AABB inAABB'" from Canvas.SendWillRenderCanvases. A UI Graphic got a NaN or infinite size or position while the effect ran, and the test aborted before its first capture. ShowcaseKindsA.Stun fails the same way. Part10Stash and ShowcaseKindsA.Stash fail with the same error too, so check code both kinds touch. |

Fixes:
1. Part10Stun (both tests): find the NaN that triggers "Invalid AABB". Check every StunSig sprite for a zero life or zero divisor, a zero-length direction passed to Deg or Normalize (StunSig.cs:28 and 603), and the eye finder returning NaN when no eye part is found. Guard with Mathf.Max(0.01f, x) or skip the sprite. Do not hide it with LogAssert.Ignore.
2. Part10Stun.cs: after the fix, keep beam 0.82, hit 0.95 and dazed 1.12 on the cutscene clock, and make sure p10_stun_line is taken while the next-attack line shows the +2 moves.
3. All shots, for the next judge: the beam must run from Dawn's card to the boss eye (Colossus Knot, about (570, 290)). It should be 40 to 60 px wide, with a #FFF3C0 core and #FFC23A edges, alpha blended, never a white bar. The dazed suns must circle the head at radius about 120 and stay above the "Strike on" line (y 692).
4. p10_stun_line: the +2 moves must show on the line itself: a #FFC23A glint sweeping the "in N moves" text for 0.3 s, and the number popping 1.3 to 1. Without that, the stun has no visible payoff.
