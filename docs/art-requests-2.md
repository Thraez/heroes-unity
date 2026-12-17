# Art we could use next (17 Dec 2026)

Who can do what: ChatGPT draws the pictures and renders the Blender sheets. Claude reviews every file, puts it in the game
and checks it by screenshot. Nothing goes in without that review.

## Worth making now

These are needed whichever of the new ideas stay.

| | What | How | Count |
|---|---|---|---|
| 1 | Battle poses for Oska, Lio, Dawn, Moss, Pell, Vey and Quill. They still stand in one picture while the other ten heroes move. | Pictures, same recipe as `chatgpt-poses-orrin-ione.md` | 9 each, 63 in all |
| 2 | A cast effect for each colour that is bigger than its normal hit: fire, water, leaf, light, shadow. Today a cast and a match share the same sheets. | Blender | 5 sheets |
| 3 | A chain burst that grows in 3 steps: small, big, huge. Neutral white, so the game can tint it. | Blender | 3 sheets |

## Only if you keep the idea after playing it

They all have a simple version drawn by code today. Play first, so nobody paints something we remove.

| Switch | What | How |
|---|---|---|
| Boss breaks at half health | A "broken" picture of each boss: same pose and size as its figure, armour split, light inside | 4 pictures |
| Colossus roots | A root that grows round one square, leaving the middle empty; the same root being cut | 2 sheets |
| Hero and blast combos | One small burst each for Vessa, Mirel, Thorne, Sola and Wren | 5 sheets |

Not yet: minions, new bosses, backgrounds for levels. Those wait for the design.

## Rules for a Blender sheet

- One PNG, 5 columns by 5 rows, each frame 256 x 256, read left to right and top to bottom. The last frame is empty.
- Light effects (fire, flash, glow): on pure black, because the game adds them to the picture. Solid things (roots, ice,
  rocks): on a transparent background.
- Nothing touches the edge of its frame. The effect starts strong in frame 1 or 2, since the hit lands then.
- The camera never moves. No text, no logo, no ground, no shadow on a floor.
- Painted fantasy look, to fit the heroes: clear shapes and few tiny sparks. At 170 pixels wide it must still read.
- Original work only. No downloaded textures or models.
- Hand in the sheet, the `.blend` file and a short moving preview.

## Where it goes

- Save in `C:/Users/pvpro/Documents/heroes-art-raw/`: poses in `anim-<hero>/raw/`, sheets in a new folder `vfx-2/`.
  Never overwrite a file; add `-t2`, `-t3`.
- Change nothing in the `heroes-unity` folder.
- Particles made in Unity itself: only in a separate copy of the project, on a branch of its own. Two programs cannot have the
  same Unity project open, and the game already builds its particles in code, so a new sheet usually helps more than a new
  particle system.
