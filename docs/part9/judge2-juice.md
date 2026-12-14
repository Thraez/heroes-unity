# Part 9 judge, round 2: juice tracks J1, J2, J3

Judged from `_run/p9f/sheets/p9_j*.jpg`, all full-size `p9_j1_*` (8), `p9_j2_*` (6) and `p9_j3_*` (6) shots in
`_run/p9f/shots/`, the eight `menu-*` shots, and side-by-side crops against the round 1 shots in `_run/p9/shots/`.
Canvas is 1080 x 2400, y counted from the top of the screenshot unless a fix says play px.

Note for the master: in `_run/p9f/workflow-results.json` the fixer entries are not in H1..J3 order. J1 is entry 10,
J2 is entry 6, J3 is entry 9.

## J1: board feedback

| | |
|---|---|
| Verdict | fix |
| Round 1 fixes | 2, 3 (partly), 4 (partly) and 5 show. 1, 6, 7 and 8 do not show on screen, though the tuning values are in the assets. |
| Summary | The chips now read as gem pieces in the gem's colour (cyan Tide shards in p9_j1_five_f04 and prism_f15), and the board clear finally shows a rainbow of green, cyan and gold cells. The main complaint is unchanged: every popped gem is still a flat white disc, and the prism rays are still white bars. The cause is the draw mode, not the numbers. `BoardLook.Pop` draws the flash with `FxMat.Silhouette(flashBright + heat, true)`, additive over the gem. `BoardLook.Ray` draws the rays with `FxMat.Add`. Pale Tide glow added on a blue gem gives white whatever the tint. The new special is still invisible in gather, slam and slam2, the failed swap shows no red and is still not called by the game, and BOARD CLEAR is a dim, see-through gold with no edge. |

Fixes, most important first:

1. p9_j1_five_f04, prism_f15, blast_f10: the pop ghosts are still white discs (five_f04 row at y 1500, prism_f15 the six Tide cells). In `BoardLook.Pop`, draw the flash silhouette alpha-blended (`FxMat.Silhouette(1, false)`) in `HeroesPalette.Core(c)`, peak alpha 0.55, and keep `flashBright + heat` only for chain 4+ and the 5-match outline. Also take the swelling copy's alpha to 0.7 at its peak. Then a Tide pop reads blue, Ember orange.
2. p9_j1_prism_f15: the six rays are 30 px white bars. In `BoardLook.Ray`, draw the body alpha-blended in the gem's Core colour at alpha 0.85, 26 px wide, and keep only the 8 px core additive at bright 1.4. The prism's own central glow and flare are `Color.white` at `b2GlowBright`: tint them with the eaten colour's Glow at bright 1.2.
3. p9_j1_gather, slam, slam2: the newborn special cannot be seen in any of the three. The centre cell is a 220 px white glow with the special under the pop ghost. Skip the pop ghost and glow on the cell where the special is born, and draw the special one sort step above the board effects layer during the gather and slam. Gather glow (`gatherGlowTo` 380) in the special's colour at bright 1.0, not white.
4. p9_j1_swapfail_f05: no red shows; the blue gem slides onto the red gem at (190, 900) with a faint white glow. Draw the bump glow alpha-blended, (1, 0.3, 0.25) at alpha 0.7, 200 px, centred between the two cells, plus a 6 px red ring 120 to 200 px over 0.2 s. Wire it: `HeroesGame.Input.cs:91` still calls only `Banner`. That line is J3's file; see J3 fix 8.
5. p9_j1_clear_f19: BOARD CLEAR is a pale, half-transparent gold over a white centre, and "Prism + prism!" still shows behind the top row (from `HeroesGame.Hud.cs:231`). Draw BOARD CLEAR at full alpha, (1, 0.82, 0.25), with a real 8 px dark edge (0.1, 0.05, 0.02) as 8 offset copies if the TMP outline stays thin, and a dark plate (0, 0, 0, 0.45) 900 x 150 behind it. Drop the board-centre white glow from 2.4 to 1.0 bright and 600 px.
6. p9_j1_clear_f19: three white rings reach 1100 px across, over the boss panel, through every hero name and off both screen sides. Cap the board clear rings at 560 px radius (the board's half-diagonal), tint them gold (1, 0.82, 0.3) at alpha 0.5, 10 px.
7. p9_j1_blast_f10: the blast row is still a thin white line with no warm band, and "Blast!" (y 1380) is a pale label half under the ghost of the cell above. Draw the band alpha-blended at (1, 0.6, 0.25), alpha 0.6, 110 px tall across the whole row and column. Move the label to the Numbers layer at 64 px, gold with a dark edge like the x3 tag, at origin + 170 px.
8. p9_j1_five_f04: the x3 tag is gold now but thin, see-through and sits on the purple gem above (y 1395). Draw it at full alpha with an 8-copy 4 px dark edge, and lift it to cell top + 40 px so it clears the ghost and the gem above.

## J2: director and numbers

| | |
|---|---|
| Verdict | fix |
| Round 1 fixes | 1, 2, 4 (position), 5, 6, 7 and 8 landed. 3 and the colour half of 4 did not read on screen. |
| Summary | The match orbs now say whose match it is: green Thorne orbs with trails rise from the cells (p9_j2_orbs_f07), the landing puts a 10 px green frame and a soft green flare on Thorne's portrait only (orbs_f23), and the chain burst sits in the board's top row, clear of the telegraph. Cracks are dark and below the hp bar, "blocked" sits above its hexagon, DOWN fits its card. What still fails: the bolt to the boss is a 6 px faint line with no impact, the chain rays are cream not orange and cover their own text, and a hit card goes pink from top to bottom so its name and hp vanish (Wren and Thorne in cards_f04; this was already so in round 1). |

Fixes, most important first:

1. p9_j2_orbs_f30: the bolt to the boss is a 6 px pale green line from (550, 1610) to (555, 600), with a 10 px head; nobody would see it. Make the head a 60 px Core-colour orb with a 120 px halo at alpha 0.5, the trail 28 px at alpha 0.8 above the board (0.5 over it), and add an impact at the boss: a 240 px hero-colour glow at bright 1.2 and a 10 px ring 60 to 220 px over 0.25 s.
2. p9_j2_cards_f04: the hit tint covers the whole card in pink at about 0.5, so "Wren Gloamweaver", "125/125" and Thorne's portrait fade out. Limit the hit flash to the portrait rect (176 x 186 at card centre + (0, -48)) at alpha 0.3, and add a 6 px red (1, 0.3, 0.3) border at alpha 0.9 for 0.15 s instead of the full-card wash.
3. p9_j2_chain_f06: the rays are cream (1, 0.9, 0.6) on screen, not orange, and they cross "CHAIN x6" so the text reads as orange on gold. Draw the rays alpha-blended (1, 0.5, 0.15) at alpha 0.9 behind the text, cap them at 200 px, and give the text a 5 px dark edge and full alpha. The right-hand ray reaches x 1080: move the centre to x 820.
4. p9_j2_orbs_f07: the gather point is a 300 px white glow at (230, 1380) that drowns the orbs and two gems. Tint it with the hero Core at bright 1.2, 180 px.
5. p9_j2_cards_f04: "-18" lands on Thorne's name (y 1830). Hero damage numbers should sit in the board's bottom margin: number baseline at card top - 30 px (y 1810), and the chevron with it.
6. p9_j2_numbers_f18: "blocked" (y 1767) has no visible dark edge and sits on the bottom-row gem. Raise its outline to an 8-copy 3 px dark edge, as J3 did for READY.
7. p9_j2_orbs_f23: 12 to 16 loose green triangles still land on Mirel's and Vessa's cards from the landing. Spawn landing sparks only inside the target card's rect, 6 of them, 12 px.
8. p9_j2_cards_f04: "bar -0.4" and "bar -1.2" sit across the bottom edge of the hit cards in pale orange. Show the charge loss as "-0.4" in 34 px with a dark edge, inside the card above the ability name (card bottom - 90 px), or drop it below 0.5.

## J3: HUD and menus

| | |
|---|---|
| Verdict | fix |
| Round 1 fixes | 1 (partly), 2, 3, 4, 5, 6, 7 (partly) and 8 (partly) landed. |
| Summary | READY now reads at a glance: big, in the hero colour, dark edge, over the bar (p9_j3_ready_rim). The pulse rings stay on screen with the edge cards growing inward, hero hp bars show a cream lagging segment, the results screen lost the doubled "Stars 2 of 3" line, and the Settings switches are proper pills. Still weak: the boss bar flash makes the name and hp white on pale pink, hero hp numbers turn pink on the cream ghost ("64/115", "140/200" unreadable), the ready rim is wider and taller than the card and cuts through Thorne's and Wren's names, the star rays are a faint gleam, and the team pick list still stops mid-line with a hard cut. |

Fixes, most important first:

1. p9_j3_hit_bars: hero hp text goes pink on the cream ghost ("64/115" on Vessa, "140/200" on Thorne); it cannot be read. Keep the hp text white with a 3 px dark edge at all times, drawn above the ghost and flash. Ghost colour (1, 0.85, 0.6) is right, but at alpha 0.8 so the drained part still looks like a bar.
2. p9_j3_hit_bars: the boss bar fill reads pale pink (about (0.9, 0.55, 0.55)) under white text; "The Hollow Colossus 6192 / 7200" has very low contrast, and "7200" over the white ghost is lost. Flash alpha 0.45 to 0.25, ghost (1, 0.85, 0.6) at 0.8 not white, and raise `bossTextOutline` 0.5 to an 8-copy 3 px dark edge (the 0.5 SDF outline does not show).
3. p9_j3_ready_rim: Sola's ready rim is a 210 x 500 px rounded rect from x 598 to 880, reaching 40 px below the card, and its line cuts "Mossback" and "Gloamweaver". Inset it to the card rect + 4 px on each side (198 x 484), 6 px, alpha 0.9, and grow the pulse inward or to at most + 8 px.
4. p9_j3_results_star: the ray burst behind star 1 is a faint 4-point gleam about 20 px past the star tips, and star 2 has none. Rays at alpha 1, `starRayScale` 2.6 (tips about 195 px from centre), 8 rays not 4, plus a 220 px gold glow at alpha 0.5 behind each star as it lands. Star 2 at 1.5x overlaps "Score 3781": cap the stamp at 1.3x.
5. menu-2-team-pick: "Feat: Win without this hero falling" is still cut in half by a hard edge above "Team power 10"; the 40 px fade does not show. Check that the fade Image sits above the viewport content (last sibling of the viewport's parent, not inside the masked content), 60 px, from panel colour alpha 0 to 1.
6. p9_j3_card_pulse: Thorne at 7% covers the right end of "Mirel Tidecall" (the l at x 432), and the 5+ ring of Vessa covers Mirel's left edge. Cap the middle cards at 5% and the rings at + 12 px past the card.
7. p9_j3_results_done, menu-8-results: the stats block below the boss art is left-aligned while everything above it is centred, and the criteria line "win, no hero down, 290 moves or fewer" floats as a lowercase fragment. Centre the stats block, and prefix the criteria line "3 stars: " in the gold of the stars.
8. Cross-track wiring from J1: `HeroesGame.Input.cs:91` should call `Director.Board.SwapFail(a, b)` before the "No match there" banner, and `HeroesGame.Hud.cs:231` should skip the "fusion" stamp when `what` starts with "Prism + prism", because BOARD CLEAR replaces it.

## Got worse than round 1

Nothing got worse. The J2 pink card wash and the "-18" on Thorne's name were already in the round 1 shot; round 1
missed them. The J1 white pops look the same as before, so the round 1 tuning changes did not reach the screen: the
additive draw modes named in J1 fixes 1 and 2 are the cause.
