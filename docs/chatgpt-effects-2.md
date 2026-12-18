# ChatGPT prompt: effects round 2, the payoff moments

Written 18 Dec 2026. Paste everything under the line into the same Work mode chat that made the first 16 sheets, or a new
one. It runs overnight without stopping. When it is done, tell Claude "check the effects".

---

# The job

Make five more animated effect sheets for my game in Blender, the same way as the first sixteen. All the rules from the
first round still hold: read `C:/Users/pvpro/Documents/heroes-unity/docs/chatgpt-effects-1.md`, sections "Tools",
"Where", "The look", "Every sheet", "How to make them" and "Check every sheet". Only read that file; do not change
anything in `heroes-unity`.

The nine sheets I kept from round one are the bar: `cast-fire`, `cast-water`, `cast-leaf`, `cast-shadow`, `ring` and
the four `tumble-` sheets in `C:/Users/pvpro/Documents/heroes-art-raw/vfx-2/`. Look at them first. The ones I sent back
were flat (one white everywhere, so they looked like paper) or lumpy (popcorn surfaces, soft blobs). Every bright part
needs three steps of light: white only in the very middle, light grey through the body, darker at the edges, then a
soft glow that reaches black.

Do not change, move or delete any sheet that is already there. Before you redo `orb`, copy the old one to
`vfx-2/old/` with the next free number.

Work through all five without stopping to ask. Up to three versions each; keep the best and write down what is still
wrong. Run `check.py` on each until it prints OK, and make the gif preview.

## The five

1. **counter-break**: grey, light, one-shot, 5 by 5 frames of 384 px. The best moment in the game: the player breaks the
   boss's big attack with one huge chain. A charged shell of energy cracks along several bright lines, holds for two
   frames, then bursts outward into big sharp shards that spin toward the viewer and leave the frame. The loudest
   sheet of all, but still big clear shapes, not a cloud of sparks. Frame 25 empty.
2. **daze**: grey, light, loop, 4 by 4 frames of 256 px. Over a stunned boss's head: three or four small bright shapes
   (stars or sparks with four points) circle on a tilted ring, passing in front and behind, so the ones behind are
   dimmer and smaller. The loop must run without a jump.
3. **heal-rise**: grey, light, one-shot, 5 by 5 frames of 256 px. Plays over a hero card when the team heals. Soft
   ribbons and a few small leaf-like motes rise from the bottom of the frame, curl once, and fade at the top. Calm, not
   an explosion. It must not hide a face: keep the middle third of the frame thin and see-through.
4. **shield-break**: grey, light, one-shot, 5 by 5 frames of 256 px. A curved pane of light in front of a hero takes a hit
   from the upper right: it cracks from that point, the cracks spread, and the pane falls apart into flat glassy pieces
   that tumble down and fade. Pieces turn, so some catch the light and flash once.
5. **orb**, redo: grey, light, loop, 4 by 4 frames of 256 px. Keep the bands from the first version. The core was a big
   soft lumpy cloud: make it about half as wide with a clear round edge, white in the middle, light grey, then a short
   glow. The bands must clearly pass in front of the core and behind it.

When all five are done, make `round-2.png`: the five sheets side by side, each at 400 px wide, on rgb 20 24 34, with
the light ones added to the blue. Then write in the chat, for each sheet, one line on what you think is still wrong.
