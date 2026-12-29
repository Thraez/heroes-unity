# ChatGPT jobs, round 4: hero poses, chapter maps, app icon, two effects, a bug hunt

Written 29 Dec 2026. Five jobs, C to G. Each goes in its own new Work mode chat. They touch different files, so any of them can run at the same time.
Send this line and change only the letter:

> Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-jobs-4.md` and do Job C. Work through it without stopping to ask.

Best order: C and D first (pictures), then E, then F and G. When one is done, tell Claude "check job C".

---

# Rules for every job

This is my own original fantasy puzzle game for phones: painted heroes, a gem board and big bosses. Never copy another game, artist or brand.

- Do only the job you were given. Do not stop for small questions and do not search the web.
- Change nothing in `C:/Users/pvpro/Documents/heroes-unity`. You only read there. Save only where your job says. Download nothing.
- Keep every try. A second try of a picture ends in `-t2`, a third in `-t3`. At most three tries, then keep the best and write down what is still wrong.
- If you run out of image quota, stop and write which files are done and which is next, so the work can go on later.
- At the end write in the chat one line for each file: the best try, and anything still wrong.

# Job C: battle poses for Pell and Moss

Pell and Moss stand on every new player's first team, and they are the ones who do not move in battle yet. Make nine poses for each, 18 pictures. Finish Pell first.

**First read** `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-poses-orrin-ione.md`: the part "How to make each picture", the file names under "Where to save", and Orrin's nine pictures as an example of how far
each pose goes. The same rules hold here: one generation for each picture, canvas 1536 x 1792, each one an edit of that hero's reference picture, only picture 5 an edit of
picture 4, never mirrored, no effects. Look at `C:/Users/pvpro/Documents/heroes-art-raw/anim-pyra/contact-sheet.png` for a finished set.

**The nine poses, the same for every hero**
1. `base`: exactly the reference, only the legs or skirt painted on down past the bottom edge.
2. `idle-b`: one breath later. Chest a little higher, hair and cloth ends lifted to the left. Nothing else changes.
3. `windup`: low and coiled, shoulders hunched, twisted to the left, the tool pulled far back. Eyes on a target high at the upper right. The outline is one compact ball and the whole face shows.
4. `strike`: the hit, the full opposite. Chest open, tool thrown out to the upper right, mouth open in a shout, hair and cloth streaming to the lower left. Clear background between the tool and the face.
5. `strike2`: an edit of 4 a short moment later. The arm has swept on to the right and down, everything loose is dragged far back to the left.
6. `follow`: the swing is over, the tool hangs low at the right, shoulders lower, chin up, a proud smile.
7. `hurt`: a hard blow. The body thrown back to the left, head snapped back, eyes shut, arms flung wide, a broken outline.
8. `down`: sunk on the knees, head low, eyes closed, the tool like dead weight on the ground, its glow gone out. Less than two thirds as tall as the base, but the head just as big.
9. `cheer`: an open laugh, the tool held up at the right with a bent elbow, the other fist up at the left.

The head keeps its size in every picture. The middle of the hips is at 768, 1456. Nothing except cloth goes further left than 160, further right than 1370 or higher than 170.
The legs or skirt run off the bottom edge. The background is one flat colour, the one in the reference, with no light from it on the figure.

**Pell Shoreling.** Reference: `C:/Users/pvpro/Documents/heroes-art-raw/anim-pell/raw/pell-ref.png`, on flat magenta 255 0 255. Save in that folder.
A cheerful grown-up young fisherman. Keep: messy sand-blond hair with one thin braid and a bead at the left, tanned skin, a shell on a cord round his neck, the blue torn tunic with the white
wave border, the rope belt, the fishing net with cork floats over the shoulder at the right, the shell bracelet. His one tool is a long wooden staff with a white spiral shell at the
tip and blue bands, as long in every picture as from his knee to above his head. It may be shorter only where it points at the viewer. He fights like a man casting a harpoon: wind-up with the staff drawn back at the left, shell tip low, strike
with the shell tip thrust to the upper right, held in one or both hands. He laughs even in the fight. In `hurt` the net flies loose but stays on the shoulder.

**Moss Tender.** Reference: `C:/Users/pvpro/Documents/heroes-art-raw/anim-moss/raw/moss-ref.png`, on flat magenta 255 0 255. Save in that folder.
A warm, round, grown-up gardener. Keep: the huge straw hat with small sprouts growing on the brim, brown curls with green ribbons, green eyes, freckles, the green dress with yellow patches, rolled white
sleeves, the brown apron with the leaf sign and a pocket full of seeds. Her body shape stays as round as in the reference. Her one tool is the mossy green watering can with the leaf sign, the same size in every picture. She fights by swinging it
with both hands: wind-up with the can low behind her at the left, strike with the can flung up to the upper right, spout first, `strike2` as the can swings on and down. No water comes out, the game adds
that. The hat never comes off. In `hurt` it slides back, in `down` it hides her forehead.

# Job D: battle poses for Vey and Dawn

Read Job C above first: its rules and its list of nine poses hold here too. Make nine poses for each, 18 pictures. Finish Vey first.

**Vey Duskling.** Reference: `C:/Users/pvpro/Documents/heroes-art-raw/anim-vey/raw/vey-ref.png`, on flat green 0 200 60. Save in that folder.
A quiet grown-up night mage. Keep: the deep purple hood with the moon pins, grey hair over the forehead, violet eyes, the small moon mark on the cheek, the long torn purple scarf that always covers nose and
mouth, the grey laced coat, fingerless black gloves, the belt with a pouch. The mouth is never seen, so all feeling is in the eyes, brows, shoulders and hands. The one tool is a short dark
crayon with gold rings and a violet tip, no longer than the hand, always in the hand at the right. Vey fights by drawing moons in the air: wind-up curled up small with the crayon hand
tucked in at the left hip, strike with the crayon arm thrown to the upper right in one long line, scarf ends streaming, `strike2` as the arm sweeps on down in a wide curve. Do not
paint the moon or any light, the game adds that. The hood never comes off.

**Dawn Kestrel.** The whole order is already written: `C:/Users/pvpro/Documents/heroes-art-raw/anim-dawn/raw/request-1.txt`. The attached picture it speaks of is `dawn-ref.png` in the same folder. Save there too.

# Job E: three chapter maps and the app icon

Save in `C:/Users/pvpro/Documents/heroes-art-raw/ui/maps/`. First look at `C:/Users/pvpro/Documents/heroes-unity/Assets/Heroes/Resources/UI/ui-menu-bg.png`, the map that all three chapters use now, and at
`C:/Users/pvpro/Documents/heroes-unity/_run/fx/journey-16-chapter-2.png`, which shows how a map looks in the game with the fights on it.

**The maps.** Each is a painted fantasy map seen from above, on old parchment, in the same style and brush work as the one there. Tall: make them at 1024 x 1536 or taller, whatever your tool can
do, with a calm top and bottom edge. The game shows them darker and lays a winding path of round fight icons with names over the middle, so the middle two thirds are quiet: big soft areas, low contrast,
no path, no road, no icons, no towers there. The interesting things stand along the left and right edge. No text, no letters, no compass, no frame, no people.
- `map-1.png`, "the way in": warm brown and green. Small farms, a stone bridge, pine woods, an old watchtower, a far mountain ruin at the top.
- `map-2.png`, "stone and snow": cold blue grey and white with a few warm lights. Frozen lake, snowed-in pines, cracked stone giants half buried at the edges, an ice fortress at the top.
- `map-3.png`, "the choice": deep plum and ember orange. Burnt woods on the left edge, dark theatre-like halls with torn curtains on the right edge, a split night sky at the top. The two sides are clearly different, because in
  this chapter the player chooses the way.
They must read as three parts of one world, and still each be known at a glance from its colour.

**The app icon.** The game has none yet. Make four different ideas at 1024 x 1024, `icon-a.png` to `icon-d.png`, full square, no rounded corners, no text, no frame. Everything important is inside the middle two thirds,
because phones cut the corners off. Each must be clear at 48 pixels: one big shape, strong light against dark, two or three colours.
- a: Pyra's face, close and fierce, with one red gem glowing in front of her. Reference: `C:/Users/pvpro/Documents/heroes-art-raw/anim-pyra/raw/pyra-ref.png`. The same person, not a new one.
- b: one big cut gem splitting open, a hero's sword of light coming out of it.
- c: five gems, red, blue, green, yellow and violet, bursting out from the middle toward the viewer.
- d: your own best idea for a game where matching gems makes heroes strike a giant boss.
Then make `icons-small.png`: all four at 48, 96 and 192 pixels on a light and on a dark background.

# Job F: two effects in Blender

Follow "Rules for both jobs" in `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-3.md`, with the same folder, `C:/Users/pvpro/Documents/heroes-art-raw/vfx-4/`. Your sheets from that round are in the game now and look good. These two are left.

1. **`pool-splash.png`**, again. First copy the old one to `vfx-4/old/pool-splash-t1.png`. Same size and grid: 1536 x 1024, 6 columns and 4 rows, 24 cells of 256 px, 30 a second. What is wrong: the crown is a flower with
   smooth pointed petals, one long spike hangs down at the right in every frame, and the drops are hard dark beans all of one shape. Wanted: a real splash. A thick uneven wall of water jumps up, its rim breaks into fingers, each finger lets go
   of a drop, and the drops are round, light and see-through, big near the viewer and small far off. The wall falls back in the last third and leaves a ring of foam. Light turquoise and white, dark blue only deep inside. Keep the
   steam in the middle.
2. **`moth-trail.png`**, new. 1024 x 512, 4 columns and 2 rows, 8 cells of 256 px, a loop at 14 a second, transparent background. It shows which way a swarm of fire moths is about to fly. Now the game draws plain
   arrows. Wanted: a stream of small glowing moths and embers that flows from the left edge of the cell to the right edge, thin at the left, thicker and brighter at the right, where it clearly points like the head of an arrow. The left and right
   edges may be touched, so pieces can be laid in a row. Orange, gold and dark red. It must be read as a direction in half a second at 100 pixels wide.

# Job G: bug hunt 5, read only

Read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-bug-hunt-3.md` and follow its "Where", "Hard rules", "Read first" and "Report" sections. Write the report to `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-5/`. Findings from
hunt 4 are in `C:/Users/pvpro/Documents/heroes-art-raw/bug-hunt-4/`: do not report them again unless the fix is wrong. You read and report. You change no code.

Scope, what is new since then, in this order:
1. **The journey:** chapters 1 to 3, stars, choosing a hero, heroes who join, the way back to the menu, saving and loading, old saves. Start in `Presentation/Data/JourneyData.cs`, `Presentation/Data/ChapterData.cs`, `Presentation/Settings/` and `Presentation/Screens/`.
   Look for a player who gets stuck, loses a hero or stars, gets a reward twice, or meets a fight they cannot start.
2. **The two new boss rules:** Lab `lure` (`Presentation/Boss/LureFx.cs`) and `curtain` (`Presentation/Boss/DarkCurtain.cs`) with their rules in `Logic/`. Look at a boss who dies, a fight that is left, a hero who falls, or a second boss who arrives
   in the middle of the rule. Then both together with every other Lab switch.
3. **New abilities and effects:** Gate Slam, High Tide, Halda, Linnea, Tamsin. Look for an effect that never ends, a board that stays locked, or a number on screen that differs from the rules.
Ten real findings with exact lines beat fifty guesses. Say how sure you are of each.
