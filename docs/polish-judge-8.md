# Polish judge 8: round 8 check (15 Dec, main at caf650a)

Shots are in `_run/p8/shots/`, sheets in `_run/p8/`. Spec: `docs/vfx-ideas-1.md`. Nothing was changed or run.
I judged stills, so speed, easing and frame rate are not judged. Causes marked "read" were found in the code; the others
are my best guess from the picture.

## The verdict

The five Rares no longer read as two still pictures. The break-out at 0.60 works: the hero grows over the band edge and the
pose carries through. The weak point has moved to the hand-off at 0.75, where the attack often shows up somewhere the hero
is not. Eight of the other twelve have a code-drawn shape over the hero or a second copy of the prop in the air.

## Ratings

"First look" is the band, "hand-off" is 0.60 to 0.75.

| Hero | Rating | Reason | Shot |
|---|---|---|---|
| Wren | good | One gold thread from his hand through each Dusk gem and up to the boss. The best cast in the game | `cut8_wren-gloamweaver_hit_076` |
| Dawn | good | Clear face, strong shield, and the beam lands on the boss. The beam leaves a second, different shield | `cut8_dawn-kestrel_075` |
| Ione | good | Clean face and scythe, then one thin cut across the boss in the same curve | `cut8_ione-duskward_075` |
| Vessa | fair | Best break-out and a great hit, but the flame starts on the board and passes over Mirel's name | `cut8_vessa-coalheart_hit_076` |
| Mirel | fair | Lovely wave and conch, then a bent white code line across Thorne, Sola and Wren | `cut8_mirel-tidecall_hit_105` |
| Thorne | fair | Solid figure and clear wards, but his dust and roots burst on the gems, far from him | `cut8_thorne-mossback_hit_076` |
| Sola | fair | Ribbons and clock read well. Her band goes pale and the gold fx plate fights her face | `cut8_sola-brightstep_045` |
| Brann | fair | Strong figure with the lantern, but at 0.75 nothing at all is travelling | `cut8_brann-ashward_075` |
| Garro | fair | Great figure. A flat gold bar crosses his chest, and the hammer that falls is not the one he holds | `cut8_garro-sunhammer_060` |
| Moss | fair | The most charming crop of all. The water comes from a second can over her head, as neon arcs | `cut8_moss-tender_075` |
| Orrin | fair | Good figure and shield. The shield then appears as a small flat badge by the boss's head, away from him | `cut8_orrin-stonevow_075` |
| Pell | fair | Great face. Dotted blue line on his cheek, then a flute he does not carry plays by itself | `cut8_pell-shoreling_060` |
| Pyra | fair | Clear grin and gauntlet, but the spark sits at her throat, not on the gauntlet, and the shot is a small dot | `cut8_pyra-flint_075` |
| Quill | fair | Superb figure and gem, but light sits on his nose and the row shows a flat purple feather | `cut8_quill-marrow_060`, `_075` |
| Lio | weak | A solid white lens covers his chest for the whole wind-up, then a flat toy arrow | `cut8_lio-briarshot_025`, `_075` |
| Oska | weak | Eight flat blue wedges circle her chin and mouth like a loading spinner | `cut8_oska-deepfang_045` |
| Vey | weak | A flat striped crescent covers his scarf and cheek. It looks like a sticker | `cut8_vey-duskling_045` |

3 good, 11 fair, 3 weak.

## The six questions

1. **Two still pictures? No longer, for the five.** Start, path and target:
   - Vessa: starts at the tongs, hits the boss. The middle is confusing. At 0.76 the flame is down on the board, its
     launch glow still on a green gem, and it heads up and left before it bends to the boss.
   - Mirel: starts at the conch (foam is in its mouth at 0.60). At 0.75 a blade, two foam balls and five drops fly at
     once, and nothing says which one is the attack.
   - Thorne: slab to the boss is clear. The ground burst is not: it sits on the second gem row.
   - Sola: ribbons run to the board rim and the clock stops. Clear, and it is right that the boss is not struck.
   - Wren: clear from hand to boss, with and without Dusk gems.
   Fast effects keeps the story. Reduced motion does too, and its still band suits it; the attack line at 0.75 reads.
2. **Face visible while the effect builds? Yes for 13 of 17.** Covered or crossed: Oska, Vey (cheek and scarf), Pell (line down the
   cheek at 0.60), Quill (glow on the nose). Sola is readable but bleached. Vessa's old problem is fixed. Thorne gets a
   few stray leaves on his nose at 0.45.
3. **Real, well cropped figure? Yes, all 17.** No letters left. Sola and Wren are the smallest figures. In the row,
   `cut8_orrin-stonevow_075` shows Garro over the name Orrin, and `cut8_quill-marrow_075` has the same problem with Ione.
   Orrin's own figure file is correct; the test swaps the hero after the fight is built and the row picture is never
   refreshed (read). So it is a test fault, not a game fault.
4. **Gem colours? Yes, all of them.** `p9_b2_ice_grow`: violet, green, gold. `p9_b2_slash_cut`: blue, the closest call, because
   ice white on pale blue leaves little colour, but the round cut gives it away. `p9_b2_whiteout_hit`: green and
   red. `a2_sunspot_3`: blue, with a fine ring and a small sun counter.
5. **Name card and status line? Mostly.** While the card stands, ability, name and effect line all read. Rarity is the weak part:
   "COMMON" is grey, "RARE" blue, both small and on the torn lower edge of the brush. The card slides off before
   the break-out ends, so at 0.60 it reads "iln Burst". "Undertow 4/10" and "Sunspot, 3 moves, 2 left" now read
   well in their pills, and so does "Healed 22%". "No Dusk gems for 6 swaps" has no backing and lies over the gems
   (`cut8_wren-gloamweaver_hit_105`).
6. **Broken?** No black or white boxes. Hard code shapes: Lio's lens, Oska's wedges, Vey's crescent, Mirel's line, Garro's bar,
   Orrin's badge, Brann's flat pink star behind "448" (`a2_rekindle_2`). Wrong place: a pale ring over the eyes of
   Mirel, Thorne, Sola and Wren (and white dots on Vessa), Thorne's dust. A black strip of about 40 px at 400 px wide shows
   under the board during casts; that is the planned letterbox.

Also seen: the one-frame hit for Mirel and Thorne (`_hit_090`) turns the whole boss solid white, and Thorne's also fills the
screen dark green so board and heroes vanish. One frame is allowed, but a support cast should not hit the eye harder
than Vessa's 896. Results (`menu-8-results`) is clean; Mirel above Thorne with a shorter bar is team order, which is fine.

## Fixes, in order of worth

Paths are under `Assets/Heroes/Presentation/` unless they say otherwise.

1. **Lio's white lens** (`cut8_lio-briarshot_025`, `_045`, `_060`). It is a 520 x 280 additive slash shape at brightness 2.6 meant as the
   drawn bow (read). Delete it: his art already holds a bow. Put a thin string and a small sap glow on that bow. Then
   use painted thorn art for the arrow (`_075`). `Abilities/Convert.cs`, `Abilities/ConvertSig.cs`, `Tuning/ConvertTuning.cs`.
2. **Oska's wedges and Vey's crescent off the face** (`cut8_oska-deepfang_045`, `cut8_vey-duskling_045`). Both anchor to a point
   set for the old art (`maw`, `stub`, read). Move Oska's swirl to the axe head, with painted drops in place of the wedges. Draw Vey's
   mark at his crystal, at about half size, with a soft glow and no stripes. `Abilities/Nukex.cs`, `Tuning/NukexTuning.cs`,
   `Abilities/Hex.cs`, `Abilities/HexSig.cs`, `Tuning/HexTuning.cs`.
3. **Pale ring over the eyes** (`cut8_mirel-tidecall_010`, `cut8_thorne-mossback_010`, worst in `cut8fast_wren-gloamweaver_010` and
   `_025`). This is the cast flare of the hero's own card, sitting behind the cutscene in the story but drawn on top of it
   (read: `RareKit.Cast` uses the `Impact` layer; the ring sits at each hero's card position). Skip ring and dots when a cutscene band
   plays, or draw them under the dim. Cheap, and it shows in the first picture of four of the five showcase casts. `RareKit.cs`.
4. **Mirel's bent white line** (`cut8_mirel-tidecall_hit_105`). It is the code foam strip in front of the figures (read). Use the painted
   `tide-foam` or `tide-wash` along the crest, or drop the strip and keep only the spray. `Abilities/HealX.cs` (`BuildCrest`),
   `Tuning/HealXTuning.cs` (`frontCrestAlpha`).
5. **Start the attack at the hero** (`cut8_vessa-coalheart_hit_076`, `cut8_thorne-mossback_hit_076`). Vessa: keep her break-out copy
   up until the bolt has left the tongs, start the bolt higher and bend it less, so it never crosses the name strip. Thorne: put dust and
   roots on the ledge at his feet, not at the fists of a figure that has gone. `Abilities/Nuke.cs`, `Abilities/NukeSig.cs`,
   `Abilities/Shield.cs`, `HeroBand.cs`, `Tuning/HeroBandTuning.cs`.
6. **One prop, not two** (`cut8_moss-tender_075`, `cut8_pell-shoreling_060`, `cut8_garro-sunhammer_060`, `cut8_orrin-stonevow_075`,
   `cut8_dawn-kestrel_075`). A second can, flute, hammer or shield hangs in the air while the hero holds the real one. Start the
   effect from the prop in the figure, and cut the floating copy to a short fly-out from that point. Pell has no flute in
   his art, so use the shell staff. `Abilities/RallySig.cs`, `SiphonSig.cs`, `ForgeSig.cs`, `SelfShieldSig.cs`, `StunSig.cs`.
7. **Brann's empty hand-off** (`cut8_brann-ashward_075`). Send embers from his lantern to each hero at 0.62, as the ideas list says
   for Brann. Replace the flat pink star (`a2_rekindle_2`). `Abilities/Rekindle.cs`, `Abilities/ReviveSig.cs`.
8. **Garro's flat bar** (`cut8_garro-sunhammer_045`, `_060`). A hard gold line across his chest that leaves the band and continues to the
   screen edge. Drop it, or lay it on the hammer head. `Abilities/Forge.cs`, `Abilities/ForgeSig.cs`.
9. **Sola's washed band** (`cut8_sola-brightstep_045`, worst in `cut8calm_sola-brightstep_060`). Hold her fx plate at about 35% and behind her, as was
   done for Vessa, and drain colour only after 0.55. `Tuning/HeroBandTuning.cs`, `Abilities/Frenzy.cs`.
10. **Glows on the wrong point** (`cut8_pyra-flint_060`, `cut8_quill-marrow_060`, `cut8_pell-shoreling_060`). Pyra's to the gauntlet, Quill's
    to the gem, Pell's to the staff. `Tuning/BurnTuning.cs` and `Tuning/StokeTuning.cs`, `Tuning/StashTuning.cs`, `Tuning/SiphonTuning.cs`.
11. **Softer one-frame hit for support casts** (`cut8_thorne-mossback_hit_090`, `cut8_mirel-tidecall_hit_090`). Lower the fill so the heroes
    stay visible. `Abilities/Shield.cs:308`, `Abilities/HealX.cs:556`.
12. **Card text** (`cut8_dawn-kestrel_025`, `cut8_vessa-coalheart_060`). Move rarity up onto the solid part of the brush. Fade the card
    in place, with a short slide, so it never shows half a word. `Cutscene.cs` (`BuildNameCard`), `Tuning/CutsceneTuning.cs` (`cardOutDist`, now 900).
13. **"No Dusk gems for 6 swaps" needs its dark bar** (`cut8_wren-gloamweaver_hit_105`), the same one "Healed 22%" has. `Abilities/Ban.cs` (the stamp) or
    `Abilities/Banish.cs`.
14. **Test figures** (`cut8_orrin-stonevow_075`, `cut8_quill-marrow_075`, also `p10_stash_circle`). After patching the hero, refresh the row
    portraits, so the next judge sees the right hero. `Tests/PlayMode/ShowcaseCutin.cs`, `Abilities2Shots.cs`, `Part10SelfShield.cs`, `Part10Stash.cs`.

Do 1 to 4 first. All four are small, and together they lift three weak heroes and clean up every showcase opening.

## Routine calls

- I rated the twelve other heroes mostly on their cutscene shots (0.25, 0.45, 0.60, 0.75), with one or two hit shots each from `p10_*` and `a2_*`.
- For Pyra, Garro, Lio and Brann the hit shots may come from a different ability variant than the cutscene, so they did not decide a rating.
- The row figure of Orrin and Quill did not count against them, since it is the test's fault.
- `_hit_090` falls on the hit frame for Mirel and Thorne, so contact shapes were judged at `_hit_105`.
