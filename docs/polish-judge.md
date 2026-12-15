# Polish judge: abilities and boss attacks on the new fight screen (15 Dec)

Shots: `_run/scrb2/shots/` from tonight's run. Viewed at full size: every ability kind (two to four frames each) and
every boss attack with shots, including the telegraph frames `p9_b1_strike_lock`, `p9_b1_mega_travel`,
`p9_b2_whiteout_windup` and `p9_b4_wild_vortex`, plus `scrb_01_idle`, `scrb_09_hit_a` and `scrb_09_sweep_4`, and the
sheet `_run/scrb2/abilities.jpg`. Read: `docs/feedback-15dec.md`, `docs/designer-guide.md`, `docs/balance-report-15dec.md`,
`docs/vfx-art-list.md`, `docs/screen-b-judge.md` (the older run; most of its numbers have landed and none are carried over
here), and the rules builder's `presentationNeeds` list.

How to read the numbers:

- **Canvas y** runs from the bottom (1080 x 2400), as every tuning field does. **Screen y** in a shot runs from the top.
  Screen y = 2400 minus canvas y.
- Layout today: board canvas 222 to 1222 (centre 540, 722), ledge 1238 to 1402, hero strips (name, hp, segments,
  ability name) canvas 1240 to 1400, heroes above the ledge with heads near canvas 1530 to 1570 in the shots,
  `HeroStageTuning.headLine` 1640, so `FightLayout.BodyTop` = 1630 and `Body` (the chest) = about 1500. The boss scene
  is 1402 to 2402. Boss trait box and intent box sit at about canvas 2000 to 2160.
- Every "from" value below was read in today's code. Tuning defaults live in the `*Tuning.cs` field initialisers, but
  the game reads the saved assets in `Assets/Heroes/Resources/Tuning/`. After changing a default, rebuild the assets
  (Heroes, Data, Create tuning assets, or the BuildAll batch method in AGENTS.md) or edit the asset too.

## Verdict

The boss attacks now aim at the heroes, which is the biggest change since the last run. Three things still make the
screen read as broken or cheap:

1. **Card shapes are still drawn on top of the heroes.** Every boss hit draws a red 192 x 258 frame and a grey
   176 x 186 rectangle over the struck hero (`HeroesFx.HitMark`). Undertow fills five blue card boxes over the faces,
   Siphon draws teal card frames, Bark Ward builds a cage of bars over the hp numbers, and the Rush clock draws a gold
   square round the old board position, framing the heroes and the top three gem rows instead of the board.
2. **You still cannot tell what most abilities did.** The cast note says "Team shielded", "Boss dazzled", "Team
   siphons", "Bars rallied", with no number, and Kiln Burst, Bulwark and Stash have no line at all. The note also sits
   under the Rush box and under the cutscene caption, so on Quickstep, Sunforge and Night Cut it cannot be read.
3. **The cheap shapes are the code-drawn props and boss bodies:** the box fist and segment arm of the Colossus, the
   yellow block moths of the Cinder Swarm, the yellow box padlock of the Veil Tyrant, the green watering can, the green
   reed, the cartoon lantern, the flat mirror disc and Kindle's brown fist. All 47 painted textures that replace them
   exist in `heroes-art-raw/vfx/`, and nothing loads them yet.

The new rules (embers, veil, root slam, chill, specials one at a time) have no visuals at all. Embers burn a hero
without ever being seen, which the rules builder called the one blocker before the owner plays.

## Abilities

"Tell?" means: could a new player say what the ability did from the screen alone.

| Kind (hero, ability) | Tell? | What is wrong (shot) | Fix |
|---|---|---|---|
| burn (Pyra, Kindle) | partly | `p10_burn_strike`: a code-drawn brown box fist floats above Pyra's head (`BurnSig.Gauntlet`, called from `Burn.cs:71` at `s.CardTop`); it looks like a placeholder. `p10_burn_tick`, `p10_burn_blaze`: flames are smooth teardrop blobs (`BurnSig.Flame`); the "Boss burning" note sits behind the flames, unreadable; the small red "Burning" status tag at the boss top (about 20 px) is cut by the boss head. `p10_burn_full_catch`: old flat boss bar "9332 / 9500" in the full cutscene. | Drop the gauntlet in `Burn.cs` (or replace with an `ember-burst` flash at `Card(slot)` plus `ember-coal` embers); swap `Flame()` for `ember-tongue` cells, additive, white tint, intensity 1.2, pivot bottom centre. Draw the burn flames on a layer under the cast note, or keep their tips below `BurnTuning.flameMaxY` 2200 and bases above the note band (see fix 2). Cast note: "Boss burns for 4 moves". |
| nuke (Vessa, Kiln Burst) | yes (big number) | `p9_h1_bolt`: the launch ring is centred above Vessa at screen x 130, half off the left edge. `p9_h1_burst`: "KILN BURST" caption buried under the burst (ghost text at screen 585); old flat boss bar again. | Launch from `HeroesFx.Card(slot)` (the chest, canvas about 1500) not `CardTop`; clamp the ring centre x to 140..940. Cast note: none needed beyond the name; add "Kiln Burst" only if fix 2 shows a line for every kind. |
| revive (Brann, Rekindle) | partly | `p10_revive_rise`: code lantern (`ReviveSig` Glass and Frame) top left; the rising flame columns sit at screen 360 to 660, far above the downed heroes (column foot at `CardTop` 1630, `ReviveTuning.columnSize` 240 x 640); heal numbers "+68" faint and half hidden behind figures; doubled boss numbers inside the plate. `p10_revive_sweep`: beam fine. | `prop-lantern` (fix 18). Column foot at `Feet(slot)` (canvas 1402) and `columnSize` (240, 640) to (220, 420), so the flame rises through the figure. Heal numbers on the Numbers layer above the figures. Cast note: "Thorne and Wren back up, team healed 40%" (fallen names from the event; "Team healed 40%" when none fell). |
| siphon (Pell, Siphon) | partly | `p10_siphon_jet`: flat green code reed. `p10_siphon_ribbons`: teal 192 x 470 card frames behind three heroes (`SiphonTuning.cardGlow*`); ribbons run flat at screen 740 above the heads (`ribbonLandY` 40 over `CardTop`). "Team siphons" says nothing. | `prop-reed` (fix 18). `cardGlowAlpha` 0.45 to 0, use the hero silhouette tint (fix 7). `ribbonLandY` 40 to -130 so ribbons end on the chest. Cast note: "Team healed 10% of the hit". |
| healx (Mirel, Undertow) | yes | `p9_h2_wave`, `p9_h2_fill`: blue fill boxes the size of the old card (`HealXTuning.fillAlpha` 0.45, `fillLevel` 0.7) cover every face, name and hp; heal number backings are dark ovals on the faces. The line "Healed 40% (5 gems)" is good. | Fix 5. |
| nukex (Oska, Riptide) | yes | `p10_nukex_tear`: the tear is a flat blue wedge with white claw strokes, the cheapest shape in the set. `p10_nukex_heal`: white glow blobs over every head, heal numbers on the faces. Line "5 Tide gems, healed 20%" is good. | Replace the wedge with `tide-wave` (alpha, white tint) moving right, `tide-foam` at the crest, `tide-splash` cell 4 on the boss. Heal glows at `Card(slot)` at alpha 0.35, size 200. `NukexTuning.panelY` (1662, 2340) to (1402, 2340), `waveBottom` 1760 to 1420. |
| rally (Moss, Rally) | partly | `p10_rally_pour`: code watering can (`Can`, `CanShade`, `CanOutline`, `CanTrim`, `CanShine`); streams land in the air at screen 750, above the heads (`RallyTuning.landOffset` (0, 10) from `CardTop`). `p10_rally_filled`: no line says what happened. | `prop-can` (fix 18). `landOffset` (0, 10) to (0, -310) so drops land on the segment row of each strip (canvas about 1320); the bar fill then reads as the effect. Cast note: "Every other hero +30% charge". |
| shield (Thorne, Bark Ward) | partly | `p9_h3_release`, `p9_h3_locked`: bark bars run from the ledge down over the names and hp numbers (cage look); the arched frames are card shaped; "Team shielded" has no amount. | Fix 6. |
| convert (Lio, Overgrowth) | yes | `p10_convert_wave`: the lash vine runs from the boss down through Lio's face and strip into the board. `p10_convert_after`: fine; "Dusk turns Grove" is clear. | Route the lash from Lio's chest (`Card(slot)`) straight down into the board, start at canvas 1240 so it never crosses the figure; `ConvertTuning.lashFadeY` 1620 to 1240. |
| stun (Dawn, Glare) | partly | `p10_stun_beam`: flat code mirror disc (`mirrorSp`). `p10_stun_dazed`: "Boss dazzled" plus "+2 MOVES" in gold; a new player cannot tell whose moves. | `prop-mirror`, `sun-flare` at the eyes, `sun-disc` for the circling suns (fix 18). Cast note: "Boss attack delayed 2 moves". |
| frenzy (Sola, Quickstep) | partly | `p9_h4_rim`, `p9_h4_hit`: the gold countdown rim is a square round canvas 598 to 1602 (`FrenzyTuning.boardCentre` (540, 1100), `rimHalf` 502), so it frames the heroes and the top three gem rows; the clock plate sits on the hero row; the cast note "Rush: Swap fast" hides under the Rush box; an orange L bracket at the left of rows 3 to 4 (screen 1650 to 1840). | Fix 3. |
| forge (Garro, Sunforge) | partly | `p10_forge_match`: same off-board gold square (Rush rim). `p10_forge_dome`: the dome arch spans the hero row (`ForgeTuning.boardCentre` (540, 1100)); the note "Rush: boss frozen, +50%" sits under the Rush box; a thin red bar across the hero row tops at screen 830. | Fix 3 and fix 16. |
| selfshield (Orrin, Bulwark) | no | `p10_selfshield_redirect`, `p10_selfshield_slam`: the plaque (`SelfShieldTuning.shieldSize` 220 x 270, cutscene zoom 1.13) covers Orrin entirely and half of Thorne and Wren; no line says he guards his neighbours; boss plate title cut by the zoom, doubled boss numbers. | `shieldSize` (220, 270) to (150, 184), centre at `Card(slot)` + (0, -40), alpha 0.85 after settle. Cast note: "Orrin shielded 80, guards his neighbours". |
| hex (Vey, Shade Mark) | partly | `p10_hex_hit`, `p10_hex_held`: code crescent brand; "Boss marked" does not say 50% more damage; the "Marked 3 moves" status tag is about 20 px at the boss top; a big faded "x1.5" chip pops over the boss hp bar. | Brand: `dusk-sigil` (additive, white tint, 260 px) behind the code crescent. Cast note: "Boss takes 50% more damage for 4 moves". Move the x1.5 chip pop (`DamageNumbers.BossHit`, restyled in `HexSig` around line 326) down to the hit number's row, never above canvas 2000. |
| ban (Wren, Eclipse) | yes | `p9_h5_cut`: the dusk panel has a hard bottom edge at screen 800 (`BanTuning.panelCentre` (540, 2000), `panelSize` (1000, 700) gives canvas 1650 to 2350). `p9_h5_veil`: the moth hits a green octagon tag on the strip (over "Undertow") and an ellipse opens over empty air right of Wren (`tag` (925, 1628), `tagRing` (330, 70)); the real ban text is at the board bottom. Line "No Grove gems: 8 swaps" good. | Fix 17. |
| lastx (Ione, Night Cut) | yes | `p10_lastx_settle`: the cutscene caption "NIGHT CUT x2.8" and the cast note "+55% for lost health" overlap in the same band (canvas about 1855). | Fix 4 (note waits for the cutscene). |
| stash (Quill, Stash) | yes | `p10_stash_pocket`: the pocket sits on top of the "Strike in 4" bubble above Quill (pocket at `CardTop` level, bubble at canvas about 1690). "Stash held: tap a gem to place it" covers the bottom gem row. | Pocket at `Card(slot)` + (0, 230) clamped to x 140..940, or beside the bubble: offset x -150 when the slot's bubble shows. Cast note: "Dusk gem stashed: tap any gem to drop it". |

## Boss attacks

| Boss, attack | Tell? | What is wrong (shot) | Fix |
|---|---|---|---|
| Colossus strike | yes | Position now right (`p9_b1_strike_travel`, `_after`: lands on Thorne's chest). The fist is a code box with three round knuckles and a purple outline (`fistSp`, `fistGlowSp`), the arm a stack of brown segments; the arm covers the "Strike next" bubble. `p9_b1_strike_lock`: telegraph is a small violet ring at the shoulder and a dashed aim line that runs through the bubble text. | Fix 12 for the art. Telegraph: fix 8. |
| Colossus sweep | yes | `p9_b1_sweep_travel`: box fist across faces; a green smear streak across board row 4 (screen 1820, canvas about 580), a leftover from the card row. `scrb_09_sweep_4`: landing ellipses float above the heads at `CardTop`; root arm is a flat brown strip. | Find the smear's y in `Colossus.Sweep` travel (any constant under 700) and set it to `clubY` 1560; landing rings at `Card(slot)`. Fix 12 for the club. |
| Colossus mega (Hollow Crush) | yes | `p9_b1_mega_lock_hex`: clear ring and "Hollow Crush in 1  BREAK 55%" banner; the ring crosses both trait boxes. `p9_b1_mega_travel`: the box fist covers Vessa entirely; the banner stays up during travel. | Ring radius so it stays inside x 380..700 (it is 600 wide now): scale 0.75. Hide the banner on release. Fix 12. |
| Colossus root slam (new, slash) | no shot, judged from code | `Colossus.cs` about line 707: plays a strike; root shells arrive as piece `place` events with `by=root` and get the plain piece pop. | Fix 9. |
| Rime strike | yes | `p9_b2_strike_travel`: lance is a flat code strip; it starts inside the intent box. | `rime-lance` tip down, then `rime-shard` and `rime-bloom` where it lands (fix 15). Start point below canvas 1990. |
| Rime sweep | partly | `p9_b2_sweep_wall`: a grey 140 x 470 slab over Sola (`RimeWardenTuning.sleetBand`), straight white streaks; red card frames and grey rectangles on Vessa and Mirel (fix 1); the intent title says FROST while the line says "Sweep!". | Fix 15; title: fix 8. |
| Rime frost | partly | `p9_b2_frost_front`: a flat white rectangle with stars and a hard white line stops at screen 815, at the heroes' heads, and never reaches the board; frozen cells (`p9_b2_ice_grow`) are flat pale squares with a 20 px "3". No line says gems froze. | Fix 15. Cast line (BossStage flight label): "Frost! 3 gems iced for 3 moves". |
| Rime slash | yes | `p9_b2_slash_cut`: red card frame round Sola (fix 1); the streak into the frozen cell reads well. | Fix 1 only. |
| Rime mega (Whiteout) | yes | `p9_b2_whiteout_windup`, `_hit`: readable and big; the lance is the plain strip again. | `rime-lance` (fix 15). |
| Rime chill (new) | no shot, judged from code | `HeroesFx.cs:662` plays the frost hit-stop whenever the last attack was frost, also for a one-cell chill. | Fix 9. |
| Veil strike | partly | `p9_b3_strike_bite`: chain and hook fine; on the hit a grey flat square with a white cloud covers Mirel, plus the red frame and a 20 px "-1.8". | Fix 1 removes the frame and grey rect; the cloud is a smoke patch with a square texture edge: use `dusk-smoke` cells, alpha 0.7. Charge loss "-1.8" at 28 px on the segment row. |
| Veil silence | partly | `p9_b3_silence_seal`: the yellow code padlock (`lockBodySp`, `lockShackleSp`) hides Sola's face; "SILENCED" and "-60" overlap; "Sola is silenced" banner does not say what silence does. | Fix 14. Banner: "Sola is silenced: no charge for 3 moves". |
| Veil drain | partly | `p9_b3_drain_siphon`: beams and gems read well; grey card-width bars behind each "-30%" (screen 820 to 845); intent title says VOID VERDICT while the line says "Drain!". "Every bar drained" lacks the amount. | Drop the bar backings in `VeilTyrant` drain (or make them 28 px dark text outline only). Banner: "Every bar lost 30%". Title: fix 8. |
| Veil mega (Void Verdict) | partly | `p9_b3_mega_plate`: the painted plate is huge and covers the plate title and intent box (fine for one beat); then the code padlock and red frame on Thorne; "-1.6" at 20 px. | Fix 14. Banner: "Void Verdict: Thorne hit 74 and silenced". |
| Veil veil (new) | no shot, judged from code | Falls back to Judgment, a strike animation with no damage; `BossStage.KindName` (line 71) has no "veil", so the flight label says "Attack". | Fix 9. |
| Cinder strike | yes | `p9_b4_strike_impact`: moths are yellow blocks with dark lines (`mothSp`); impact glow fine; red card frame on Sola. | Fix 13; fix 1. |
| Cinder sweep | yes | `p9_b4_sweep_band`: block moths, red frames and grey rectangles on Vessa and Mirel. | Fix 13; fix 1. |
| Cinder mega (Wildfire) | yes | `p9_b4_wild_vortex`: the flame painting ends in a hard horizontal cut at screen 900 across the heroes' heads. `p9_b4_wild_wall`: the wall plate ends in a hard straight edge at screen 1265 across the top gem row, a white rectangle behind Sola's "-26", red frames, block moths diving into rows 4 and 5. | Fix 13. |
| Cinder embers (new) | no shot, judged from code | Embers have no board overlay (`HeroesGame.Hud.cs:685` shows spike, shell, eye and lock only); the boom plays `SpikeBoom`; the toast says "a ember". | Fix 9. |
| Specials one at a time (new) | no shot, judged from code | The `primed` event (cells, ks) has no handler in Presentation, so waiting specials look like plain gems until they fire. | Fix 10. |
| Shared: chain counter | n/a | `p10_burn_tick`, `p9_b2_frost_front`, `p9_b4_wild_vortex`: "CHAIN x2" pops on Wren's face (`DamageNumbersTuning.chainAt` (1010, 1500)). | `chainAt` (1010, 1500) to (1030, 1190): the board's top right corner, where it was meant to be. |

Not found, not fixed: a purple card-size rectangle round Wren in `p10_burn_tick` (screen x 800 to 1075, y 725 to 1070),
and a thin cyan ellipse on Mirel's hp bar (`p10_stun_dazed`, `p9_h4_rim`, `scrb_01_idle`). Both look like card-row
leftovers in the HUD or an ambient effect at `CardFeet`; grep the callers of `KindsBKit.CardFrame` and the Tide ambient
before moving either.

## Painted effect textures

`C:/Users/pvpro/Documents/heroes-art-raw/vfx/` holds all 47 textures from `docs/vfx-art-list.md` plus
`contact-sheet.png` (48 PNGs):

- Ember: `ember-tongue`, `ember-coal`, `ember-burst`, `ember-wall`
- Tide: `tide-splash`, `tide-drop`, `tide-wave`, `tide-foam`
- Grove: `grove-leaf`, `grove-vine`, `grove-bloom`, `grove-thorn`
- Sun: `sun-ray`, `sun-flare`, `sun-glint`, `sun-disc`
- Dusk: `dusk-wisp`, `dusk-slash`, `dusk-smoke`, `dusk-sigil`, `dusk-shard`
- Shared: `fx-glow`, `fx-spark`, `fx-smoke`, `fx-ring`, `fx-impact`, `fx-dust`, `fx-crack`, `fx-star`
- Bosses: `colossus-fist`, `colossus-arm`, `colossus-debris`, `rime-lance`, `rime-shard`, `rime-bloom`, `rime-sleet`,
  `rime-front`, `veil-ribbon`, `veil-glare`, `veil-lock`, `cinder-moth`, `cinder-trail`
- Props: `prop-can`, `prop-lantern`, `prop-hammer`, `prop-mirror`, `prop-reed`

How to load them (fix 11): copy the PNGs to `Assets/Heroes/Resources/VFX/<name>.png` (the art list says `Vfx`; pick
`VFX` and use it everywhere), let Unity import them, and add a `VfxRoot = "Assets/Heroes/Resources/VFX/"` branch to
`Editor/ArtPostprocessor.cs` beside `UiRoot` that sets sRGB on, alpha is transparency, no mip maps, clamp, high quality.
Then a loader `FxArt.Get(string name, int cell = 0, int cells = 1)` in `VFX/` built like `UiArt.Get`:
`Resources.Load<Sprite>("VFX/" + name)`, falling back to `Resources.Load<Texture2D>` and `Sprite.Create` of the cell rect,
cached by name and cell, returning null when the file is missing so each effect keeps its code-drawn shape. Draw
`white` textures with a white image colour and change only alpha; start additive ones at intensity 1 to 1.5. Where the
drawn sprite has layers (shade, outline, rim, shine), hide them when the painted one loads.

## The 20 fixes that matter most (effects side)

Ranked by how often the player sees the problem and how much it hurts the owner's complaints.

1. **Hit mark draws a card box on every hero hit.** `HeroesFx.HitMark` (HeroesFx.cs:184) draws four red bars round
   `CardHalf(s)` (192 x 258 from `CardRect`) and a white rect `flareSize` (176, 186) at `flareOffset` (0, -48), which
   reads as a grey square on the figure. Shots: `scrb_09_hit_a`, `p9_b2_sweep_wall`, `p9_b4_sweep_band`,
   `p9_b4_wild_wall`, `p9_b3_strike_bite`, `p9_b2_ice_grow`. Fix: in `CardHitBlocked` replace `HitMark(s, tk)` with
   `FlashHero(s, tk.hitMarkLife)` (the figure silhouette flash already exists, HeroesFx.cs:103 and 108), and add a red
   tint: a new tuning `hitTintColour` #ff5a4a at alpha 0.5 for `tintTime`. Keep `HitMark` behind a new bool
   `hitMarkBox = false`.
2. **One line that says what each ability did.** `HeroesGame.CastNoteText` (HeroesGame.Hud.cs:216) is HUD code, owned
   by the game-flow side; ask before editing or hand it over. The `special` event has no amount, so pass the game and
   read `g.team[e.Int("slot")].Sp`. Lines: burn "Boss burns for 4 moves"; nuke none; revive "<names> back up, team
   healed 40%" or "Team healed 40%"; siphon "Team healed 10% of the hit"; shield "All heroes shielded 65"; selfshield
   "<name> shielded 80, guards his neighbours"; stun "Boss attack delayed 2 moves"; hex "Boss takes 50% more damage for
   4 moves"; frenzy "Rush: free swaps for 8 s, boss frozen"; forge "Rush: free swaps for 7 s, boss frozen, hits +50%";
   rally "Every other hero +30% charge"; ban "No Grove gems for 8 swaps"; stash "Dusk gem stashed: tap any gem to drop
   it"; keep healx, nukex, lastx, convert. Numbers come from the hero's `Pow`, `Rest`, `Heal` (Data.cs). Effects side:
   the note band (canvas about 1830 to 1880) is under the Rush box (canvas 1854 to 1980) and the cutscene caption
   (`p9_h4_hit`, `p10_forge_dome`, `p10_lastx_settle`). Move it to canvas 1760 (screen 640, clear of the Rush box
   and above the "Strike in" bubbles at about 1690) through `HeroesGameHudTuning.notePos`, and show it only after the
   cutscene ends.
3. **Rush clock frames the old board.** `FrenzyTuning.boardCentre` (540, 1100) with `rimHalf` 502 draws the gold rim,
   ticks and head star round canvas 598 to 1602 (screen 798 to 1802), over the heroes and the top three rows. Shots:
   `p9_h4_rim`, `p9_h4_hit`, `p10_forge_match`. Fix: `boardCentre` (540, 722), better read `FightLayout.BoardTop - 500`
   in `FrenzySig` so it follows the board; `rimHalf` 502 stays; `clockRadius` 540 to 500 so the painted clock in
   `p9_h4_hit` stays on the board. Remove the orange L bracket at the left of rows 3 to 4 in `p9_h4_hit` (it sits on
   the old rim path). This is the owner's "free moves need a clear look and duration" complaint: with the rim on the
   board edge the countdown finally wraps what the player is swapping.
4. **Cutscenes hide the boss plate and draw the old bar.** In the fast and full cutscenes the top letterbox covers the
   plate (black to screen 215) while the trait box stays lit (`p9_h1_bolt`, `p10_burn_strike`); full mode adds a flat
   red bar "9332 / 9500" (`Cutscene.BuildHitBar`, Cutscene.cs:423; `p10_burn_full_catch`, `p9_h1_burst`) and when the
   plate shows it gets a second set of numbers inside its bar (`p10_revive_rise`, `p10_stun_dazed`), and the 1.13 zoom
   cuts the title (`p10_selfshield_redirect`). Fix: in layout B skip `BuildHitBar` and drain the BossPlate bar instead;
   keep the top letterbox at 0 height in layout B (`CutsceneTuning` letterbox top) or dim the trait and intent boxes
   with it; keep the plate on an unzoomed layer. Show the cast note (fix 2) after the shot, not under its caption.
5. **Undertow fills card boxes over the faces.** `HealXTuning.fillAlpha` 0.45, `fillLevel` 0.7 on the 192 x 470 card
   rect (`p9_h2_wave`, `p9_h2_fill`). Fix: `fillAlpha` 0.45 to 0; tint each hero's silhouette (`HeroView.silhouette`,
   as the ready glow does) `sea` #2e9eff at alpha 0.45 for `fillLife`; heal numbers at `Card(slot)` + (0, 60) with the
   `numberBacking` oval at 0.6 alpha and 120 x 60, not over the face.
6. **Bark Ward builds a cage over the strips.** `p9_h3_release`, `p9_h3_locked`: the root bars start at
   `ShieldTuning.rootFootY` 1238, inside the strip band (canvas 1240 to 1400), so they cross every name and hp number;
   the closing bark frames are card arches. Fix: `rootFootY` 1238 to 1402 (ledge top), roots end at `headLine` 1640;
   the locked frame becomes a soft green rim on each figure's silhouette (`FxMat.Silhouette`, colour `sap`, alpha 0.6)
   plus a 64 px `grove-leaf` badge with the shield number on the hp bar's right end. `wardTopY` 1760 stays. Cast note
   "All heroes shielded 65" (fix 2).
7. **Card-size frames left in support effects.** `KindsBKit.CardSize` (192, 470) and `KindsBKit.CardFrame` (KindsBKit.cs:15
   and 72), `SiphonTuning.cardGlowAlpha` 0.45, the `CardRect` users in `Rally.cs:300`, `ReviveSig.cs:319` and
   `SelfShield.cs:125`. Shots: `p10_siphon_ribbons` (teal frames), `p10_revive_rise`. Fix: `CardFrame` draws the
   figure silhouette glow (copy of `HeroView.figure` with `FxMat.Silhouette`, scale 1.06) in the given colour and life
   instead of a rectangle; `CardSize` to `FightLayout.BodySize` (192, 258) for anything that still needs a box;
   `cardGlowAlpha` to 0. Also `SiphonTuning.ribbonLandY` 40 to -130, `RallyTuning.landOffset` (0, 10) to (0, -310),
   revive column foot at `Feet(slot)` with `columnSize` (220, 420).
8. **Boss telegraphs are too small, and the intent title lies.** `p9_b1_strike_lock`: the lock is a small violet ring
   at the shoulder and a dashed aim line that runs through the "Strike next move" bubble. `p9_b2_sweep_wall`,
   `p9_b3_drain_siphon`: the intent box title shows the next attack (FROST, VOID VERDICT) while its line shows the
   current one ("Sweep!", "Drain!"). Fix in `BossStage` (`UpdateMarker` and the aim line): on lock, a red silhouette rim
   on the target hero pulsing at 2 Hz (alpha 0.5 to 0.9) and a red glow under its strip; end the aim line at
   `HeroesFx.CardHead(target)` and skip the bubble rect; the boss figure's gather glow at 1.5x `gatherSize` for the
   last move before an attack. During the flight, the title must use the current beat's kind (`beat.kind` through
   `KindName`), not the next planned one.
9. **New boss board actions have no look or words.** From the rules builder's list; none has a shot. Embers first
   (they hurt without warning): an ember overlay on the cell, `ember-coal` cell 0 at 120 px with a 28 px countdown
   badge like the spike, a colour in `BoardFx.PieceColour`, and its own boom (`ember-burst` plus a flame column up the
   column to that hero's chest), not `SpikeBoom`; toast "an ember" (HUD side, `HeroesGame.Hud.cs:271`). Veil: add
   "veil" to `BossStage.KindName` ("Veil"); a cast in `VeilTyrant` (a `veil-ribbon` falls from the Tyrant onto the
   fullest-bar hero's colour column) and veiled gems shown from `g.ban`, not from the ability's special event; line
   "No <colour> gems for 3 swaps". Root slam: in `Colossus` (about line 707) play a slam that drives the fist into the
   struck hero's column and then grows `grove-thorn` shells into the placed cells (`place` events with `by=root`);
   line "Roots on Thorne's column". Chill: skip the frost hit-stop at `HeroesFx.cs:662` when the frost event has
   `chill=true`; give the one cell a 0.4 s `rime-bloom` grow and a small "Chill" tag. Spell out each in the intent box
   line once there is room.
10. **Specials one at a time need a waiting look.** Handle the `primed` event (cells, ks) in `BoardFx`: each waiting
    special gets a pulsing ring in its element colour (`fx-ring`, 1.1x cell, alpha 0.5 to 1 at 3 Hz) and a small
    number 1, 2, 3 for its order, falling with its gem; the ring flares white for 0.1 s when it fires, every
    `Data.SpecialStepT` (0.33 s). Without this the new rule reads as lag.
11. **Load the painted textures.** `FxArt` loader and `ArtPostprocessor` branch as in the section above, with
    `FxParticles.Build` getting an optional art name (sheet module 4 x 1, random start frame, no playback) and
    `MatFor` keyed by shape and art name. Every swap below depends on it.
12. **Colossus fist and arm.** `Colossus.cs` `fistSp` (box fist), `fistGlowSp` (purple outline), segment arm.
    Shots: `p9_b1_strike_travel`, `p9_b1_strike_after`, `p9_b1_sweep_travel`, `p9_b1_mega_travel`. Fix: `colossus-fist`
    (alpha, white tint, wrist at top centre, 300 px) and `colossus-arm` repeated end to end between shoulder and wrist;
    drop `fistGlowSp`; landing `fx-ring` squashed to 0.35 high, `fx-dust` tinted brown, `colossus-debris`, a short
    `fx-crack` with an `fx-glow` under it.
13. **Cinder moths and the Wildfire edges.** `CinderSwarm.cs` `mothSp` (yellow blocks) in `p9_b4_strike_impact`,
    `p9_b4_sweep_band`, `p9_b4_wild_wall`. Fix: `cinder-moth` stepping cells 1, 2, 3, 2, head along the flight, a small
    orange `fx-glow` behind, no `mothLit` over it; `cinder-trail` behind; `ember-burst` on the hit. Wildfire: the vortex
    plate ends in a hard cut at canvas 1500 (`p9_b4_wild_vortex`) and the wall plate at canvas 1135 with
    `CinderSwarmTuning.wallY` 1450 (`p9_b4_wild_wall`). Replace the wall plate with `ember-wall` (two copies plus a
    third at a different height, `ember-tongue` in front) based at `flameBaseY` 1402, and give the vortex plate a
    bottom alpha fade over its lowest 30%. Remove the white rectangle behind Sola's "-26" (a number backing at full
    alpha).
14. **Veil padlock.** `VeilTyrant.cs` `lockBodySp` and `lockShackleSp` (yellow box) in `p9_b3_silence_seal` and
    `p9_b3_mega_plate`. Fix: `veil-lock` as one piece at 150 px on the struck hero's chest (`Card(slot)` + (0, -30)),
    not over the face, with a 1.2x scale punch instead of the shackle snap; "SILENCED" word 60 px above the lock so it
    does not overlap the damage number. Strike smoke: `dusk-smoke` cells instead of the square patch
    (`p9_b3_strike_bite`). Drain: `veil-ribbon` for the threads (try on one hero first; it is muted on the red
    backdrop) and drop the grey bars behind "-30%".
15. **Rime sleet slab, frost front and lance.** `RimeWardenTuning.sleetBand` (140, 470) is the grey slab in
    `p9_b2_sweep_wall`; the frost front in `p9_b2_frost_front` is a flat rectangle that stops at the heads (`washTop`
    1640, `smearTop` 1640). Fix: sleet wall becomes `rime-sleet` travelling right (mirrored for left) with `rime-shard`
    particles, `sleetBand` (140, 470) to (140, 260), `sleetBandAlpha` 0.55 to 0.3. Frost front: `rime-front` with the
    ice edge leading down, travelling from canvas 1640 through the ledge onto the board and stopping on each frozen
    cell with `rime-bloom`; frozen cells keep a `rime-bloom` frame and the turns-left number at 28 px (now about 20).
    Lance: `rime-lance` tip down for strike, slash and Whiteout, with `rime-shard` and `rime-bloom` on landing; start
    below the intent box (canvas 1990).
16. **Sunforge dome and the forge rays.** `ForgeTuning.boardCentre` (540, 1100) puts the dome and frame flash on the
    hero row (`p10_forge_dome`). Fix: `boardCentre` (540, 722) or `FightLayout.BoardTop - 500`; `boardSize` (1010, 1010)
    stays. `prop-hammer` with `sun-flare` for the strike. Also `HeroesFxTuning.boardBottomY` 590 and `boardTopY` 1610
    (the band where the Kiln bolt is faint) to 222 and 1222.
17. **Eclipse panel and ban tag.** `BanTuning.panelCentre` (540, 2000) and `panelSize` (1000, 700) leave a hard dusk
    edge at screen 800 (`p9_h5_cut`). Fix: (540, 1902) and (1080, 1000), the boss scene. `tag` (925, 1628) aims at the
    old strip: set it to the ban line's real place at the board bottom, (540, 237), and `tagRing` (330, 70) to
    (520, 70). The green octagon and slash on "Undertow" (`p9_h5_veil`) go with it. `plateTop` and `mothTop` 2260 stay.
18. **Props that look cheap.** Rally can (`RallySig` `Can`, `CanShade`, `CanOutline`, `CanTrim`, `CanShine`) to
    `prop-can` alone, rose offset reset to about x 232, y 35 from the top left (`p10_rally_pour`); Siphon `Reed` to
    `prop-reed` (`p10_siphon_jet`); Rekindle `Glass` and `Frame` to `prop-lantern` alone, wick flame dropped, glow kept
    (`p10_revive_rise`); Glare `mirrorSp` to `prop-mirror`, `sun-flare` at the eyes, `sun-disc` for the circling suns,
    `sun-glint` for sparkles (`p10_stun_beam`, `p10_stun_dazed`). Hide the drawn shade, outline, rim and shine layers
    when the painted one loads.
19. **Kindle flames and fist.** `BurnSig.Flame` teardrop blobs (`p10_burn_tick`, `p10_burn_blaze`) to `ember-tongue`, a
    different cell per flame, additive, white tint, intensity 1.2, about 96 x 192, pivot bottom centre; `ember-burst`
    behind the hit, `ember-coal` for embers, `fx-smoke` tinted dark. Drop the brown code gauntlet (`BurnSig.Gauntlet`,
    `Burn.cs:71`, `p10_burn_strike`); the hero art already holds one.
20. **Small position leftovers.** `DamageNumbersTuning.chainAt` (1010, 1500) to (1030, 1190) ("CHAIN x2" on Wren's
    face); Stash pocket off the "Strike in" bubble (`p10_stash_pocket`, pocket at `Card(slot)` + (0, 230), x clamped
    140..940, or shifted 150 px left when the bubble shows); Bulwark plaque `SelfShieldTuning.shieldSize` (220, 270) to
    (150, 184) (`p10_selfshield_redirect`); Kiln launch ring from `Card(slot)` with x clamped 140..940 (`p9_h1_bolt`);
    Riptide `NukexTuning.panelY` (1662, 2340) to (1402, 2340) and `waveBottom` 1760 to 1420; Overgrowth
    `ConvertTuning.lashFadeY` 1620 to 1240; the Colossus sweep smear on board row 4 (`p9_b1_sweep_travel`) moved to
    `clubY` 1560; hex x1.5 chip kept below canvas 2000.

## Routine calls made

- Rows for veil, root slam, chill, embers and primed specials are judged from code and the rules builder's notes,
  since no shot exists.
- Cast note text is in HUD code (game-flow side); the fix names it and says so rather than moving it.
- Path for painted textures: `Resources/VFX` as the task says, not `Resources/Vfx` from the art list.
- Where a field was not read (the Colossus sweep smear, the Veil drain bar backings, the letterbox height), the fix
  names the function and asks for the constant to be found, instead of guessing a "from" value.
- Two boxes with no source found are listed, not fixed.
