# Fight screen mockups, 15 Dec

Four layouts that answer the owner's design feedback in `docs/feedback-15dec.md`. Each is a static page at 1080 x 2400
that uses the game's own art by relative path. `all.png` puts the four side by side. `png/` has every page twice: the
main frame and a `-dazed` frame (open any page with `#dazed` to see it). Run `sh render.sh` to render them again.

All four show the same moment, so they can be compared fairly: Hollow Colossus, boss 1 of 3, Sola has just fired
Quickstep (a Rush is running), Thorne is ready, Mirel is low and is the target of the next strike, and a spike sits on
the board.

## Shared across all four

- **Font:** Alegreya Sans (400, 500, 700), SIL Open Font License, free to ship in a commercial game. The files and the
  licence are in `fonts/`. It reads well at small sizes and suits a fantasy game better than LiberationSans. Unity needs
  one TMP SDF font asset made from it.
- **Boss plate:** a framed crimson bar with 10% ticks and a pale ghost chunk for recent damage. The name and hp are big
  white text with a dark outline. They no longer sit inside the bar.
- **Stage line:** "Grove boss, weak to Ember" in a green pill with the Grove gem, and "Boss 1 of 3" with three
  diamonds. Today's "Grove · Single fight" doesn't say that Grove is the boss's element or what that means. "Weak to
  Ember" only shows when the Elements switch is on; with it off, the pill shows the element alone.
- **Daze instead of the crack:** a gold daze meter with a spiral icon sits under the hp bar. When it fills, the boss
  goes "Dazed": it tilts, loses colour and gets three stars over its head. A tag says "Dazed, 2 moves, hits x1.5" and
  the next attack line becomes "Dazed 2 moves: hits x1.5, skips its next attack". That matches the Break meter
  switch text and `BrkMoves` and `BrkVuln` in `Data.cs`. Glare already puts "Boss dazzled" with suns on screen
  (`p10_stun_dazed.png`); keep that look for Glare's own stun so the two states don't blur, and give the break the
  stars and the gold meter.
- **Boss trait:** "Spike: clear it in 3 moves or the hero in its column takes a 1.5x hit" (`PieceFuse = 3` and
  `Spike = 1.5` in `Data.cs`, the hit in `Rules.cs` `PieceTick`). The spike on the board shows its fuse count.
- **Next attack:** it names the target and gives the move count. A, B and C also mark the target hero with a red ring.
- **Charge:** one segment is 2 charge, so a need of 16 shows 8 segments, 14 shows 7 and 17 shows 9 (the last one
  half-lit). Segments light in the hero's element colour and turn white and glow at full. An odd need leaves the last
  segment worth 1, so it must count as full at full charge.
- **Hero hp:** a thick bar that goes from green to amber to red, with the current hp big and the max small.
- **Tap to fire:** the mockups assume the Tap to fire switch is on. With it off, a full bar fires on the next move, so
  the READY tag and the ability panel should say "fires on your next match" instead of TAP TO FIRE.
- **Rarity pips:** dropped from the fight screen. They are the rarity gems, which matter at team pick and not
  mid-fight. The element badge is the hero's own gem, so it matches the board.

## A. Polished cards

This is today's layout with the card row redrawn, and the cards now sit on the same 196 px pitch as the board
columns, so each card lines up with its own column. Each card gets a dark panel with a gold rim and only a hint of the
element colour. It also gets a round framed bust with the element gem badge, the first name only, a thick hp bar,
charge segments, and the ability name with a six-word effect line ("Shield every hero for 65"). The ready card glows
and shows TAP TO FIRE, and the target card is tagged NEXT HIT. Rush is a gold bar on the board's top edge, and the
board frame glows while it runs. **Cost:** the smallest of the four. Rewrite the card build in
`HeroesGame.Hud.cs` (about lines 457 and 715) and its numbers in `Tuning/HeroesGameHudTuning.cs`. New art: one
9-slice card frame, a circle mask and a segment sprite. The effect line needs a short-text field on `HeroAsset` (17
lines to write), because the `Logic/` ability text is too long and can't be edited. The weak spot: the cards are still
a row of boxes, and the boss still can't hit anyone on screen.

## B. Heroes on stage (pick)

The boss scene runs down to y 1010. The five heroes stand on its floor with a soft ground shadow, and each one sits
straight above its own board column. Under each is a slim strip: gem and name, hp bar, charge segments, ability name.
The next strike shows as a "Strike in 2" bubble over its target plus a red ring at her feet. The ready hero glows with
a "READY, TAP" bubble. A bar at the bottom spells out the ready (or tapped) hero's full ability. Rush is a gold bar
under the board. **Cost:** a new hero layer that replaces the cards. That means a figure, a shadow, a strip and hit
and charge anchors, either in `HeroesGame.Hud.cs` or in a new `Presentation/HeroStage.cs`. The ability, cutscene and
damage number effects (`Abilities/`, `Cutscene.cs`, `DamageNumbers.cs`) now aim at cards and must aim at figures.
That work is on the effects side, so agree the split first. Boss attacks finally have a body to land on. The big art
cost: only 6 of 17 heroes have a standing `-figure.png` (Vessa, Mirel, Thorne, Sola, Wren, Orrin). The other 11 need
one each, and until they exist a bust on a plinth can stand in. The figures face the camera. To have them literally
face the boss, every hero needs a back or three-quarter-back figure. I'd keep them facing the camera. The owner's
"bobbing feels off" fits here too: swap the bob for a slow breathe.

## C. Arena

The boss scene takes the top 45%. The heroes stand smaller along its bottom edge in a shallow arc: the outer two are
closer and bigger, the middle three further back. They still line up with their columns. The board fills the lower
55% with an info strip at the very foot: one compact column per hero (hp, charge), then the selected hero's ability.
The next attack is a dashed red arc from the boss to its target. Rush is a gold frame round the board that drains
clockwise, with a "RUSH 3.7s" tab. **Cost:** the same hero layer and effect re-aiming as B, plus depth scaling and
sorting, and the same 11 missing figures. It looks the most like a battle. The catch is that the hp you need sits
at the bottom while the hero is at the top, with the board between them. You read two places to learn one hero's
state, and at phone size the figures are small.

## D. Medallions and spotlight

The heroes become round medallions on the seam between scene and board. Charge is a segmented ring round each
portrait, with the hp bar underneath. The bottom panel is a spotlight on the ready (or tapped) hero: their figure
breaks out of the frame, with the ability name at 52 px, the full effect sentence, a big TAP TO FIRE, and "Next up:
Wren, 3 charge to go". Rush moves into the boss's intent box as a gold countdown ring ("RUSH: boss frozen, free swaps
until the ring runs out, pauses while gems fall"). The countdown to the next strike sits under it. Rush matters because
it stops the boss, so it belongs with what the boss does next. **Cost:** a ring sprite with a segment mask (radial
fill), a medallion prefab, and a spotlight panel in `HeroesGame.Hud.cs`. The figure breaking out of the panel needs the
same standing figures as B. Without them, the spotlight can show a framed crop of `-cutin.png`, which every hero has,
but it is a full RGB scene, so it sits inside the frame and can't break out. It reads the best of the four. But the boss still hits
portraits rather than bodies, so it misses the owner's main idea.

## Costs every layout shares

- Boss plate, daze meter and dazed state: the boss bar in `HeroesGame.Hud.cs`, its tuning class, and the break look in
  `Boss/BossStage.cs` and `HeroesFx.cs`. The dazed state retires the `-break.png` crack art and adds a small star sprite.
- Trait and stage lines: one short-text field per boss piece on the boss data asset (`Data/Bosses`).
- Rush timer: the Hud reads `g.rush`, so drawing the timer is cheap. The rules already stop the Rush clock while a
  swap resolves (`rdt = g.res != null ? 0 : dt` in `Rules.cs`), and the cutscene hold stops it too. If it still feels
  like it runs during animations, the gap is effects that play on after the rules finish resolving. Measure that
  before anyone touches `Logic/`, which would need the HTML game changed first and the parity recordings redone. A
  longer Rush is a data change to each hero's `pow`.
- Font: one TMP font asset from Alegreya Sans, set on `UiTheme`.

## Pick

**B.** It is the layout the owner described: heroes standing above the board as figures, UI below them, and the
boss able to hit them. It also keeps each hero over its own column, which the rules already depend on (the Rime
Warden's slash hits "the hero standing in it", spikes hit the hero in their column, shells charge that column's hero, and Swap places moves a hero's column), so the screen finally shows
something the game already does. The strips read at half size, and the bottom bar answers "the ability name doesn't
say what it does". I'd borrow two things. From D: Rush in the intent box, since it says "boss frozen" where you look
for the next attack. From A: the six-word effect line under each ability name, if the strips get room for it.
The price is 11 standing figures, so start with the bust-on-plinth fallback and add figures as they come. Be aware
the mock team is five of the six heroes that already have figures, so B is shown at its best; a team of mostly busts
on plinths will look plainer until the art lands.

## Files

- `a-polished-cards.html`, `b-heroes-on-stage.html`, `c-arena.html`, `d-spotlight.html`: the four pages.
- `mockup.css`, `mockup.js`: shared look, team data and builders (boss plate, chips, board, bars, segments, ring).
- `img/gem-*.png`: gems cut from `_run/full/shots/board_gems_special.png`, since the game draws gems in code.
- `fonts/`: Alegreya Sans and its licence.
- `png/`: renders, main and dazed. `all.html` and `all.png`: the side-by-side sheet. `render.sh`: re-renders all of it.
