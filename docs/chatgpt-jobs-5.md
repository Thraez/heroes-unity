# ChatGPT jobs, round 5: a Dusk boss, title and store art, two reward effects, a bug hunt

Written 30 Dec 2026. Jobs H to O are done: L is in the game, O's findings are fixed, N waits for the owner's pick, M goes in next. Next to run: P. Each goes in its own new Work mode chat. They touch different files, so all of them can run at the same time.
Send this line and change only the letter:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-5.md` and do Job P. Work through it without stopping to ask.

When one is done, tell Claude "check job P".

---

# Rules for every job

This is my own original fantasy puzzle game for phones: painted heroes, a gem board and big bosses. Never copy another game, artist or brand.

- Do only the job you were given. Do not stop for small questions and do not search the web.
- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where your job says. Download nothing.
- Keep every try. A second try of a picture ends in `-t2`, a third in `-t3`. At most three tries, then copy the best to the plain name and write down what is still wrong.
- If you run out of image quota, stop and write which files are done and which is next, so the work can go on later.
- At the end write in the chat one line for each file: the best try, and anything still wrong.

# Job H: three ideas for a Dusk boss

The game has five gem colours but only four bosses: Grove (the Hollow Colossus), Tide (the Rime Warden), Sun (the Veil Tyrant) and Ember (the Cinder Swarm). The fifth, violet Dusk, has none.
Make three different ideas. I pick one, and only that one gets the full set of pictures later.

**First look at** the four bosses: `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Art/Bosses/`, in each folder the plain picture, `-figure.png`, `-splash.png` and `-bg.png`.
Then read the STYLE paragraph in Chat 1 of `C:/Users/pvpro/Documents/heroes-unity/docs/boss-chatgpt-messages.md`. It holds for every picture here.

**What the new boss needs**
- A shape you know at 100 pixels, unlike the others: we have a tree with one arm, an ice armour, a tall veiled figure with a halo, and a swarm of moths.
- Violet and near black, with one second light colour. The Sun boss already has gold and rose, so stay away from those.
- One part that can glow brighter while it charges a big attack, and one part that can break when the player stops it.
- Eerie, sad or majestic. No blood, no gore. Not a dragon, not a plain skeleton, not a hooded reaper.

**Three ideas**
- A: a giant drowned bell with something alive inside it, hanging from chains that go up into the dark.
- B: a huge night bird made of torn paper and ink, whose wings are pages.
- C: your own best idea, as far from A and B as you can.

For each one save in `C:/Users/pvpro/Documents/heroes-art-raw/dusk-boss/`:
1. `a-figure.png` (`b-`, `c-`): 1024 x 1536, the whole boss from the front in a calm stance, 10 percent empty at every side, on one flat colour, green 0 200 60, with no green light on the boss.
2. `a-charge.png`: the same boss at the moment before its big attack, an edit of picture 1, same size and same place.
3. `a-place.png`: 1024 x 1536, where it lives, without the boss. The middle is dark and calm, because the boss stands there.

Then make `three-ideas.png`: the three bosses side by side in front of their places, and under each one the same boss 100 pixels tall. And `ideas.txt`: for each boss a name, one sentence on who it was, and which part glows and which breaks.

# Job I: title picture and store pictures

Save in `C:/Users/pvpro/Documents/heroes-art-raw/ui/title/`. The game has no name yet, so there is no text anywhere. Leave calm room where a name can go.

**The people** must be the same ones as in the game, not new ones. References in `C:/Users/pvpro/Documents/heroes-art-raw/`: `anim-pyra/raw/pyra-ref.png` (Ember), `anim-pell/raw/pell-ref.png` (Tide), `anim-moss/raw/moss-ref.png` (Grove),
`anim-dawn/raw/dawn-ref.png` (Sun), `anim-vey/raw/vey-ref.png` (Dusk). The boss is `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Art/Bosses/hollow-colossus/hollow-colossus-figure.png`.

1. `title-tall.png`, 1024 x 1536 or taller: the first screen of the game. Seen from low behind and beside them, the five heroes stand at the bottom in a loose half circle, each lit by their own colour. Above them the Hollow Colossus fills the sky, eye glowing.
   Cut gems in the five colours fly up between them and the boss like sparks. The faces of at least three heroes show. The top quarter is calm and dark for a name, the bottom eighth is calm for a button. Everything important is inside the middle 80 percent of the width.
2. `title-wide.png`, the same moment as a wide picture at 1536 x 1024: heroes at the left, boss at the right, gems between them. The middle is a little calmer, for a name.
3. `feature.png`, exactly 1024 x 500, cut or painted from picture 2: clear at 300 pixels wide, no small details near the edges, no transparent parts.
4. `back-soft.png`, 1024 x 1536: the forest of picture 1 with no people, no boss and no gems, soft and dark, as a quiet background behind screenshots.

Check each hero against the reference before you call a picture done: hair, clothes, tool and colours. A wrong tool or a sixth finger means another try.

# Job J: two reward effects in Blender

Follow "Rules for both jobs" in `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md`, with two changes: the folder is `C:/Users/pvpro/Documents/heroes-art-raw/vfx-5/`, and both sheets are new, so there is no old one to match or compare.
They are for the calm moments after a fight, when the player gets something. They should feel warm and earned, not like an explosion in battle.

1. **`star-land.png`**, 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. A golden star lands on the results screen and this happens round it. The game draws the star itself, a flat star about 110 px wide in the middle of the cell, so leave that
   place without detail. Frames 1 to 3: a short hard flash and a thin ring. Then gold flakes and small cut chips of light fly out in all directions, unevenly, some big and near, some small and far, slow down in the air, turn over once and sink a little as
   they fade. The last 3 frames are almost empty.
2. **`hero-join.png`**, 1536 x 1024, the same grid and speed. A new hero joins the team and this plays behind the painted figure. A column of soft light rises from the ground and opens at the top like a flower. Broad ribbons of light curl round it, and small motes drift up.
   It opens in the first 8 frames, stands for 10 and fades in the last 6. White and light grey only, because the game tints it in the colour of the hero: use the whole range from dark grey to white, so it keeps its depth when it is tinted. The bottom edge may be touched.

# Job K: bug hunt 6, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-6/`. Findings from hunt 5 are in
`C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-5/`. They have been fixed: do not report them again unless the fix is wrong. You read and report. You change no code.

Scope: what changed since commit `787cb078`. List it with `git diff --stat 787cb078 HEAD -- Assets/Heroes`. In this order:
1. **Today's fight:** `Presentation/Data/DailyRecipe.cs`, `Presentation/Screens/DailyFight.cs`, `Presentation/Screens/DailyScreen.cs`, `Presentation/Settings/DailyBest.cs`. Look at midnight, a changed clock or time zone, a fight that is left and taken up again,
   and anything that lets this fight change the journey, Free play or the own team, or the other way round.
2. **The Heroes page and the player version:** `Presentation/Screens/HeroesScreen.cs`, `Presentation/Settings/PlayerVersion.cs`. Look for a way a player reaches the Lab, or a setting from a test version that stays on where the player cannot turn it off.
3. **The fixes for hunt 5.** Does each one hold, and did it break something next to it?
4. **Effects:** sparks (`FxBurst.Settle` in `VFX/FxParticles.cs`) and the boss taking a plain hit. Look for effects that outlive their fight.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.

# Job L: the two reward effects again

Read "Job J" above first: folder, sizes, grid, speed and the frame plan still hold. Copy your first sheets to `vfx-5/old/`. Then make both again from a fresh idea, because the first ones do not work yet:

1. **`star-land.png`.** What is wrong: from frame 4 on it is a thin ring of small crumbs, all at the same distance from the middle, and they hang still for ten frames. There is no moment of landing. Wanted: frames 1 and 2 a bright, thick burst that fills half the cell.
   Then 25 to 35 chips and flakes in three clear sizes, the biggest about 30 px, thrown to very different distances, so the cell is filled unevenly from the star to the edge. They fly fast, slow down, fall in a curve and spin. No two frames may look alike.
   Each big chip has a light side and a dark side. At 150 pixels wide it must read as a joyful hit of gold.
2. **`hero-join.png`.** What is wrong: it reads as a stone goblet or a plant in a pot, with hard edges and a clear object in the middle. Wanted: only light and air, no object. A wide soft glow rises from the ground, as wide as two thirds of the cell, with long rays of different
   lengths fanning out upwards. Two or three broad see-through veils drift round it, thin at their edges. Motes float up in front and behind. The middle is the calmest part, because the hero stands in front of it. From frame to frame the rays and veils keep moving.

# Job M: the Dusk boss, all pictures

I picked idea B from Job H, the bird of torn paper and ink. But every boss in the game is a living creature, and the first bird looks like folded paper: the head is tiny, it has no legs, and both wings are the same stiff shape. So first bring it to life, then make the set.

Read the STYLE paragraph in Chat 1 of `C:/Users/pvpro/Documents/heroes-unity/docs/boss-chatgpt-messages.md`: it holds for every picture. Look at `dusk-boss/b-figure.png` and `dusk-boss/b-place.png` in `C:/Users/pvpro/Documents/heroes-art-raw/`, and at the four bosses in
`C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Art/Bosses/`, which it must stand next to. Save in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/`.

**The boss: The Last Folio.** The keeper of a drowned archive folded the names of the missing into a bird and hid inside it. Now it is awake, old, clever and hungry for names. Keep from idea B: the wide wings of torn pages, violet and near black with pale ivory paper, the folded breast that glows
pale ivory, the paper clasp under it. Change:
- A real head, about a quarter as wide as the body: a heavy hooked beak of black lacquered paper, a crest of torn page edges, and two deep eyes with a small ivory light that look at the player. It has a mood: watchful, sad, dangerous.
- A living body: a strong neck, a deep chest, weight on two big ink-black talons. Feathers and pages grow out of each other, soft near the body and torn paper at the tips. Wet ink runs down the longest feathers and drips.
- The two wings are never the same shape. One is a little higher or more open.
- Pages carry only blots, strokes and faded lines. No readable letters.

**The pictures.** Make number 1 first, up to three tries, and go on only when the head, eyes and talons are right. Every other picture is an edit of it or uses it as the reference: same head, same clasp, same colours. Where it says clear background, make it really transparent, with no rim. If your tool can't, use flat green 0 200 60 and say so.
1. `last-folio-figure.png`, 1024 x 1536, clear: the whole boss from the front in a calm stance on its talons, wings half folded and hanging like a cloak, head a little to one side. 8 percent empty at every side.
2. `last-folio.png`, 1254 x 1254, clear: head, neck and chest, the glow on the breast at the bottom third, nothing important in the lowest 15 percent.
3. `last-folio-charge.png`, 1024 x 1536, clear: the moment before its big attack. Wings spread and lifted, head low and forward, beak open, the breast blazing ivory, loose pages pulled in towards it. Talons in the same place as in picture 1.
4. `last-folio-break.png`, 1024 x 1536, clear: the attack was stopped. The clasp is torn, the breast hangs open and dim, one wing is crushed and dragging, the head hangs, pages fall out. Sad, not gory.
5. `last-folio-strike.png`, 1024 x 1536, clear: the hit. It lunges towards the viewer, one talon forward, wings swept back.
6. `last-folio-cutin.png`, 1536 x 1024, full picture: very close on one eye and the beak, the ivory light flaring, torn pages rushing past, violet speed streaks.
7. `last-folio-splash.png`, 1024 x 1536, full picture: the big entrance, seen from low down. It drops out of the dark between broken bookshelves with its wings wide open, ivory light through the pages, ink rain.
8. `last-folio-bg.png`, 1024 x 1536, full picture, no boss: the flooded archive of `b-place.png`, dark and calm in the middle, a little softer and darker than the boss.
9. `last-folio-fx.png`, 1024 x 1536, clear, no boss: its big attack alone. A whirl of torn pages and black ink that closes in from all sides, ivory light in the cracks, the middle left fairly clear.
10. `sheet.png`: pictures 1, 3, 4 and 5 side by side at the same scale, and each once more 100 pixels tall.

# Job N: a living bell, for a later boss

The bell from Job H (`C:/Users/pvpro/Documents/heroes-art-raw/dusk-boss/a-figure.png`) is a strong idea, but it is a thing with something in it. Make it a creature. Same rules and STYLE as Job M. Save in `C:/Users/pvpro/Documents/heroes-art-raw/bell-boss/`.
Three different ways, each 1024 x 1536, the whole boss from the front on flat green 0 200 60, no green light on it:
- `bell-1.png`: a huge hermit creature from the deep that wears the cracked bell as its shell. Heavy claws and long feelers reach out from under the rim, two old eyes in the dark.
- `bell-2.png`: a drowned giant whose head and shoulders are the bell. Long arms wrapped in chains, the glowing clapper is its heart.
- `bell-3.png`: your own best way to make the bell alive.
Then `bells.png`: the three side by side, and each once more 100 pixels tall.

# Job O: bug hunt 7, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-7/`. Findings from hunt 6 are in
`C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-6/`. They have been fixed: do not report them again unless the fix is wrong. You read and report. You change no code.

Scope: what changed since commit `a7b83006`. List it with `git diff --stat a7b83006 HEAD -- Assets/Heroes`. In this order:
1. **Wounded heroes, now in every fight.** A hero at 0 health stays, cannot attack, and its colour hits at half strength until 6 matches or a heal bring it back. Read `Logic/Rules.cs` for `wounded`, `Rev`, `CanRise` and `Fell`, then go through every hero ability, hero piece and
   passive in `Logic/` and ask what it does when its hero, or its target, is wounded. Look for a hero that gets up when it should not, never gets up, attacks at 0 health, or takes a hit twice. Look also for a fight that does not end when all five are wounded.
2. **Several rules at once.** Boss counter, roots, ice wall, lure, curtains and Wounded heroes are now all on by default. Look for a boss whose big attack cannot be stopped, or is stopped by nothing, when they meet.
3. **Saves.** `Presentation/Settings/SettingsStore.cs`, `Load` and `DefaultRound`: an old save takes the new defaults once and keeps every choice made after that. `Presentation/Settings/DailyBest.cs`: a result of today's fight from before an update.
4. **Words on screen.** Any line that still says a hero is out, down or gone in a fight where it is wounded: hints, tutorial, results, hero pages, settings.
5. **The smaller Android app.** Code that is only reached by name, by reflection or from Java and could be stripped away: `Assets/Heroes/link.xml` and the share button for play logs.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.

# Job P: two more bird poses, and the torn pages on the board

**First, two more pictures of the bird.** Save them in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/`. Both are 1024 x 1536 on a really transparent background, with no rim. Use `last-folio-figure.png` and `last-folio-strike.png` there as the reference: same head, same clasp, same paper, same colours. The body keeps the size it has in `last-folio-figure.png`.
- `last-folio-rage.png`: it hits the whole team at once. It stands on both talons in the same place as in `last-folio-figure.png`, chest forward, and both wings are thrown open and low, as if it just swept them across the ground towards the viewer. Loose pages fly off the wing tips. The beak is open, the breast glows. Nothing touches the edges of the picture.
- `last-folio-fallen.png`: beaten. It lies on the ground on its side, low and wide, in the lowest third of the picture: wings spread flat like wet paper, head on the floor, eyes dark, the breast torn open and without light. A few loose pages lie round it. Quiet and sad, no blood.
Then `poses-sheet.png`: figure, charge, strike, rage, break and fallen side by side at the same scale.

**Then the pages.** The bird's big attack lays three torn pages on the board. Each lies behind one gem, and the player swaps the right gem onto it. Same rules and STYLE as Job M, and the same paper as the finished bird in `C:/Users/pvpro/Documents/heroes-art-raw/last-folio/`. Save in
`C:/Users/pvpro/Documents/heroes-art-raw/last-folio/pages/`. Everything on a really transparent background, with no rim. If your tool can't, use flat green 0 200 60 and say so.

1. `page.png`, 512 x 512: one torn page seen straight from above, nearly square, filling 92 percent of the picture. Pale ivory, torn on all four sides, one corner curled up, faded ink strokes along the edges. The middle 60 percent is plain and a little darker, because a bright gem lies on it. No readable letters.
2. `page-frame.png`, 512 x 512: only the torn edge of the same page, with the middle 70 percent cut out. It lies in front of the gem.
3. `page-ring.png`, 256 x 256: a round ink blot, violet and near black, with an ivory torn rim. A small gem goes in its middle, so the middle is calm and dark.
4. `page-fold.png`, 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second: the page folds up round something small and bright in its middle. Frames 1 to 8 the corners come in, 9 to 16 it creases into a small paper bird, 17 to 24 the bird beats its wings once and gets smaller, as if it flies away from the viewer.
   The page fills the cell in frame 1 and matches `page.png`. Nothing touches the edge of a cell.
5. `page-tear.png`, 1536 x 1024, the same grid and speed: nobody saved the page. It snaps shut in frames 1 to 6, then bursts into torn scraps and ink drops that fly out unevenly and fall. The last 3 frames are almost empty.
6. `pages-sheet.png`: 1, 2 and 3 on a dark violet ground with a red, a blue and a green cut gem on them, once large and once 120 pixels wide. The colour of the gem must be clear at the small size.
