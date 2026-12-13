# Parity sweep: fight screen as the player sees and touches it

Read only. HTML reference: `heroes.html` (scratchpad copy, 4260 lines). Unity: `Assets/Heroes/Presentation/` unless a path says otherwise.
Short names: `Game.cs` = `HeroesGame.cs`, `Hud.cs` = `HeroesGame.Hud.cs`, `Input.cs` = `HeroesGame.Input.cs`, `Flow.cs` = `HeroesGame.Flow.cs`, `App` = `Screens/HeroesApp.cs`.
Status words: done, partial, missing. Where a row says "not checked in play", I read the code but did not run Unity.

## 1. The known open items (State.md "Still open")

| Item | Verdict | HTML evidence | Unity evidence | What is absent / where the fix goes |
|---|---|---|---|---|
| Boss hp bar position | Confirmed, partial (cosmetic) | `heroes.html:2156` bar at the top row (`Y(0.08)`, 0.3 cell high), text drawn inside it at 2160; break bar under it 2161; caption 2163 | `HeroesGame.cs:326-327` name at y 2270, hp bar at y 2212, status line above both at `HeroesGame.cs:294` (y 2342); break bar `Hud.cs:200` (y 2196); pill `Hud.cs:205` | Unity stacks status, name, bar, break, caption. The HTML has bar, break, caption only, and puts name inside the bar text. Everything is readable; it is just a different order. Fix in `HeroesGame.cs` BuildBoss and `Hud.cs` HudBuildBoss (move the bar to the top, put "name  hp / max" in the bar text, drop the separate name row). |
| OS reduced motion not read | Confirmed, missing | `heroes.html:777` `FX_RM = ?rm=1 \|\| matchMedia('(prefers-reduced-motion: reduce)')`; used at 990, 1050-1053, 2188 | `Flow.cs:44` reads only the `ReducedMotion` player setting (default off, `Settings/HeroesSettings.cs:85`); no `SystemParametersInfo`, `AccessibilitySettings` or similar anywhere (grep) | Nothing asks Windows. Fix in `Flow.cs` MakeRuntimeFeel: OR the setting with the OS flag (Windows `SPI_GETCLIENTAREAANIMATION` through user32, guarded by `#if UNITY_STANDALONE_WIN`). Note the HTML also has `rm=1` in the URL, which has no Unity meaning. |
| `nextboss` not deferred to cutscene end | Refuted for `nextboss`, confirmed for `over` | `heroes.html:1252` `cdSee` defers `nextboss`; 859 `fxDrain` defers `over` through `cdDefer`; 1256-1258 `cdEnd` replays both; 1206 `cdBossView` draws the old boss until then | `nextboss` is handled by state, not by event: `HeroesFx.cs:UpdateShown` (`g.boss.D != shown.bossDef` starts `Boss.BeginTransition()` only when `!Cine.Active`), `Boss/BossStage.cs:63-76`. `Refresh` draws `sh.bossDef` (`HeroesGame.cs:181-186`), so the old boss name, bar and "Boss n of 3" stay until the cutscene ends. For `over`: `Screens/FightHostAdapter.cs:48` raises `FightOver` the frame `g.over` is set; `App:250-253` starts the 1.1 s results timer then | `nextboss` is effectively done (the boss swap, stamp and entrance wait for the cutscene). `over` is not deferred: with an ability kill, `g.over` is set at the hit (`Logic/Rules.cs:259`), so the results screen opens about 1.1 s after the hit, which is about 0.5 s after the cutscene ends. The HTML opens it 1.1 s after the cutscene ends. The win is cut short (see gap 3). Fix: `FightHostAdapter.Update` or `App.OnFightOver` should wait for `Director.Cine.Active == false` (and the boss death to start) before arming the 1.1 s timer. |
| Previews do not lock input | Confirmed, missing | `heroes.html:1205` `cdLock = !!CD \|\| CDQ.length` (previews count); 2352, 2371, 2385 every input path checks it | `Input.cs:164` `InputOpen` and `Input.cs:84` GemSwap check `g.cine` only. `Cutscene.cs:283-300` `Preview` sets `hold.preview` and `Holding` is true, but nothing in the input reads `Holding`. `App:212-217` `OpenBossInfo` also ignores it | During a Lab cutscene preview the rules are held but a tap still reaches `Rules.SwapGems`, tap-fire, swap places and the boss info modal. Low impact (dev tool). Fix: add `Director.Cine.Holding` to `InputOpen`, to the first line of `GemSwap`, to `CellTapped`, and to `App.OpenBossInfo`. |
| No finisher hold (`cdExt`, `CD_EXT_MAX`, finisher) | Confirmed missing in Unity, but inert in the HTML too | `heroes.html:1191` `CD_EXT_MAX = 2.5`; 1245-1247 `cdExt` reads `CD.F.hold`; 1245 calls `cdHook('fin_start', CD.F)`; 3514: "fin_start and fin_draw are left undefined on purpose" | No `ext`, `finisher` hold or `fin_start` in `Cutscene.cs`. `Cutscene.cs:368` only uses "finisher" for the team-up stamp | In the shipped HTML nothing sets `F.hold`, so `cdExt` always returns 0 and no fight is ever extended. Unity matches the live behaviour. Only the Lab "Preview finisher" test (`cdStartTest 'finisher'`, 1226) differs, and Unity has no such button. Recommend: drop this from State.md "Open"; nothing to port. |

## 2. Fight screen rows

### 2a. Frame loop, layout, top HUD

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Frame loop: dt clamp 0.1 s, fixed 1/60 steps, hold skips and drops the leftover | done | `4246-4252`, `cdHold 1266` | `Game.cs:116-135`, `HeroesFeel.cs` maxStep 0.1, `Cutscene.cs:173-185` HoldRules | Matches, including `stepAcc = 0; break` on a hold. |
| Paused: rules and HUD frozen, effects frozen | partial | `4251` `draw(paused ? 0 : dt)`: effect clock gets dt 0 | `Game.cs:118` stops rules, HUD, director. But `VFX/FxStage.cs:102` `FxClock.Tick` runs every frame regardless | While paused, bolts, numbers and `S.After` timers keep running and finish behind the menu. `FxClock.RealT`-based holds (`shown.bossHold`, `gateUntil`) expire during the pause, so on resume the boss and hero bars jump to live values. Not checked in play. Fix in `VFX/FxStage.cs` Update: skip `FxClock.Tick` (or pass 0) while `HeroesGame.Paused`. |
| Layout: design 1080x2400 fitted to any canvas | partial | `1556-1562`, column max 480 wide | `Game.cs:302-315` `PlayFit` | Fits and letterboxes. No `Screen.safeArea` handling (notches). Android is not set up, so low. |
| Status text "Boss n/3 85% - move N / k/5 heroes standing" | done | `1571-1574` | `Game.cs:191-192` | Same words, one line instead of two. |
| Start of a fight resets selection, boost modal, effects | partial | `1550-1555` clears `gsel`, `drag`, boost modal | `Game.cs:85-100` StartWith clears `selected`, banner, floaters, effects. Does not clear a held swap (`heldOn`) | Trivial: a held swap from the old fight is dropped by `InputTick` on `g` change anyway (`selected != heldA`). |
| Boost offer: modal, reason line, 500 ms click guard | done | `1575-1585` | `Game.cs:198-210`, `Game.cs:410` guard uses `Time.unscaledTime` | The HTML also clears `gsel` and `drag` when the modal opens (1576); Unity leaves `selected` set. Cosmetic. |
| Boost tick on the boss bar | done | `2158` (`BOOST_AT` has one entry, 0.5) | `Hud.cs:203`, `Logic/Data.cs:205` | |

### 2b. Boss panel

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Hp bar, ghost, "hp / max" text | partial | `2156-2160` | `Game.cs:326-331`, `Game.cs:Refresh 183-190` | Done apart from position (section 1). |
| Break meter bar (gold, pale when open) | done | `2161-2162` | `Hud.cs:200`, `Hud.cs:336-340` | |
| Caption "Single fight / Boss k of 3" with element tag | done | `2163-2170` | `Hud.cs:343-355` | |
| Status tags Open +50%, Marked N, Burning | done | `2171-2172` | `Hud.cs:357-361` | The HTML overlaps tags 2 and 3 at the right edge; Unity joins them. Better. |
| Next-attack line: who, when, mega numbers, rush and timed wording, red at 1, orange for mega, fit to width | done | `2173-2181` | `Hud.cs:364-412` | Wording matches, including "after this move" and mega "N damage breaks it". |
| Boss line names the attack while a beat plays ("Strike on X!", "Mega name!", "Spike!", "The mega fizzles") | missing | `1080-1085` `fxBossLine`, used at 2173 | `Hud.cs:366` blanks the line only for cutscene or boss swap; otherwise shows the next plan | The attack animation plays while the line already reads the next attack (timer and kind have moved on). Fix in `Hud.cs` HudBoss, reading the active beat from `Boss/BossStage.cs` (it knows the attack kind, target and mega). |
| Line hidden during a cutscene | done | `2173` `!(CD && CD.ctx)` | `Hud.cs:365-366` | |
| Boss body, bob, wind-up swell, hit flash, death | partial | `2139-2155` | `Boss/*` views (all four code-drawn, Colossus painted) | Effects work, out of this sweep. |
| Boss tap opens info (above the hero row) | done | `2353`, `2395-2401` | `App:92-97` zone at y 1700-2200, `BossInfoModal.cs` | HTML only blocks it for pause, over, offer, cutscene. Unity zone is hidden when not live, but ignores an open offer and a running cutscene (`App:212`). Low. |

### 2c. Hero cards

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Card layout: bust, border in colour, rarity gems, colour-shape badge, red cross when down | done | `2088-2102` | `Hud.cs:288-318`, `Hud.cs:502-541` | Unity cards are tall (192x470) and add name, hp numbers, charge numbers and the ability name, so it reads differently but carries more. |
| Bust art on the card | partial | `2056-2087` every hero has a code-drawn bust | `Game.cs:370` portrait at 55% alpha; `Game.cs:RefreshPortraits` hides it when a hero has no art; State.md: 5 of 17 heroes have art | 12 of 17 heroes show a flat colour card with a name. The 55% alpha dims the five that have art. Art work plus: raise portrait alpha to 1 in `Game.cs:370` and `Hud.cs:514`. |
| Health bar, red under 30%, ghost | done | `2198` | `Game.cs:RefreshHero`, `Hud.cs:523` | |
| Revive bar with n/12 on a downed card | done | `2195-2198` | `Hud.cs:517-522` | |
| Charge bar, white and full when queued or held | done | `2199` | `Hud.cs:524-528` | |
| Ready glow pulse while full | partial | `2189` pulse `16 + 6 sin(10t)` while queued or held | `HeroesFx.cs:CardGlow` is a 0.5 s fade on the `ready` event; the tap ring (`Hud.cs:530-532`) pulses while held | A queued hero (not tap to fire) glows once, not while it waits. Minor. |
| Tap to fire: gold ring and "TAP" | done | `2193` | `Hud.cs:312-315`, `Hud.cs:529-532` | |
| Shield outline and number | done | `2194` | `Hud.cs:312`, `Hud.cs:533-534`, `Game.cs:RefreshHero` "Shield N" | |
| Silenced: dark veil, padlock, moves left | done | `fxA_card 2672`, fallback 2203 | `Hud.cs:303-310`, `Hud.cs:535-537` | |
| Benched label, free-pick short names | done | `2200-2201` | `Hud.cs:539`, `Game.cs:ShortNames` | |
| Down: grey card, cross, `DOWN` toast | done | `2186`, `1639-1673` | `Hud.cs:512-514`, toast `Hud.cs:175` | |
| Card hit shove, tilt, flash, tint | done | `3043-3059`, `fxB_cardPose 3089` | `Game.cs:RefreshHero` uses `Director.CardOffset/Tilt/Flash/Tint` | Effects work. |

### 2d. Board, gems, pieces, ice, strip, preview

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Gem shapes per colour | done | `1716-1745`, `2236-2239` | `BoardLookGems.cs` (a different silhouette per colour, cut-gem look) | Different drawing, same job (colour is not the only cue). |
| Blast and prism gems | done | `2241-2247` | `BoardLookGems.cs`, fallback "B" and "P" tile `Game.cs:RefreshCell` | |
| Selection edge | done | `2238` | `Game.cs:RefreshCell` white border | |
| Dead-colour dim 35%, board locked dim 80% | done | `2232`, `2236` | `Hud.cs:323-327`, `Hud.cs:473-474` | |
| Ice overlay, cracks, thaw count, hidden until its beat | done | `2248-2253` | `Hud.cs:246-254`, `Hud.cs:475`, `HeroesFx.cs:IceShown` | |
| Spike, shell, eye, lock overlays, hidden until placed | done | `2261-2287` | `Hud.cs:255-283`, `Hud.cs:476-481` | Drawn with rects and dots, not the zigzag and almond of the HTML, but same info (fuse number, hits left). |
| Rush border (gold or pale blue, pulse) | done | `2257` | `Hud.cs:441-443` | |
| Strip row: rush bar and text, timed boss clock, swap places ready/used, stash held, "No colour: n swaps" | done | `2208-2221` | `Hud.cs:415-439` | |
| Next-gem preview row | done | `2222-2227`, board shifts down 0.26 | `Hud.cs:233-240`, `Hud.cs:445-454` | Unity puts it in the gap above the board instead of moving the board. Off by default (Lab only). |
| Gem fall tween | done | `2230`, `2235` | `BoardFx.cs` | Effects work, different curve. |

### 2e. Messages and toasts

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Blocked-input messages ("Iced gems cannot move...", "Shells and locked gems cannot move", "No match there", "Swap places is used...", "Cannot swap places now") | partial, probable bug | `2388-2390`, `2363` | Text is right (`Input.cs:89-91`, `Input.cs:182`) but they go through `Banner(text, Color.white)` (`Game.cs:162`), which stores white as the background colour; `Hud.cs:460-461` then draws the box in `bannerCol` and the text in white | White text on a white box at 85%: these five messages are most likely unreadable. The `Say` path (`Hud.cs:157`) sets a dark `bannerCol` and is fine. Seen in code only, not in play. Fix in `Game.cs:162`: set `bannerCol` to the dark colour (ignore the `col` argument) or make `Hud.cs:461` use `col` for the text. |
| Toasts: places, fusion, mega broken, fizzle, break, every bar drained, silenced, back up, down, boost, reshuffle, rush over, piece placed, defused, cracked, board stuck | done | `1639-1673` | `Hud.cs:161-193` | |
| Toasts: "X gems fall again" (`unban`), "Ice thaws", "Chain xN" | missing | `1671`, `1669`, `1673` | no case in `Hud.cs:HudSee` (the rules raise `unban`, `Logic/Rules.cs:509,526,535`) | Thaw and chain are covered by effects (`Board.Thaw`, `Numbers.Chain`) and the old spec drops them. Only `unban` has no feedback at all. Fix in `Hud.cs` HudSee. Low. |
| Ability notes under the boss ("Healed 24% (3 gems)", "Boss burning", "Rush! Swap fast", "No Tide gems", "X turns Grove", ...) | missing | `1651-1664` (legacy `special` branch; every storyboard block is empty, so they all play) | grep for any of those strings in Unity: none; `Cutscene.cs` has no note line | The player gets no one-line statement of what a cast did (Rush especially: "Rush! Swap fast" is the only prompt that the swap rules changed, though the strip row shows the rush bar). Fix in `HeroesFx.cs` `special` case or `Hud.cs:HudSee`. Medium-low. |
| Next-boss flash, name stamp, green rings on cards | partial | `1649` | `Boss/BossStage.cs:73` stamps the name; no flash or card rings seen | Effects work. |
| Message line placement and fade | done | `16`, `1570` | `Game.cs:391-398`, `Hud.cs:456-461` | |

### 2f. Input

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Tap select then tap neighbour; tap same deselects; non-neighbour moves selection | done | `2380` | `Input.cs:103-115` | |
| Swipe at 0.45 of a cell | done | `2362` | `Input.cs:117-134`, `HeroesFeel.cs:16` | Measured in screen px so it holds at any scale. |
| 10 px "moved" flag stops a tap | done | `2361`, `2379` | Unity's drag threshold on `IPointerClickHandler` | Same effect. |
| Input gate: held swap (1.5 s), gate times per boss event | done | `963`, `2302`, `2384-2387`, timings `790-799` | `Input.cs:18-100` | Timed from the event, not the beat's own clock, so hit-stop does not stretch the gate. Cosmetic. |
| Gate off in timed mode | done | `773-775` | `Input.cs:41-48` | The `?gate=timed` URL has no Unity equivalent. Fine. |
| Cutscene drops swaps, never buffers | done | `2385` | `Input.cs:84` (`g.cine`) | Preview gap in section 1. |
| Stash drop, gated | done | `2377-2378` | `Input.cs:106-110` | |
| Tap to fire, swap places drag (12 px) | done | `2354-2358`, `2372-2375` | `Input.cs:174-185` | Fires on release, HTML fires on press. Same result. |
| Tapping a hero with neither lab switch on clears the selected gem | missing | `2360`/`2361` falls through to `gemAt = -1` and clears `gsel` | no handler | Trivial. |
| Pause | done | `2492`, pause gate rows `2452-2459` | `App:200`, `Screens/PauseScreen.cs` | Unity's pause screen does not grey the gate switch in timed mode or add "(moves mode only)" (`2456-2458`). Cosmetic; timed is hidden by default. |

## 3. Flow: results, loss, three-boss run, daily, timed

| Item | Status | HTML | Unity | Notes / fix file |
|---|---|---|---|---|
| Results modal 1.1 s after `over` | partial | `1675-1684` timer 1100 ms; deferred past a killing cutscene `859` | `App:109-113`, `App:250-253`, `Screens/UiTheme.cs:70` | Delay is right for a plain loss or a match kill. For an ability kill it starts at the hit, not the cutscene end (section 1). |
| Results header, summary line, stat block, feats, new-best marks, "Best for this team" | done | `1678-1707` | `Screens/DailyFight.cs:72-120`, `Screens/ResultsScreen.cs` | Wording matches line for line. Extra: painted broken-boss art on a win. |
| Copy result, daily only | done | `1708-1714`, `2499` | `ResultsScreen.cs:285-289`, `DailyFight.cs:FightText.DailyText` | |
| Fight again (replays daily seed; else a fresh random fight), Change team | done | `2501-2502` | `App:224-225`, `ResultsScreen.cs:290-291` | |
| A results screen can be skipped | partial, low | HTML shows it from a timer regardless | `App:112` shows it only if `!AnyMenuOpen` at the moment the timer fires, and clears `resultsPending` first | The pause and boss-info buttons are hidden once the fight is over, so a menu cannot open inside the 1.1 s window. Safe today. |
| Loss: screen drains to grey over 600 ms once the killing beat reaches recovery | missing | `1143-1147`, `860`, `952` | none (grep for loss, grey, desaturate: nothing in `Presentation/` or `VFX/`) | A loss goes straight to a results modal over a normal-looking board. Fix in `HeroesFx.cs` (on `over` with `!won`, after the beat) with a full-screen desaturate or grey overlay in `VFX/FxStage.cs` / `FxGfx.cs`. |
| Win after an ability kill: boss death plays under the results | partial | win has no extra sequence; results at cutscene end + 1.1 s | `HeroesFx.cs:UpdateShown` starts `Boss.Die()` only after `!Cine.Active`; results already armed from the hit | The death animation is cut about 0.5 s in by the modal. Same fix as `over` deferral. |
| Boss transition in a three-boss run | done | `252-254`, `1649`, `cdBossView 1206` | `HeroesFx.cs:UpdateShown`, `Boss/BossStage.cs:63-76`; HUD shows `sh.stage`/`sh.bossDef` (`Hud.cs:343`) | No skip: the swap waits for the old boss's death and any cutscene; the new boss is stamped and enters. The boost offer after a kill opens at once over the board (`Game.cs:198-210`), as the HTML modal does. |
| Three-boss run end-to-end | done | `126`, `1549` | `Game.cs:StartWith`, `App:BuildOptions 240-248` | A fight can always finish: the rules guard swaps (`Rules.cs:515`), and the offer panel buttons are not under the boss tap zone (`App:94-96`, y 1700+; offer is y 780-1420). Not run in Unity here. |
| Daily fight path | done | `1689-1695`, `2500` | `Screens/DailyFight.cs:21-38`, `App:222-248` | FNV hash, seed, team roll and forced settings match the HTML (Free picks off, no contracts, level 1, rank 0, run, moves). One difference: Unity "Restart" in a daily replays the daily (`App:224`); the HTML Restart (via the Fight button) starts a random fight (`2496`). Unity is arguably better. |
| Timed mode | done | `1558`, `2208-2221`, boss line `2178` | `Hud.cs:428-432`, `Hud.cs:408`, `Input.cs:43`; button in the Lab Dev section | HUD, gate-off and clock bar are all there. The pause-screen gate switch is not greyed (above). |

## 4. What could make a full Unity run worse than the HTML

- A fight can be finished and every flow ends in a results screen. I found no dead end in code.
- Likely unreadable blocked-input messages (section 2e).
- Results screen arrives early after an ability kill, cutting the cutscene tail and the boss death (section 1, `over`).
- No grey-out on a loss.
- Pausing during effects lets them finish behind the menu and makes bars snap on resume (section 2a). Not seen in play.
- 12 of 17 heroes have no bust on the card; the five that do are shown at 55% opacity.
- No one-line note after an ability (what Rush, Burn, Ban did).

## Gaps (sorted by how much a player would notice)

1. Blocked-move messages ("No match there", "Iced gems cannot move...", "Shells and locked gems cannot move", swap places refusals) are white text on a white box. Fix: `HeroesGame.cs:162` (`Banner` stores the colour as the box colour; `HeroesGame.Hud.cs:460-461`). Needs a quick look in play to confirm.
2. 12 of 17 heroes have no bust on their card, and the five with art are drawn at 55% opacity (`HeroesGame.cs:370`, `HeroesGame.Hud.cs:514`). Art work, plus the alpha change.
3. After an ability kill the results screen opens about 0.5 s after the cutscene, not 1.1 s, and covers the boss death. Fix: defer `FightOver` or the results timer until the cutscene has ended (`Screens/FightHostAdapter.cs:48`, `Screens/HeroesApp.cs:250`).
4. No grey drain on a loss (`heroes.html:1143`). Fix in `HeroesFx.cs` plus a full-screen grey overlay in `VFX/`.
5. No one-line note after an ability cast ("Rush! Swap fast", "Boss burning", "Healed 24%"; `heroes.html:1651-1664`). Fix in `HeroesFx.cs` or `HeroesGame.Hud.cs` HudSee.
6. Boss line shows the next attack while the current attack still plays; the HTML names the attack in progress (`heroes.html:1080`). Fix in `HeroesGame.Hud.cs` HudBoss.
7. Effects keep running under the pause menu and bars snap on resume. Fix in `VFX/FxStage.cs:102`.
8. Boss hp bar sits under the name and status line, not in the top row (cosmetic). `HeroesGame.cs:326`, `HeroesGame.Hud.cs:197`.
9. Lab cutscene previews and running cutscenes do not block the boss info tap; previews do not block swaps. Fix in `HeroesGame.Input.cs:164`, `:84`, `Screens/HeroesApp.cs:212`.
10. OS reduced motion not read. Fix in `HeroesGame.Flow.cs:44`.
11. No toast for `unban`; pause screen gate switch not greyed in timed mode; queued (non-tap-fire) heroes glow once instead of pulsing. All small.
12. Not a gap: the finisher hold (`cdExt`) is inert in the HTML (`heroes.html:3514`), and `nextboss` is already deferred by state. Remove both from State.md "Open".
