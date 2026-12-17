# ChatGPT prompt: 16 effect sheets made in Blender

Written 17 Dec 2026. Paste everything under the line into one new Work mode chat. It needs to be able to run Blender on this PC.

It makes three sheets and stops. Tell Claude "check the effects"; Claude looks at them and gives you the message to send
next. That way a wrong look costs three sheets and not sixteen.

None of them belongs to a hero, so they stay useful if the heroes change.

---

# The job

Make animated effect sheets for my own original fantasy puzzle game on phones, in Blender, by script. There are 16 in the list. Make the three in Part 1 first, then stop and report. Do not search the web and do not stop for small questions.

The game plays each sheet as a short moving picture on top of a dark fantasy scene, about 170 to 760 pixels wide, for less than a second. So big clear shapes matter much more than detail.

**Tools**
- Blender: `C:/Program Files/Blender Foundation/Blender 5.3/`. Run it without a window: `blender.exe -b -P script.py`.
- Python with Pillow and numpy for putting the frames together.
- If you cannot run programs or save files on this PC, say so and stop. Do not draw the sheets with image generation: the frames would not move smoothly from one to the next.

**Where**
- Everything goes in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-2/`. Sheets are named as in the lists below, for example `chain-3.png`. Scripts and `.blend` files go in `vfx-2/src/`, loose frames in `vfx-2/frames/<name>/`, moving previews in `vfx-2/preview/`.
- When you redo a sheet, first copy the old one to `vfx-2/old/<name>-t1.png`, then `-t2` and so on.
- Change nothing else on this PC, and nothing in the `heroes-unity` folder. Download nothing: no textures, no models, no add-ons.

**The look**
- Look at `C:/Users/pvpro/Documents/heroes-art-raw/flipbooks/contact-sheet.png` first. Those are the sheets the game has today. Keep their painted colours. Beat them in two things: they look flat, and they mostly swell and fade instead of moving. Yours should have depth, with parts coming toward the viewer and turning, and a real change of shape from start to end.
- Painted fantasy, not a photo and not a cartoon with black outlines. Few big shapes, two or three steps of light, crisp edges on the bright parts, very few tiny sparks.
- The outline must change: it opens fast, breaks into pieces or tongues, and the pieces leave. Never a round ball that only grows and fades.
- No two effects may be the same shape in another colour.

**Every sheet**
- One PNG, frames in a grid, read left to right and top to bottom, no gaps and no lines between them.
- The camera never moves, orthographic, seen straight from the front unless the list says otherwise. The middle of the effect stays at the middle of its frame.
- Nothing touches the edge of its frame. Keep 4 percent clear on every side. At its fullest the effect fills 80 to 90 percent of the frame, except chain-1 and chain-2.
- No ground, no cast shadow, no text, no logo, no character.
- **Light** sheets (fire, glow, energy): on pure black, 0 0 0, no transparency. The game adds them to the picture, so black means nothing. Soft glow must reach exactly 0 before the edge of the frame. Only the very middle may be pure white.
- **Solid** sheets (water, leaves, smoke, stones): on a transparent background, clean edges with no dark or light rim.
- **Grey** sheets: no colour at all, because the game colours them. Use the full range from dark to white.
- **One-shots**: 25 frames, played at 30 a second. The hit lands on frame 1, so frame 1 already shows a small, very bright start. Fullest between frames 4 and 9. Then it breaks up and leaves. Frame 25 is empty.
- **Loops**: the last frame runs into the first with no jump.

**How to make them**
- Use the Standard view transform, not Filmic or AgX, so black stays black and colours stay strong.
- Render at twice the size, then scale down. Render 25 real moments of one animation. Never blend between two frames.
- Fire and smoke: a fluid simulation is welcome if it bakes in a few minutes; otherwise moving, twisting meshes with animated noise. Choose what gives the clearest shapes.
- Use a fixed random seed, so a sheet can be made again.

**Check every sheet before you call it done**
1. Run `python C:/Users/pvpro/Documents/heroes-art-raw/vfx-2/check.py <name>`. Fix what it says until it prints OK. Do not edit `check.py`.
2. Look at the whole sheet, and at frames 1, 3, 6, 10, 15 and 20 at 170 pixels wide on a dark blue background, rgb 20 24 34. Can you tell what it is? Does the shape change?
3. Make a moving preview, `vfx-2/preview/<name>.gif`, on the same dark blue, at real speed, repeated. Add a light sheet to the blue; do not paste its black square on it.

Try at most three versions of a sheet, then keep the best and write down what is still wrong.

# Part 1: one of each kind. Make these three, then stop

| Name | Grid | Kind | What it shows |
|---|---|---|---|
| `chain-3` | 5 x 5 of 384 px | light, grey | The biggest moment in the game. A star of 7 to 9 thick, uneven blades of light bursts open, a few of them toward the viewer. A torn ring rushes outward, then the blades break into large splinters that fly off and burn out. |
| `cast-fire` | 5 x 5 of 384 px | light, colour | A hero's great fire spell. A white-hot core bursts into 5 or 6 heavy tongues of flame that roll over and curl back, deep red at the tips, orange inside. It ends as torn scraps of flame and a few embers. |
| `tumble-shard` | 4 x 4 of 128 px, loop | solid, grey | One broken piece of a gem with flat, sharp sides, turning over once in 16 frames. One side flashes bright as it catches the light. |

Then put the three in one picture, `vfx-2/part-1.png`, with six frames of each on the dark blue, and report: for each sheet the file, what `check.py` printed and anything you think is still weak. Then stop and wait for my answer.

# Part 2: only after I say go on

Keep everything I liked in Part 1 and change what I asked for.

| Name | Grid | Kind | What it shows |
|---|---|---|---|
| `chain-1` | 5 x 5 of 384 px | light, grey | Small brother of chain-3, about 45 percent of the frame: 4 short blades, no ring, over by frame 12 and empty after that. |
| `chain-2` | 5 x 5 of 384 px | light, grey | Between the two, about 65 percent: 6 blades and a few splinters, no ring, over by frame 18. |
| `ring` | 5 x 5 of 384 px | light, grey | A shockwave running out over the ground, seen from a little above, so it is three times as wide as it is tall. The front edge is thick, torn and bright, the far side thinner. |
| `gather` | 5 x 5 of 384 px | light, grey | The opposite of a burst: thick streaks of light are pulled in from all sides in a spiral and squeeze into a bright point. Fullest around frame 18, then the point snaps shut. Frame 25 is empty. |
| `orb` | 4 x 4 of 256 px, loop | light, grey | A ball of energy for something that flies: a bright core with two or three thick bands winding round it, in front and behind. |
| `smoke` | 5 x 5 of 384 px | solid, grey | One heavy puff that bursts out, rolls over itself and tears into pieces. Lit from the upper left, thick and round, not a mist. |
| `cast-water` | 5 x 5 of 384 px | solid, colour | A great water spell: a thick twisting spout breaks open and throws out sheets of water that tear into large drops. Deep blue to light blue with white foam edges. It must be liquid, not ice or jelly. |
| `cast-leaf` | 5 x 5 of 384 px | solid, colour | A great nature spell: three or four thick vines shoot out in curves, big leaves snap open along them, then the leaves tear loose and spin away. |
| `cast-light` | 5 x 5 of 384 px | light, colour | A great sun spell: a golden disc flashes open like a flower with broad petals of light, some toward the viewer. The petals turn a little, then split into long rays and go out. |
| `cast-shadow` | 5 x 5 of 384 px | light, colour | A great shadow spell: a violet crescent rips open, its torn edges peel outward, thick wisps are dragged out and curl round, then it all collapses inward. Bright violet edges, because black cannot be seen. |
| `tumble-rock` | 4 x 4 of 128 px, loop | solid, grey | One chipped piece of stone turning over once. |
| `tumble-leaf` | 4 x 4 of 128 px, loop | solid, colour | One green leaf with a light middle vein, flipping over once and showing its paler back. |
| `tumble-feather` | 4 x 4 of 128 px, loop | solid, grey | One soft curved feather rocking and turning over once. |

At the end, run `check.py` with no name so it covers all 16, make one picture with six frames of every sheet, `vfx-2/all.png`, and give me one line for each sheet: the file, OK or not, and anything still weak.
