# Part 9 judge: juice tracks J1, J2, J3

Judged from `_run/p9/sheets/p9_j*.jpg`, the `ba_board_*` pairs and the full-size shots in `_run/p9/shots/` (all six
J1 shots, all six J2 shots, all six J3 shots, the nine `menu-*` shots, cropped where detail mattered). Canvas is
1080 x 2400.

Note for the master: the order of `_run/p9/workflow-results.json` is not H1..J3. J1 is entry 8, J2 is entry 9, J3 is
entry 7.

## J1: board feedback

| | |
|---|---|
| Verdict | fix |
| Summary | The landing squash reads well (p9_j1_slam: whole columns land flat and wide), and prism rays as held lines from the prism to each gem are a clear step up. Everything else turns into white. Every popped gem becomes a flat white disc, so a five match has no colour, the chips are small white or grey triangles, the "x3" tag is white on white, and the board clear is a white sheet where no rainbow wave shows. The slam shot was taken before the special was born, so the gather and slam cannot be judged, and the failed swap barely reads and is not wired into the game. |

Fixes, most important first:

1. p9_j1_five_f04, p9_j1_prism_f15, ba_board_match: popped gems go pure white and lose their colour. `BoardFxTuning.popWhite` 0.6 to 0.25; `BoardLookTuning.flashWhite` 0.25 to 0.1, `flashHeat` 0.6 to 0.35, `flashBright` 2 to 1.3. Only the 5-match outline and chain 4+ should go near white.
2. p9_j1_five_f04, p9_j1_blast_f10: the chips read as 10 to 15 px white or grey triangles, not gem pieces. Tint each chip with its gem's full colour and drop `shardBright` from 1.8 to 1.2 so additive does not blow it to white. Raise `shardSizeMin`/`shardSizeMax` from 14/30 to 22/44 px, and draw chips above the pop ghost.
3. p9_j1_clear_f19: the whole board is white and the rainbow wave does not show. `b4CellAlpha` 0.6 to 0.45, `b4CellBright` 2 to 1.2, `b4CellSat` 0.2 to 0.6. Replace the stacked "Prism! Prism! Board clear!" labels, unreadable on white, with one "BOARD CLEAR" at 96 px, gold (1, 0.85, 0.3), with a 6 px dark outline on the Numbers layer at the board centre.
4. p9_j1_five_f04: the "x3" tag sits inside the white ghost and cannot be read. Set `tagSize` 46 to 64 and `tagLift` 30 to 110 so it clears the cell. Colour it gold (1, 0.85, 0.3) with a 5 px dark outline.
5. p9_j1_slam: taken while the five-match ghosts still fill row 3. The new prism, its gather motes and the slam are not in the frame. Retake at the first frame where the special's scale is above 1.05 (about 0.12 s after its fall event). Add one shot mid-gather with the motes halfway, so `gatherMoteWidth` 84 and `gatherGlowTo` 380 can be judged.
6. p9_j1_swapfail_f05: the gems move 40 px, there is no squash to see, and the bump glow is white, not red. `failLunge` 0.2 to 0.28 (56 px), `failSquash` 0.14 to 0.22, `failGlowBright` 2.4 to 1.4 so the red (1, 0.42, 0.38) survives, `failGlowSize` 200 to 260. Wire it in: `BoardFx.SwapFail` is never called. J3's `HeroesGame.Input.cs` needs `Director.Board.SwapFail(a, b)` on a refused swap (worker's note: near line 91).
7. p9_j1_blast_f10: the row and column beams are thin white lines, the soft bands are not visible, and the ring covers the "Blast!" label. `b1Beam` 74 to 110, `b1BandAlpha` 0.6 to 0.8 tinted with `blastGlow` (1, 0.8, 0.5). Lift the label 120 px above the origin cell.
8. p9_j1_prism_f15: the rays are white. Tint each ray with the colour it is taking (Tide blue here), `rayBright` 2.8 to 1.6, `rayCoreBright` 3.6 to 2.4, so a prism says which colour it ate.

## J2: director and numbers

| | |
|---|---|
| Verdict | fix |
| Summary | The hero damage numbers are the best part. The red chevron, the hexagon shield badge, "0 blocked" and the large mega number read at a glance, and the card shove, tilt and crack sell hit weight (p9_j2_cards_f04). The match orb path is white from end to end: the gathered orb, the flare on the card and the bolt to the boss carry no hero colour, so the player cannot tell whose match fed whom. Placement also needs work. The chain burst covers the boss telegraph, "blocked" sits on Mirel's name, DOWN runs into the next card, and loose green sparks spray over every card. |

Fixes, most important first:

1. p9_j2_orbs_f07: the five orbs and the 150 px gathered orb are white blobs that merge with the white pop ghosts. Colour the orb body with the hero colour (Thorne green, about (0.35, 0.8, 0.4)) and keep the white core to 30% of its width. Bright about 1.4 so the hue survives additive.
2. p9_j2_orbs_f23: the landing flare washes the whole Thorne card, portrait and name, to pale grey, and the "hero colour" outline reads white. Flare alpha 0.6 to 0.35, clipped to the portrait rect. Outline in the hero colour at full saturation, 10 px.
3. p9_j2_orbs_f29: the bolt to the boss is a 40 px white column through the whole board. Tint it with the hero colour, width 28 px, alpha 0.5 where it crosses the board and full above it.
4. p9_j2_chain_f06: the CHAIN x6 burst is centred near (830, 760). Its rays cover the boss panel and cut through "Strike on Mirel in 5 moves", and the rays are white, not the orange the notes promise. Move the counter into the board's top-right at about (860, 900), cap ray length at 260 px, and colour the rays (1, 0.55, 0.2).
5. p9_j2_numbers_f18: "blocked" under the 0 hexagon lands on "Mirel Tidecall" (y about 1890) and both texts are lost. Put the word above the hexagon at y about 1770, 30 px, with a 4 px dark outline.
6. p9_j2_numbers_f18: DOWN spans x 615 to 865, over the Thorne and Sola card tops, and touches slot 4's -96. Size it to 64 px and centre it on its own card (x 740, y 1800).
7. p9_j2_numbers_f18, p9_j2_cards_f04: green and yellow 20 to 30 px triangle sparks scatter over all five cards and off the right edge, and the Thorne name is hidden under them. Find the emitter (the hit or shield-hex sparks), keep the sparks inside the hit card's rect, cut the count in half and the size to 16 px.
8. p9_j2_cards_f04: the heavy-hit cracks are white 4 px wires running through Wren's name and hp. Start them below the hp bar (card top + 180 px), with a dark core (0.15, 0.1, 0.1) and a 1 px light edge at 0.7, so they read as cracks.

## J3: HUD and menus

| | |
|---|---|
| Verdict | fix |
| Summary | The menus at rest look finished. The results screen is the clear win: two gold stars, an outline star and a big "Score 4321" turn a text block into a reward. The card pulse rings and the ready rim read as hero colour. The fight HUD effects hurt reading. The boss bar flash washes out the name and hp, the full charge bar turns into a blank pale block, READY is pale and half off the bar, and the 5-match pulse pushes Wren's ring off screen. Two shots were taken at the wrong moment. |

Fixes, most important first:

1. p9_j3_hit_bars: the boss bar flash (0.8) turns the whole bar pale pink with white text, and "The Hollow Colossus 6192 / 7200" cannot be read. Flash only the fill, under the text, at 0.45. Keep the name and numbers, with their outline, above the flash.
2. p9_j3_ready_rim: the full charge bars on Mirel and Sola are flat pale grey blocks with no "16/16". The shine covers the fill. Make the shine a 40 px band at 0.5 alpha that runs along the bar, and keep the hero-colour fill and the text above it.
3. p9_j3_ready_rim: READY on Sola sits at x 720 to 840, half over the bar and the card edge, pale and clipped. Centre it on the card over the charge bar, 40 px, hero colour with a 4 px dark outline. Clamp the pop scale so it never gets wider than the card (190 px).
4. p9_j3_card_pulse: at 13% plus a 46 px ring, Wren's ring is cut by the screen edge at x 1080, and Thorne's grown card covers Sola's name. Scale 6/9/13% to 5/7/10%, ring end 46 to 30 px, and pivot the two edge cards on their outer edge so they grow inward.
5. p9_j3_card_pulse: the 5+ white flash at 0.55 makes Wren's portrait and name grey. Use 0.35 over 0.12 s.
6. p9_j3_hit_bars: the white fill flash hides the lagging pale bar, so no drain shows on either card. Flash 0.16 to 0.08 s. Ghost colour (1, 0.85, 0.6) at full alpha. Retake the shot at frame 12, when the ghost segment is clear.
7. p9_j3_results_star: taken after both stars had settled and the score had reached 4218 of 4321 (98%), so the stamp and rays are not shown. Retake about 0.40 s after the stars start (second star at 1.3 to 1.6x). The ray burst is faint: gold (1, 0.85, 0.35), 140 px rays, alpha 0.8.
8. menu-8-results and p9_j3_results_done say stars and "new best" twice: the star row plus "Score N new best", then "Stars 2 of 3 new best". Drop the "Stars 2 of 3" line and keep its criteria line under the score. Also, menu-2-team-pick and menu-4-lab cut text mid-line at the bottom of the scroll view ("Feat: Win without...", "Next gem preview"). Add a 40 px fade at the bottom of the viewport. The Settings switches stretch to row height (about 150 x 140 px, near square). That predates part 9 but looks unfinished: fix the switch at 60 px high.

Nothing got worse than before in the before and after pairs. The white-out on pops and the white bolts were already there in the "before" frames; J1 and J2 added more white on top rather than adding colour.
