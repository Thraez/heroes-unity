# ChatGPT, one job with everything that is open

Written 30 Dec 2026. Send this one line in a new Work mode chat:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-6.md` and do all of it, part 1 to part 4. Work through it without stopping to ask.

When it is done, tell Claude "check jobs 6".

---

# Rules

This is my own original fantasy puzzle game for phones: painted heroes, a gem board and big bosses. Never copy another game, artist or brand.

- Do the parts in order. Do not stop for small questions and do not search the web.
- **If the image quota runs out,** do not stop: go on with what needs no image quota (the Blender sheets in parts 2 and 3, then part 4). When the rest is done, try the missing pictures once more. Then write which files are still missing.
- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where a part says. Download nothing.
- Look first at what is already there. A finished file from an earlier try stays; go on after it.
- Keep every try. A second try ends in `-t2`, a third in `-t3`. At most three tries, then copy the best to the plain name and write down what is still wrong.
- Pictures follow the STYLE paragraph in Chat 1 of `C:/Users/pvpro/Documents/heroes-unity/docs/boss-chatgpt-messages.md`. Transparent means really transparent, with no rim. If your tool can't, use flat green 0 200 60 and say so.
- Blender sheets follow "Read first", "Every sheet" and "Check each sheet" in `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md`, but these sheets are all new, so there is no old one to match. No readable letters anywhere.
- At the end write one line for each file: the best try, and anything still wrong.

The boss in parts 1 to 3 is **The Last Folio**, a huge violet night bird of torn paper and ink. Its finished pictures are in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/`. Look at `sheet.png` there before you start.

# Part 1: two more poses (pictures)

Save in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/`. Both are 1024 x 1536 and transparent. Use `last-folio-figure.png` and `last-folio-strike.png` there as the reference: same head, same clasp, same paper, same colours. The body keeps the size it has in `last-folio-figure.png`.

- `last-folio-rage.png`: it hits the whole team at once. It stands on both talons in the same place as in `last-folio-figure.png`, chest forward, and both wings are thrown open and low, as if it just swept them across the ground towards the viewer. Loose pages fly off the wing tips. The beak is open, the breast glows. Nothing touches the edges of the picture.
- `last-folio-fallen.png`: beaten. It lies on the ground on its side, low and wide, in the lowest third of the picture: wings spread flat like wet paper, head on the floor, eyes dark, the breast torn open and without light. A few loose pages lie round it. Quiet and sad, no blood.
- `poses-sheet.png`: figure, charge, strike, rage, break and fallen side by side at the same scale.

# Part 2: the torn pages on the board (pictures 1 to 3 and 6, Blender for 4 and 5)

The bird's big attack lays three torn pages on the board. Each lies behind one gem, and the player swaps the right gem onto it. They are the same paper as the bird. Save in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/pages/`. Everything is transparent.

1. `page.png`, 512 x 512: one torn page seen straight from above, nearly square, filling 92 percent of the picture. Pale ivory, torn on all four sides, one corner curled up, faded ink strokes along the edges. The middle 60 percent is plain and a little darker, because a bright gem lies on it. No readable letters.
2. `page-frame.png`, 512 x 512: only the torn edge of the same page, with the middle 70 percent cut out. It lies in front of the gem.
3. `page-ring.png`, 256 x 256: a round ink blot, violet and near black, with an ivory torn rim. A small gem goes in its middle, so the middle is calm and dark.
4. `page-fold.png`, made in Blender: 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second: the page folds up round something small and bright in its middle. Frames 1 to 8 the corners come in, 9 to 16 it creases into a small paper bird, 17 to 24 the bird beats its wings once and gets smaller, as if it flies away from the viewer.
   The page fills the cell in frame 1 and matches `page.png`. Nothing touches the edge of a cell.
5. `page-tear.png`, made in Blender: 1536 x 1024, the same grid and speed: nobody saved the page. It snaps shut in frames 1 to 6, then bursts into torn scraps and ink drops that fly out unevenly and fall. The last 3 frames are almost empty.
6. `pages-sheet.png`: 1, 2 and 3 on a dark violet ground with a red, a blue and a green cut gem on them, once large and once 120 pixels wide. The colour of the gem must be clear at the small size.

# Part 3: the bird's attacks in motion (Blender)

Save in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-6/`, scripts and `.blend` files in `vfx-6/src/`. Each sheet is 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. Colours: pale ivory paper with a light and a dark side, violet to near black ink, ivory light. Paper bends, turns over and flutters; it does not fly like stones.

1. `folio-claw.png`: three claw cuts through the air, from the top right to the bottom left. Frames 1 to 5 they open one just after the other, sharp ivory in the middle and wet black ink at the edges. Frames 6 to 14 the ink runs and drips and small scraps flutter off. Then it fades.
2. `folio-gust.png`: a wing beat crosses the picture from left to right. A curved front of torn pages and ink, thick at the front and thin behind. It loops: frame 24 runs into frame 1, and the front stays in the middle of the cell, because the game moves it.
3. `folio-gather.png`: loose pages are pulled in from all sides to a bright point in the middle, slowly at first, then faster. The light in the middle grows until frame 20 and flashes once on frame 21. The last 3 frames fade.
4. `folio-burst.png`: the big attack was stopped. A burst of ivory light out of a tear, then 30 to 40 pages in three sizes thrown to very different distances. They slow down in the air, turn over and sink. No two frames may look alike.
5. `folio-scrap.png`: one small torn page that tumbles in the air, seen from the side. A loop of 24 frames that fills 80 percent of the cell. The game shows many of them small.

Then `vfx-6/job.png`: a few frames of each on a dark violet ground, large, and once 150 pixels wide.

# Part 4: bug hunt 8, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-8/`. Findings from hunt 7 are in `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-7/`. They have been fixed: do not report them again unless the fix is wrong. You read and report. You change no code.

Read the newest commit on main and write its number in the report. The scope is what changed since commit `1a4f15b8`: `git diff --stat 1a4f15b8 HEAD -- Assets/Heroes`. In this order:
1. **Give back the names** (Lab switch `names`): `LayPages`, `GiveNames`, `GivesPage` and `NamesOn` in `Logic/Rules.cs`, and `Presentation/BoardFx.Pages.cs`. Look for a page that can never be answered, a page that stays after the fight moves on, a swap that is allowed when it should not be, and a hero piece or special gem that is lost.
2. **The fixes for hunt 7.** Does each one hold, and did it break something next to it? Look hardest at `PlainNeed` and at every place that reads or writes `MegaNeed`.
3. **A fifth boss,** if `The Last Folio` is in `Logic/Data.cs` by then. Look for places that still count on four bosses, for a way it gets into today's fight, the journey or a run when it should not, and for saves that name a boss by its number.
4. **Menu effects:** `Presentation/Screens/MenuFlip.cs`, `ResultsScreen.cs`, `JoinScreen.cs`. Look for a picture that stays in memory, or one that plays after its page closed.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.
