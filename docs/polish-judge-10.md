# Polish judge 10: round 10 check, with motion for the first time (15 Dec, main at 8d1c941)

Shots are in `_run/r10/shots/`, sheets in `_run/r10/`, raw clip frames in `_run/clips/<name>/`, last round in `_run/r9/shots/`.
No code was changed and nothing was run. Clips are 30 frames a second, so one frame is 0.033 s. "Read" means I found it in the
code; any other cause is my best guess from the picture. Only five casts, three sweeps, the drain and one board chain have
clips. Motion of the other 12 heroes and the other boss attacks is still unjudged.

## The verdict

The best round so far. Heroes go from 7 good, 9 fair, 1 weak to **11 good, 6 fair, 0 weak**. Attacks now leave the right
hero, the white line is gone, and both invisible sweeps are real attacks. The clips show what stills could not:

- **In all five cast clips the whole cast painting covers the screen for one frame, about 0.7 s after the hit.** Either players see
  it, and it is the worst fault in the game, or only the test camera does. Fix 1 settles it.
- The best pose of each cast, the hero bursting out of the band, is on screen for about 0.1 s. The band before it drifts for 0.7 s.

## Heroes

| Hero | Round 9 | Now | Reason | Shot |
|---|---|---|---|---|
| Wren | good | good | Thread, knots and crescent still lead the set. In the clip the eye glints land on the ear and cheek | `cut8_wren-gloamweaver_hit_090`, `cast-wren/0015` |
| Ione | good | good | The scythe's curve now rises from her and cuts the boss | `cut8_ione-duskward_hit_076` |
| Dawn | good | good | Better: flare on the shield, beam from the shield, "+1 MOVE" clear | `cut8_dawn-kestrel_hit_076`, `_hit_105` |
| Sola | good | good | Time stop, ribbons and clock. The flare sits on Wren, and little happens for 0.15 s before the hit | `cut8_sola-brightstep_hit_076`, `cast-sola/0049` |
| Brann | good | good | Embers climb from his own lantern. A flat yellow cut-out stands behind him at the end | `cut8_brann-ashward_hit_090`, `_hit_105` |
| Pell | good | good | Best flight of the round: one rope of water from staff to boss, eye clear | `cut8_pell-shoreling_hit_076` |
| Lio | good | good | The bud on his bow opens as he fires, and the vine still delights. The flying thorn is still thin | `cut8_lio-briarshot_hit_066`, `_hit_105` |
| Vessa | fair | good | Fire leaves her own chest and grows as it flies, and the hit is the best in the game | `cut8_vessa-coalheart_hit_066`, `_hit_090` |
| Thorne | fair | good | He throws the shield from his raised fist, and the cut edge is gone. Flat green cut-outs stand behind everyone for about a second | `cut8_thorne-mossback_hit_076`, `cast-thorne/0072` |
| Moss | fair | good | Clear arcs of water, then filled bars and +3s. At 0.66 the water looks like rabbit ears | `cut8_moss-tender_hit_076`, `_hit_066` |
| Vey | fair | good | The mark leaves his crystal with a solid beam behind it | `cut8_vey-duskling_hit_076` |
| Mirel | fair | fair | One solid blade, and it is lovely. Two blobs of foam stay on Sola and Wren, and half a wave hangs over Wren's bar | `cut8_mirel-tidecall_hit_066` |
| Garro | weak | fair | Big hammer, gold bursts. He still holds one hammer while a different one flies, and it looks aimed at the boss until it lands on the board | `cut8_garro-sunhammer_hit_076`, `_hit_090` |
| Orrin | fair | fair | The wall of light reads at once now, but it looks like a toy castle and hides his real shield. His attack is still one small star | `cut8_orrin-stonevow_hit_105`, `_hit_076` |
| Oska | fair | fair | The crescent turns away from the boss, toward Vessa, then a wave breaks over Thorne. Drops still cross names and bars | `cut8_oska-deepfang_hit_076`, `_hit_105` |
| Pyra | fair | fair | The coal is bigger but mostly black rock, and it covers her face on the way up. The hit is small | `cut8_pyra-flint_hit_066`, `_hit_076` |
| Quill | fair | fair | The torn ink ring is good. The flare hides his face and the thing he throws is a sliver | `cut8_quill-marrow_hit_066`, `_hit_076` |

## Bosses

| Boss | Attack | Round 9 | Now | Reason | Shot |
|---|---|---|---|---|---|
| Colossus | Strike | good | good | Root arm and fist on the right hero. Unchanged | `p9_b1_strike_travel`, `_after` |
| Colossus | Slash | no shot | fair | It is the strike again: a fist, not a slash. The iced column tells it apart, after the fact | `p9_b1_slash_travel`, `_after` |
| Colossus | Sweep | fair | good | Huge fist, heavy forearm, crosses in about 0.4 s. Biggest boss gain | `p9_b1_sweep_mid`, `colossus-sweep/0015` |
| Colossus | Hollow Crush | good | good | Roots and purple light. Unchanged | `colossus3_mega_t700` |
| Colossus | Board piece | fair | fair | The thorns are painted and the count is clear. The white needle and the crack (beige squares, white ring, triangles) are still code shapes | `p8_w7_spike_frame`, `p8_w6_place_f07`, `p8_w6_crack_f08` |
| Rime | Strike | good | good | One clear lance to Wren | `p9_b2_strike_travel` |
| Rime | Slash | fair | fair | The wedges and icicle are gone, but so is the cut: a white puff hides Sola | `p9_b2_slash_cut` |
| Rime | Sweep | weak | fair | A real wall that pushes heroes. Its front is a straight vertical edge, and it bleaches the hero it stands on | `p9_b2_sweep_mid`, `rime-sweep/0019` |
| Rime | Frost | fair | fair | Intent box clear and the line is now puffs. The burst still hides the boss, and haze washes the bars | `p9_b2_frost_front` |
| Rime | Whiteout | good | good | Hard, icy hit. The wind-up still bleaches two heroes and the intent box | `p9_b2_whiteout_hit`, `_windup` |
| Veil | Strike | good | good | Gold chain, clear bite | `p9_b3_strike_bite` |
| Veil | Drain | fair | fair | Dark ribbons that end in points: much better. They hang almost still, and the beads are plain blurry dots | `p9_b3_drain_siphon`, `veil-drain/0014` |
| Veil | Silence | fair | good | The health number is clear and the chain ring fits her. The hook still touches "-12" | `p9_b3_silence_seal` |
| Veil | Veil | no shot | **weak** | A pink scrap of cloth floats past Vessa's head, with a white stick and a purple smudge. Nobody is veiled | `p9_b3_veil_fall`, `_down` |
| Veil | Void Verdict | good | good | Still the most expensive-looking attack | `p9_b3_mega_plate` |
| Veil | Sweep (Lab only) | new | good | Gold blade with torn silk. Prettier than most attacks he really uses | `p9_b3_sweep_mid` |
| Cinder | Strike | good | good | Stream of moths, sparks on Sola | `p9_b4_strike_travel`, `_impact` |
| Cinder | Sweep | weak | good | A tall flame blade crosses all five with a burning floor behind. Nobody could miss it | `p9_b4_sweep_mid`, `cinder-sweep/0016` |
| Cinder | Wildfire | good | good | Cleaner: the rims behind the heroes are thin light now | `p9_b4_wild_sun`, `_wall` |

12 good, 6 fair, 1 weak.

## Motion

- **Is the figure smooth?** Yes, in all five clips. Hair, braid and ribbons sway, the picture slides slowly, nothing stutters.
- **Rubbery?** No. Faces and hands keep their shape. If anything there is too little life: from 0020 to 0041 the pose hardly changes,
  so it reads as a fine painting being slid along.
- **Too brief.** The break-out shows from 0042 to 0045 and is clear for two of those frames. The eyes get 0.55 s and the band 0.7 s. Mirel's big wave
  crosses in four frames (`cast-mirel/0043` to `0046`).
- **Jumps.** The one-frame painting at 0075 (fix 1). For Sola and Wren the eyes leave to the right while the band comes in from
  the right, so they cross and the bare row shows for a frame (`cast-sola/0018`). For the other three they push each other, which
  looks right. At a sweep's first hit the whole screen kicks sideways in one frame (`colossus-sweep/0012`); that suits a fist, less so a wave of fire.
- **Empty beats.** Flight to hit is tight, about 0.25 s. After the cast there is a quiet second, which is fair, since play is back.
- **Sweeps.** The pace is right, about 0.4 s to cross, and each hero's number pops as the front reaches them. Two gaps: in the clips the Colossus
  and Rime stand still while the attack comes from off screen, so nobody seems to throw it. And the five health bars stay
  full until about 0.4 s after the first number, then all drop at once (`rime-sweep/0024`).
- **Drain.** The ribbons hold one pose for about half a second. Only the beads move.
- **Board chain.** It reads as a build-up and never stalls. From the third link it is too much at once: matched gems are solid white
  shapes, old rings hang on, and damage numbers climb over the intent text (`board-chain/0034`, `0045`).

## Did the 15 fixes take?

| # | Fix | Result |
|---|---|---|
| 1 | White line on the gems | Yes, gone in all 17 casts |
| 2 | Attack leaves the right hero | Yes for most. Left over: Mirel's foam, Oska's direction, Sola's flare on Wren. Quill's flare hides his face |
| 3 | Garro's rings and toy hammer | Mostly. Gold and large now. Still two hammers, and thin bubble rings round the new blasts |
| 4 | Two sweeps nobody can see | Yes. Cinder fully. Rime can be seen but needs a better edge |
| 5 | Thorne's cut edge | Yes |
| 6 | Effects over health numbers | Yes for the hook, gems and icicle. Frost haze still washes them |
| 7 | Intent icon over its text | Yes, everywhere. The text wraps more now, which is fine |
| 8 | Flat shapes on the board | Half. Bursts and bolts are painted. Dots on sticks, thin circles and flat tails remain (`p9_j1_five_f04`, `p9_j1_slam`) |
| 9 | Rime's straight line | Yes |
| 10 | Small casts | Orrin and Moss yes, Pyra half |
| 11 | Drop on Pell's eye | Yes |
| 12 | Quill's flat ring | Yes |
| 13 | Colour cut-outs | Bosses yes. The heroes' own shield and heal outlines were not touched |
| 14 | "+1 MOVE" hidden | Yes |
| 15 | Test row figures | Yes, so Orrin and Quill are now properly rated |

## Fixes, in order of worth

Paths are under `Assets/Heroes/Presentation/`.

1. **Whole painting for one frame after every cast** (frame `0075` of `cast-vessa`, `cast-mirel`, `cast-thorne`, `cast-sola`,
   `cast-wren`). It fits the frame where the shot ends: `CutsceneDirector.Tick` calls `CineShot.Kill`, which uses `Destroy`, and that only
   takes effect later in the frame (read). The band's picture seems to lose its mask before it goes. The clip camera is fired by hand
   mid-frame, so players may never see it; I can't tell from pictures. Switch each owned object off (`SetActive(false)`) before
   destroying it in `Kill`, then run the Clips tests again. Cheap, and right either way. `Cutscene.cs`, `CineShot.Kill`.
2. **Give the break-out time** (`cast-vessa/0043` and `0044`, `cut8_vessa-coalheart_hit_060`). Start it at about 0.48 to 0.50 story time in place of
   0.56, and keep the end. That roughly doubles it, and the time comes out of the still stretch of the band, so the cast
   gets no longer. `Tuning/HeroBandTuning.cs`, `breakout.x`, `breakout.y` and perhaps `breakoutOwn`. Check that it does not cover the gather glow.
3. **The Veil Tyrant's veil** (`p9_b3_veil_fall`, `p9_b3_veil_down`). Drop a dark, wide silk over the whole hero from above, let it settle
   on head and shoulders, and tint the hero under it. Use the silk from his sweep. Lose the white stick. Also, two messages print over each
   other ("No Ember gems for 3 swaps" on "Veil: no Ember gems..."): keep one. `HeroesFx.cs` (it drops the ribbon, read), `Boss/VeilTyrant.cs` `VeilWind`.
4. **Match shots and the chain's clutter** (`board-chain/0014`, `0034`, `0045`, `p9_j1_five_f04`, `p9_j1_slam`). Players see these in every match. The
   hero's shot is a flat line with a dot on its end, and the gather to a special gem is the same dots. Give them the painted element bits the
   gems already use. Keep the white of a matched gem to one or two frames so its colour shows, and clear old rings when the
   next link starts. Stop the number column below the intent box. `HeroesFx.cs`, `BoardFx.cs`, `Tuning/BoardFxTuning.cs`, `DamageNumbers.cs`.
5. **Flat cut-outs behind heroes** (`cut8_thorne-mossback_hit_105`, `cast-thorne/0072`, `cut8_brann-ashward_hit_105`,
   `cut8_orrin-stonevow_hit_105`, `cast-sola/0056`, `board-chain/0034`). Same cure as the bosses got: added light at about 1.03. Thorne's is not added light and sits at 1.06 (read).
   Orrin's is added light at 1.05 and still looks cut out, so size matters as much. `Abilities/Shield.cs:311` with `Tuning/ShieldTuning.cs` `rimScale`,
   `Abilities/Rekindle.cs:80`, `Abilities/SelfShield.cs:86`, `Abilities/KindsBKit.cs:81`. I did not trace Sola's.
6. **Eye glints off the eyes** (`cast-wren/0015`, then `cast-sola/0015`, `cast-mirel/0015`, `cast-thorne/0015`). Wren's are on his ear and
   cheek. Sola's left one is beside the iris, Mirel's are at the corners, Thorne's left one is off the iris. Vessa's are right. They are hand-read numbers in one table, so
   this is ten minutes. Sola's closed eye should have none. `CutinBeat.cs`, `Table`. Add a shot at about 0.16 story time to the tests; no still catches the glint.
7. **Oska throws the wrong way** (`cut8_oska-deepfang_hit_076`, `_hit_105`). Open the crescent toward the boss and send it up. Bring the gathered
   drops in below the name strip, then up behind her. `Abilities/Surge.cs`, `Abilities/Nukex.cs`.
8. **Mirel's leftovers** (`cut8_mirel-tidecall_hit_066`, `cast-mirel/0045` to `0050`). The foam starts at the conch in the big picture, which by
   then is over Sola. End it with the band, or start it at her row figure. Let the crossing wave leave with the band or fade. `Abilities/HealX.cs` (the blow, read), `Abilities/Swell.cs`.
9. **Rime's wall and slash** (`rime-sweep/0019`, `p9_b2_slash_cut`). Give the wall a jagged, leaning front and cap its brightness so faces show. The slash
   needs one clear diagonal cut that outlives the white puff. `Boss/RimeWarden.cs`, `Tuning/RimeWardenTuning.cs`.
10. **Bosses that stand still in a sweep** (`colossus-sweep/0006` to `0014`, `rime-sweep/0006` to `0014`). Lean the body or swing a shoulder just before
    the front enters. Drop each health bar as its own hero is hit. `Boss/Colossus.cs`, `Boss/RimeWarden.cs`, `HeroesFx.cs`.
11. **Garro's two hammers** (`cut8_garro-sunhammer_hit_076`). Draw the flying one like the round one he holds, and hide the one in his hand until it lands.
    If the row picture can't lose it, throw a golden copy made of light. `Abilities/Temper.cs`, `Abilities/ForgeSig.cs`.
12. **Quill and Pyra** (`cut8_quill-marrow_hit_066`, `cut8_pyra-flint_hit_066`). Quill: move the flare to the quill's tip and throw a nib twice the size.
    Pyra: make the coal glow more than it is black, and start it at arm's length. `Tuning/HeroBandTuning.cs` `rowProps`, `Tuning/BandShotTuning.cs`, `Abilities/Stash.cs`, `Abilities/Stoke.cs`.
13. **Placing and cracking a board piece** (`p8_w6_place_f07`, `p8_w6_crack_f08`). Drop a painted thorn in place of the white needle. Replace the beige squares and white ring with bark chips. `BoardFx.cs`, `BoardLook.cs`.
14. **Make the Colossus's slash a slash** (`p9_b1_slash_travel`). Rake the claws down the hero and on down the gem column. `Boss/Colossus.cs`.
15. **Drain** (`veil-drain/0014`). Let the ribbons ripple or pull taut, and swap the plain dots for small gems or sparks. `Boss/VeilTyrant.cs`.
16. **Sola and Wren's band swap** (`cast-sola/0018`, `cast-wren/0018`). Let the eyes leave to the left for those two slots. `CutinBeat.cs`.

Do 1, 2, 5 and 6 first: they are small and touch most casts. 3 and 4 are the real work.

Next round needs clips of Oska, Garro, Orrin, Pyra and Quill, and of the Tyrant's veil. Those are the weakest left.

## Routine calls

- Ratings do not mark down the one-frame painting, since it may be a camera artefact. If players can see it, no full cast is better than fair.
- Cut-outs behind heroes did not cost Thorne or Brann their rating, since the cast reads without them.
- The blue or purple bubble on bosses in many `p9_*` shots is the test's own match just before, so I did not count it. The white ring on Sola in `p9_b3_veil_fall` is probably the same.
- The flat purple boss at the hit (about 0.15 to 0.2 s in clips) is the wanted hit freeze. I would not lengthen it.
- The Tyrant's sweep is rated but is Lab only. It is good enough to give him in a real fight.
