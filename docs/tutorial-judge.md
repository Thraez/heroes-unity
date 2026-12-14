# First-fight tutorial: judged from the screenshots

Source: `_run/tut-build/shots/` (1080 x 2400). Screen y is from the top; canvas y in the fixes is from the bottom, as in
`TutorialTuning` (canvas y = 2400 - screen y). Verdict: **fix**. The bones work: real swap, real hero, the dim and hole read
well, the panel never covers its subject, and every step but one is short and true. Two things break the lesson for
every player on seed 7: the boss breaks at move 4 before the break step teaches it, and the cast step points at a bar
that is already empty. The rest is wording and one ring.

## Step by step

**1 swap** (`tut_01_swap`, `tut_skip_before`). Works. The pair (column 2, rows 3 and 4) is undimmed and the swap is real:
red goes up into the two reds in row 3. Two small faults. Only the red gem has the yellow square, so it reads as "this
one gem", not "these two". And the fingertip is a flat white disc that, at the start of its loop, covers the purple gem
completely (`tut_skip_before`); it reads as a dot, not a finger. The full-width Skip button is the only button on the
panel, the same size as a real answer, which invites a first-tap skip.

**2 hero** (`tut_02_hero`). Ring sits on Vessa, correct. The line misses the one idea a newcomer needs here: the red gems
powered the red hero. Without it, "this hero" is magic. "Its bar" is also unclear: the card has two bars, the green
115/115 and the 1/16 one, and the 1/16 bar moved by a sliver. The attack itself happened under the panel, so the
player never sees "attack".

**3 line** (`tut_03_line`). Best step. Ring and arrow sit on "Strike on Vessa in 4 moves", panel over the dimmed board,
nothing covered. The corner brackets on Vessa's card (the target mark) and the STRIKE label below it are never
explained; one clause would tie them to this line.

**4 fill** (`tut_04_fill`). Fine. Board fully lit, ring on the most charged hero, panel clear of the strike line.

**5 cast** (`tut_05_cast`). Broken in practice. Vessa already cast (boss 7152 to 5499, "-1,653" showing), so the ring
points at a bar reading 0/16 under a line about a full bar. The cast and its damage played behind the panel. Worse, the
same cast filled the break bar: the toast "Break! The boss skips its attack" sits across the dimmed board at screen y
960, and "Open +50%" is up under the health bar. Break is step 7, so the player meets the word with no explanation.

**6 special** (`tut_06_special`). The fallback line ran (no four-swap on this board; I checked rows 3 and 4). Board ringed
and lit, text true. It is the weakest step: nothing to do, nothing to see, and the special-gem hint already covers the
moment a special is made. Keep it, but it is the one to drop if the count must shrink.

**7 break** (`tut_07_break`). Wrong moment and one layout fault. The bar is already full and the boss already "Open
+50%", so "Full, the boss skips a hit" describes something past. The text also leaves out the +50% damage, which the
HUD tag shows right there (`HeroesGame.Hud.cs:538`). The ring (screen y 104 to 148) cuts through the "Open +50%" tag and
touches the bottom of the health-bar text; ringPad 18 is too big for an 8 px bar sandwiched between two text rows.

**8 down** (`tut_08_down`). Ring around all five cards, panel over the board, all readable. "lose ... you lose" repeats.

**done** (`tut_09_done`). Fine. "Beat the boss" never says how; nothing in the tutorial says health to zero wins.

**Hints.** `blocked`, `break`, `down`, `special` all fit on one line at screen y 440 and are true. `hint_mega` wraps,
leaving "it." alone on a second line. The mega shot was taken with no mega planned, so I could not check that "the
damage shown" points at something visible.

## Order and coverage

Order should follow what the fight does. On seed 7 the break lands during step 4 or 5, so break belongs right after
cast. Missing for a new player: colour to hero (step 2), how to win (done line), and the target mark (step 3, optional).
Nothing is one too many; special is the weakest.

## Fixes

1. **Break step, order and timing.** `TutorialCoach.BuildSteps`: put `break` after `cast`. Better, make it event-driven:
   when the `break` event fires during steps 1 to 5, show the break step next; if no break by the end of `special`, show
   it where it is now. While a tutorial step is up, let the "Break!" toast play only after the panel for that step
   closes (or show it above the panel), so it never sits under the dim.
2. **Break text.** `breakText` = "Damage fills this bar. Full, the boss skips a hit and takes 50% more." (68 chars, two
   lines.)
3. **Break ring.** For the break step, hole and ring cover the bar and the tag row together, so "Open +50%" is lit and
   explained: hole canvas x 50 to 880, y 2236 to 2278. For this step only, ringPad 2 and ringThick 4, so the ring runs
   y 2230 to 2284 and stops at the bottom of the health bar instead of crossing its text. Arrow unchanged.
4. **Cast text** (auto cast, the default). `castAutoText` = "Its bar filled, so this hero cast its ability on its own."
   It now matches the 0/16 the player sees. Put the panel at `panelMidY` (canvas 1180) for this step so the boss health
   drop and the damage number above stay in view.
5. **Hero text.** `heroText` = "Gems power the hero of their colour. This one attacked and filled its bar." Add an arrow
   pointing up at the charge bar: canvas x 140, y 330 (tip at the bar, canvas y 385, which is Vessa's 1/16 row at screen
   2015); the coach already knows `heroSlot`, so use that card's x.
6. **Swap pointer.** Ring both cells as one rect (canvas x 236 to 444, y 796 to 1204) and drop the single-gem yellow
   square for this step. Give the fingertip a darker edge and 70% alpha so the gem shows through, and start the swipe on
   the red gem moving up, the gem that makes the line.
7. **Skip button.** Make it a small text button at the panel's top right: 260 x 70, centre canvas x 880, 50 px below
   the panel's top edge. On steps 1 and 4 the panel then needs no button row and shrinks by about 130 px.
8. **Down text.** `downText` = "A hero falls at zero health. If all five fall, you lose."
9. **Done text.** `doneText` = "Well done. Bring the boss's health to zero to win!"
10. **Mega hint.** `hintMega` = "Mega soon! Deal the damage shown to stop it." (44 chars; the 52-char down hint fits, so
    this should too). Recheck with a real mega planned so "the damage shown" has something on screen.
11. **Optional, step 3.** `lineText` = "This line shows who the boss hits next, and when. Corners mark that hero." Only if it
    stays at two lines in the panel; otherwise leave it.
