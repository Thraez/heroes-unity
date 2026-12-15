# Menu mockups, 15 Dec

The menus redrawn in the look of fight layout B: Alegreya Sans, dark panels with a thin gold rim, pills, one gold
primary button. They answer the owner's notes in `docs/feedback-15dec.md` ("the UI UX looks meh", "the colored bars
feel cheap", "the font feels off", "the name of the ability doesnt say much if it doesnt say what it does"). Each page
is 1080 x 2400 and uses the game's own art by relative path. `all.png` shows every screen at 432 x 960. Run
`sh render.sh` to render `png/` and `all.png` again; open a page with `#audit` to list text under 28 px, tap targets
under 96 px, missing images and text past the frame (every page lists none today).

The frames behind pause, boss info, results and the tutorial are `../png/b-heroes-on-stage.png`. That render still has
full figures; the chosen B uses upper bodies behind the ledge. The menus don't depend on it.

## Files

| Mockup | PNG | Builds into |
|---|---|---|
| `1-boss-select.html` | `png/1-boss-select.png` | `Screens/BossSelectScreen.cs` |
| `2-team-pick.html` | `png/2-team-pick.png` | `Screens/TeamPickScreen.cs` (the Daily fight button calls `DailyFight.cs` through `HeroesApp.StartDaily`) |
| `3-results.html`, `#loss` | `png/3-results.png`, `png/3-results-loss.png` | `Screens/ResultsScreen.cs`, text from `FightText` in `Screens/DailyFight.cs` |
| `4-pause.html` | `png/4-pause.png` | `Screens/PauseScreen.cs` |
| `5-settings.html` | `png/5-settings.png` | `Screens/SettingsPanel.cs`, labels and help in the `HeroesSettings` asset |
| `6-lab.html`, `#end` | `png/6-lab.png`, `png/6-lab-end.png` | `Screens/LabPanel.cs` |
| `7-boss-info.html` | `png/7-boss-info.png` | `Screens/BossInfoModal.cs` |
| `8-tutorial.html`, `#hint` | `png/8-tutorial.png`, `png/8-tutorial-hint.png` | `Screens/TutorialOverlay.cs`, lines in `TutorialTuning`, steps in `TutorialCoach.cs` |

`menus.css` holds the shared components below, `menus.js` the hero and boss data, icons and the audit. Both load after
`../mockup.css` and `../mockup.js`. `MenuScreen.cs` (the modal base and `SettingRowSet`) and `UiKit.cs` / `UiTheme.cs`
are where the shared components get built once.

## Shared components (make once)

Colours are the fight mockup's (`../mockup.css :root`): gold `#e9c877`, dim gold `#8a7444`, ink `#f4efe4`, ink-2
`#c9c2b3`, ink-3 `#8f8a80`, panel `#1b2134` to `#111524`, elements Ember `#ff7a52`, Tide `#52aaff`, Grove `#62d474`,
Sun `#f4cc52`, Dusk `#b08cff`. One font asset, Alegreya Sans 400, 500, 700. No text below 28 px.

| Component | Size | Look | Painted piece |
|---|---|---|---|
| Menu background | full screen | today's boss `-bg.png`, brightness 0.42, slight blur, dark vignette | `ui-menu-bg` replaces it |
| Scrim behind a modal | full screen | `#060810` at 78% (84% on results) | none |
| Panel | 28 corner, 36 padding | vertical gradient `#1b2134` to `#111524`, 2 px rim gold at 55%, an inner gold hairline at 25% 7 px in | `ui-panel` (9-slice 48) |
| Title | 60 px bold, white | subtitle 30 px ink-2 under it | none |
| Section header | 28 px bold, caps, 0.14em spacing, gold | a gold line fading out to the right; optional count at the right, 28 px ink-3 ("10 switches, 1 on") | none |
| Primary button | 136 tall, 20 corner, 48 px bold | gold gradient `#ffe6a3`, `#e9c877`, `#b88a34`, dark text `#1d1405`, soft gold glow. One per screen | `ui-button` tinted gold |
| Secondary button | 120 tall (110 in tight rows), 40 px (34 px) bold | `#232a42` to `#181d30`, 2 px gold rim at 55%, ink text, optional 44 px icon | `ui-button` untinted |
| Danger button | as secondary | text `#ffb4a8`, rim red at 55% (Restart) | `ui-button` |
| Quiet button | 110 tall | no fill, underlined 32 px ink-2 (Reset to defaults, Skip tutorial) | none |
| List row | min 116 to 120 tall, 18 corner, 24 side padding | fill `#0a0d18` at 55%, 1 px white at 7%; label 34 to 36 px bold white, help 28 px ink-2 one line; right side holds a toggle, stepper or chevron. A row whose switch is on gets a 6 px gold bar on its left edge so on-rows stand out in a long list | `ui-panel` at low alpha, or code |
| Toggle | 120 x 64, knob 52 | off: track `#262c42`, grey knob; on: gold track, white knob at the right | code |
| Stepper | two 96 x 96 buttons round the value | value 46 px bold gold, min width 84 | `ui-button` |
| Choice (segmented) | 96 tall per option | dark well; the chosen option is the gold fill with dark text | code |
| Pill | 52 tall, 28 px bold | `#080a14` at 75%, gold line; element pills take the element colour and its dark tone; "New best" pill is gold fill | `ui-pill` (9-slice 30) |
| Card | 24 corner, 3 px rim dim gold | gradient `#1b2134` to `#12162a`. Picked: rim in the element colour plus an element glow, and an "On team" ribbon | `ui-card-frame` (9-slice 40) |
| Stat | inline: label 28 px caps ink-3, value 38 to 42 px bold white, tabular numbers | tile version on results: `#000` at 38% fill | none |
| Stars | 150 px (results), 36 px (cards) | gold `ICON.star`; empty is `#2a2f44` with a grey outline | `ui-star-result` |

`UiTheme.buttonHeight` and `rowHeight` carry `[Min(110)]`; every button here is 110 or taller. Only the stepper keys
are 96, and they sit inside a 116 row.

## Per screen

### Boss select

What changes: each boss is a painted card, 1008 x 376. The splash fills the right 60% and fades into the dark left
side. A coloured left edge shows the element. On the card: an element pill ("Grove boss, weak to Ember"), the name at
46 px, one sentence on what makes it hard, and the player's best ("3 stars in 48 moves", or "Not beaten yet"). The run
card shows the three boss busts. The last chosen boss gets the gold rim. Why: today each boss is a text block of six
lines in two greys, all the same weight. The owner can't tell the bosses apart at a glance, and the strong and weak
line reads like rules text.

There is no gold button. The card is the action, as today, and a tap opens team pick. Adding a "Fight" button would
add a step for nothing.

| Control today | Where it is now |
|---|---|
| Four boss buttons | four cards |
| All three in a row | the fifth card, "Boss run" |
| Settings, Lab and advanced | same two buttons at the bottom, with icons |

Data the builder needs: a short "hard" line per boss on the boss data asset (`Data/Bosses`). The best per boss is not
stored as such: bests are keyed by team, contracts and level (`SettingsStore.BestKey`, `b<stage>|...` for single
fights, `run|...` for the run). The card shows the most stars over keys that start with `b<i>|`, and the fewest
moves among those. With Elements off, the pill shows the element alone.

### Team pick

What changes: one element at a time. Five element tabs across the top show the hero picked for each; the open tab lists
its three heroes (four with Free picks on, which scrolls) as cards 1008 x 340. Each card has the bust large on the
left (320 wide), name, rarity and cost, Health, Attack and Charge as big numbers, the ability name with its hit
multiplier ("Kiln Burst, hits 31x"), one plain sentence of what the ability does, and the feat line (gold star when
done). The picked card has the element rim and an "On team" ribbon. The whole team sits in a strip near the bottom
with team power; tapping a slot opens its element tab. Why: today all 15 heroes scroll in one long list under a
paragraph of rules, so you can't see your team, and every stat is one grey line ("HP 115 · ATK 32 · bar 16").

| Control today | Where it is now |
|---|---|
| Boss: X (change) | the "vs The Hollow Colossus" bar with a Change button |
| Rules paragraph (plus the spell shapes line) | "How the fight works" button, opens the same text in a sheet |
| Hero cards, tap to pick | hero cards under the element tabs |
| Wants and Bond lines (switch-gated) | one extra 28 px gold line under the sentence, only when the switch is on |
| Feat line, done state | feat line with a filled or empty star |
| Contracts expander, 4 toggles, max 2 | "Contracts: none" button, opens the four toggle rows in a sheet |
| Mode buttons (only with Show the timed mode button) | a choice row above the team strip, only when on |
| Settings, Lab and advanced | gear and flask buttons at the top right (110 x 110) |
| Team power | top right of the team strip |
| Random team, Daily fight | the secondary row above Fight |
| Fight (reads Restart mid-fight) | the gold button. Mid-fight, "Back to the fight" becomes the gold button and Restart takes the Random team slot; Restart is the one that loses progress, so it should not be the big friendly button |
| Free picks lineup, tap two slots to swap | the team strip becomes the lineup: the dashed slot is the one being filled, a second tap swaps; the tabs then show all heroes of that colour |

Data the builder needs: one short sentence per hero, a new field on `HeroAsset` (the `Logic/` text is too long and
can't be edited). Proposed lines, in `menus.js` as `say`:

| Hero | Ability | Sentence |
|---|---|---|
| Pyra Flint | Kindle | Hits, then burns the boss for 40x more over your next 4 moves. |
| Vessa Coalheart | Kiln Burst | One huge hit, and nothing else. |
| Brann Ashward | Rekindle | Brings fallen heroes back at 70% health and heals the rest 40%. |
| Pell Shoreling | Siphon | A heavy hit, and every hero heals a tenth of its damage. |
| Mirel Tidecall | Undertow | Heals the team 8% for every Tide gem on the board. |
| Oska Deepfang | Riptide | Hits 5x per Tide gem on the board; the team heals 4% per gem. |
| Moss Tender | Rally | Fills every other hero's charge by 30%. |
| Thorne Mossback | Bark Ward | Gives every hero a 65 point shield. |
| Lio Briarshot | Overgrowth | Turns the most common other colour into Grove gems. |
| Dawn Kestrel | Glare | The boss waits 2 more moves before its next attack. |
| Sola Brightstep | Quickstep | 6 seconds of free swaps. The boss can't attack meanwhile. |
| Garro Sunhammer | Sunforge | 6 seconds of free swaps, and matches hit 50% harder. |
| Orrin Stonevow | Bulwark | Shields himself for 80. Takes hits aimed at a neighbour, at half damage. |
| Vey Duskling | Shade Mark | The boss takes 50% more damage for 4 moves. |
| Wren Gloamweaver | Eclipse | One colour stops falling for 8 swaps. |
| Ione Duskward | Night Cut | Hits harder the more health your team has lost, up to 80x more. |
| Quill Marrow | Stash | Lifts a Dusk gem into a slot. Drop it on any gem later as your move. |

The numbers in these lines are base values; with level and rank on, fill them from `#hit` and `#pow` like
`TeamPickScreen.AbilityText` does. "Charge 16" is the bar size; in the fight that is 8 segments.

### Results (win and loss)

What changes: a big VICTORY or DEFEAT word, the boss art (broken art on a win, the figure on a loss), three stars at
150 px, the score with a "New best" pill, and under it the three star rules as ticks and crosses (win, moves at or
under par, no hero down, from `g.won`, `g.made <= g.par` and `g.fell`). A new "Damage by hero" block shows each
hero's share as an element-coloured bar with the number, marks the top hitter and the fallen. Biggest hit, longest
chain and moves become stat tiles; a new feat gets its own gold strip; the best for this team is one muted line. On a
loss, the boss's remaining health shows as the boss bar. The panel fits its content and sits in the middle, like
today. Why: today it is a centred column of same-size lines, and "new best" sits in plain text where nobody sees it.

| Control today | Where it is now |
|---|---|
| Fight again | gold button |
| Change team | secondary, left |
| Copy result (daily fights only) | secondary, right; hidden outside daily fights, and Change team then spans the row |
| Launcher note "bests and feats are not saved" | replaces the best line, same muted style |

Data the builder needs: per-hero damage for the whole fight. `Logic/` only keeps the last 5 moves (`g.mv`, `g.hist`).
Tally it in Presentation from the `bosshit` event on `IFightHost.FightEvent` (fields `d` and `slot`), reset at
`StartFight`. Swap places moves slots, so key the tally by hero, not by slot.

### Pause

What changes: the context pills (boss, "Boss 1 of 3, move 9") under the title, Resume as the gold button, the three
switches as toggle rows under "Quick switches", the menu links as rows with icons and chevrons, and Restart apart at
the bottom in red. Why: today Resume, three toggles and four same-looking buttons stack in one column, and Restart
looks as safe as Settings.

| Control today | Where it is now |
|---|---|
| Resume | gold button |
| Wait for boss hits to land, Fast effects, Sound | toggle rows; labels "Wait for boss hits", "Short cutscenes", "Sound" |
| Settings, Change team, Lab and advanced | rows with chevrons |
| Restart | "Restart this fight", danger button |

### Settings (short panel)

What changes: the same six rows as toggle rows with a one-line plain help under each, on-rows marked with the gold
edge, then a Lab row with a chevron, then Reset to defaults as a quiet text button next to Close. Why: today's help
lines run three lines of rules text, and "Special fusion" or "Break meter" don't say what they do. Don't add rows;
the six are the owner's picks.

New labels and help (in the `HeroesSettings` asset; keys stay):

| Key | Label | Help |
|---|---|---|
| gate | Wait for boss hits | Your moves wait while a boss attack plays. (timed mode adds "moves mode only" and greys it, as today) |
| elements | Elements | Hitting a boss's weak element does x1.5. |
| teamup | Team-up | Abilities fired on the same move hit harder. |
| break | Daze meter | Fill it and the boss skips a hit, then takes 50% more. |
| pieces | Boss board pieces | The boss drops spikes, shells and eyes on the board. |
| fusion | Combine special gems | Swap two special gems together for a bigger blast. |

| Control today | Where it is now |
|---|---|
| Six toggles | six toggle rows |
| Lab and advanced | row with chevron |
| Reset to defaults | quiet button (fix bug 3 in the feedback file when rebuilding the stepper) |
| Close | gold button |

### Lab and advanced

What changes: a row of section chips under the title ("Rules 1 on", "Look 2", "Sound 4", "Contracts 0 of 2", "Boss 1",
"Dev 4", "Tutorial 2", "Previews 23") that jump the scroll to each section and show what is on. Every switch is one
row with a one-line help, and on-rows carry the gold edge, so a quick scroll shows what you changed. Close stays fixed
at the bottom. The cutscene previews are named by ability ("Kiln Burst", with "nuke" small under it) instead of the
raw kind. Why: today it is a long scroll of identical rows with two to three line help texts and no way to see what is
on, and preview buttons say "nukex" and "lastx".

| Section today | Rows (label, help) |
|---|---|
| Rules switches | Spell shapes (Square heals, L hits, T shields.), Boosts (Pick a boost at half health and between bosses.), Revive meter (Matching a fallen hero's colour brings it back.), Swap credit (Only the swapped gem charges bars. Bars are 40% smaller.), Free picks (Any 5 heroes. Colours may repeat.), Hero wants (Each hero charges faster from one kind of match.), Tap to fire (A full bar waits for your tap instead of firing.), Swap places (Drag a hero onto a neighbour to trade columns.), Hero bonds (Partners side by side get 10% stronger abilities.), Next-gem preview (Shows the next gem to fall in each column.) |
| Effects, now "Look and motion" | Short cutscenes (Fast effects), Reduced motion |
| Sound | Sound, Sound volume stepper, Music, Music volume stepper |
| Contracts | the four toggles, note "Each one adds 25% to the score", count "0 of 2 chosen"; the third is greyed once two are on, as today |
| Other, now "Boss" | the Boss choice as a five-way segmented row |
| Dev | Hero level and Rank steppers, Mode choice ("After your moves", "Every 1.6 s"), Show the timed mode button |
| Tutorial | Replay tutorial, Reset first run |
| Cutscene preview | 17 ability buttons in three columns, Play every cutscene, Finisher |
| Boss attack preview | Strike, Sweep, Dazed (the `open` preview), Piece |

### Boss info

What changes: the splash fills the top 470 px with the name over it and pills for element, resist and run position.
Below, four short sections: "How it attacks" with the pattern as icon chips (Strike, Strike, Sweep, then Mega) and
one sentence; "Mega: Hollow Crush" with the damage needed to stop it; "Daze meter" (only with the switch on); "On the
board" with an icon and one line per boss piece (only with Boss pieces on, from the boss's `Pieces`). Close is the
gold button. Why: today it is two paragraphs of trait text plus small grey rules lines; the pattern is a comma list
("Pattern: strike, strike, sweep").

| Control today | Where it is now |
|---|---|
| Close | gold button |

The piece lines are new text on the boss asset, the same short-text field the fight mockups need for the trait box.
The shell line is a placeholder; check what a cracked shell does before shipping it.

### Tutorial step panel and hint line

What changes: the panel gets the step label with eight progress dots, a 42 px line, and Skip tutorial as a 110 px quiet
button beside Next (today Skip is a 70 px link in the corner, under the 96 px target size). The dim cuts a hole round
the subject and a gold ring and arrow point at it. The hint line is an 82 px pill over the boss with a small timer bar
that runs out in `hintSeconds`. Why: the tutorial panel and hint were placed for the old card row; on layout B the
heroes stand above the board.

Placement on layout B: when the subject is a hero, the five strips or the next-attack line, the panel goes over the
board (top at y 1236); when the subject is the board, it goes over the boss scene under the plate. The hint pill sits
at y 489 to 571, between the dazed tag and the READY bubble. Update the old canvas values `panelTopY`, `panelMidY` and
`hintY` in `TutorialTuning`.

Lines to change so the words match the fight screen: `breakText` becomes "Damage fills the daze meter. Full, the
boss skips a hit and takes 50% more."; `hintBreak` becomes "Boss dazed! It skips its next hit."; `lineText` drops
"Corners mark that hero" for "A red ring marks that hero."; `heroText` can name the colour and hero, as in the
mockup ("Your Ember match made Vessa attack. Her charge bar filled a little too.").

| Control today | Where it is now |
|---|---|
| Next (Got it on the last step) | gold button |
| Skip tutorial | quiet button, 110 tall |
| Tap anywhere to go on | unchanged |
