# Parity sweep: menus, settings, storage (outside the fight board)

HTML = `heroes.html` (scratchpad copy, 4260 lines). Unity paths are under `Assets/Heroes/Presentation/` unless shown. "Done" for a switch means the Unity UI exposes it and the value reaches the rules (`Lab` fields in `Logic/Game.cs:20`, all 15 present) or the presentation.

Standing deviations that are on purpose (user call, 13 Dec, see `Settings/HeroesSettings.cs:98-103` and `State.md`): elements, team-up, break meter, boss pieces and special fusion start ON (HTML: all Lab switches off); the short Settings panel shows only those five plus "Wait for boss hits"; level, rank, mode and the timed button sit under Dev. These are not listed as gaps.

## 1. Screens and modals

| Item | Status | HTML | Unity | Missing and where to fix |
|---|---|---|---|---|
| Startup opens boss select with the fight held | done | 4256, 2490 | `Screens/HeroesApp.cs:47-73`, `HeroesGame.Flow.cs:34` | none |
| Boss select: one button per boss, element tag, line, 2 traits, strong/weak line, "All three in a row" | done | 2480-2489 (buildBosses) | `Screens/BossSelectScreen.cs:56-84` | none (adds boss busts) |
| Boss select: help text | done | 41-44 | `BossSelectScreen.cs:23` | none |
| Boss select: Lab reachable | done | shared Lab panel, 2435 | `BossSelectScreen.cs:24` ("Lab and advanced") | none |
| Boss select: short Settings panel reachable | partial | n/a (HTML has one Lab panel) | only on team pick (`TeamPickScreen.cs:95`) and pause (`PauseScreen.cs:18`) | boss select has no "Settings" button, so the favourites are two taps deep on first launch; add one in `BossSelectScreen.cs` |
| Team pick: title, boss button "Boss: X (change)", returns to boss select | done | 2430, 2495 | `TeamPickScreen.cs:48-49, 98` | none |
| Team pick: rules paragraph (hidden with Free picks, Spell shapes sentence when `shapes` on) | done | 47, 2467 | `TeamPickScreen.cs:16-17, 71-74` (text identical) | none |
| Team pick: hero rows, 3 per colour, 4th (Orrin, Quill) only with Free picks, tap sets colour pick | done | 2414-2428 | `TeamPickScreen.cs:77-90, 130-166`, `HeroesApp.cs:153-162` | none |
| Team pick: card contents (rarity and cost, name, HP/ATK/bar, ability text, Wants line, Bond line, feat line with star, bust) | done | 2419-2422 | `TeamPickScreen.cs:143-165` | none (no bust shows a coloured initial; art is a separate track) |
| Free-pick lineup: 5 slots, dashed current slot, tap two to swap, "Already on your team", help text, shared-colour note | done | 2461-2477 | `TeamPickScreen.cs:106-122`, `HeroesApp.cs:153-171` | none (current slot is an accent border, not dashed) |
| Team power line | done | 2429 | `TeamPickScreen.cs:99` | none |
| Random team (power 10 to 12; Free picks: 5 distinct of 17) | done | 2478-2479 | `Screens/DailyFight.cs:46-62`, `HeroesApp.cs:173-178` | none |
| Mode buttons "Boss acts per move" and "Boss acts every 1.6 s" | done (by decision) | 53, 2493-2494 | `TeamPickScreen.cs:179-186` | both buttons hidden until the Dev "timed button" setting is on; HTML always shows the "per move" one. No fix needed |
| Contracts panel: collapsible, max 2, "+25% score", summary "N chosen, score +X%" | done | 2404-2410 | `TeamPickScreen.cs:168-177`, `Screens/MenuScreen.cs:90-93` (third contract refused) | none |
| Fight button, "Restart" label mid-fight, Back to the fight only mid-fight | done | 2490-2491, 2496 | `TeamPickScreen.cs:57-58, 100-101`, `HeroesApp.cs:209-237` | none |
| Daily fight button (starts at once, team set to the day's team) | done | 2500, 1689-1695 | `HeroesApp.cs:223-248`, `DailyFight.cs:21-33` | none |
| Daily recipe: FNV-1a seed, team roll, Free picks off, no contracts, level 1, rank 0, run, moves, other Lab kept | done | 1552, 1689-1695 | `HeroesApp.cs:240-248`; test `Tests/EditMode/ScreensTests.cs:13-14` pins two dates | none |
| Team button in the top bar (pause and open team pick mid-fight) | partial | 38, 2497 | pause screen "Change team" (`PauseScreen.cs:19`) | no top-bar Team button; same result one tap deeper. Optional: `HeroesApp.BuildHud` |
| Pause button and pause screen | done (different shape) | 39, 2498, 2451-2459 | `HeroesApp.cs:99-102, 200`, `PauseScreen.cs:11-29` | Unity pause is a modal (Resume, gate, fast effects, Settings, Change team, Restart, Lab); HTML shows two checkboxes over the board. Superset, fine |
| Pause screen switches: gate (greyed in timed mode, label "(moves mode only)") and Fast effects | done | 2451-2459, 34 | `PauseScreen.cs:16-17`, `MenuScreen.cs:94-99` | none |
| Settings panel (short) | done | n/a, user addition | `Screens/SettingsPanel.cs` (6 rows, cap 7, Reset to defaults) | none |
| Lab and advanced panel | done (see section 2) | 2435-2447 | `Screens/LabPanel.cs` | see section 2 |
| Boss info modal (tap boss): name, 2 traits, mega line, break rule when `break` on, Close restores previous pause | done | 58, 2393-2401 | `Screens/BossInfoModal.cs`, `HeroesApp.cs:212-218` | none (adds element tag, bust, a "Pattern:" line that the HTML lacks) |
| Boss info: tap ignored while a boost offer or a cutscene is up | partial | 2351-2352 (`g.offer`, `cdLock`) | `HeroesApp.cs:114-115` hides the tap zone only for menus and game over | the zone stays live during an offer or `g.cine`; also lets the info open mid-cutscene. Add `g.offer == null && g.cine == null` to `live` in `HeroesApp.Update` |
| Boost offer modal: title, reason line, 2 options with name and text, 500 ms click guard | done | 57, 1575-1585 | `HeroesGame.cs:197-206, 400-414` | none (the HTML also clears the drag and selected gem when it opens; Unity blocks input while open via `InputOpen`, `HeroesGame.Input.cs:164`, but keeps a held selection) |
| Results: delay 1.1 s, header, summary line | done | 1674-1683 | `ResultsScreen.cs:41-58`, `UiTheme.cs:70`, `DailyFight.cs:79-92` | none |
| Results: Score (+contracts note), Stars with rule text, Moves, Biggest hit, Longest chain, Feats (new marked), "Best for this team", "new best" marks | done | 1704-1707 | `DailyFight.cs:108-128`, `Settings/SettingsStore.cs:244-268` | none |
| Results: Copy result (daily only), "Copied" / "Copy failed" | done | 1708-1714, 2499 | `ResultsScreen.cs:28-33, 59-65`, `DailyFight.cs:95-106` | none; the "(lab: ...)" list is in fixed order, HTML uses insertion order, and with the default-on switches it always lists five |
| Fight again (replays daily seed, else new random with current picks) | done | 2501 | `HeroesApp.cs:225` | none |
| Change team from results (opens team pick, no Back button) | done | 2502 | `ResultsScreen.cs:34` | none |

## 2. Settings and Lab switches

Defaults below are the Unity defaults from `Resources/HeroesSettings.asset`. HTML default is off for every switch. Every Lab switch row shows its HTML label and the full HTML help text (`Settings/HeroesSettings.cs:79-83`, `Logic/Data.cs LabSwitches`). Values reach the rules through `SettingsStore.BuildOptions` (`Settings/SettingsStore.cs:130-142`, reflection over the `Lab` fields).

| Setting | HTML | Unity default and place | Reaches | Status | Gap |
|---|---|---|---|---|---|
| Wait for boss hits (gate) | 774, 2437, 2445 | on; short panel and pause | `HeroesGame.Input.cs:41-48` (`GateHeld`, off in timed mode) | done | HTML label in Lab is "Wait for boss hits to land before you can move (moves mode)"; Unity uses the short label |
| Gate in timed mode (`?gate=timed`) | 775 | none | n/a | missing | dev only; add a Dev switch in `HeroesSettings.BuildCodeInfos` and read it in `GateHeld` if wanted |
| Fast effects | 1182, 2438 | off; Lab and pause | `HeroesGame.Flow.cs:17`, `Cutscene.cs:139` | done | listed under "Rules switches" heading in Lab (`LabPanel.cs:33`); cosmetic |
| Reduced motion | 777 | off; Lab | `HeroesGame.Flow.cs:41-54` live | partial | OS "prefers reduced motion" is not read (HTML ORs it in). Needs a platform call; `HeroesGame.Flow.cs` `MakeRuntimeFeel` |
| shapes (Spell shapes) | 156 | off; Lab | `lab.shapes` | done | none |
| boosts | 157 | off; Lab | `lab.boosts` | done | none |
| revive (Revive meter) | 158 | off; Lab | `lab.revive` | done | none |
| swapcredit | 159 | off; Lab | `lab.swapcredit` | done | none |
| freepick (Free picks) | 160 | off; Lab | `lab.freepick` and lineup UI | done | help text says 17 heroes (HTML says 15, stale there) |
| elements | 161 | ON; short panel | `lab.elements` | done | none |
| wants | 162 | off; Lab | `lab.wants`, card line | done | none |
| tapfire (Tap to fire) | 163 | off; Lab | `lab.tapfire` | done | none |
| teamup | 164 | ON; short panel | `lab.teamup` | done | none |
| break (Break meter) | 165 | ON; short panel | `lab.break`, info modal line | done | none |
| pieces (Boss pieces) | 166 | ON; short panel | `lab.pieces` | done | none |
| fusion (Special fusion) | 167 | ON; short panel | `lab.fusion` | done | none |
| swapplaces (Swap places) | 168 | off; Lab | `lab.swapplaces` | done | none |
| bonds (Hero bonds) | 169 | off; Lab | `lab.bonds`, card line | done | none |
| preview (Next-gem preview) | 170 | off; Lab (user dropped it from favourites) | `lab.preview` | done | `State.md` still lists it among the favourites; text is stale, not code |
| Hero level (1 to 50) | 182, 2446 | 1; Dev | `GameOptions.Level` (`Logic/Rules.cs:25`) | done | none |
| Rank (0 to 5) | 182, 2446 | 0; Dev | `GameOptions.Rank` | done | none |
| Contract sooner | 176 | off; team pick and Lab | `GameOptions.Contracts` | done | none |
| Contract halfheal | 177 | off | same | done | none |
| Contract bench | 178 | off | same | done | none |
| Contract bosshp | 179 | off | same | done | none |
| Mode moves/timed | 756, 2432 | moves; Dev and team pick when timed button on | `GameOptions.Mode`, `Data.TickS` 1.6 | done | none |
| Timed button visible | 53 (hidden) | off; Dev | n/a | done | none |
| Boss choice (run or 0 to 3) | 764 | run; boss select | `GameOptions.Boss` | done | none |
| Cutscene test buttons | 2440-2442 | Dev, one per ability kind | `IFightHost.PreviewCutscene`, `Cutscene.cs:283` | partial | no "Play every cutscene", no "Preview finisher"; kinds `strike`, `sweep`, `open`, `piece` in HTML `CINE_KINDS` (1193) are not buttons (Unity only lists hero kinds, `LabPanel.cs:49-55`); buttons do nothing before a fight starts (`LabPanel.cs:69`) while HTML works from the first screen. Fix in `LabPanel.cs` plus `Cutscene.Preview` |
| Reset to defaults | n/a | Settings panel | `SettingsStore.ResetToDefaults` | done (Unity extra) | none |
| Lab panel sections (Rules switches, Contracts, Other, Dev) | 2435-2447 | `LabPanel.cs:14-37` | n/a | done | none |

## 3. Contracts

| Item | HTML | Unity | Status | Gap |
|---|---|---|---|---|
| Four contracts, labels and text | 175-180 | `Logic/Data.cs:179`, row text in `HeroesSettings.cs:88-89` | done | none |
| Chosen on the team pick, max 2, none by default | 2404-2410 | `TeamPickScreen.cs:168-177`, `SettingsStore.cs:68-74, 94-103` | done | none |
| Scored: floor(100000 / moves x (1 + 0.25 x contracts)) on a win; "+25% each" shown | 181, 390 | rules `g.score`; shown `DailyFight.cs:111-113` | done | none |
| Part of best key and ignored in a daily | 1697, 1552 | `SettingsStore.cs:222-231`, `HeroesApp.cs:246` | done | none |
| Kept between sessions | in memory only | saved as `heroes.contracts` (`SettingsStore.cs:156-157`) | done (deviation) | Unity remembers contracts across launches, HTML resets them. Pick one and say so in `State.md` |

## 4. Storage keys

| Key | HTML | Unity | Status | Gap |
|---|---|---|---|---|
| `heroes.lab` (15 switches plus level and rank) | 758-761, 2436 | `SettingsStore.cs:150-153, 172-178`, PlayerPrefs, same JSON | done | Unity writes all 15 keys every time, HTML only touched ones; both read back fine |
| `heroes.best` (key format, score, stars, moves, hit, chain) | 1697-1702 | `SettingsStore.cs:222-268` | done | none |
| `heroes.feats` | 759, 1703 | `SettingsStore.cs:270-284` | done | none |
| `heroes.gate` (default on, only explicit false turns off) | 774 | `SettingsStore.cs:154, 180` | done | none |
| `heroes.fastfx` (default off) | 1182 | `SettingsStore.cs:154, 181` | done | none |
| Unity-only keys: `heroes.contracts`, `heroes.boss`, `heroes.team`, `heroes.mode`, `heroes.reducedmotion`, `heroes.timedbutton` | HTML keeps team, boss, mode in memory | `SettingsStore.cs:24-26` | deviation | Team, boss and mode persist across launches in Unity. Likely wanted; note it |
| Clear saved data | n/a | `SettingsStore.ClearSavedPlayerSettings` (menu **Heroes > Settings > Clear saved player settings**) | done | none |

## 5. URL parameters

| Parameter | HTML | Status | Note |
|---|---|---|---|
| `?lab=a,b` | 760-761 | n/a, replaced by settings | `Lab.Parse` still exists for tests (`Logic/Game.cs:21`) |
| `?gate=0/1` | 774 | n/a, replaced by the gate setting | |
| `?gate=timed` | 775 | missing | dev only, see section 2 |
| `?fastfx=1/0` | 1182 | n/a, replaced by the Fast effects setting | |
| `?rm=1` | 777 | n/a, replaced by the Reduced motion setting | OS part missing, see section 2 |
| `?fxslow=N` | 776 | missing | debug only, `State.md` already says so |
| `?fxdebug=1`, `?lab=fxdebug` | 778 | missing | debug only |
| `?cinetest=` | 3998, 4257 | partial | replaced by the Dev preview buttons (with the gaps in section 2) and PlayMode `Showcase` tests |

## 6. Hero level, rank, mode, timed mode

| Item | HTML | Unity | Status | Gap |
|---|---|---|---|---|
| Level 1 to 50 (+2% hp and atk a level), clamped on entry | 182, 2446 | stepper `LabPanel`, clamp `SettingsStore.cs:80`, rules `Logic/Rules.cs:25-26` | done | none |
| Rank 0 to 5 (+10%) | 182 | same | done | none |
| Level and rank in best key (`|L..R..`) | 1697 | `SettingsStore.cs:229` | done | none |
| Daily forces level 1, rank 0 | 1552 | `HeroesApp.cs:246` | done | none |
| Timed mode: boss acts every 1.6 s, gate off, HUD countdown | 756, 774 | `Data.TickS`, `HeroesGame.Input.cs:45`, `HeroesGame.Hud.cs:408` | done | none |

## Gaps (most noticeable first)

1. Cutscene preview buttons are thinner than the HTML's: no "Play every cutscene" or "Preview finisher", no `strike`, `sweep`, `open`, `piece`, and they do nothing until a fight is running (`Screens/LabPanel.cs:49-69`, `Cutscene.cs:283`).
2. Short Settings panel is not reachable from boss select, the first screen (`Screens/BossSelectScreen.cs`).
3. Boss info opens during a boost offer or a cutscene; HTML ignores the tap then (`Screens/HeroesApp.cs:114-115`).
4. Team, boss, mode and contracts persist across launches in Unity, HTML resets them (`Settings/SettingsStore.cs:24-26, 156-161`). Decide and document.
5. OS reduced-motion preference is not read (`HeroesGame.Flow.cs:41-54`).
6. No top-bar Team button (reachable through pause, "Change team").
7. Cosmetic: Fast effects and Reduced motion sit under the "Rules switches" heading in Lab (`LabPanel.cs:33`); gate label is shortened in Lab; Daily copy text lists Lab switches in fixed order and always names the five default-on ones.
8. Debug only, missing: `?gate=timed`, `?fxslow`, `?fxdebug`.
9. `State.md` still lists next-gem preview among the favourites; the asset has it off and not favourite.
