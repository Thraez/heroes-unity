# Heroes parity checklist: HTML game to Unity port

Written 13 Dec 2026 from `lane-game-vfx/heroes.html` (4260 lines: logic block 61 to 740, presentation 742 to 4259), checked against `docs/feature-audit.md`, `heroes-lab-spec.md`, `docs/vfx-spec.md` and `docs/cutscene-storyboards.md`, and against `Assets/Heroes` as it stood at the time of writing.

Unity status words:

- done: built and matches the HTML.
- partial: something exists but it is cut down or differs; the Notes cell says how.
- missing: nothing in Unity yet.
- effects-session: belongs to the effects work in progress (session heroes-fx-2: `HeroesFx.cs`, `Cutscene.cs`, `BoardFx.cs`, `DamageNumbers.cs`, `Abilities/`, `Boss/`, `VFX/`). Do not build it from this list; check with that session.

Status after part 7 (15 Dec 2026): rows that part 7 closed or changed are updated below with the Unity file that does the work. Rows in sections 1 to 3 that parts 5 and 6 built (menus, team pick, results, bests, daily, settings storage, HUD wording and similar) still carry their 13 Dec status and were not re-audited here; `docs/part7/sweep-*.md` has the audited tables for those, with `path:line` evidence. Do not trust a "missing" in those sections without checking the code.

Where a row says "Logic done", the rule itself is in `Assets/Heroes/Logic` (parity-proven) and only the screen, input or storage is missing. Line numbers are lines of `heroes.html`.

What existed in Unity for the fight screen on 13 Dec (kept as history): `HeroesGame.cs` builds a 1080x2400 canvas and starts a fight at once from four inspector fields (seed, team picks, boss, lab string). It draws the boss panel text, the 5x5 board as tinted tiles, five hero cards, a boost offer panel and a VICTORY or DEFEAT panel with Restart. There was no pick screen, no pause, no top bar, no settings, no storage and no extra input (tap to fire, swap places, stash, boss tap). Parts 5 to 7 added all of those: `Presentation/Screens/` holds boss select, team pick, Settings, Lab, pause, boss info and results, and the Fight Launcher window is under **Heroes > Fight Launcher**.

## 1. Screens and flow

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| App shell and layout | 7-13, 37-40, 1556-1562, 2503 | Column max 480 px wide, top bar 48 px, canvas stage fills the rest; canvas scales to 5.15 world units wide by `WH` high, centred; re-laid out on resize | partial | `PlayFit` scales a 1080x2400 design to the canvas. No top bar, no safe-area padding, no resize hook beyond that |
| Startup order | 4256 | `start()` builds a game, then `openPick(false, true)` opens the boss-select screen with the fight paused behind it | missing | Unity starts the fight at once in `Start()` from inspector fields |
| Boss select screen | 41-44, 2480-2489 | Modal titled "Pick a boss" with help text, one button per boss (name in boss colour, element tag if Elements on, one line, two trait lines, strong/weak line if Elements on) and an "All three in a row" button | done | `Screens/BossSelectScreen.cs`. Part 7 added a Settings button on this screen (`BossSelectScreen.cs:27`) and pinned the button row to button height. The chosen boss is remembered between launches (`heroes.boss`); the HTML forgets it on reload |
| Boss select: single boss | 126-136, 1550-1555 | Picking a boss index starts a single fight with `solo` hp, damage multiplier and par; the fourth boss (Cinder Swarm) is single only | partial | Logic done (`GameOptions.Boss`). Chosen by an inspector int, no screen |
| Boss select: three in a row | 126, 2487, 764 | `'run'` plays the first three bosses back to back (par = sum of the three) | partial | Logic done (`Boss = null`). Inspector default -1 |
| Boss select to team pick | 2482, 2489 | Choosing a boss calls `showSel(false)`, which fills the team pick screen | missing | |
| Team pick screen | 41-56, 2411-2433 | Modal titled "Pick your team": boss button, rules text, hero rows, power line, Lab, contracts, mode buttons, Random / Daily / Fight buttons | missing | |
| Team pick: boss button | 46, 2430, 2495 | Shows "Boss: [name or All three in a row] (change)"; tap returns to boss select | missing | |
| Team pick: rules text | 47, 2467 | Plain-language rules paragraph (match damage x2 for 4, x3 for 5+, +15% a chain step, blast and prism, bars, rarity). Hidden when Free picks is on. Appends the Spell shapes sentence when `shapes` is on | missing | Needs the exact text from line 47 and 2467 |
| Team pick: hero rows (normal) | 2414-2428 | One row per colour (coloured heading in capitals), the first 3 heroes of each colour as cards; tap sets that colour's pick; selected card has coloured border and lighter fill | missing | Sun and Dusk have a 4th hero (Orrin, Quill) that only shows with Free picks |
| Team pick: hero card contents | 2419-2422, 24-26 | Rarity name and cost, hero name in colour, HP / ATK / bar, ability name and text (`spText`), "Wants:" line (wants on), "Bond:" line (bonds on), feat line with a star once done, 46 px bust thumbnail | missing | Hero data is in `Data` (done); thumbnails need the bust art (see section 5) |
| Team pick: default team | 756 | Default is pick 1 (the middle hero) in each colour: `team = [1,1,1,1,1]` | done | `HeroesGame.team` default is the same |
| Free-pick lineup | 48, 755, 2461-2477 | Five slot buttons in column order; the dashed slot (`fcur`) receives the next tapped hero; tap two slots to swap them; "Already on your team." note; help text, plus a line about shared colours when fewer than 5 colours | missing | Logic done (`TeamPick.Pair`). Default lineup is the middle hero of each colour |
| Free-pick rules | 160, 3b spec | Any 5 of 17 heroes, colours may repeat, no budget cap, shared matches split, a colour nobody has makes a random hero attack | partial | Logic done; UI missing |
| Budget / power line | 28, 50, 2429 | "Team power N" (sum of rarity cost: 1, 2, 3, 4), information only; the `.bad` red style exists but is never set | missing | |
| Random team | 54, 2478-2479, 2492 | Rolls a team with power between 10 and 12 (normal) or 5 random distinct heroes from all 17 (Free picks) | missing | |
| Mode buttons | 53, 2432, 2493-2494, 756 | "Boss acts per move" (default) and "Boss acts every 1.6 s"; the timed button is hidden (`display:none`) | partial | Logic done (`mode "timed"`, `TickS`). No buttons, and timed stays hidden by decision |
| Contracts panel | 52, 175-181, 2404-2410 | Collapsible "Contracts (none)" with 4 checkboxes, max 2, each "+25% score"; summary line updates "N chosen, score +X%" | missing | Logic done (`GameOptions.Contracts`) |
| Lab panel on the pick screen | 51, 2435-2447 | Collapsible "Lab" with the wait-for-boss-hits switch, Fast effects switch, three cutscene test buttons, 15 switches, level and rank numbers (all in section 2) | missing | |
| Fight button | 54, 2490, 2496 | Closes the pick modal, calls `start()` with the team (or free lineup), boss, mode, Lab, contracts, level and rank; label becomes "Restart" when opened mid-fight | partial | `StartGame()` exists; inspector options only |
| Random seed per fight | 1552 | Normal fights use a random integer below 1e9; daily uses the date seed | done | `Random.Range(1, int.MaxValue)` when seed is 0 |
| Daily fight button | 54, 2500 | Starts today's fight at once with the team from `dayInfo()`; sets `team` to it | missing | |
| Daily fight rules | 1689-1695, 1552 | Seed from the local date `YYYYMMDD`: FNV-1a hash over the digit characters, `seed = hash % 1e9 + 1`; team rolled with `rng(seed ^ 0x5bd1e995)`, up to 1000 tries until team power is 10 to 12; Free picks forced off, no contracts, level 1, rank 0, boss run, mode moves, other Lab switches kept | missing | Need the same hash and roll to match HTML days |
| Back to the fight | 55, 2490-2491 | Shown only when the pick screen was opened mid-fight; closes it and resumes | missing | |
| Team button (top bar) | 38, 2497 | Pauses and opens the team pick; mid-fight if the fight is not over | missing | |
| Pause button (top bar) | 38, 2498 | Toggles pause; text "II" or "play"; ignored while the pick screen is open | missing | No pause in Unity |
| Pause screen extras | 34, 39, 1408-1415, 2451-2459 | While paused (not in pick, not over): a "Wait for boss hits to land" checkbox (greyed in timed mode, label adds "(moves mode only)") and a "Fast effects (short cutscenes)" checkbox | missing | |
| Restart | 2490, 2496 | The Fight button reads "Restart" mid-fight and starts a new fight with the same pick options | partial | End-panel Restart exists; no mid-fight restart |
| Frame loop | 4246-4256 | `dt` clamped to 0.1 s; rules step at fixed 1/60; paused draws with dt 0; HUD refreshed every 0.2 s | partial | Unity steps once per frame with `Rules.Step(g, min(dt, maxStep))`, not a fixed 1/60 accumulator. Check parity tests do not depend on it |
| HUD line | 1571-1574, 11 | "Single fight" or "Boss n/3", boss health percent in gold, "move N", second line "k/5 heroes standing" | partial | Unity shows "Moves N", RUSH seconds, "Chain xN" in a status line; no percent, no heroes standing |
| Boost offer (modal) | 57, 1575-1585 | Modal "Boost: pick one" with the reason line (`offerWhy`) and the two offered boosts (name and text); clicks ignored for 500 ms after it opens; clears drag and selection when it opens | partial | Panel with two buttons exists; no reason line, no 500 ms guard |
| Boost triggers | 197, 252, 387, 139-146 | Offer when a boss drops below half health and after each kill, only with the `boosts` switch; 6 boosts (Sharpen, Second wind, Breather, Overflow, Ward, Echo) | partial | Logic done |
| Boss tap info (modal) | 58, 2350-2353, 2393-2401 | Tapping above the hero row pauses and opens a modal: boss name, the two trait lines, "Mega: [name] lands for N times a strike or sweep. X damage while it charges breaks it.", and the break meter rule when `break` is on; Close restores the previous pause state | done | `Screens/BossInfoModal.cs`. Part 7: the tap zone is off while a boost offer or cutscene is up (`HeroesApp.cs:116,215`) |
| Hero tap info | 2350-2360 | Not in HTML: tapping a hero on the fight screen only fires it (tapfire) or starts a swap drag (swapplaces). Hero info lives on the pick cards only | done | Nothing to port; do not invent a fight-screen hero panel |
| Results screen | 59, 1674-1683 | 1100 ms after `over`: modal with a header, a summary line and stat block | done | `Screens/ResultsScreen.cs`. Part 7: the results timer starts when the cutscene ends, so an ability kill is seen out first (`FightHostAdapter.cs:60`, HTML 859) |
| Results header text | 1678 | Single win: "[boss] is down in N moves"; run win: "All three bosses down in N moves"; single loss: "Your team fell to [boss]"; run loss: "Your team fell to boss k of 3" | missing | |
| Results summary line | 1679 | Win: "N abilities fired. k/5 heroes standing. m:ss on the clock."; loss: "[boss] had P% left after N moves." | missing | |
| Results stat block | 1704-1707 | Win only: Score (with contracts note), Stars with the rule, Moves; always: Biggest hit, Longest chain; Feats line (new ones marked); small "Best for this team" line; "new best" marks | missing | Logic gives `score`, `stars`, `bestHit`, `maxChain`, `FeatsEarned` |
| Stars | 390, 1688 | 1 for a win, +1 if no hero fell, +1 if moves <= par; shown as filled and empty stars | partial | Logic done (`stars`); not displayed |
| Score | 181, 390 | `floor(100000 / moves * (1 + 0.25 x contracts))` on a win | partial | Logic done; not displayed |
| Bests | 1696-1709 | Per team key, best score, stars, fewest moves, biggest hit, longest chain; saved in `heroes.best`; "new best" beside each beaten record | missing | Key format is in section 2 |
| Feats | 407-409, 1703, 2421 | One feat per hero by pick index (win without it falling; fire 3 times in a win; killing blow); earned on a win, saved in `heroes.feats`, marked on pick cards, listed on the results screen | partial | Logic done (`FeatsEarned`); no storage or display |
| Copy result | 59, 1708-1714, 2499 | Daily only: copies `Heroes daily YYYY-MM-DD: won in N moves` (or `fell to boss k after N moves`), `, best hit N, ` stars, ` (lab: a, b)` when switches are on, a newline and five coloured squares (red, blue, green, yellow, purple for heroes standing, black for fallen); button text "Copied" or "Copy failed" | missing | |
| Fight again | 59, 2501 | Hides results and calls `start(daily)`: replays the daily seed if it was a daily, otherwise a new random fight with the current picks | partial | Restart button restarts with the inspector options only |
| Change team | 59, 2502 | Hides results and opens the team pick (not boss select) | missing | |
| Between-boss flow | 252-254, 1649 | After a boss falls: boost offer (if on), fallen heroes rise, others heal, next boss appears with a name stamp; HUD updates stage | partial | Logic done (`nextboss`); transition look is effects-session (`BossStage`) |
| Loss flow | 860, 1143-1147 | On loss the end screen timer still runs 1100 ms; the screen drains to grey over 600 ms | done | Part 7: after the killing beat reaches recovery the screen drains to grey over 0.6 s (`HeroesFx.cs:377-382`, `S.LossDrain`) |
| Cutscene input lock | 1205, 2352, 2371, 2385 | While a cutscene or queued preview plays no pointer input is accepted at all; a swap made then is dropped, not buffered | done | `HeroesGame.Input.cs:85,107,165` (`CineLocked`, also true while the rules are held and for Lab previews); `Busy` (`:175`) keeps boss info shut during a boost offer or cutscene (`HeroesApp.cs:215`). The full-mode 0.9 s lead-in and 0.3 s after-hit hold are `HeroesFx.HoldRules` (`HeroesFx.cs:339`), off with Fast effects |
| Debug and test hooks | 1416-1419, 4257 | `window.CINEDBG` (play, all, finisher, kinds, last), `?cinetest=` autoplay | effects-session | Unity has `FxShowcase` and `FxCapture` PlayMode tests |

## 2. Settings and storage

Storage: HTML keeps state in `localStorage` through `store.get` and `store.set` (JSON, errors swallowed, line 758). Five keys exist: `heroes.lab`, `heroes.best`, `heroes.feats`, `heroes.gate`, `heroes.fastfx`. Nothing else is stored; the team, boss choice, mode and contracts live in memory and reset on reload. Unity differs on purpose (decision D5): `SettingsStore` keeps the five HTML keys and also remembers team, boss, mode and contracts between launches (`heroes.team`, `heroes.boss`, `heroes.mode`, `heroes.contracts`, `SettingsStore.cs:25`), plus `heroes.reducedmotion` and `heroes.timedbutton`. The storage rows below were written when Unity had no `PlayerPrefs` use and are stale; `docs/part7/sweep-menus-settings.md` has the audited state.

URL parameters read by the HTML (the only reads of `location`): `lab`, `gate`, `fxslow`, `rm`, `fxdebug`, `fastfx`, `cinetest`. The brief asked about `mode=` and `seed=`: heroes.html does NOT read either. `mode: 'timed'` and `seed` are `newGame` options used by `heroes-bot.cjs`; the audit's "`mode=timed` still works" refers to that option, not a URL.

### 2a. Storage keys and URL parameters

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| `heroes.lab` | 758-761, 2436, 2446 | JSON object of the 15 Lab switches (true/false) plus `level` and `rank`; saved on every Lab change. Default: nothing saved, so all switches off, level 1, rank 0 | missing | The saved object is the same `LAB` object, so a `?lab=` session overwrites the saved Lab as soon as any control is changed |
| `heroes.best` | 1697-1702 | Object keyed by team and boss key, each `{score, stars, moves, hit, chain}`. Key = (`b[stage]` for a single boss, else `run`) + (a `C` part with the sorted contracts joined by `+`, after a bar character, if contracts) + a bar character + five picks (with Free picks each is colour then pick, such as `01`) + (a bar character then `L[level]R[rank]` if level > 1 or rank > 0). Default: empty | missing | In a single fight `g.stage` is the boss index (`setBoss` sets `g.stage = i`, line 244), so the key reads `b0` to `b3` |
| `heroes.feats` | 759, 1703 | Object `{ heroName: true }` of feats earned. Default: empty | missing | Read once at load, written on each win that earns any |
| `heroes.gate` | 774, 2448 | Boolean for "wait for boss hits to land". Default: on (only an explicit `false` turns it off) | missing | Order: `?gate=0/1/timed`, then this key, then on |
| `heroes.fastfx` | 1182-1183 | Boolean for Fast effects (short cutscenes). Default: off (only an explicit `true` turns it on) | missing | Order: `?fastfx=1/0`, then this key, then off |
| URL `?lab=a,b` | 760-761 | Comma list of Lab keys turned on; REPLACES the saved Lab (saved switches and numbers ignored); `?lab=` empty means all off | missing | Unity `lab` string field plus `Lab.Parse` is the equivalent for tests |
| URL `?gate=0/1/timed` | 774-775 | Overrides the gate setting; `timed` also gates timed mode (timed mode is ungated otherwise because its clock keeps running) | missing | |
| URL `?fastfx=1/0` | 1182 | Overrides Fast effects | missing | |
| URL `?fxslow=N` | 776 | Debug slow motion: effects run N times slower, logic stays real time. Default 1 | missing | Debug only |
| URL `?rm=1` | 777 | Reduced motion on (also on when the OS says `prefers-reduced-motion: reduce`): no shake or tilt, impact frames become a local flash | done (setting only) | The in-game Reduced motion setting sets `feel.reducedMotion` (`HeroesGame.Flow.cs:44,52`) and impact frames become a local flash (`VFX/FxGfx.cs:162`, G20). The OS setting is not read, by decision D6 (Unity has no API for it); no URL either |
| URL `?fxdebug=1` or `?lab=fxdebug` | 778, 1148-1154 | Shows frame ms, particles, effects, beats on screen. `fxdebug` is a pseudo Lab key, not in `LAB_SWITCHES`, so it never appears in the panel | missing | Debug only |
| URL `?cinetest=` | 3998, 4257 | `all`, one kind, or a comma list: plays those cutscene previews on load and preloads all art | effects-session | |

### 2b. The 15 Lab switches

Each is a key in `LAB_SWITCHES` (lines 155-171). The panel shows the full text line next to a checkbox, in this order. Stored in `heroes.lab`. Default for every one: off. The rules gate every switch through `g.lab`, so with all off the game plays as it did before the switch existed. The panel calls `buildBosses()` after any change, and `buildPick()` after `freepick` or `wants`.

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| `shapes` | 156, 149-153 | Label "Spell shapes". Text: "Spell shapes: square heals, L hits, T shields". Square of 4 heals that colour's hero 10%, L of 5 hits 2x and delays the boss 1, T of 5 gives every hero a 15 shield. Default off | partial | Logic done. `spell` event handled by `BoardFx`; the pick-screen sentence (2467) is missing |
| `boosts` | 157, 139-146 | Label "Boosts". Text: "Boost picks at half health and between bosses". Default off | partial | Logic done; offer panel exists. Boss bar tick mark at 50% (2158) missing |
| `revive` | 158, 198, 2195-2198 | Label "Revive meter". Text: "Revive meter: matches of a downed hero's colour revive it (12 fills it up)". Default off | partial | Logic done. The dimmed revive bar with `n/12` on a downed card is missing |
| `swapcredit` | 159 | Label "Swap credit". Text: "Swap credit: only matches with the swapped gem charge bars (every bar is 40% smaller to pay for it)". Default off | done | Logic done; nothing to draw |
| `freepick` | 160 | Label "Free picks". Text: "Free picks: any 5 of the 15 heroes, colours may repeat; heroes of one colour share its matches, and a colour nobody has makes a random hero attack". Default off | partial | Logic done. The text still says 15 though there are 17 heroes (audit gap). Card name labels when colours repeat (2200) and the lineup UI are missing |
| `elements` | 161, 185-186 | Label "Elements". Text: "Elements: Tide > Ember > Grove > Tide, Sun and Dusk beat each other; x1.5 on a boss you beat, x0.75 on one that beats you". Default off | partial | Logic done. Boss element tag (2164-2170) and the strong/weak line on boss select missing |
| `wants` | 162, 101-106 | Label "Wants". Text: "Wants: each hero has one trigger that charges its bar more (shown on the pick cards)". Default off | partial | Logic done; pick-card line missing. Orrin and Quill have no want (audit) |
| `tapfire` | 163 | Label "Tap to fire". Text: "Tap to fire: a full bar waits, glowing, until you tap the hero (no move spent); drains and silences still wipe a held bar". Default off | partial | Logic done (`FireHero`). No tap input, no glow ring, no "TAP" label (2193) |
| `teamup` | 164, 196 | Label "Team-up". Text: "Team-up: abilities fired on the same move hit 25% harder per extra hero (15% with tap to fire); three or more add a joint finisher". Default off | partial | Logic done. `teamup` event goes to `Cine.Teamup` (effects-session). Audit: no shared cutscene in HTML either |
| `break` | 165, 138 | Label "Break meter". Text: "Break meter: strong-element damage and every ability fill it (with Elements off, ability damage only); full, the boss skips its next attack, takes +50% for 2 moves and a mega in progress is cancelled". Default off | partial | Logic done. The meter bar under the boss bar (2161-2162) is not in `HeroesGame`; `BossStage` handles the break reaction (effects-session) |
| `pieces` | 166, 201-205 | Label "Boss pieces". Text: "Boss pieces: the boss puts spikes (3-move fuse, then a heavy hit on the hero in that column), shells (two matches next to one crack it), eyes (the mega charges twice as fast) and locks on the board". Default off | done | Logic done. Piece overlays (spike with fuse count, shell, eye, lock) are in the HUD (`HeroesGame.Hud.cs:41-42`). Part 7 (G10) gave `BoardFx.Piece` separate looks for place, dent, crack, clear and defuse and fixed `piece free` ringing cell 0 |
| `fusion` | 167 | Label "Special fusion". Text: "Special fusion: swapping two special gems always works. Blast + blast clears a 3-wide cross, blast + prism turns every gem of the blast's colour into blasts, prism + prism clears the board". Default off | partial | Logic done; `blast` events go to `BoardFx` (effects-session). `fusion` event has no case in `HeroesFx` |
| `swapplaces` | 168 | Label "Swap places". Text: "Swap places: drag a hero card onto its neighbour to swap their slots and columns; it costs a move and works once for each boss attack". Default off | partial | Logic done (`SwapPlaces`). No card drag input, no "ready/used" strip text, no `places` event case |
| `bonds` | 169, 404-406 | Label "Hero bonds". Text: "Hero bonds: each hero names a partner; seated next to each other, both abilities are 10% stronger (shown on the pick cards)". Default off | partial | Logic done; pick-card line missing |
| `preview` | 170, 229 | Label "Next-gem preview". Text: "Next-gem preview: a thin row above the board shows the next gem to fall in each column, so cascades can be planned". Default off | partial | Logic done (`g.next`). The preview row (2222-2227) is not drawn and the board does not shift down 0.26 units for it (1558) |

### 2c. Lab numbers, contracts, mode, choices, panel-only switches

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| Lab number: level (`level`) | 182, 2446, 1552 | "Hero level (1 to 50)"; +2% health and attack a level. Stored in `heroes.lab`. Default shown and used: 1 (the input shows 1 when unset). Clamped and rounded on change. Ignored (1) in a daily | partial | Logic done (`GameOptions.Level`). No input, no storage |
| Lab number: rank (`rank`) | 182, 2446, 1552 | "Rank (0 to 5)"; +10% health, attack and ability strength a rank. Stored in `heroes.lab`. Default 0 (input shows 0, the range minimum). Ignored (0) in a daily | partial | Logic done (`GameOptions.Rank`). The `L..R..` part of the best key adds both |
| Contract `sooner` | 176 | "Boss acts one move sooner: every wait is one move shorter, never below 1". Max 2 contracts. In memory only, none by default. Each adds 25% to the score | partial | Logic done (`g.con`). No UI |
| Contract `halfheal` | 177 | "Heals, revives and the heal boost do half" | partial | Logic done |
| Contract `bench` | 178 | "The hero in the first slot sits out: you fight with four" (the hero is down all fight; shows "benched" on the card, 2201) | partial | Logic done. "benched" card label missing |
| Contract `bosshp` | 179 | "The boss has 30% more health" | partial | Logic done |
| Mode (`moves` / `timed`) | 53, 756, 2432 | In memory only. Default `moves`. Timed ("Boss acts every 1.6 s") is hidden. In timed mode the boss ticks every `TICK_S = 1.6` s and the gate is off unless `?gate=timed` | done (differs) | Buttons in `TeamPickScreen.cs:184`; the choice is remembered (`heroes.mode`, D5). The timed button stays hidden unless the `timedbutton` setting is on |
| Boss choice (`selBoss`) | 764 | In memory only. Default `'run'` (all three in a row), or a boss index 0 to 3 | done (differs) | Chosen on `BossSelectScreen`; Unity remembers it between launches (`heroes.boss`, D5), the HTML forgets it |
| Team (`team`) | 756 | In memory only. Default `[1,1,1,1,1]`. Daily fight overwrites it | done (differs) | `HeroesApp.SaveTeam` writes `Store.Team` (`HeroesApp.cs:137`); remembered between launches (`heroes.team`, D5), the HTML forgets it. The Fight Launcher does not touch the stored team (`HeroesApp.cs:268`) |
| Free-pick lineup (`fteam`) | 755 | In memory only. Default the middle hero of each colour as `[colour, pick]` pairs | missing | |
| Gate switch ("Wait for boss hits to land") | 774, 2437, 2445, 34 | Input is held while a boss beat plays (see section 4 for open times). Shown first in the Lab panel and on the pause screen; label gets "(moves mode)" unless `?gate=timed`; greyed in timed mode. Key `heroes.gate`, default on | missing | Not part of `LAB`, so it never reaches the rules |
| Fast effects switch | 1182, 2438-2444, 1408-1415 | Short ability cutscenes (1.2 s total instead of 2.4 s or 3.2 s). Under the gate switch in the Lab panel and on the pause screen. Key `heroes.fastfx`, default off | effects-session | The HTML keeps the rules running in fast mode and does not hold them |
| Cutscene test buttons | 2440-2442 | "Play every cutscene", "Play Kiln Burst", "Preview finisher": queue previews on the current fight | partial | Part 7 (G15): `Screens/LabPanel.cs:59-90` has a button per cutscene kind, "Play every cutscene", "Preview finisher" and the boss attacks (strike, sweep, open, piece and the rest, via `BossStage.PreviewAttack`). They only work mid-fight (`app.MidFight`); from the menus they do nothing |
| Reduced motion | 777 | Derived from `?rm=1` or the OS setting; not a switch in the panel | done (setting only) | Unity has it as a player setting (Lab, under how it looks: `LabPanel.cs:32`), saved as `heroes.reducedmotion`. OS reduced motion is dropped on purpose (D6) |
| Low mode (automatic) | 971-974, 1557 | Frame-time based, not a setting: on above 22 ms average over 60 frames, off after 300 frames under 14 ms; effects use lower caps and pixel ratio 1.5 | effects-session | |

## 3. Fight screen visuals and input

World units: boss row 0 to about 3, hero row at `HY = 3.1`, strip at `PY = 4.4`, board top `GY = 4.72` (4.98 with the preview row), board 5x5 cells, `L.s` pixels per unit (line 766).

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| Top bar | 10-11, 38, 1571-1574 | `#stat` two-line text, pause button, Team button | partial | See section 1 rows for HUD, pause and Team |
| Boss body | 2139-2155 | Eight-sided body with a rim, five spikes, a dark core with an eye that pulses, two side eyes; bobs on a sine of `g.t`; when its timer is 1 or less it swells 6% and turns red-eyed; white hit flash overlay; dark body when dead | done | `Boss/BossView` with `Colossus.cs`, `RimeWarden.cs`, `VeilTyrant.cs`, `CinderSwarm.cs`: code-built bodies, each swapped for the painted figure when the art library has it (G1, part 7) |
| Boss art per boss | 2110-2137, 2133-2136 | Colossus bark plates, Tyrant corona and lidded eye drawn over the shared body | done | All four bosses paint their fight: figure, break pose, backdrop and cutin band from `HeroArtLibrary`, with the code body as fallback (`UseArt` flag on each view). The `-fx` and `-splash` slots on Rime, Veil and Cinder are not used yet |
| Boss health bar | 2156, 2160 | Bar across the top, red `#d9455a`, centred text "[name]  hp / max" | done | `HeroesGame.cs:335-343`. Part 7 (G21) moved it to the top row of the boss panel, name and numbers inside |
| Boss boost marker | 2158 | White tick at 50% of the bar when `boosts` is on | missing | |
| Boss break meter bar | 2161-2162 | With `break` on, a thin gold bar under the health bar (full and pale when the boss is vulnerable) | missing | `brk_bar` hook in HTML is empty |
| Boss caption line | 2163-2170 | "Single fight" or "Boss k of 3" on a dark pill; with Elements on, an element shape and name in its colour before it | partial | Unity writes "name   k/3" in the name text; element tag missing |
| Boss status tags | 2171-2172 | "Open +50%" (vulnerable, gold), "Marked N moves" (hex, Dusk purple), "Burning" (burns, Ember) at the caption row, left and right | missing | |
| Boss line: next attack | 2173-2181 | One line under the boss: who it hits and when. Strike/Silence "on [hero]", Slash "on [hero] and its column", Sweep "on the whole team", Frost "on the board", Drain "on every bar", Piece "Places a spike (3 moves)" etc., Mega "Mega in N moves: [damage] on [hero], X damage breaks it" with the mega damage computed from strike x mul x growth x damage mult; "after this move" at 1, "now" at 0; red text at 1 or less, orange for mega, shrinks font to fit; rush shows "frozen" or "waits for the rush"; timed mode shows seconds | partial | Written in part 6 with the HTML wording and mega numbers (`HeroesGame.Hud.cs`); part 7 made it name the attack in flight (see next row). Timed-mode seconds and rush wording not re-checked |
| Boss line during a beat | 1080-1085 | While a boss beat plays, the line names that attack instead ("Strike on X!", "Mega name!", "Spike!", "The mega fizzles") | done | Part 7 (G7): `BossStage.InFlight` (`BossStage.cs:43`) feeds the HUD boss line |
| Target marker | 1114-1142 | Watch, Lock, Fire brackets on the slot the boss will hit, replacing the old red ring | done | `BossStage.UpdateMarker`. Part 7 added Fire, the aim line (dashed at Lock, solid at Fire; `BossStage.cs:331-350`) and the kind icon |
| Timer shown | 2173-2178 | Countdown in moves (or seconds in timed mode) | partial | `bossTimer` shows the integer only |
| Strip row | 2208-2221 | One row between boss and board with up to four items: rush bar and "Rush 4.2s: free swaps, boss frozen" (or "hit every second"); timed "boss clock" bar; "Swap places ready/used" (swapplaces); "Stash held: tap a gem to place it" (centre, in the colour); "No [colour]: N swaps" (right, in the colour) | missing | Unity folds rush seconds into the status text only |
| Hero cards: frame | 2088-2102, 2184-2207 | Square card in the colour with a rounded corner, bust portrait, border 4% of width, rarity gems (one per rarity step) top left, colour-shape badge top right, a red cross when down (portrait greys out) | partial | Part 7 (D2): busts draw at full opacity (`HeroesGame.cs:380`, `HeroesGame.Hud.cs:579`). Rarity gems, shape badge and cross not re-checked |
| Hero cards: health | 2198 | Bar under the card, green, red below 30% | partial | Bar, ghost and `hp/max` text exist |
| Hero cards: charge bar | 2199 | Bar in the colour; turns white and full when queued (or held) | partial | Bar and "READY" text; no white-when-full |
| Hero cards: ready glow | 2189 | A queued hero's card pulses a glow `16 + 6 sin(10t)` | effects-session | `CardGlow` exists in HeroesFx |
| Hero cards: shield | 2194 | Pale blue outline and the number at the bottom right | partial | Text "Shield N"; no outline |
| Hero cards: states | 2186-2203 | Down (grey, cross, health bar replaced by revive bar if `revive`), silenced (chained padlock plus moves left, drawn by Part A), benched label, Free picks name label when colours repeat | partial | "DOWN" and "HUSH n" text only |
| Hero cards: tap to fire | 2193 | With `tapfire`: a full bar shows a gold pulsing ring and "TAP" | missing | |
| Hero cards: ability name | none | HTML cards do not show the ability name | done | Unity shows it as an extra |
| Bench (4-hero fight) | 227, 2201 | The benched first hero stays shown as down with a "benched" label | partial | Logic done; label missing |
| Gems: tile and shapes | 1716-1745, 2236-2239 | Tile (0.84 cell, rounded 9) tinted 15% with a 1.2 px colour edge, and a shape per colour so colour is never the only cue: Ember triangle, Tide drop, Grove square leaning 10 degrees, Sun eight-point star, Dusk hexagon with a bite out. (The flag `GEM_SHAPES_V2` false gives circle, diamond and plain hexagon) | missing | Unity uses one gem sprite tinted by colour: a colour-only cue |
| Gem colours | 63-69 | Ember `#ff6a4a`, Tide `#4aa8ff`, Grove `#5ad36c`, Sun `#ffd24a`, Dusk `#b67bff` | done | `Data.Cols` |
| Blast gem | 2241-2243 | White cross through the gem and a white frame | partial | Unity: dark "B" tile |
| Prism gem | 2244-2247 | Glowing white frame (blur pulses with `g.t`) and a small white core shape | partial | Unity: white "P" tile |
| Ice | 2248-2253, 2388 | Pale blue overlay, white edge, crack lines and the thaw count at the corner; hidden until the boss beat's ice phase | partial | Unity: pale tile with "ICE", no count, no cracks |
| Locked gem / shell / spike / eye | 2261-2287 | Spike: red zigzag frame with a red fuse badge showing moves left (brighter at 1); Shell: thick sand frame, rivets, "x2" or "x1"; Eye: purple almond with a pupil and a dashed frame; Lock: gold padlock and gold frame | missing | Hidden until the placement moment (`fxPiece`) |
| Dead colour dimming | 2236-2237 | Gems of a colour whose hero is down and not revivable are drawn at 35% alpha | missing | `ColourLive` exists in logic |
| Board lock dim | 2232 | Gems at 80% alpha while input is gated or the board is busy | missing | |
| Selection | 2238, 2379 | Selected gem: white 3 px edge; tap one, then a neighbour to swap; tap the same to deselect; tap a non-neighbour moves the selection | done | `CellTapped` |
| Rush border | 2257 | Gold (or pale blue if the boss is frozen) pulsing frame around the board during Rush | missing | |
| Next-gem preview row | 2222-2227, 1558 | Thin row above the board with the next gem of each column (shape in colour) | missing | |
| Stash slot | 2219 | The HTML draws no slot: a centre line in the strip reads "Stash held: tap a gem to place it" | missing | Logic done (`PlaceStash`); the spec's "drawer under the board" was never built in HTML |
| Shape legend | 2289-2297 | The legend row is gone; only glow timers still run | done | Nothing to draw |
| Swipe input | 2350-2369 | Press a gem, drag more than 0.45 of a cell (and the pointer counts as moved after 10 px) to swap with that neighbour; edges ignored | done | `CellDragged` with `feel.dragThreshold`; check the value matches 0.45 cell |
| Tap-select input | 2370-2380 | A press without a drag selects; a second tap on a neighbour swaps | done | |
| Swap places drag | 2354, 2372-2375 | With `swapplaces`, press in the hero row and drag more than 12 px onto another card; costs a move; message "Swap places is used until the boss attacks" or "Cannot swap places now" | missing | |
| Tap hero to fire | 2355, 2374 | With `tapfire`, tap a hero card to fire (works while the board is free; ignored while gated) | missing | |
| Stash drop | 2377-2378 | While a stash is held, tap any gem to place it | missing | Held while a boss beat plays (gate) |
| Boss tap | 2353 | Tap above the hero row opens boss info | missing | |
| Input gate | 963, 2302, 2386 | While a boss beat plays (until its `open` time) swaps are held: the first gem stays selected and the swap runs when the gate opens if it is still selected within 1.5 s; drag and tap-fire are ignored | missing | Gate times in section 4 |
| Input blocked messages | 2388-2390 | "Iced gems cannot move until they thaw or are matched", "Shells and locked gems cannot move", "No match there" | missing | |
| Message line (`#msg`) | 16, 1570 | Big centred text at 40% height, 22 px, fades after 1.2 s by default (`say(text, ms)`), `pre-line` | done | `HeroesGame.Hud.cs:155-160,523-526`. Part 7: blocked-move messages ("No match there", ice, shells, swap places) were white on white and are now white on a dark box (G2) |
| Message toasts | 1639-1673 | Lines said: "[A] and [B] swap places", "[fusion]!", "Mega broken!", "The mega fizzles", "Break! The mega is cancelled", "Break! The boss skips its attack", "Every bar drained", "[hero] is silenced", "The boss placed a spike/shell/eye/lock", "Spike defused", "Shell cracked: +2 charge", "The board was stuck: shells and locks fell away", "[hero] is back up", "[hero] is down", "[boost]!", "[colour] gems fall again", "No plays left: gems reshuffled", "Ice thaws", "Rush over", "Chain xN". The spec drops the thaw, unban and chain toasts | partial | `HeroesGame.Hud.cs:180-225` says the HTML lines for `unban`, piece events ("Spike defused", "Shell cracked: +2 charge") and more; part 7 added a cast note under the boss (see Ability banner notes). Not re-audited line by line; the rest are shown as effects |
| Chain counter | 1673, spec 10 | "Chain xN" text; the spec's board-corner counter | effects-session | `Numbers.Chain` |
| Hero tap on non-tapfire fight | 2350-2360 | Nothing happens | done | |
| Rush strip and bar flecks | 2210-2213, 4227 | Rush timer bar. The fleck block is empty and, per the audit, the rush hit path is dead because `g.frozen` is never cleared | effects-session | Do not port rush hits |

## 4. Effects and feel

Timings are from `FX_T` (789-800), `FX_SHAKE` (779), `FX_STOP` (780), `CD_MODE` (1187-1190), `FIN_TM` and `FIN_TB` (3961-3969) and `docs/vfx-spec.md`. Unity canvas distances are about 2.9 times the HTML px (`FxFeel`). Everything in this section is effects-session unless the Notes say otherwise. The Source cell says where a row was read in the game code. A row whose source is only "spec" is the spec's wish, not confirmed in the code; the Notes cell says so, and where the spec and the code differ the code is what the table gives. Heroes-fx-2 owns it; this list is the target to check against, not a task list.

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| Effect layers | 784 | Order back to front: BG 1, BOSS 2, BOARD 3, BOARDFX 4, TRAVEL 5, CARDS 6, MARKER 7, IMPACT 8, CINE 9, NUMBERS 10, SCREEN 11 | effects-session | `FxLayer` |
| Boss beat queue | 845-926 | Boss-side events become beats (strike, sweep, frost, slash, silence, drain, place, boom, mega, fizzle). Player events play at once. A beat's hits, ice, hush and drain wait for its impact moment. Next beat starts at the previous one's recovery | effects-session | `HeroesFx` holds team and boss displayed state (`HoldTeam`, `HoldBoss`) |
| Beat timing: strike | 790 | ms: travel 180, hit 340, recovery 370, end 700, input open 550; S2, H2, 2 impact frames, shove toward the target; normal weight | effects-session | |
| Beat timing: sweep | 791 | travel 220, hit 380, 45 ms per card, recovery 560, end 800, open 650; S3, H1 | effects-session | `attackStagger = 0.045` |
| Beat timing: frost | 792 | travel 220, hit 380, stagger 45, ice from 560 to 760 (40 ms per cell), recovery 760, end 880, open 800; S3, H1 | effects-session | Crystal fall delay 0.12 s plus 0.06 s per cell in `HeroesFx` |
| Beat timing: slash | 793 | travel 200, hit 260, ice 320 to 470 (30 ms per row), recovery 470, end 800, open 650; S4, H3, 2 frames, shove down; heavy | effects-session | |
| Beat timing: silence | 794 | travel 160, hit 320, seal 340 to 640, recovery 640, end 750, open 500; S2, H2 | effects-session | |
| Beat timing: drain | 795 | travel 200, hit 200, siphon 200 to 600, recovery 600, end 900, open 750; S1; light | effects-session | |
| Beat timing: piece place | 796 | travel 150, hit 450, land 450 to 600, end 600, input never gated; S1 | effects-session | |
| Beat timing: spike boom | 797 | travel 100, hit 220, recovery 300, end 550, open 400; S3, H2, 1 frame, shove up; heavy | effects-session | |
| Beat timing: mega release | 798 | travel 350, hit 500, stagger 45, extras 560 to 800, recovery 800, end 1300, open 1100; S5, H4, 3 frames plus one inverse frame; mega weight | effects-session | |
| Beat timing: mega fizzle | 799 | travel 250, hit 250, recovery 500, end 500; no shake, no hit-stop, no gate | effects-session | |
| Input gate while a beat plays | 773-775, 963 | `fxGated()` is true until a beat's `open` ms; off in timed mode unless `?gate=timed`; off if the setting is off | missing | Needs the setting, the beat clock and the held swap (section 3) |
| Shake tiers | 779, 985-995 | Pixels S0 0, S1 3, S2 5, S3 9, S4 12, S5 16, S6 18. A new shake only raises the scalar (never adds). Decay 40 px per second. Aimed hits lean along the boss-to-target line for the first 2 frames at 60% of the amount, then random. Low mode caps at S3; reduced motion zeroes it | effects-session | `FxFeel.shake` = 0, 9, 14, 26, 35, 46, 52 (about x2.9); decay 115 |
| Hit-stop tiers | 780, 989 | ms: H0 0, H1 33, H2 60, H3 90, H4 120, H5 140. Never stacks (longest remaining wins). Stops the effect clock only; board gems keep falling | effects-session | `FxFeel.hitStop` same values in seconds |
| Effect clock | 966-983 | `FX.clk` stands still during hit-stop and pause; `FX.real` only stops on pause; both divided by `?fxslow` | effects-session | |
| Impact frames | 997-1028 | N (1 to 3) two-tone frames at 60 fps units (0.85 alpha fill, white silhouettes of cards or boss, 10 to 16 tapered brush wedges from the contact point), optionally one inverse frame after; merges with one already playing | effects-session | |
| Flash safety | 996, 1012-1014, 2335-2338 | At most 3 full-screen flashes per second; never two dark and light frames closer than 333 ms; over the cap or reduced motion becomes a local flash of the cards (30% reduced, 50% otherwise); low mode a single 40% white frame | effects-session | `FxFeel.flashesPerSecond = 3` |
| Low mode | 971-974, 1042, 1557 | Automatic. Pixel ratio 2 to 1.5, particle cap 120 to 40, effect cap 150 to 60, spawn counts x0.35, shake capped at S3 | effects-session | |
| Reduced motion | 777, 990, 1050-1053, 2188 | No shake, tilt or card rotation; impact frames become local flashes | done (setting only) | |
| Target marker states | 1114-1142, spec 3 | Watch (timer > 1: thin brackets at 40% alpha), Lock (timer 1: brackets close 6 px in 120 ms, full alpha, pulse 3 Hz, dashed aim line with "NEXT"), Fire (snap 80 ms, solid line). Whole-row bracket for sweep, frost, drain and the Wildfire mega. A piece turn marks no card | effects-session | |
| Slot-aimed targeting and the Colossus ring fix | 1056-1064, spec 3 | The marker is drawn on the slot `nextTarget(g)` returns, not on the random `b.target`. For the Colossus rule `topdmg` it drops `hist[0]` when five moves are stored (what the next tick does) and adds burn ticks with hex, vuln and element multipliers, so the marker names the hero who will be hit. The old red ring read `b.target` and could ring the wrong hero. When the target changes the brackets slide over 160 ms with a 200 ms ghost | effects-session | `Rules.BossTarget` is done in logic. Colossus retarget slide and swap-places follow are in the spec |
| Kind chips | 1086-1112 | Path-drawn icons (wedge, arc, flake, blade, circle with bar, drop with arrow, hexagon, star with number) plus a short label, as a colour-blind cue | effects-session | |
| Guard chip and bend | 2915-2957, spec 3, 4 | When a guard hero (Orrin) is above 30% a shield-arrow chip shows from the guard to the neighbour; on `guard` the shot bends into the guard's card at 70% of travel | effects-session | `HeroesFx` has a basic `guard` case |
| Boss attack art | 2685-2833 | Per boss: Colossus bark fist, Rime lance, Cinder coal moths, Veil Tyrant chain; sweep front crossing the row left to right; ice shards per new cell; slash blade arc then a vertical line; place mote arc; spike boom flare 100 ms | partial | All four bosses have a view with their attacks in `Boss/`; plain strikes and slashes now land with an impact frame (`BossStage.cs:166`, G3). Not compared with the HTML art item by item |
| Mega warning | 1066-1085, spec 6 | 0 to 400 ms the mega name stamps on at 140% to 100% in the boss accent; a charge ring with `mega.t` segments draws in 0 to 300 ms; 200 to 500 ms doubled brackets with a star chip showing moves left | effects-session | `BossStage` mega ring. Warning checked at 2535-2542 (name stamp 900 ms life, ring and total set); marker doubled brackets via the `mega` flag at 1138 |
| Mega charge | 2836-2870, spec 6 | One ring segment per tick (two with an eye on the board), cracks on the ring grow with damage dealt (`mdmg`, `crackT` set at 2540) | effects-session | Glow steps, 6 to 20 motes and the final-move vignette are spec 6, code at 2854-2870 not re-read |
| Mega broken | 957, 2527-2534 | 2 impact frames on the boss, H3, S4 (957); 16 shards fly out of the ring and live 700 ms; "BROKEN" stamp from 100 ms for 800 ms (2533); the marker falls apart | effects-session | `Boss.MegaBreak` |
| Mega release | 798, 2885, spec 6 | 0 to 350 ms background darkens to 60% and boss rises 0.2 unit; 350 to 500 travel; 500 impact (3 frames plus inverse, H4, S5); extras 560 to 800; recovery to 1300 | effects-session | |
| Hit reaction by weight | 3043-3059, 3089-3103 | Shove 3, 6 or 10 px for light, normal, heavy (halved if a shield blocked part); heavy adds a 4 degree tilt; shove envelope 300 ms (50 ms in, then a squared fall); white flash 0 or 17 ms or 34 ms (normal 1 frame, heavy 2) then a 80 ms fade; red tint 120, 200 or 300 ms; shards 0, 12 or 20; heavy border crack. A downed card tilts 8 degrees, drops 6 px and greys over 300 ms | effects-session | `HeroesFx.Hurt` and `CardOffset/CardTilt/CardFlash/CardTint` |
| Hero damage numbers | 2993-3004, 3043-3059 | `-N` red with a chevron: pops 160% to 100% in 100 ms, holds 450 ms by default (700 for DOWN), rises then fades over 400 ms; size 22% smaller than the spec sizes (about 16, 20, 25 px at 72 px per unit); shield-blocked amount in a hex above it, a full block shows `0` in a hex with "blocked"; "bar -N" under the card; "DOWN" in red with a white edge; heals and shields come from `fxB_heal` and `fxB_shield` | effects-session | `DamageNumbers.Hero`; spec heal look not re-read |
| Displayed HP ghost | 819-840, spec 5 | The bar drops at the impact moment; a white ghost holds 300 ms then drains over 250 ms; heals fill over 300 ms; when the queue is empty displayed state equals live state | effects-session | `Director.shown` and ghost bars |
| Multi-target stagger | spec 5 | 45 ms per card left to right; numbers alternate 0.4 and 0.55 unit rise | effects-session | |
| Shield, heal, down, revive looks | 2988-3148, spec 9 | Shield motif by newest source; heal fill; down drops and greys; revive: a card stands up with rings | effects-session | `HeroesFx` down and revive cases |
| Match feedback | 3330-3345, spec 10 | Gem pop with shards (4 for 3 gems, 6 for 4, 10 for 5+, +2 on chain 3+), orbs to the hero card, card pulse 4%, 6%, 8%; 5+ adds a white outline, S1, H1; size and chain tags ("x2", "+15%") | effects-session | `BoardFx.Match`, `DamageNumbers` |
| Chain feedback | 3356-3361, 1673 | Chain 2 and 3: S1; chain 4 and up: S2 and H1; chain 5 and up: a burst of 8 orange sparks behind the counter at about (4.2, board top). The counter text itself is drawn by `fxC_numbers` | effects-session | Counter sizes (16, 20, 24, 28 px) and the border glow are spec 10; `fxC_numbers` (3253) not re-read |
| Gem fall tween | 2230, 2235 | `gemFall` runs 0.22 s: each gem starts `fall` cells up and eases down by `(1 - p)^2` | effects-session | `BoardFx.Fall` uses gravity with a small bounce inside the 0.33 s resolve step, a different curve (parity of feel to be judged) |
| Born tween | 3408-3424 | Matched gems' light pulls into the new special's cell in 120 ms, then the special slams in from 130% scale for 110 ms with a white ring 1.2 cells wide (second ring for a prism, plus 8 sparks); S1 blast or S2 prism after 120 ms | effects-session | `BoardFx.Born` |
| Specials and fusions | 1632-1638, 3362-3407, spec 10 | Blast kind 1 beams row and column (S2, H1); prism rays (S3, H2); wide blast (S4, H2); board clear (S5, H4, 2 frames); fusion pulls two specials together first; blast plus prism fires one blast per gem 40 ms apart capped at 600 ms | partial | `HeroesFx` has a `fusion` case (`HeroesFx.cs:166`, `BoardFx.Fusion`). Part 7 (G11) made blasts heavier with impact frames and name stamps. The beam, 40 ms and 600 ms cap numbers are spec 10; `fxC_blast` and `fxC_fusion` not re-read |
| Boss hit from a match | 1613-1625, spec 7 | Orb from the hero card to the boss 180 ms after the gems fly (legacy bolt 0.18 s, delay 0.32 s); small number 15 px, up to 6 stacked, with a running total under the boss; boss rim flicker | effects-session | `HeroesFx.BossHit` uses a 0.32 s orb. Shape hits (the L) are a medium hit with S1, a 200 ms knock and a 28 px number, no impact frame (3443-3451). `fxC_ability` (3455) not re-read |
| Boss hit from an ability | 3455-3473, spec 7 | At the cutscene hit point: S6, H3, 2 impact frames, 6 px knockback, white frame, rim tint 200 ms; 44 px number | effects-session | |
| Hex and vulnerable chip | 3252, 3437-3440 | Cracked-glass overlay and an "x1.5" chip by the number | effects-session | |
| Boss flash | 1618, 1623, 2154 | `bossFlash` white overlay: 0.3 s after a big hit, 0.08 s after a small one | effects-session | |
| Cutscene director | 1177-1415 | One cutscene per ability cast, own clock `T`. The director holds `step()` for lead-in A before the cast and hold B after the hit so the hit lands on the impact frame; a 12 s failsafe; waits up to 2.5 s for a boss beat to reach recovery; a finisher hold up to 2.5 s; a killing ability defers the end screen and `nextboss` until the cutscene ends and draws the old boss | done | Part 6 added the full-mode hold (`HeroesFx.HoldRules`, `HeroesFx.cs:332-339`). The finisher hold is not a gap: the HTML leaves `fin_start` undefined, so the extension is always 0 (`heroes.html:3513`). `nextboss` and the boss swap already wait for the cutscene through state (`HeroesFx.cs:314,319,388`, `BossStage.cs:63`) |
| Cutscene timings, generic | 1187-1190 | Full: A 0.9, B 0.3, zoom 1.14; windows intro 0 to 0.95, name 0.12 to 1.0, wind-up 0.7 to 1.45, release 1.45 to 1.8, impact 1.8 to 2.15, result 1.9 to 2.4; total 2.4 s. Fast: A 0, B 0, zoom 1.06, total 1.2 s | effects-session | |
| Cutscene shared layers | 1331-1400 | Letterbox, dim to 35%, vignette, slanted portrait band with parallax art, name card (ability, hero, effect line from `CINE_CAP`, rarity colour edge), camera zoom, card lift | done | `Cutscene.cs` builds these. Part 7 (G12) added the effect line on the name card (`Cutscene.cs:576,606`) |
| Generic storyboard | 1422-1440 | Light gathers into the card, a bolt in the hero colour flies to the boss. Used by 19 of the 21 kinds in the HTML | effects-session | `Cutscene.cs` has a generic fallback; storyboard docs in `cutscene-storyboards.md` are the Unity target |
| Kiln Burst cutscene | 1442-1548, 3512-4210, storyboards 4 (nuke) | Vessa Coalheart, `nuke`. Art path: painted cut-in, character plate, fx and background, with its own timings `FIN_TM`: full 3.2 s (A 1.2, B 0.8, zoom 1.12, impact window 2.1 to 2.55), fast 1.2 s. Beats `FIN_TB`: shot 0.96 to 1.8, anticipation 1.42 to 1.72, smear 1.72 to 1.8, whip pan 1.8 to 1.92, slow 1.92 to 2.1, hit frames 3 at 24 fps, freeze 0.15 s; kiln door opens, white-hot core, 24 motes, fireball, oxblood impact frame, S6, H3, ring, 16 rays, 36 sparks, smoke | effects-session | `Abilities/Nuke.cs` exists (FAST column of the storyboard); the full art-path timing is not mirrored |
| Bark Ward cutscene | 3802-3955, storyboards 6 (shield) | Thorne Mossback, `shield`. Bark plates grow over every living card and lock into a ring, green pulse out from Thorne, forearm shove on the boss (IF 1, S4); shield chip per card. Art path with `FIN_ART['thorne-mossback']` | effects-session | No `Abilities/` class yet; portrait and cutscene art are already imported |
| Other 19 cutscenes | 3484-3506 | `cine-damage`, `cine-control` and `cine-support` blocks are empty in the HTML, so strike, sweep, nukex, lastx, burn, siphon, piece, open, hex, stun, ban, convert, stash, healx, selfshield, rally, revive, frenzy, forge all use the generic bolt | effects-session | The Unity storyboards in the doc are new work, not a port |
| Finisher kit | 3512-3700 | Particle pool of 400 (spark, ember, debris, leaf, bark, smoke), 16 rings with chroma fringe, cheap bloom, focus lines, vignette, impact frames (neg, sil, inv), slow-motion warp, freeze, camera punch | effects-session | `VFX/FxKit`, `FxParticles`, `FxStage` |
| Idle portrait motion | 2079-2087, 4238-4243 | `drawPortrait` calls `idle_pose` and `idle_over` hooks, but the idle block is empty, so nothing moves | effects-session | Breathe, bob and glint (storyboards section 9, spec) are spec only, not in the game |
| Team-up effect | 1665 | Flash 0.12 s, gold rings on each member, "Team-up xN" or "finisher!" text 1.6 s | effects-session | `Cine.Teamup` |
| Ability banner notes | 1656-1664 | After a cast: a line under the boss (for example "Healed 24% (3 gems)", "Boss burning", "Rush! Swap fast", "No Tide gems") and rings on every card for team effects | done | Part 7 (G9): `HeroesGame.Hud.cs:202-260` (`CastNoteText`, `CastNote`). Ban and forge also show as team tags (`Hud.cs:414-417`, G18) |
| Next boss | 1649, 805-806 | `nextboss` is not in the event routing tables, so only the old look plays: a 0.3 s flash, the boss name as a 2.2 s stamp, and a 0.8 s green ring on each card. Healing and rising of heroes is rules only; the displayed state just catches up | done | `HeroesFx.NextBossLook` (`HeroesFx.cs:367`) plays the flash and green card rings once the cutscene has ended (G13). The spec's 400 ms crumble and rise is spec only. `BossStage` has its own death and entrance (an addition) |
| Win and loss sequences | 859-860, 1143-1147, 1674-1683, 3512 | `over` shows the results modal after 1100 ms. A killing ability defers it until the cutscene ends. A win has no extra sequence (the finisher block says there is no separate kill finisher). A loss drains the screen to grey over 600 ms once the killing beat reaches recovery | done | Results after the cutscene: `FightHostAdapter.cs:60`. Grey drain: `HeroesFx.cs:377-382`. Part 7 also gives a downed hero a beat of its own (`HeroesFx.cs:206`, G3) | The spec's win sequence (seam blow-out, 12 rays, body crumbling into gems) is spec only, not in the game |
| Spell shape effects | 1605-1612, spec 10 | Outline traces the shape, a name stamp ("Mend", "Bolt", "Ward") for 1.1 s, ring on the healed hero or on every hero | effects-session | `BoardFx.Spell` |
| Ready ring | 1655 | 0.5 s ring on the card when a bar fills | effects-session | Done in `HeroesFx` (`ready`) |
| Debug overlay | 1148-1154 | Frame ms, particle and effect counts, beats | effects-session | |

## 5. Hero and boss data the presentation reads

Rules numbers (hp, atk, need, ability) are in `Logic/Data.cs` and already match. This section covers what the screens draw. Hero art in the HTML is one code-drawn bust per hero (`HERO_ART`, 2020-2026, painters at 1797-2018, each in a 0 to 1 square, with a grey copy for a downed card); painted PNGs override two heroes (`HERO_IMG`, 2048-2051). Unity has portrait PNGs for two heroes only.

### 5a. Colours and rarities

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| Colour names and hex | 63-69 | Ember `#ff6a4a`, Tide `#4aa8ff`, Grove `#5ad36c`, Sun `#ffd24a`, Dusk `#b67bff`; gem shape per colour (section 3) | done | `Data.Cols` |
| Rarity names, colour, cost | 70-75 | Common `#a7b0c2` cost 1, Rare `#5fb4ff` cost 2, Epic `#c07bff` cost 3, Legendary `#ffb02e` cost 4; one small diamond per rarity step on the card | partial | Data done; diamonds not drawn |
| Element wheel | 185-186 | Tide beats Ember, Ember beats Grove, Grove beats Tide, Sun and Dusk beat each other; x1.5 and x0.75 | done | Logic |
| Element presentation colours | `HeroesPalette` | Per-element Core, Glow, Shadow colours for effects | effects-session | |

### 5b. Heroes (17)

Art key = the `HERO_ART` painter and, for the two with art files, the image slug (`heroSlug`, lowercase with hyphens). Pick index is the order in the colour row (0, 1, 2, then 3 for Orrin and Quill). Feat text is by pick index modulo 3.

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| Pyra Flint | 80, 1797 | Ember, Common, pick 0, Kindle (burn). Art key `artPyraFlint`: spiky coral hair, tongue cape. Want: chain | partial | Data done; bust art missing |
| Vessa Coalheart | 81, 1809, 2049 | Ember, Rare, pick 1, Kiln Burst (nuke). Painted `art/web/vessa-coalheart.png` plus cutscene art (`vessa-coalheart-*`). Want: big | partial | `Art/Portraits/vessa-coalheart.png` and `Art/Cutscenes/vessa-coalheart` imported (effects-session) |
| Brann Ashward | 82, 1823 | Ember, Legendary, pick 2, Rekindle (revive). Grey hood and beard, lantern staff. Want: hurt | partial | Bust art missing |
| Pell Shoreling | 83, 1840 | Tide, Common, pick 0, Siphon. Messy sand hair, reed pipe. Want: hurt | partial | Bust art missing |
| Mirel Tidecall | 84, 1851 | Tide, Rare, pick 1, Undertow (healx). Pearl veil. Want: column | partial | Bust art missing |
| Oska Deepfang | 85, 1864 | Tide, Epic, pick 2, Riptide (nukex). Hooked glaive, ink hair. Want: big | partial | Bust art missing |
| Moss Tender | 86, 1878 | Grove, Common, pick 0, Rally. Huge straw hat. Want: ability | partial | Bust art missing |
| Thorne Mossback | 87, 1892, 2050 | Grove, Rare, pick 1, Bark Ward (shield). Painted `art/web/thorne-mossback.png` plus cutscene art. Want: hurt | partial | Portrait and cutscene art imported (effects-session); no `Abilities/` class yet |
| Lio Briarshot | 88, 1904 | Grove, Epic, pick 2, Overgrowth (convert). Living bow. Want: chain | partial | Bust art missing |
| Dawn Kestrel | 89, 1917 | Sun, Common, pick 0, Glare (stun). Falconer's hood. Want: special | partial | Bust art missing |
| Sola Brightstep | 90, 1929 | Sun, Rare, pick 1, Quickstep (frenzy). Clock face, high bun. Want: chain | partial | Bust art missing |
| Garro Sunhammer | 91, 1942 | Sun, Legendary, pick 2, Sunforge (forge). Bald, umber beard, apron. Want: big | partial | Bust art missing |
| Orrin Stonevow | 92, 1956 | Sun, Rare, pick 3 (Free picks only), Bulwark (selfshield), passive guard. Blocky sandstone helm. No want | partial | Bust art missing. Bulwark shield bug from the audit is fixed in the HTML (`selfshield` branch in `doSpecial`, line 426) |
| Vey Duskling | 93, 1971 | Dusk, Common, pick 0, Shade Mark (hex). Hooded scarf. Want: ability | partial | Bust art missing |
| Wren Gloamweaver | 94, 1982 | Dusk, Rare, pick 1, Eclipse (ban). Moth-wing shawls. Want: column | partial | Bust art missing |
| Ione Duskward | 95, 1996 | Dusk, Legendary, pick 2, Night Cut (lastx). Back to the viewer. Want: hurt | partial | Bust art missing |
| Quill Marrow | 96, 2007 | Dusk, Epic, pick 3 (Free picks only), Stash. Hunched archivist with a monocle and a held Dusk gem. No want | partial | Bust art missing |
| Hero feats text | 407 | Pick 0 "Win without this hero falling"; pick 1 "Fire this ability 3 times in a win"; pick 2 "Land the killing blow with this ability"; pick 3 repeats pick 0 | done | `Data.FeatTxt` |
| Hero bond partner | 404 | Partner is the same-index hero of the next colour (wraps; index folded when the next row is shorter) | done | `Data` |
| Hero cutscene art keys | 3956-3961 | `FIN_ART` slugs `vessa-coalheart` and `thorne-mossback`: colour, hot, deep, motes, eye points, tip, anticipation and lunge offsets, whip, hit-frame box, fx kind (`blast`, `ring`) | effects-session | Files in `lane-game-vfx/art/web`: bg, char, cutin, fx, figure, splash for each |
| Bust fallback | 2027 | A hero with no painter draws a dark card with its first initial | done | Nothing to port |

### 5c. Bosses (4)

Logic colours (`body`, `rim`, `eye`) are off-element for the Colossus (violet) and the Veil Tyrant (rose). The presentation overrides them with `BOSS_TINT` (749-753) and the accents `FX_ACC` (782). Unity reads `HeroesPalette` for the same purpose.

| Item | HTML source | What it does | Unity status | Notes |
|---|---|---|---|---|
| The Hollow Colossus | 128-129, 750, 2112 | Element Grove. Run hp 10500, solo hp 7200, attacks every 4 moves, pattern strike, strike, sweep, mega Hollow Crush (3x strike, charges 5). Logic body `#2b2338`, rim `#5b4a78`, eye `#c25bff`; drawn body `#2a3a22`, rim `#8fd45e`, eye `#c25bff`, name `#8fd45e`, accent `#8fd45e`. Rule `topdmg`. Art: bark plates | done | `Boss/Colossus.cs`, painted. Off-element in the logic colours, so the tint override is required (`HeroesPalette`, and `BossAsset` colours now feed it, D3). Part 7 added the mega dim and the `-fx` overlay |
| The Rime Warden | 130-131, 782 | Element Tide. Run hp 15000, solo 6400, every 3 moves, pattern strike, frost, slash, sweep, mega Whiteout (also ices 4). Colours body `#1f3040`, rim `#5aa7d6`, eye `#bfe6ff`; accent `#5aa7d6` | done | `Boss/RimeWarden.cs`, painted figure, break pose, backdrop and cutin band (part 7). `-fx` and `-splash` unused |
| The Veil Tyrant | 132-133, 751, 2120-2126 | Element Sun. Run hp 16000, solo 5800, every 3 moves, pattern strike, silence, drain, strike, silence, mega Void Verdict (also silences); drain takes 40% of every bar. Logic body `#331d2a`, rim `#d0577f`, eye `#ff9ac0`; drawn body `#4a3410`, rim `#d9a93e`, eye `#e8799d`, name and accent `#d9a93e`. Art: corona and lidded eye | done | Off-element in logic; override required. `Boss/VeilTyrant.cs`, painted (part 7); the code halo is toned down over the figure. `-fx` and `-splash` unused |
| The Cinder Swarm | 134-135, 782 | Element Ember. Single fight only (not in the run), solo hp 7000, attacks every 2 moves, pattern strike, sweep, strike, mega Wildfire (3x sweep, charges 4). Colours body `#3a2118`, rim `#e0703a`, eye `#ffc46b`; accent `#e0703a` | done | `Boss/CinderSwarm.cs`, painted figure, break pose, backdrop and cutin band, bigger moths (part 7); the painted body hides the resting code moths. `-fx` and `-splash` unused |
| Boss lines and traits | 128-135 | One short line and two trait lines per boss, shown on boss select and the boss tap modal | partial | Text in `Data.Bosses`; no screen shows it |
| Boss pars | 129-135 | Single par: 70, 62, 67, 55; run par is the sum of the first three: 70 + 100 + 120 | done | Logic |
| Boss pieces per boss | 129-135 | Colossus spike or shell at slot 1; Rime lock, shell, spike; Tyrant spike, eye at slot 3; Cinder spike, eye | partial | Logic done; piece art missing (section 3) |
| Boss colour on pick screens | 750-753, 2485 | Boss names on boss select use `bossTint(D).name`; element tag in the element colour | missing | |

## 6. Settings grouping proposal

Basis: the audit says every Lab switch is default off and test-only except the always-on features (stars, bests, daily, contracts, boss select, level and rank numbers). The HTML puts the gate and Fast effects switches first in the Lab panel and repeats them on the pause screen, which is the one place a casual player is shown them. Contracts sit on the team pick screen as a collapsed "Contracts (none)" line. A casual player touches only a handful of controls.

### (a) Main screen (boss select and team pick)

| Setting | Why |
|---|---|
| Boss choice (single boss or "All three in a row") | Chosen on the first screen in HTML; always on |
| Team (one per colour, or the free-pick lineup when `freepick` is on) | The team pick screen |
| Team power line | Information only |
| Random team | Team pick button |
| Daily fight | Team pick button; always on |
| Contracts (up to 2, collapsed by default, none chosen) | Always available in HTML on the team pick screen; keep collapsed |
| Fight and Back to the fight buttons | Flow, not settings |

### (b) Short Settings panel (at most 6; three qualify)

| Setting | Key | Default | Why |
|---|---|---|---|
| Wait for boss hits to land | `heroes.gate` | on | Shown on the pause screen in HTML, so players are expected to flip it. Greyed in timed mode |
| Fast effects (short cutscenes) | `heroes.fastfx` | off | Also on the pause screen; the one switch that changes how long a fight takes |
| Reduced motion | no HTML key (`?rm=1` or the OS setting) | off | Part 7: a player setting in Unity (Lab group, `HeroesSettings.cs:85`); it does not follow the OS (D6) |

Room for three more later (sound, haptics and similar). Nothing else in the HTML qualifies as a casual setting.

### (c) Advanced / Lab (hidden behind a "Lab" row, as in HTML)

| Setting | Key | Default |
|---|---|---|
| Spell shapes | `shapes` | off |
| Boosts | `boosts` | off |
| Revive meter | `revive` | off |
| Swap credit | `swapcredit` | off |
| Free picks | `freepick` | off |
| Elements | `elements` | off |
| Wants | `wants` | off |
| Tap to fire | `tapfire` | off |
| Team-up | `teamup` | off |
| Break meter | `break` | off |
| Boss pieces | `pieces` | off |
| Special fusion | `fusion` | off |
| Swap places | `swapplaces` | off |
| Hero bonds | `bonds` | off |
| Next-gem preview | `preview` | off |
| Hero level (1 to 50) | `level` in `heroes.lab` | 1 |
| Rank (0 to 5) | `rank` in `heroes.lab` | 0 |
| Mode: boss acts per move or every 1.6 s | in memory | per move; the timed button stays hidden |
| Cutscene test buttons (play every cutscene, play Kiln Burst, preview finisher) | none | n/a |
| Debug: `?fxdebug`, `?fxslow`, `?cinetest`, `?lab=` | URL only | off |

Stored data, not settings (never shown): `heroes.best`, `heroes.feats`.

Two notes on the grouping. First, two Lab switches change what the player sees on the main screens (Free picks adds the lineup and 4th heroes, Elements adds a tag on boss select and the boss panel), so the Lab panel still has to rebuild the main screens when they flip, as HTML does. Second, the `bonds`, `wants` and `freepick` texts are stale in places (15 heroes, Orrin and Quill without wants); fix the wording when the Settings screen is built.

## 7. Editor tools (not in the HTML game)

Part 7 added these so the project can be edited without code. Detail and steps are in `docs/designer-guide.md`.

| Item | What it does | Unity status | Notes |
|---|---|---|---|
| Fight Launcher (E1) | **Heroes > Fight Launcher**: pick boss, five team slots, seed, Lab switches, level, rank and mode, then Play. Sets `HeroesApp.PendingOptions` (`HeroesApp.cs:233`), which starts that fight instead of boss select | done | `Editor/HeroesFightLauncher.cs`. Leaves the stored team, settings and bests alone |
| Art library safety (E2) | `Rebuild Art Library` merges instead of clearing, a postprocessor gives any PNG under `Art/` sprite settings, an inspector lists every hero and boss with empty slots marked, bust-only heroes get entries | done | `Editor/ArtImport.cs`, `ArtInbox.cs`, `ArtPostprocessor.cs`, `HeroArtLibraryEditor.cs` |
| Colour assets (E3) | `UiTheme` and `HeroesPalette` assets built from the code defaults; `BossAsset` look colours feed the boss colours (D3). `BossAsset` rim is read by no view yet | done | `Resources/UiTheme.asset`, `Resources/HeroesPalette.asset`, `HeroesPalette.cs:58` |
| Rule-word dropdowns (E4) | `[RuleWord]` fields get a dropdown of valid words; **Heroes > Data > Validate catalog** reports unknown words and name mismatches | done | `Data/RuleWordAttribute.cs`, `Editor/RuleWordDrawer.cs`, `Editor/HeroesDataMenu.cs` |
| RulesTuning asset (E5) | Boosts, shape numbers and text, wants text, rarity costs, team-up numbers and `BoostAt` as an asset, applied beside the catalog with snapshot and restore. The `const` rules values stay locked | done | `Data/RulesTuning.cs`, `Resources/RulesTuning.asset`; parity with the default asset is proved by `Tests/EditMode/RulesTuningTests.cs` |
| Play helpers (E6) | **Heroes > Play > Play from Main**, a 1080 x 2400 Game view size, and Sync favourites asks before overwriting Inspector ticks | done | `Editor/HeroesSceneMenu.cs`, `HeroesDataMenu.cs` |
| Hurt flash and big-hit scale (E7) | `HeroesFeel.hurtFlashTime` and `bigHitScale` are read by the fight | done | `HeroesGame.cs:270,274` |
| Designer guide (E8) | How to change each kind of tunable, valid rule words, what parity locks | done | `docs/designer-guide.md`, linked from `README.md` |
| Layout, cutscene and boss-view numbers in assets | About 380 `Vector2`, 330 `new Color(` and 130 hex literals are still hard-coded | missing | Part 8 |
