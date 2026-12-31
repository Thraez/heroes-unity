# ChatGPT, one job with everything that is open

Done, 31 Dec: everything is in the game (`Tools/flipbooks/pack_vfx7.py` makes the copies) except `map-4.png`, which waits for chapter 4. All 11 findings of bug hunt 9 are fixed.

Written 31 Dec 2026. Send this one line in a new Work mode chat:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-7.md` and do all of it, part 1 to part 5. Work through it without stopping to ask.

When it is done, tell Claude "check jobs 7".

---

# Rules

This is my own original fantasy puzzle game for phones: painted heroes, a gem board and big bosses. Never copy another game, artist or brand.

- Do the parts in order. Do not stop for small questions and do not search the web.
- **If the image quota runs out,** do not stop: go on with what needs no image quota (the Blender sheets in parts 2 and 3, then part 5). When the rest is done, try the missing pictures once more. Then write which files are still missing.
- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where a part says. Download nothing.
- Look first at what is already there. A finished file from an earlier try stays; go on after it.
- Keep every try. A second try ends in `-t2`, a third in `-t3`. At most three tries, then copy the best to the plain name and write down what is still wrong.
- Pictures follow the STYLE paragraph in Chat 1 of `C:/Users/pvpro/Documents/heroes-unity/docs/boss-chatgpt-messages.md`. Transparent means really transparent, with no rim. If your tool can't, use flat green 0 200 60 and say so.
- Blender sheets follow "Read first", "Every sheet" and "Check each sheet" in `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md`, but these sheets are all new, so there is no old one to match.
- No letters and no numbers in any picture.
- At the end write one line for each file: the best try, and anything still wrong.

# Part 1: the places of the special levels (pictures)

A special level is a fight on a board with another shape. Each needs its own place, so the player sees at once that this is not a normal fight. Save in `C:/Users/pvpro/Documents/heroes-art-raw/special/`.

**Three backgrounds,** each 1024 x 1536, painted to all four edges, no people and no creatures. Use `C:/Users/pvpro/Documents/heroes-art-raw/hollow-colossus/bg-v1.png` as the reference for how dark, how soft and how detailed. A big boss stands in the middle of the upper half and heroes stand in front of the lower half, so the middle stays calm and dark. The detail is at the sides.

1. `pass-bg.png`, the Narrow Pass: a deep, tight mountain gorge. Two dark rock walls lean towards each other and leave only a thin strip of cold evening sky. Old rope bridges and roots hang between them. Moss green and brown, one warm light far behind.
2. `flood-bg.png`, the Flood: a huge drowned stone hall. Water pours in between the pillars at both sides and stands high on the floor, with pieces of ice in it. Deep blue and teal, white foam, a few warm lamps still burning above the water.
3. `prison-bg.png`, the Missing Friend: a round tower room with a broken roof. Heavy chains run from all sides into the dark. Violet and cold grey, one beam of soft golden light from above.

**Three badges** for the map, each 512 x 512 and transparent: a round painted medal with a worn gold rim that fills 94 percent of the picture. They are shown only 112 pixels wide, so each has one big, clear shape.

4. `badge-pass.png`: two dark cliffs with a bright gap between them.
5. `badge-flood.png`: one big breaking wave.
6. `badge-prison.png`: a small golden light behind crossed chains.
7. `special-sheet.png`: the three badges large and once 112 pixels wide, on a dark brown and on a dark blue ground.

# Part 2: the caged friend (pictures 1 to 3, Blender for 4 and 5)

In the level "The Missing Friend" one of the five heroes is locked in a cage on the board. The player breaks the cage, and the hero joins the fight. Save in `C:/Users/pvpro/Documents/heroes-art-raw/special/cage/`. Everything is transparent.

1. `cage.png`, 512 x 512: a small, strong cage of dark violet iron, seen straight from the front, nearly square, filling 94 percent of the picture. Thick bars at the edges and only two thin bars across the middle, because a round hero portrait lies behind them and must stay easy to recognise. A heavy lock at the bottom.
2. `cage-cracked.png`: exactly the same cage in the same place, hit once. One bar is broken, the lock is bent, golden light shines through the cracks.
3. `chains.png`, 768 x 1024: crossed chains with a lock in the middle, for laying over the tall picture of the locked hero. The upper third stays free, because the face is there.
4. `cage-break.png`, made in Blender: 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. The cage from picture 1 bursts from inside. Frames 1 to 4 it swells and light comes through, frame 5 is the flash, then bars, lock and links fly to different distances, turn and fall. Golden light in the middle, violet iron outside. The last 3 frames are almost empty.
5. `cage-hit.png`, made in Blender, the same grid and speed: one hard hit on the iron. Sparks and a short ring of light, a few splinters of metal. It is over by frame 18 and the rest is empty.
6. `cage-sheet.png`: 1, 2 and 3 on a dark violet ground, once large and once 176 pixels wide, with a round coloured disc behind the cage.

# Part 3: long chains (Blender)

One move can set off a chain: gems fall, match again, and again. That is the best moment of the game, and a long chain has to look clearly bigger than a short one. These effects play behind the chain counter. Save in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-7/`, scripts and `.blend` files in `vfx-7/src/`. Each sheet is 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. The middle 40 percent of every cell stays nearly empty, because the number stands there. Paint them in warm white and pale gold with soft grey shadows: the game colours them.

1. `chain-small.png`, a chain of 3: one quick ring of light with a few sparks that fly up. Light and short, over by frame 14.
2. `chain-mid.png`, a chain of 5: a ring of flame that turns once round the middle and throws off sparks in uneven sizes. Over by frame 20.
3. `chain-big.png`, a chain of 8 and more: the ring bursts open like a crown. Long tongues of light shoot out to different lengths, shards of light fly after them, and embers sink at the end. No two frames alike.
4. `chain-loop.png`: a calm ring of embers that turns slowly while the chain still runs. Frame 24 runs into frame 1.

Then `vfx-7/job.png`: frames 3, 8, 14 and 20 of each on a dark ground, large, and once 200 pixels wide. The three steps must be easy to tell apart at the small size.

# Part 4: the map of chapter 4 (picture)

Save as `C:/Users/pvpro/Documents/heroes-art-raw/ui/maps/map-4.png`, 1080 x 2400. It belongs to `map-1.png`, `map-2.png` and `map-3.png` in the same folder: look at them first and keep the same view from above, the same brush, the same darkness and the same calm middle, where the path and the words lie. The game draws the path, so paint none.

"The night library": midnight violet and ink black with ivory paper and small candle lights. At the edges stand huge crooked bookshelves that grow out of dead trees, stairs that lead nowhere, and drifts of torn pages like snow. At the top a tower with a giant open window, and in front of the moon the far shadow of a huge bird of paper.

# Part 5: bug hunt 9, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-9/`. Findings from hunt 8 are in `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-8/`. Numbers 1 to 8 are fixed, except that today's fight ignores the star number on purpose, and 9 and 10 stay as they are on purpose. Do not report them again unless a fix is wrong. You read and report. You change no code.

Read the newest commit on main and write its number in the report. The scope is what changed since commit `c0f575d3`: `git diff --stat c0f575d3 HEAD -- Assets/Heroes`. In this order:
1. **Boards of four and six rows.** The height is `Game.GR` in the rules and `FightLayout.Rows` on the screen. Look for any place that still counts on 5 rows, 25 squares or 200 pixels a row: rules, bosses, hero abilities, effects, the hand of the tutorial, finger input. Look at what happens when a fight with six rows is followed by one with five.
2. **The special levels** (`ChapterData.special`, `JourneyData.SpecialFrom`, `IsSpecial`, `Step`, `ChapterProgress`, `ChapterScreen.MakeSpecial`, `ResultsScreen.ShowChapter`). Their place in the journey is a number from 1000 up. Look for any place that uses such a number to read the normal list of fights, for stars that are counted twice or not at all, and for a wrong button after a win, a loss, a restart or a reset of the journey.
3. **The fixes for hunt 8.** Does each one hold, and did it break something next to it?
4. **The new pictures of The Last Folio** (`Presentation/Boss/LastFolio.cs`, `Presentation/BoardFx.Pages.cs`). Look for an effect that outlives its fight or a paper bird that flies to a hero who is gone.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.
