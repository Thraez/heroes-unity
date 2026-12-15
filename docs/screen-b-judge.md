# Fight screen B, judged against the mockup (15 Dec)

Shots: `_run/scrb/shots/scrb_*` (all 56 viewed at full size or as full-width top crops), `_run/scrb/abilities.jpg`, and
p10/p9 shots `p10_forge_dome`, `p10_selfshield_redirect`, `p10_revive_rise`, `p10_stun_beam`, `p10_siphon_jet`,
`p10_rally_pour`, `p10_burn_strike`, `p10_nukex_heal`, plus `scrb_09_strike_*`, `scrb_09_sweep_*` and `scrb_10_cast_*`.
Target: `docs/mockups/png/b-heroes-on-stage*.png`, `d-spotlight.png` for the Rush box. Canvas y below is from the bottom
(HeroStageTuning convention); screen y is from the top (shot pixels). Screen y = 2400 - canvas y.

## Verdict

The bones of layout B are there: heroes stand above their columns behind a ledge, the strip under each has gem, name,
hp, segments and ability name, the new font is in, the boss plate, stage pill, daze meter, dazed tag, trait text and
ability bar all exist. It is not shippable yet, for three reasons.

1. **The heroes hide each other.** Each hips-up figure is laid out about 372 px wide on a 200 px column. Thorne's
   raised fist covers most of Mirel, so the strike target (Mirel in nearly every shot) cannot be seen, and her red ring
   sits on Thorne's arm (`scrb_01_idle`, `scrb_04_targeted`).
2. **The effects still aim at the old card row and draw card boxes.** The Colossus fist lands on Vessa's strip and then
   runs down the board to row 4 (`scrb_09_strike_2`, `_3`); the sweep cracks the bottom board row and puts a SWEEP label
   on the ability bar (`scrb_09_sweep_4`); Bark Ward's roots run from below the screen up through the board
   (`scrb_10_cast_b`); the Forge dome and Bulwark plaque sit on the board (`p10_forge_dome`, `p10_selfshield_redirect`).
   Hits, heals and shields draw 192 x 470 rectangles over the figures (`scrb_09_hit_a`, `scrb_10_cast_c`,
   `p10_revive_rise`, `p10_nukex_heal`). Damage numbers float 200 px above the heads (`scrb_09_strike_3`, `sweep_4`).
3. **The old boss-side markers were never removed.** Corner brackets, a purple wash rectangle and a "STRIKE" / "NEXT
   STRIKE" pill still mark the target, on top of the new ring and bubble. The pill covers the hp bar, segments and
   ability name (`scrb_01_idle`, `scrb_09_strike_0`). Rush shows twice: the D-style box in the intent chip and a second
   bar under the board (`scrb_08_rush`).

Also: the boss painting stops at screen y about 750 and 40 px short of each side, so a downed hero leaves a dark hole
(`scrb_05_downed`); the cutscene draws the old flat red boss bar over the new plate (`p10_selfshield_redirect`,
`p10_forge_dome`, `scrb_10_cast_b`); the daze stars are clipped by the daze bar (`scrb_boss_dazed`,
`scrb_boss_veil-tyrant_dazed`). Every shot reads darker and greyer than the mockup; check whether that is the capture or
a post effect before tuning colours.

## The owner's feedback, line by line

| Owner said | Answered? |
|---|---|
| UI down here looks meh, coloured bars feel cheap | Partly. Strips, framed hp bars and the ability bar are better. The STRIKE pill and brackets clutter the strip, and empty segments are near invisible. |
| The squares, I don't know what they mean | Yes. Rarity pips are gone. |
| The font feels off | Yes. Alegreya Sans everywhere on the fight screen. |
| The hp is hard to read | Hero hp yes (32 px, outlined). Boss hp no: "7,200" is small, "/ 7,200" about 18 px, and it sits on the bar rim. |
| Charge counter, maybe segments | Partly. Segments exist (2 charge each) but are 14 px tall, the unlit ones are #2a2833 on dark stone, and the STRIKE pill covers them. |
| Ability name doesn't say what it does | Yes for one hero at a time: the ability bar spells it out (ready hero, or tapped hero). Long text wraps to 3 lines and nearly hits the frame (`scrb_09_sweep_4`). |
| Cool abilities nice, some worse quality | Worse now: many effects land on the board or draw card boxes (list below). |
| All heroes should do decent damage | Rules, not this screen (rules round 1). |
| The bobbing feels off | Replaced by a 1.5 %, 3.6 s breathe. Stills can't show motion; check in play. |
| Heroes above the board, no background, UI below them, standing sprites, boss attacks them | Layout yes. Boss attacks no: the strike lands on the board, the sweep on the old card row, numbers above the heads. Figures overlap so badly that the target is hidden. |
| The boss looks static | Partly. A weight shift every 3.5 to 6.5 s; idle_a and idle_b differ by a few px only. |
| "Grove, boss 1 of 3" reads poorly; Spike doesn't say what it does | Yes. "GROVE BOSS weak to Ember" pill; Spike chip says "Clear it in 3 moves or the hero in its column takes a 1.5x strike". |
| Health and crack bar cheap, maybe a daze | Yes. Gold daze meter, DAZED tag, desaturated boss. Stars clipped. |
| Stacked specials one at a time | Rules. |
| Lio's ability | Rules / abilities. |
| Bosses should do more on the board, act more often | Rules. |
| Yellow free moves: clear what and how long, longer, timer pauses in animations | Mostly. The Rush box has a countdown ring and "Paused while gems fall". It shows twice, its text is 21 px and wraps an orphan "moves". Longer duration is rules. |
| All hero abilities readable | Mostly, through the ability bar; its text may shrink to 17 px. |
| Later: heroes on stage, upper body images | Yes, but see overlap. |

## Fix list, heroes side

(HeroStage.cs, HeroStageTuning.cs, HeroesGame.Hud.cs, Screens/, UiTheme.)

1. **Figures overlap and hide the target.** `HeroStage.cs` `FitFigure`, artFigure branch: after `w = h * aspect`, add
   `if (w > k.figureMaxWidth) { w = k.figureMaxWidth; h = w / aspect; }` and anchor the figure bottom on the hip line
   (pivot (0.5, 0), anchoredPosition (0, 0)) so a shrunk figure still meets the ledge. New tuning `figureMaxWidth = 250`;
   `clipWidth` 380 to 250. Shots: `scrb_01_idle` (Mirel behind Thorne's fist), `scrb_04_targeted`.
2. **Bring the target and the ready hero to the front.** `RefreshHero`: when `strike != null` or `ready`, set that
   hero's `root` sibling index to just under the ledge (last of the five hero roots); otherwise restore slot order.
   Shot: `scrb_03_ready` (Thorne ready, Mirel targeted, both covered).
3. **Head line follows the smaller figures.** `HeroStageTuning`: `headLine` 1744 to 1640, `bodySize` (192, 330) to
   (192, 258), `clipAbove` 140 to 100. Bubbles and every effect anchor move with it through FightLayout.
4. **Bubbles overlap each other and run off screen.** `BubbleAt`: clamp width to 196 (was 90..340); allow 2 lines
   (`textWrappingMode = Normal`, height 72 when wrapped, 52 otherwise); `fontSizeMin` 18 to 28, `bubble.y` 30 to 28;
   clamp the bubble's screen x so it stays inside 12..1068. Shots: `scrb_07b_ready_no_tapfire` ("Fires on your next
   match" over "Strike in 2"), `scrb_09_strike_0` ("Strike next move" cut at the left edge), `scrb_06_silenced`.
5. **Bubble colours.** `bubbleReady` #1f6b38 to the hero's element colour (Grove #62d474, Ember #ff7a52, Tide #52aaff,
   Sun #f4cc52, Dusk #b08cff) with text #0d1a10; `bubbleTarget` #7a1414 to #8e1c18 with a 3 px #ffb0a6 rim (mockup
   `.bubble`). Shot: `scrb_03_ready` (dark READY bubble).
6. **Ready glow is a white blob.** `RefreshHero` glow: replace the radial glow with the figure silhouette tinted the
   element colour: a copy of `v.figure` with `FxMat.Silhouette`, scale 1.06, alpha 0.6 + 0.25 sin(5 t). Shot:
   `scrb_05_downed` (white haze between Thorne and Sola).
7. **Empty segments invisible.** `HeroStageTuning`: `segRow` (1278, 14, 4) to (1276, 18, 4); `segOff` #2a2833 to
   #46435a. Shots: `scrb_01_idle`, `scrb_06_silenced`.
8. **Strip text under 28 px.** `hpFontSmallShare` 0.66 to 0.875 (max hp 21 to 28 px); `abilityRow` to (1238, 34, 28)
   and `v.ability.fontSizeMin` 18 to 28; `v.name.fontSizeMin` 20 to 28. Shot: `scrb_01_idle` ("/115", ability names).
9. **Shield "+65" overlaps names and is about 22 px.** `RefreshHero`: drop the floating `shieldT` beside the name;
   append the shield to the hp text as `<color=#bfe6ff>+65</color>` at 28 px and keep the 7 px `hpShield` sliver.
   Shots: `scrb_10_cast_c` ("Thorne+65"), `scrb_06_silenced` ("+40" on Vessa).
10. **Rush shows twice.** `BuildRushBar` / `RefreshRushBar`: keep the root hidden in layout B; the boss plate owns the
    Rush box (boss item 3). Shot: `scrb_08_rush`.
11. **Board rim during Rush is pale blue.** Board frame rim while `g.rush > 0`: #f4cc52, 4 px, outer glow 40 px at alpha
    0.5 (mockup `.board.rushing`), not `rushFrozen` #bfe6ff. Shot: `scrb_08_rush`.
12. **Ability bar text too small and nearly cut.** With the Rush bar gone: `abilityRect` (22, 12, 1036, 122) to
    (22, 12, 1036, 190); `abilityTextFont` 27 and `fontSizeMin` 17 both to 28; `abilityWhoFont` 26 to 28. Shot:
    `scrb_09_sweep_4` (Quickstep text on 3 lines touching the frame).
13. **Downed hero reads as a hole.** `downTint` (0.32, 0.30, 0.36) to (0.55, 0.55, 0.60, 0.85). Shot: `scrb_05_downed`.
14. **Pause button.** `UiTheme` `pauseButtonSize` to (64, 64), `pauseButton` fill #151a2a with a 2 px #e9c877 rim at
    alpha 0.35, glyph 30 px; `pauseButtonPos` so it sits at screen x 980..1044, y 16..80. Shot:
    `scrb_11_tutorial_first` (150 x 115 blue box).

## Fix list, boss side

(BossPlate.cs, Boss/, Abilities/, Cutscene.cs, DamageNumbers.cs, HeroesFx.cs, BoardFx.cs and their tunings.)

1. **Old target markers on top of the new ones.** `Boss/BossStage.cs` `UpdateMarker` and `DropBrackets`: in layout B
   do not draw the corner brackets, the wash rectangle, the target chip ("STRIKE" / "NEXT STRIKE"), the whole-row
   sweep bracket or its row label. Keep the aim line, ending at `HeroesFx.CardHead(target)`. Shots: `scrb_01_idle`
   (brackets, pill over Mirel's strip), `scrb_04_targeted` (purple wash), `scrb_09_strike_0` (pill over "Kiln Burst"),
   `scrb_09_sweep_4` (brackets and SWEEP on the ability bar). `BossStageTuning.aimFullBelowY` 592 to 2000;
   `guardChipY` 520 to 1660.
2. **Boss painting doesn't fill the scene.** `Colossus.BuildBg`, and the same in CinderSwarm, RimeWarden, VeilTyrant:
   `bgSize` (1000, 700) to (1080, 1000), positioned so its bottom edge is canvas 1402 and its top 2402; add the mockup
   shade (alpha 0.85 at the top to 0 at 26 %, 0 at 80 % to 0.9 at the bottom, #080a14). Shot: `scrb_05_downed`.
3. **Rush box (D style).** `BossPlate.cs` rush build (`plRush`, about line 170): full width x 36..1044, screen y
   420..546 (canvas 1854..1980), shown only during Rush; intent chip shows the normal next attack. Ring 100 px;
   `rushTitleFont` 27 to 34, `rushTextFont` 21 to 28 and every `fontSizeMin` (16, 15, 14) to 28; text on one line,
   "Free swaps until the ring runs out, paused while gems fall", then "Then: strike on Mirel in 5 moves" on line 2.
   Move the dazed tag to screen y 560 while Rush shows. Shots: `scrb_08_rush`, `scrb_boss_rush_full` ("moves" orphan,
   21 px).
4. **Boss hp numbers small and on the bar rim.** BossPlate hp row: turn off auto size so `hpFont` 38 and `hpSmallFont`
   26 to 28 apply; baseline 10 px above the bar top (screen y 124 for a bar at 136). Shot: `scrb_boss_plate_100`.
5. **Daze label under 28 px.** `dazeFont` 25 to 28 and the "0%" / "2 moves" part to 28. Shot: `scrb_boss_daze_half`.
6. **Trait text shrinks to 17 px.** `boxBodyFontMin` 17 to 28 and `boxSize` (340, 142) to (340, 170); if Shell text
   still doesn't fit, widen to 400. Shot: `scrb_boss_trait_shell`.
7. **Daze stars clipped.** `BossStage.cs` near line 378: clamp the star orbit centre to canvas y 2100 or lower (screen
   300) so the stars clear the daze bar at screen 205. Shots: `scrb_boss_dazed`, `scrb_boss_veil-tyrant_dazed`.
8. **Colossus strike lands on the board.** `ColossusTuning`: `fistStartY` 1640 to 1960, `fistLandY` 500 to 1560
   (chest), `crackArtY` (120, 370) to (1420, 1700), `teleCrackY0` 583 to 1410, `teleCrackYEnd` 574 to 1405, `clubY`
   610 to 1560. Shots: `scrb_09_strike_2`, `scrb_09_strike_3` (fist on the strip, arm to row 4), `scrb_09_sweep_4`
   (cracks on row 5).
9. **Rime and Cinder still aim at the card row.** `RimeWardenTuning` `sleetY` 400 and `sleetBandY` 325 to 1560,
   `fxCardY` 570 to 1630. `CinderSwarmTuning` `bandY` 420 to 1560, `wallY` 280 to 1450, `flameBaseY` 390 to 1402.
   Shots: `p9_b2_sweep_wall`, `p9_b4_sweep_band` (in abilities.jpg).
10. **Card-shaped rectangles on hits.** Every `Fx.ImpactFrame(..., new[] { fx.CardRect(slot) }, ...)` (BossView.cs 305,
    Colossus.cs 817, RimeWarden.cs 1088 and 1255, VeilTyrant.cs 1236, CinderSwarm.cs 836 and 1183, BoardFx.cs 739,
    HeroesFx.cs 734): pass null for the rect list and instead flash the hero's silhouette (`HeroView.flash`, alpha 0.85
    for 0.12 s). Shots: `scrb_09_hit_a` (red 190 x 320 box on Mirel), `scrb_09_sweep_4` (box on Wren).
11. **Card frames on heals, shields and buffs.** `KindsBKit.CardFrame`, `NukexSig.CardFrame`, the ReviveSig card glow,
    the Frenzy card plates and the Shield plates: replace the 192 x 470 rectangle (`KindsBKit.CardSize`) with a soft
    oval glow (FxShape.Glow) 260 x 340 at `HeroesFx.Card(slot)`, same colour and life. Shots: `p10_forge_dome`,
    `p10_revive_rise`, `p10_nukex_heal`, `scrb_10_cast_a`, `scrb_10_cast_c`.
12. **Damage numbers and hit glow float above the heads.** `DamageNumbersTuning` `heroBaseline` 50 to -140 and
    `heroRows` (30, 70) to (-120, -80). `HeroesFxTuning` `hitGlowLift` 110 to -130, `crackTopInset` 180 to 60. Shots:
    `scrb_09_strike_3` ("-35" at screen 560 over "Strike in 4"), `scrb_09_sweep_4`, `scrb_09_hit_a` (white glow above
    Mirel).
13. **Small "-0.2" at the target's feet.** About 20 px, inside the red ring during a strike; find its source in
    `DamageNumbers.HeroHitFull` (likely the charge loss line) and set it to 28 px at the body centre, or drop it. Shot:
    `scrb_09_strike_3`.
14. **Bark Ward roots come up through the board.** `ShieldTuning` `rootFootY` -40 to 1238 (behind the ledge),
    `wardTopY` 600 to 1760. Shot: `scrb_10_cast_b`.
15. **Forge on the board.** `ForgeTuning` `anvil` (540, 598) to (540, 1230), `hammerTop` 1560 to 1960, `fallClipY` 604
    to 1402, `domeRayTop` 1580 to 2050. Shots: `p10_forge_dome`, `p10_forge_match`.
16. **Bulwark plaque on the board.** `SelfShieldTuning` `floorY` 120 to 1402, `linkY` 532 to 1650, `dustY` 590 to 1410,
    `moteY` 600 to 1420; the redirect plaque goes to `HeroesFx.Card(slot)`. Shot: `p10_selfshield_redirect`.
17. **Other old card-row numbers.** `HealXTuning.waveY` 320 to 1560; `ReviveTuning.beamFootY` 380 to 1402;
    `LastxTuning` `duskLowBelow` 550 to 1402 and `duskFullAbove` 1650 to 2000; `NukexTuning.waveBottom` 1662 to 1760;
    `BanTuning.edge` 1612 to 1222. `BoardFxTuning.boardTop` 1600 to 1222 (refills would show over the hero strips;
    check in a cascade shot).
18. **Old boss bar during cutscenes.** `Cutscene.BuildHitBar`: match the plate (`hitBarX` 40 to 36, `hitBarW` 1000 to
    1008, `hitBarH` 36 to 40, `hitBarBelowTop` 190 to 156, no name text, numbers at 28 px), or skip it in layout B and
    keep the BossPlate visible. Shots: `p10_selfshield_redirect` (two bars), `scrb_10_cast_b`, `p10_forge_dome`.
19. **Cutscene caption under 28 px.** `scrb_10_cast_a`: "RARE" about 20 px and "Thorne Mossback" about 26 px, raise
    both to 28 in `CutsceneTuning`.

Not a fix yet: a thin cyan ellipse sometimes circles Mirel's name (`scrb_07_low_hp`, `scrb_boss_cinder-swarm_idle_b`),
probably a Tide ambient effect drawn at `CardFeet`. Find it before moving it.
