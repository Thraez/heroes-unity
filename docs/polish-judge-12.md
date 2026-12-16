# Polish judge 12: hero poses and moving effects (16 Dec, main at b288324)

Raw frames are in `_run/clips/<name>/`, shots in `_run/r12/shots/`, last round in `_run/r11/`. A clip runs 30 frames a second, so one
frame is 0.033 s. No code was changed and nothing was run. "Read" means I found it in the code. Any other cause is a guess from the picture.

## The verdict

The owner asked for real animation, a hit frame, and effects instead of sliding pictures. **The first half is there and it works. The
second half is mostly not on screen.**

- **Poses: yes.** A chain now has heroes swinging at the boss, and a sweep rolls hurt poses down the row. This is the biggest gain in life so
  far. Casts are less good: the big band hides the windup, and the strike changes size just before the hit.
- **Moving effects: no.** The new flipbook sheets don't draw when played as single pictures, and the old paintings were taken out to make room for
  them. Fire on burning heroes is gone altogether. Fix this before judging the effects again.

## The sheets do not draw

`flipbook-show` is the clip made to show them, each 700 to 900 px wide over the hero row. Frames `0000` to `0396` show only the idle
fight. Measured against frame 0, the picture changes by 12 of 255 at most there, which is the boss and heroes breathing. It jumps to 22 at
`0408`, when the same sheets play as particles, and drops back after. The two bending trails at the end (`0436` to `0492`) don't show either.

The fight clips agree:

- `cinder-burn/0028` to `0056`: five heroes take Wildfire and no flame stands on any of them. Round 11 had tall flames there. Compare
  `p9_b4_wild_wall` in both shot folders.
- Brann is the plainest proof. Round 11 has a fire burst on the boss in `cut8_brann-ashward_hit_090` and `_105`. The same shots this round have
  only the number. `BandShot.Mark` skips the painting when the fire sheet is loaded (read), so nothing is left.
- `cast-vessa/0057` to `0065`: the ring of flames round her blast is gone.
- The flame Vessa throws does draw (`cast-vessa/0048` to `0052`). It uses the same sheet kind through another route, `ElementFx.Part`.

**Likely cause, read in the code but not run.** `ElementFx.Part` and the pose smear make their object with a `CanvasRenderer`. `Fx.Flip` and `Fx.Trail` add
their graphic to the bare object from `FxStage.Group`, which has none. Unity's `Graphic` is meant to add a missing one, but it tests with
`ReferenceEquals(..., null)` (`Graphic.cs` line 469). In the Editor a failed `GetComponent` returns a stand-in object that fails that test, so
nothing is added and `Rebuild` quits without an error. If that's right, the sheets are missing in the Editor and in our clips but may show in the phone build.
Check the phone build too.

**Why the tests passed.** `FlipbookPlay` checks frame numbers, and the clip test checks that the files load. Neither looks at a pixel.

## The five posed heroes

Every cast has the same timing. The band covers the row until about `0044`, the strike holds from `0046`, the hit lands at `0053`, the
follow-through runs to `0064`, and the base pose is back at `0065`.

| Hero | Cast | Windup, hit, follow-through | Leaves the prop? | Jump in size or place | Frames |
|---|---|---|---|---|---|
| Vessa | **good** | Strike and follow read. The windup is a ghost behind the band | Yes, right off the tongs. The best of the five | Almost none | `cast-vessa/0046`, `0050`, `0053`, `0056` |
| Thorne | fair | The only windup you can see: fists up, then down. The follow hides behind the ward | Yes, the slab rises between his fists | Big. The strike is far larger than the row, then shrinks | `cast-thorne/0044` to `0046`, `0051` to `0053` |
| Sola | fair | Strike and ribbon circle read well. No windup | Nearly. The star sits at her wrist, over Wren's face | Two Solas at once for two frames | `cast-sola/0046`, `0051`, `0056` |
| Mirel | fair | Strike and follow read, quietly. No windup | Not clearly. The water wraps her face before it goes | Double image for two frames | `cast-mirel/0046` to `0048`, `0051` |
| Wren | **weak** | A good strike, then he vanishes behind Sola and pops back. No windup or follow | Yes, but at the screen edge, with a thread across his face | The worst: gone for 14 frames | `cast-wren/0046`, `0051` to `0064`, `0065` |

| Hero | In a chain | Hurt | Cheer | Reason and frames |
|---|---|---|---|---|
| Vessa | good | good | good | The smear shows the swing. Her arm covers her face when hurt, and the tongs go up in the cheer. `row-chain/0016`, `row-hits/0008` to `0019` |
| Mirel | good | fair | good | Clear with her arm out. Her flinch is small. `row-chain/0032`, `row-hits/0024` |
| Thorne | fair | good | good | His raised arms are the biggest pop in the row, but the strike hides his face and his neighbours. `board-chain/0058` to `0060` |
| Sola | good | good | good | The clearest change of shape. The white arrival glow sits on her body during the strike. `row-chain/0024`, `board-chain/0010` |
| Wren | fair | fair | good | Half the strike is off the screen. `board-chain/0050` to `0052`, `cinder-sweep/0022` |

**Chain: good.** Two frames of windup and three or four of strike are enough. You can tell who hit, even at five links. A match strike cuts
straight to base with no follow pose, which is fine for small links and flat for the last one. In `board-chain-short` the shot leaves about
four frames after the strike (Vessa strikes at `0009`, the flame leaves at `0013`), so the arm and the attack are out of step.

**Hurt: good, and the best new thing.** `cinder-sweep/0012` to `0024` against round 11 is the clearest before and after of the round.

**Down: weak.** I only have Thorne. He cuts to a bowed standing pose and dims (`row-hits/0040` to `0050`). There is no drop, no knee, and no
get-up beat when he returns (`0085` to `0092`). From the art alone: Vessa (leaning on her tongs) and Sola (hands on knees) good, Wren fair, Mirel weak, as she looks asleep. None has been seen moving.

**Cheer: good.** It is staggered, bouncy and easy to read (`row-cheer/0004` to `0014`), then nearly still behind the Victory panel.

## The effects that changed

| Effect | Rating | Moves like the real thing? | Softer than the old painting? | Frames |
|---|---|---|---|---|
| Wildfire on heroes | **weak** | There is none. Only the side walls and sparks | Yes. The flames are gone | `cinder-burn/0028` to `0056` |
| Fire hits | **weak** | The moving burst doesn't show | Yes. Pyra's boss hit keeps its old look, since that is still a painting | `flipbook-show/0000` to `0396`, `cast-pyra/0053` |
| Vessa's thrown flame | **good** | Yes. It stretches and curls off the tongs | No, stronger | `cast-vessa/0048` to `0052` |
| Vessa's blast | fair | Partly. The coals tumble, but the fire behind is one fading picture | Yes. Round 11 had bright flames and tongues all round. Now one tongue is left and the middle is dark coal | `cast-vessa/0053` to `0065` |
| Water hits | fair | Yes. Drops break off and fall | Yes. Lighter and smaller on the boss. The thin rings over the row look like stray lines | `cast-mirel/0054` to `0059`, `veil-veil/0006` to `0014` |
| Pell's water rope | good | Yes, it bends | No | `cast-pell/0046` to `0052` |
| Leaves on a match | good | Yes. They scatter and drift. These are particles, not the sheet | No | `board-chain/0052` to `0060` |
| Thorne's swirl and dust | **weak** | Neither shows. The slab and ward carry the cast | About the same | `cast-thorne/0046` to `0064` |
| Light flashes | **weak** | The sheet doesn't show. Sola's star is the painted hand-over flare, swelled and faded | About the same | `cast-sola/0045` to `0048` |
| Wren's wisps | **weak** | No smoke rises from the cut | The cut itself is unchanged | `cast-wren/0053` to `0064` |
| Rime's ice hit | fair | Loose see-through shards. No moving shatter seen | About the same. It still bleaches Sola | `rime-sweep/0018` |
| Colossus's dust | fair | The trunk and torn bark sell it. No dust cloud seen | No | `colossus-sweep/0012` to `0024` |
| Board blasts | fair | No. Every colour gets the same orange bars and glass chips | Bright, short, and all alike | `board-blasts/0004`, `0036`, `0072`, `0104`, `0140` |
| Veil's void light | fair | Drain still moves well. The cloth is still a stiff slab | Same as round 11 | `veil-drain/0014`, `veil-veil/0006` |

**Marks on the boss: fair.** Sola, Wren, Orrin, Quill, Garro, Thorne, Dawn and Ione still show one still picture held for 10 to 20 frames and faded.
That is the "moving pngs" the owner meant. Brann's boss shows only a number, for the reason above.

**Is the screen too busy? No.** Even the `worst-*` clips stay readable, with 19 to 24 particle systems alive. That count flatters us while
the sheets are missing, so check it again after fix 1. Three places are too bright: the white blob over about four cells where a prism
forms (`board-chain/0014` to `0020`), the Wildfire white-out (`cinder-burn/0024`), and Sola's boss turning cream (`cast-sola/0053` to `0060`).

## Fixes, in order of worth

1. **Make the sheets and trails draw.** Put `[RequireComponent(typeof(CanvasRenderer))]` on `FlipGraphic` and `FxRibbon`, as `LivingFigure` already has. Add a test that compares pixels with and
   without each sheet. Then film all the clips again and judge the effects again, because this table will change.
2. **Show the windup in casts.** Once the band clears, give the row figure 3 to 4 frames of windup, then strike. Take that time from the five
   frames of still strike, so the cast gets no longer.
3. **One figure, one size, through the hit.** End the double image at `0045` and `0051` to `0052`. Hold the strike until two or three frames after the
   hit, as Vessa already does, then follow.
4. **Keep Wren in view.** `PoseShift` in `Poses/HeroesGame.Poses.cs` draws an edge hero behind his neighbour in both strike and follow (read). Draw
   him in front for the whole cast, and bring the shuttle in from the edge.
5. **Fire match shots on the strike frame, from the prop tip.** Move the white arrival glow off the body to the prop or the feet.
6. **Make the boss marks move.** Let them open, tear and break into bits. Give each colour its own board blast. Brann's hit should come back with fix 1.
7. **Down and get-up.** A drop of 3 or 4 frames with a thud, and a short rise on revive. Use the follow pose on the last link of a chain.
8. **Small ones.** The chain count still prints on Wren's note (`cast-wren/0090` to `0102`). Remove Mirel's rings over the row. Shrink the prism blob.

Fixes 1 to 4 are worth a round. I would not ship round 12's effects without fix 1, since burning heroes and Brann's hit look worse than in round 11 in the Editor.

## Ready for the other twelve?

**The system is ready. The cast timing is not.** Poses load by folder, the points sit in one tuning file, and chains, hurt and cheer work. So the art can start
now. Do fixes 2 to 4 before wiring the new heroes in, or twelve more casts will get the same hidden windup and size jump. Draw one hero first, wire
it, and look at the frames before ordering the other eleven. Pick one who stands at the edge, as that is where it breaks.

What their art should do differently:

- **Aim up and inward.** The boss is above the middle. Wren's prop leaves his canvas on the right, so half his strike is lost. Keep every prop
  tip at least 80 px inside the 768x896 canvas.
- **Draw every pose at one body size.** Vessa and Wren needed their strikes scaled by 1.12. Check head height across the set before delivery.
- **Make windup and strike opposites.** Coiled, low and back, then open, high and forward. Judge them as black shapes at 200 px tall.
- **Keep the face in the strike.** Thorne's is hidden, and the strike is the frame people remember.
- **Leave clear space round the prop tip.** The attack starts there. Mirel's shell is so close to her head that the water covers her face.
- **Add a second strike frame.** One just past the hit, with hair, cloth and prop dragged along, would do more than any other extra drawing.
- **Make down a real collapse.** On a knee or slumped, head low. Thorne's down is hard to tell from his follow.
- **Make hurt big.** Vessa's arm over her face works. Mirel's is too quiet at phone size.
- **Make idle-b differ or skip it.** Wren's two idles look the same.
- Keep what works: hips fixed at (384, 728), the same light, the same line weight.

## Routine calls

- I rated what is on screen, not what the code means to show. An effect whose sheet is missing is weak even if the sheet is good.
- The bursts at Sola's and Vessa's hands are paintings, not sheets: `TickHandOver` in `Cutscene.cs` draws them for every hero (read).
- The siphon and frenzy `worst-*` clips show one hero in the band and another in the row. The test swaps only the cast, so I didn't count it.
- Heroes without poses got no cast rating. Their casts look like round 11 apart from the rows above.
- `cinder-burn` had no clip last round, so that comparison uses stills.
