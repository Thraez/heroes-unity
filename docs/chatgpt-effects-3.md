# ChatGPT prompt: effects round 3, water, fire and cloth

Written 29 Dec 2026. Two jobs that can run at the same time, one in each ChatGPT account, each in a new Work mode chat that
can run Blender on this PC. Send this line and change only the letter:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md` and do Job A. Work through it without stopping to ask.

When one is done, tell Claude "check the effects".

---

# Rules for both jobs

You make animated effect sheets in Blender, by script, for my own original fantasy puzzle game on phones. Each one replaces a
sheet the game has now, so its size and the meaning of its frames are fixed. Only the picture gets better.

**Read first**
- `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-1.md`, the sections "Tools", "The look" and "How to make them". They still hold,
  except the frame counts and the folder, which are below. You only read in `heroes-unity`. Change nothing there.
- The sheet you replace, in `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Resources/VFX/`, and the script that made it, in
  `heroes-unity/Tools/flipbooks/` or its `blender/` folder. You may copy a script into your own folder and start from it.
- The bar: `cast-water.png`, `cast-fire.png` and `cast-leaf.png` in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-2/`. Look at them before you start.
  Yours must stand next to them and look like the same game: painted, deep, rich in light and dark.

**Where**
- Finished sheets: `C:/Users/pvpro/Documents/heroes-art-raw/vfx-4/`. Scripts and `.blend` files in `vfx-4/src/`, loose frames in `vfx-4/frames/<name>/`, moving
  previews in `vfx-4/preview/`. The other job uses the same folder, so touch only your own names.
- Change nothing else on this PC. Download nothing.

**Every sheet**
- Keep the exact size in pixels, the grid and the frame order given below. PNG with a transparent background, clean edges, no dark or light rim.
- Things stay where they are in the frame of the old sheet. Lay your frame over the old one to check: the game places it by those pixels.
- Leave 3 percent of each cell empty at every side, unless it says that something touches an edge.
- Render at twice the size and scale down. Fixed random seed. No text, no logo, no characters.
- It must read at the size on the phone, about 150 pixels wide for a square. Big shapes, two or three steps of light, no fine noise.

**Check each sheet**
1. Size and grid are right, every frame has a picture unless it says empty, and a loop runs from its last frame into its first with no jump.
2. Make `vfx-4/preview/<name>.gif` at the speed given, on rgb 20 24 34, and `<name>-old-new.png` with the old sheet above and yours below.
3. Look at both at phone size. Is yours clearly better? If not, try again, up to three versions. Keep the best.

At the end write in the chat, for each sheet: the file, the size, and one line on what is still weak. Make `vfx-4/job-a.png` or `job-b.png` with
all your old-new pictures under each other.

# Job A: the burning square, the pool, and the light that flies

A swarm of fire moths flies over a board of gems. Squares it leaves catch fire. One square is a pool, and the player lures the swarm into it.
A coloured gem stands in the middle of each square, between the picture behind it and the picture in front, and must stay easy to see.

1. **`lure.png`**, replaces `flip-lure.png`. 1536 x 1152, 8 columns and 6 rows, 48 cells of 192 px. Four loops of 12 frames, played at 12 a second:
   - Frames 0 to 11, **fire behind the gem.** Now it is flat, like a sticker. Wanted: a square of scorched, cracked stone with a red glow in the cracks, and real
     tongues of flame licking up along the left, right and back edges, curling and breaking off. The middle stays dark and calm: a gem stands there.
   - Frames 12 to 23, **fire in front of the gem.** Low flames along the bottom edge only, in the lowest quarter of the cell, with a few sparks rising.
   - Frames 24 to 35, **the pool.** Now it is flat rings. Wanted: a square basin of deep, clear water seen from above, with a stone rim, light playing on the surface, soft
     ripples running to the edge, and a cool glow from below. It must look like the safe, inviting place on a burning board, and never like ice or a portal.
   - Frames 36 to 47, **water in front of the gem.** A low wave lapping along the bottom edge, in the lowest quarter, with one or two glints.
2. **`pool-splash.png`**, new. 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, one time at 30 a second. The swarm falls into the pool: this is the winning moment. A crown
   of water shoots up and opens toward the viewer, thick sheets tear into big drops, steam bursts from the middle where the fire goes out, and a few dead
   embers fly. Frame 1 is already bright. Fullest at frames 6 to 9. The last frame is empty.
3. **`rescue-light.png`**, new. 1024 x 512, 4 columns and 2 rows, 8 cells of 256 px, a loop at 14 a second. Light, so on pure black, 0 0 0, not transparent, and grey only, because the game
   colours it. A small bright wisp that flies to the right: a round head with a clear edge and a soft tail of two or three ribbons that wave behind it. The game
   turns it and moves it. Now this is only a hard white spike.

# Job B: Halda's deep water, and the Tyrant's cloth

Halda is a deep sea diver. Her spell opens the floor of the board, and the sea comes up under the boss.

1. **`fathom-rise.png`**, replaces `flip-fathom-rise.png`. 928 x 1008, 4 columns and 3 rows, 12 cells of 232 x 336 px, one time at 17 a second. A column of deep sea water that
   shoots up from the bottom edge of the cell, stands, and falls apart. The lower end touches the bottom edge. Now it looks like carved stone: too many small
   lumps, hard shine, orange stains and no flow. Wanted: heavy, smooth sheets of water that stream upward and roll over at the top, dark blue inside, clear
   turquoise where light comes through, thick white foam only at the crest. No orange. Fullest at frames 6 to 8, then it tears open and drops. The boss behind it should
   show through a little.
2. **`fathom-crown.png`**, replaces `flip-fathom-crown.png`. 1536 x 624, 4 columns and 3 rows, 12 cells of 384 x 208 px, one time at 22 a second. The wide splash that comes out of a long hole
   when the floor falls into the sea. Now it is a lumpy ring. Wanted: a long, low wave that bursts up along the whole width, curls outward to both sides, and throws big
   drops. The same water as the column. Fullest at frames 4 to 6, the last frame almost gone.
3. **`dark-curtain.png`**, replaces `flip-dark-curtain.png`. 1728 x 1344, 12 columns and 2 rows, 24 cells of 144 x 672 px, at 14 a second. A heavy velvet curtain that hides one column of the board.
   The top edge of the cloth touches the top of the cell.
   - Frames 0 to 7 it falls open from the top, with weight: the hem overshoots and settles.
   - Frames 8 to 15 it hangs and sways, played there and back. **Its middle is see-through, about as much as in the old sheet, because gems behind it must keep their
     colour.** The folds and both edges are richer: deep wine red velvet with soft light on the folds, an embroidered gold hem with small tassels, and wisps of dark
     mist at the foot.
   - Frames 16 to 23 it is torn away: it rips from the middle in long pieces that swing and fall out of the cell. The last frame is empty.
4. **`tumble-cloth.png`**, new. 512 x 512, 4 columns and 4 rows, 16 cells of 128 px, a loop at 24 a second. One torn scrap of the same velvet with a bit of gold hem, turning over once while it flutters.
   Now the game throws plain triangles.
