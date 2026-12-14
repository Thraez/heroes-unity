# Part 10 judge 3: Revive, Forge, Lastx, SelfShield

Judged from `_run/p10/sheets/` and full-size shots in `_run/p10/shots/` (1080 x 2400, y counted from the top), held to
the part 9 finish in `_run/p9g/sheets/overview.jpg`. Pixel boxes are in the frame of the shot named. Cutscene frames
(no HUD bar at the top) put the card row at y 1840 to 2310; HUD frames (`settle`, `match`, `quench`, `settled`) put it at
y 1840 to 2320 with a narrower board. None ships. SelfShield is closest: the shield art is the best new piece here, but
it sits on the cards it guards. Revive's column needs rebuilding.

## Revive: Brann Ashward, Rekindle

| | |
|---|---|
| Verdict | rework (the column only) |
| Summary | Keep the lantern, the sweep, the amber edge glow on living cards and the green heal numbers; they work in outline. Rebuild the column. It is a stack of flat, alpha-blended orange flame tongues about 240 x 500 px, opaque enough to hide the row 4 and 5 gems. On top sits the fallen hero's portrait as a dark silhouette, which reads as a brown mushroom cloud. The embers are cream teardrops that look like rain. The catch beat barely shows: Wren gets nothing and Thorne gets six cream drips. The lantern ends parked on a board gem, not over Brann's card. |

Rework, column: per fallen card, a soft additive glow column on FxLayer.Impact, Glow texture stretched to 200 x 620 px
with its foot on the card top. Colour #FF7A1E at the base, #FFB347 in the middle, 0 at the top, peak alpha 0.75, up
over 0.25 s, held 0.5 s, out over 0.4 s. Inside it, 40 to 60 additive round embers, 6 to 14 px, #FFD27A core to #FF5A1A,
rising 350 to 600 px with a slight sway, each blinking out on its own. Drop the alpha-blended Tongue stack and the dark
figure. If the "stands up" figure stays, it is the portrait lit warm (#FFC27A tint, additive, alpha 0.5), never charred.

Fixes:
1. p10_revive_column, p10_revive_rise, p10_revive_alone: build the column as above, replacing the Tongue calls (bodySize, sideSize, innerSize, coreSize) and the dark figure (figureAlpha, charred colour) on FxLayer.Impact. Nothing of the column may sit over a card name above alpha 0.3, so the foot glow stops at the card top, y 1850.
2. p10_revive_column, p10_revive_rise: the embers are cream teardrops (about 8 x 16 px, #FFF0C0, point up) and read as rain. Use round soft dots tinted #FFD27A to #FF5A1A, additive, so they glow over the dim board.
3. p10_revive_catch: dead cards barely react. When the sweep crosses a fallen card, put a #FF5A1A coal glow 240 px on the portrait at alpha 0.8 (coalSize, now about 120 px and faint), pulsing twice at 6 Hz like a coal being blown on, plus 8 additive sparks thrown up 80 to 140 px. Every fallen card gets it; Wren gets nothing today.
4. p10_revive_sweep, p10_revive_catch: the beam travels, but it is a beige wedge at about alpha 0.15 that is hard to see on a phone. Raise sweepAlpha and the beam's lantern-end alpha to 0.45, tint #FFB347, and make the card end 220 px wide. Recapture p10_revive_sweep when the beam is over the middle card.
5. p10_revive_sweep, p10_revive_catch: the lantern finishes at about (85, 1610), 120 x 220 px, sitting on the row 5 gem. Move lanternTo so it ends over Brann's card at y 1780, make lanternSize 160 x 280, and add an additive #FFB347 halo 360 px at alpha 0.6 behind it. Capture a frame at the start of the lift (card slide-out, about 0.6 of the shot) so the lift can be judged.
6. p10_revive_column: the flat orange star behind the 416 (about 300 px, alpha blended) runs down through "Team rekindled" at y 465. Shorten the boss tongues (bossTongueLen) so they stop 20 px above the caption, or draw them additive at alpha 0.6.
7. p10_revive_rise: the living cards' amber frames are hard rectangles about 12 px wide. Feather them to 24 px with soft corners, #FFB347 at alpha 0.55, and add three additive #FFD27A motes per card rising 120 px.

## Forge: Garro Sunhammer, Sunforge

| | |
|---|---|
| Verdict | fix |
| Summary | The strike is a big gold moment: the shock dome and the fan of rays are bold enough for a phone, and the rim goes from gold in Rush to orange-red when Rush ends. Three things hurt it. The hammer is not a sun-disc hammer: it is a dark box with an orange top stripe, a beige bottom stripe and a star in the middle, on a thin brown handle, and the box's hard edges still show at the strike. Forge's own match sparks are lost under the shared match rings. The falling sparks are long thin lemon lines that cross the card names. |

Fixes:
1. p10_forge_drop: the hammer head is a flat 340 x 165 px dark rectangle with an orange top band and a beige bottom band (x 370 to 710, y 1310 to 1480). Draw a round sun-disc head on FxLayer.Impact: a 220 px gold disc (#FFC83A rim 18 px, #FFE7A0 face, #B8741A inner ring), eight short rays out to 300 px, alpha blended at 1, plus an additive #FFD27A halo 420 px at alpha 0.5. Handle 26 px wide, #6B3A1A with a #FFC83A cap.
2. p10_forge_strike, p10_forge_dome: the head's rectangle shows at the strike as a hard pale box, x 355 to 715, y 1855 to 2030. Fade the head out over 0.06 s after impact, or use the disc from fix 1, which has no straight edges.
3. p10_forge_drop: the falling sparks are thin lemon streaks (#E8E070, 3 to 4 px, up to 700 px long) that cross the card names down to y 2400. Make them 60 to 140 px long and 6 px thick, #FFB347 to #FF6A1E, additive, and clip them at the board bottom, y 1990.
4. p10_forge_match: the white outline circles round the cleared cells are the shared match juice; Forge's own glow, star and sparks (FxLayer.BoardFx) are faint under them. Make Forge's spark fountain 10 to 14 sparks per cell, 8 to 14 px, #FFE7A0 core to #FF6A1E tail, 300 to 550 px/s, gravity 1200, life 0.35 s, and the cell glow #FF8A2A at alpha 0.7, 200 px.
5. p10_forge_match: the Rush rim is a clean gold frame about 10 px wide with a soft glow, closer to a selection frame than hot metal. Add a 4 px #FFF3C0 inner core line, let the outer glow breathe 0.7 to 1.0 at 2 Hz, and add a 30 px additive #FF8A2A band outside the rim at alpha 0.3.
6. p10_forge_strike, p10_forge_fast_strike: the rays are #F5B800 lemon-gold at high alpha and cover rows 3 to 5 for most of their life. Tint them #FFC24A to #FF8A2A along their length, peak alpha 0.7, and shorten domeRayLife so they are gone by impact + 0.35 s.
7. p10_forge_strike: the card row doubles (names ghost about 6 px apart) and every card border flashes lemon at the strike. If the double image is Forge's own camera kick, cut it; if it is shared screen shake, hand it to the HeroesFx owner. Tint the border flash #FFC83A at alpha 0.6.
8. p10_forge_quench: the steam puffs are small (about 40 px) and grey. Make them 120 to 200 px, #E8EEF5 at alpha 0.5, rising 150 px over 0.8 s from the rim, 6 per side.

## Lastx: Ione Duskward, Night Cut

| | |
|---|---|
| Verdict | fix |
| Summary | The beats are right: the dusk dim lands, the cuts cross the boss in the still frame, the open is violet, and the near-death cast is visibly bigger. The look is not. The still cuts are flat grey-white bands with no sheen. At the open, dozens of straight lavender spikes stick out of the crescents, so it reads as a thorny purple blob; in the near-death shot that blob covers the whole boss panel and the boss is gone. Everything is alpha blended at about #9A6AE0, so it looks like paint, not light. The wound is still at full strength in the settle frame. |

Fixes:
1. p10_lastx_open, p10_lastx_neardeath_open, p10_lastx_full_open: remove the straight Streak rays round the crescents (rayWidth, rayLength, rayLengthGain). They read as a thorn crown, cover the boss, and break the white core into segments every 60 to 80 px where they cross it. If light should spill, use one soft additive Glow along the crescent, 1.6 times its thickness, #7A3CFF at alpha 0.45.
2. p10_lastx_open, p10_lastx_neardeath_open: the wound body is a flat lavender band (alpha about 0.8, alpha blended) up to 120 px thick. Draw the opening as light on FxLayer.Impact: core (woundCore) #F0E6FF 10 px additive at alpha 1, body (woundBody) #9B5CFF additive at alpha 0.7 and 40 px thick, glow (woundGlow) #5A1FCC alpha blended at alpha 0.5 and 110 px thick. The boss must show through the body.
3. p10_lastx_still: the cuts are flat #C8C8D8 bands about 28 px thick with no edge light. Give each a silver look: #FFFFFF 4 px leading edge, #B8C4E0 body, additive #D8E4FF glow 30 px at alpha 0.4, and a glint that runs along the crescent in 0.15 s.
4. p10_lastx_neardeath_open: at x4.4 four or more full-width crescents stack from y 170 to 640 and the boss vanishes. Cap it at three cuts, length at 980 px (bladeLengthGain), and space the cuts 70 px or more apart so the boss face (x 470 to 620, y 230 to 360) shows between them.
5. p10_lastx_settle: the violet crescents are still at full alpha here, over the captions at y 640 to 720. Fade the wound to 0 by impact + 0.9 s (EndFade).
6. p10_lastx_settle: "+55% for lost health", "NIGHT CUT x3.1" and "Strike on Ione in 5 moves" stack on each other at y 640 to 720. The first and last come from HeroesGame.Hud.cs, not LastxSig: hand to the HUD owner to hold the countdown line until the cut caption has gone, or move the caption up 60 px.
7. p10_lastx_still: the dim is a flat purple-grey wash over the whole screen at about alpha 0.55, cards included (FxLayer.CineBack). Use a vertical gradient: #120A2A at alpha 0.6 over the boss panel, falling to alpha 0.35 over the cards, so the names stay readable.

## SelfShield: Orrin Stonevow, Bulwark

| | |
|---|---|
| Verdict | fix |
| Summary | The tower shield is strong: sandstone face, gold sun boss, glowing cracks. It reads Sun and "shield" at a glance in the fall frame, and the gold guard arcs to Thorne and Wren are clear. But the shield lands on Orrin's card at about 275 x 330 px and covers his portrait, and in the settled frame shield and slabs run off the bottom of the screen. The slabs cover the neighbours' portraits and ability names ("Ba ard", "E e"), and the "Shield 8" label is half hidden. The slabs are flat beige cut-outs with square stair-step tops and thin lemon crack lines (#FFE040), not glowing gold. |

Fixes:
1. p10_selfshield_wall (cutscene frame): the shield covers Orrin's portrait, x 630 to 905, y 2000 to 2340. Land it smaller, 200 x 240 px, centred on the card's lower third at y 2200, and fade it to alpha 0.35 by impact + 1.0 s so the portrait shows while the shield holds.
2. p10_selfshield_settled (HUD frame): shield and slabs reach y 2400, past the card bottom at y 2320, and the shield top covers the "Shield 8" label at y 2070. Keep everything above y 2310 and draw the shield below the Numbers layer.
3. p10_selfshield_wall, p10_selfshield_settled: the slabs, about 100 x 200 px each, cover Thorne's and Wren's portraits and the words Bark Ward and Eclipse. Keep them inside Orrin's card, at most 60 px past its sides, 90 to 140 px tall.
4. p10_selfshield_wall: the slab tops are square stair steps with hard edges. Give them broken irregular tops (3 to 5 points), a 6 px #8A6A3A rim, and a soft 20 px shadow under each at alpha 0.4.
5. p10_selfshield_wall, p10_selfshield_noplate_wall: the crack lines are thin lemon and look drawn on. Make them #FFB830 core, 4 px, with an additive #FF9A1A glow 14 px wide at alpha 0.6, pulsing once at the slam.
6. p10_selfshield_noplate_wall: without the plate the shield is a flat beige panel with thin lemon rays and reads as a gravestone. Add a 12 px #C8901E rim, a radial shade from #E8C890 at the centre to #A07840 at the edge, and the cracks from fix 5.
7. p10_selfshield_slam: the shield meets the card with nothing at its foot. Add a dust ring there on FxLayer.Impact: a 280 x 80 px ellipse, #D8B880 at alpha 0.6, spreading to 420 px over 0.3 s, and a 6 px card shake for 0.12 s.
8. p10_selfshield_settled: the guard arcs sit at y 1750 to 1830 over the board's bottom row and read as two basket handles. Run them lower, between the card tops at y 1850 to 1870, as a 6 px #FFC83A arc with an additive #FFD27A glow 16 px at alpha 0.5 and a small chevron at each neighbour's end.
