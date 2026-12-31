# ChatGPT, round 9: the hourglass, the burned tree and the healed tree, the fire line

Written 31 Dec 2026. Send this one line in a new Work mode chat:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-9.md` and do all of it, part 1 to part 5. Work through it without stopping to ask.

When it is done, tell Claude "check jobs 9".

---

# Rules

The rules are those at the top of `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-8.md`, under "Rules". Read them first; they all hold here. The most important ones again:

- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where a part says.
- No letters and no numbers in any picture. Keep every try. If the image quota runs out, go on with part 4 and part 5, then try the pictures once more.
- At the end write one line for each file: the best try, and anything still wrong.

# Part 1: the hourglass (pictures)

In the Sealed Vault three blue squares on the gem board belong together. Clear all three and the door stays open longer. Save in `C:/Users/pvpro/Documents/heroes-art-raw/special/vault/`, next to `lock-cell.png`, which it must match in weight and style.

1. `sand-cell.png`, 512 x 512, transparent: a square frame for a square on the gem board. A gem lies on top, so the middle 80 percent stays empty. Cold blue steel with pale blue light in its corners, as thin as `lock-cell.png`. It must be told apart from that golden frame at a glance, also by someone who can't tell colours apart: give its corners a round shape where the other has pointed ones.
2. `sand-mark.png`, 256 x 256, transparent: a small hourglass, dark steel frame, bright blue sand, a thick dark outline. It sits in the corner of a square, so it must be clear at 48 pixels wide. Few big shapes.
3. `sand-turn.png`, 1024 x 1024, transparent: the same hourglass large and in detail, half turned over, its blue sand streaming.
4. `sand-sheet.png`: `lock-cell.png` and `sand-cell.png` side by side over a red, a blue, a green, a yellow and a violet gem, 180 pixels a square, with `sand-mark.png` in the corner of the blue one.

# Part 2: the tree that burned (pictures)

The Hollow Colossus, our tree boss, comes back later in the game, changed. Open every picture in `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Art/Bosses/hollow-colossus/` first. It is the same creature in the same poses, so each picture here is an **edit** of one of those: same size, same outline, same feet on the same row, same place of eye and hands. The game swaps one for the other.

Save in `C:/Users/pvpro/Documents/heroes-art-raw/colossus-burning/`, named like the originals with `colossus-burning` in place of `hollow-colossus`: the bust, `-figure`, `-break`, `-cutin` and `-splash`.

Then its poses, which matter just as much, because the game moves the boss with them: edit every picture in `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Resources/Poses/hollow-colossus/` the same way, same size and same place to the pixel, and save them under the same names in `colossus-burning/poses/`.

**What happened.** The forest burned and it did not fall. The bark is black and split. Deep in the cracks it still glows, dark orange, brightest in the hollow of the chest. The leaves are gone; a few bare branches smoke. It looks tired and dangerous, not like a demon: no flames all over it, no horns, no lava rivers.

# Part 3: the tree that healed (pictures)

The same creature again, in the same way. Save in `C:/Users/pvpro/Documents/heroes-art-raw/colossus-blooming/`, named with `colossus-blooming`: the bust, `-figure`, `-break`, `-cutin` and `-splash`. Its poses go to `colossus-blooming/poses/`.

**What happened.** Spring came back to it. Young green bark grows over the old wounds, moss hangs from the arms, and white and pink blossom fills the branches. The hollow in the chest holds soft green light. It is calm and very strong. It is still a boss: heavy, huge, not sweet.

Then `colossus-sheet.png` in the folder `colossus-blooming/`: the original, the burned one and the healed one side by side on one ground, large, and once 300 pixels high. Could you tell all three apart at that size?

**What to avoid in parts 2 and 3**, because the owner turned down the last giants for looking machine made: equal detail everywhere, glowing cracks spread evenly like a net, perfect mirror symmetry, fog that hides unclear shapes, and a glow round everything. Pick one place to look at. Leave large areas quiet.

# Part 4: moves for all of it (Blender)

Save in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-9/`, scripts and `.blend` files in `vfx-9/src/`. Each sheet is transparent, 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. Your round 8 sheets were a little thin: fill at least half the cell at the peak, with three sizes of particle and one clear main shape.

1. `sand-burst.png`: an hourglass turns. A ring of blue sand whips round once and bursts outward in a spiral, big grains near, fine dust far. Over by frame 20.
2. `blossom-open.png`: a blossom opens on a square, five petals unfold one after another, pollen floats off. The last frame is the open flower and stays.
3. `blossom-heal.png`: petals and green light rise from the bottom of the cell and gather at the top. Fades by frame 22.
4. `ember-root.png`: a root on the ground catches fire. A line of fire runs along it from left to right, it cracks, and embers rise.
5. `fire-edge.png`: a wall of low fire along the left side of the cell, tongues licking to the right, no more than 60 percent of the width. A loop: frame 24 runs into frame 1. It can be laid above itself without a visible seam.
6. `frost-edge.png`: the same place and the same rules in ice: crystals grow from the left side, cold mist creeps ahead of them. A loop.

Then `vfx-9/job.png`: frames 3, 8, 14 and 20 of each on a dark ground, large, and once 200 pixels wide. Lay three `fire-edge` cells above each other on it as well.

# Part 5: bug hunt 11 (read only)

Read `docs/bosses-and-levels.md`, `Assets/Heroes/Logic/Rules.cs` (search for "Vault"), `Presentation/Boss/SealedVault.cs`, `Presentation/BoardFx.Vault.cs` and every place that names `IsVault` or `g.vault`, in `C:/Users/pvpro/Documents/heroes-unity`. Look for real mistakes in the new vault level and in what it shares with normal fights: moves counted twice or not at all, a square that is cleared but stays marked, a win and a loss on the same move, special gems, a Rush, abilities, a restart, the pause page, the results, the stars, a lost level played again on easier.

Save `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-11/findings.md`. For each: the file and line, how a player gets there step by step, what happens, what should happen, and how sure you are. Only mistakes you can follow in the code from start to end. Change nothing.
