# ChatGPT, round 8: everything that is open

Written 31 Dec 2026. Send this one line in a new Work mode chat:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-8.md` and do all of it, part 1 to part 5. Work through it without stopping to ask.

When it is done, tell Claude "check jobs 8".

State: all done. The vault pictures and three of its four sheets are in the game (`Tools/flipbooks/pack_vfx8.py`; `lock-charge` is too thin to see and stays out).
The bell crab waits for its rule. Next round: `docs/chatgpt-jobs-9.md`.

---

# Rules

This is my own original fantasy puzzle game for phones: painted heroes, a gem board and big bosses. Never copy another game, artist or brand.

- Do the parts in order. Do not stop for small questions and do not search the web.
- **If the image quota runs out,** do not stop: go on with what needs no image quota (the Blender sheets in part 2, then parts 4 and 5). When the rest is done, try the missing pictures once more. Then write which files are still missing.
- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where a part says. Download nothing.
- Look first at what is already there. A finished file from an earlier try stays; go on after it.
- Keep every try. A second try ends in `-t2`, a third in `-t3`. At most three tries, then copy the best to the plain name and write down what is still wrong.
- Pictures follow the STYLE paragraph in Chat 1 of `C:/Users/pvpro/Documents/heroes-unity/docs/boss-chatgpt-messages.md`. Transparent means really transparent, with no rim. If your tool can't, use flat green 0 200 60 and say so.
- Blender sheets follow "Read first", "Every sheet" and "Check each sheet" in `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md`, but these sheets are all new, so there is no old one to match.
- No letters and no numbers in any picture.
- At the end write one line for each file: the best try, and anything still wrong.

# Part 1: the Sealed Vault (pictures)

A special level without a boss. A huge vault door stands where the boss normally stands, held shut by five locks, one for each column of the gem board. A match at the foot of a column opens the lock of that column. All five open: the door swings wide and the player has won. Save in `C:/Users/pvpro/Documents/heroes-art-raw/special/vault/`.

Look first at `prison-bg.png`, `flood-bg.png` and `badge-prison.png` in `C:/Users/pvpro/Documents/heroes-art-raw/special/`. This level belongs to the same family.

1. `vault-bg.png`, 1024 x 1536, painted to all four edges, no people, no creatures and **no door**: a round chamber deep inside a mountain, warm brown stone and old bronze. Broad steps lead up to an empty arch in the middle of the upper half, dark inside. Detail only at the sides: pillars, hanging braziers with low fire. The middle and the lower half stay calm and dark, because the door and the heroes are laid over them.
2. `vault-door.png`, 1024 x 1024, transparent: the closed door alone, straight from the front, filling 94 percent. A heavy round door of dark bronze and blue-black iron with worn gold edges. Five empty round sockets lie side by side in one straight, level row across the middle, all the same size, evenly spaced, each about 14 percent as wide as the picture. The game lays the locks into them. Dim gold light glows in the thin gap round the door.
3. `vault-door-open.png`, 1024 x 1024, transparent, an edit of picture 2: the same frame in the same place, the door swung wide open to the left, and warm golden light pours out. No treasure is visible, only light.
4. `lock-closed.png`, 512 x 512, transparent: one round lock that fits a socket. Dark iron, a gold ring, one large, simple keyhole. It must be clear at 90 pixels wide.
5. `lock-open.png`, an edit of picture 4 in the same place: the ring has turned, the keyhole is split open and shines gold.
6. `lock-cell.png`, 512 x 512, transparent: a square frame for a square on the gem board, with a small keyhole plate at the middle of its lower edge. A gem lies on top, so the middle 80 percent stays empty. Dark iron and gold, thin enough that the gem stays the brightest thing.
7. `badge-vault.png`, 512 x 512, transparent: a round painted medal with the same worn gold rim as `badge-prison.png`. One big shape: a round bronze door with a glowing keyhole.
8. `vault-sheet.png`: picture 2 with five closed locks laid into the sockets, the same with three locks open, and picture 3, all on the background. Then the badge 112 pixels wide and the lock 90 pixels wide, closed and open.

Check yourself on the sheet: do the locks sit right in the middle of all five sockets? If not, paint the door again. Write down the middle point of each socket and its width in pixels.

# Part 2: the vault moves (Blender)

Save in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-8/`, scripts and `.blend` files in `vfx-8/src/`. Each sheet is transparent, 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second.

1. `lock-open.png`: a lock springs open. Frames 1 to 3 the ring turns with a jerk, frame 4 is a bright gold flash, then the bolt flies off, with iron chips and gold sparks in three sizes that go to very different distances and fall in a curve. Over by frame 20. Leave out the lock itself: only the light, the bolt and what flies away.
2. `lock-charge.png`: gold light runs up. It starts as a bright point at the foot of the cell, stretches into a stream that thins at its tail, and reaches the top by frame 12. It shows the way from a match on the board to its lock on the door. The rest fades by frame 18.
3. `vault-burst.png`: the door opens. A line of light in the middle grows wide, then long rays of different lengths fan out, dust rolls out low on both sides, and gold motes hang in the air at the end. No two frames alike. The last 3 frames are almost empty.
4. `vault-glow.png`: a calm glow with slow rays and motes for behind the open door. Frame 24 runs into frame 1.

Then `vfx-8/job.png`: frames 3, 8, 14 and 20 of each on a dark ground, large, and once 200 pixels wide.

# Part 3: the bell boss (pictures)

Use **`bell-1.png`**, the hermit creature in the cracked bell, from `C:/Users/pvpro/Documents/heroes-art-raw/bell-boss/`. The light behind the crack comes from the first try, `bell-1-t1.png`: the final picture lost it, and the boss needs it. Look at the five bosses in `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Art/Bosses/`, which it must stand next to. Save in `C:/Users/pvpro/Documents/heroes-art-raw/bell-keeper/`.

**Who it is.** The bell of a drowned harbour rang for every ship that did not come home. When the harbour sank, something old moved into it. It still rings, but now it calls the ships down.

Keep its shape, its colours, the eyes and the feelers. Make it bigger and heavier: the bell is as tall as a tower, with barnacles and small houses of old wood on its shoulders to show how huge it is. Behind the crack swings the clapper, a ball of cold blue-green light. That light is its mood: dim when calm, blazing before the big attack, out when it is beaten. One claw is much larger than the other.

**I chose the crab because it looks like a real creature with a history. The two giants next to it (`bell-2.png`, `bell-3.png`) look like typical AI pictures, and I do not want that here.** So:
- Not a mirror image. The bell hangs a little crooked, the crack is on one side only, the legs stand on uneven ground at different heights, one feeler is bent or broken short.
- Damage has a reason and a place: rope and an anchor chain worn into the rim, one old chip on the big claw, barnacles thick at the waterline and none higher up. No ornament spread evenly over everything.
- No smooth, polished skin and no glowing lines all over the body. The shell is dull, wet and scarred. Only the eyes, the clapper and the tips of the feelers give light.
- Big calm surfaces next to a few places with much detail. Visible brush strokes, like the five bosses in the game.
- A clear pose with weight in it: you can see which leg carries it.

Make number 1 first, up to three tries, and go on only when the eyes, the crack and the big claw are right. Every other picture is an edit of it or uses it as the reference.

1. `bell-keeper-figure.png`, 1024 x 1536, transparent: the whole boss from the front, calm, low on its legs, the bell upright above it. It uses the height of the picture. 8 percent empty at every side.
2. `bell-keeper.png`, 1254 x 1254, transparent: eyes, feelers, the lower half of the bell and the crack with the light. Nothing important in the lowest 15 percent.
3. `bell-keeper-charge.png`, 1024 x 1536, transparent: the moment before its big attack. It has reared up, the bell is tilted far back, the clapper is swung out and blazes. The legs stay in the same place as in picture 1.
4. `bell-keeper-break.png`, 1024 x 1536, transparent: the attack was stopped. The bell has sunk down over it, the light is almost out, the claws lie flat, the feelers hang. Sad, not gory.
5. `bell-keeper-strike.png`, 1024 x 1536, transparent: the big claw comes down towards the viewer.
6. `bell-keeper-cutin.png`, 1536 x 1024, full picture: very close on both eyes under the rim of the bell, the light flaring above them, violet and blue-green speed streaks.
7. `bell-keeper-splash.png`, 1024 x 1536, full picture: the big entrance, seen from low down. It climbs out of black water between the masts of sunken ships, water pouring off the bell.
8. `bell-keeper-bg.png`, 1024 x 1536, full picture, no boss: the drowned harbour at night, masts and leaning houses at the sides, dark and calm in the middle, softer and darker than the boss.
9. `bell-keeper-fx.png`, 1024 x 1536, transparent, no boss: its big attack alone. Rings of sound pressed into water, one inside the other, breaking into foam and blue-green light. The middle stays fairly clear.
10. `sheet.png`: pictures 1, 3, 4 and 5 side by side at the same scale, and each once more 100 pixels tall.

# Part 4: names for the game (text)

The game has no real name yet. Write `C:/Users/pvpro/Documents/heroes-art-raw/names/names.md`, in plain English.

What it is: you bring a team of five painted heroes, one for each gem colour. You swap gems on a small board, their matches are the heroes' attacks, and long chains hit hardest. The bosses are huge, sad, living creatures: a hollow tree giant, a frozen knight, a silent queen, a swarm of embers, a bird of torn pages. The mood is dark and warm, with humour in the heroes.

- Find 40 names, 1 to 3 words, easy to say and spell in English and German, and good under an app icon (up to 12 letters is best). None may lean on the name of a game you know.
- Pick the best 8. For each: one line on why it fits, one line on what speaks against it, any game or brand you already know with a close name, and a line of at most 30 characters to stand under it in a store.
- Name your first choice and say why.
- You are not searching the web, so say clearly that nobody has checked whether the names are free.

# Part 5: bug hunt 10, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-10/`. Findings from hunt 9 are in `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-9/`. All 11 are fixed: do not report them again unless a fix is wrong. You read and report. You change no code.

Read the newest commit on main and write its number in the report. The scope is what changed since commit `99747596`: `git diff --stat 99747596 HEAD -- Assets/Heroes`. In this order:
1. **The Missing Friend** (Lab switch `friend`, the special level of chapter 3). One of the five heroes starts in a cage on the board, their colour does not fall, and five hits set them free. Go through every hero ability, hero piece, passive and boss attack in `Logic/` and ask what it does while a hero is caged and in the second after they are freed. Look for a caged hero who is healed, hit, charged, counted as wounded or swapped into another place, for a cage that moves, vanishes or can never be opened, for a board with no move left, and for a fight that ends wrongly when the other four are down.
2. **The fixes for hunt 9.** Does each one hold, and did it break something next to it?
3. **The places of the special levels** (`ChapterFight.place`, `BossView.HangPlace`). Look for a background that stays for the next fight, or is missing after a restart, a loss or a change of team.
4. **The rings behind the chain counter** (`DamageNumbers.CountRing`, `EndCountRings`). Look for a ring that stays when the fight ends, restarts or is paused, and for work done every frame that a phone would feel.
5. **One whole journey on paper.** Follow a new player from the first launch through chapter 1 to its special level, in the code. Write down every place where a screen, a word or a button would confuse them.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.
