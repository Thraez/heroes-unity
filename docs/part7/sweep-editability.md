# Editability sweep: what a designer can change in the Unity Inspector today

Read-only audit of `C:\Users\pvpro\Documents\heroes-unity`, 14 Dec 2026. Paths are under `Assets/Heroes/` unless noted.

## Short answer

Rules numbers for heroes and bosses are well covered and really reach the game. Everything else a designer would want (look, feel, timings, layout, colours, board and rules constants, art swaps, "play this boss now") is either buried in code or has a trap. The biggest gap is not a missing field. It is that nothing is visible in edit mode, there is no one-click "fight boss X with team Y", and the art library gets wiped by the importer if you edit it by hand.

## 1. Hero and boss numbers

`HeroesCatalog.ApplyToLogic` runs before the first scene loads (`Presentation/Data/HeroesCatalog.cs:282-283`) and calls `HeroAsset.WriteTo` / `BossAsset.WriteTo` on every rules object matched by name (`HeroesCatalog.cs:277-278`). The 17 hero assets and 4 boss assets are listed in `Resources/HeroesCatalog.asset`. A test proves parity still holds after apply (State.md).

| Asset | Fields applied to rules | Fields that do nothing |
|---|---|---|
| `HeroAsset` | rarity, hp, atk, need, passive, want, whole ability block (name, kind, text, pow, hit, rest, heal) (`HeroAsset.cs:201-208`) | `colour`, `pick` (find the hero only; changing them does not move it), `note` (says so), `codeBaseline` (editor bookkeeping) |
| `BossAsset` | element, line, rule, traits, hp, solo block, first, turns, par, grow, pattern, strike, sweep, frost, slash, drain, drainAll, rush, ice, thaw, slashThaw, hushMoves, mega block (name, kind, mul, turns, ice, hush), megaBreak, pieces, pieceAt, spike (`BossAsset.cs:117-127`) | `body`, `rim`, `accent`, `core` (confirmed unread: grep of Presentation finds only `pal.*` from `HeroesPalette`, never the asset), `logicBody`, `logicRim` (written into `BossDef.Body/Rim`, but nothing reads those two; grep of Logic and Presentation finds no use), `note` |

`logicEye` is the one logic colour that is read (`Screens/UiTheme.cs:107`, boss eye tint in menus). `HeroAsset` look fields are live: `accent` (`HeroesGame.Hud.cs:490`, `RareKit.cs:84`), `bobAmplitude`, `bobSpeed`, `breatheScale` (`HeroesGame.Hud.cs:495-497`).

Pattern, order, timings and mega are fully editable: `pattern` (string list, cycled), `first`, `turns`, `megaBreak`, the `mega` block, and the `rule` tag (`topdmg`). Two weaknesses for a designer:

- `pattern`, `kind`, `rule`, `passive`, `want` and `pieces` are free text strings. A typo (`"strik"`) is accepted silently. Tooltips list the valid words, but there is no dropdown.
- `MegaEvery = 4` (`Logic/Data.cs:144`) is a `const`, so "every 4th attack is the mega" is not per boss and not editable. Traits text on the boss card says "Every 4th attack", and that text is editable but does not drive anything.

Not exposed anywhere as assets: `Data.Boosts` (six boost names and text), `Data.Shapes` (square, L, T numbers), `Data.Wants` text, `Data.Contracts`, `Data.Cols`, `Data.Rar` (rarity names, colours, costs). Their fields are plain mutable public fields on static arrays, so a new data asset could write them at start exactly as the catalog does, without touching Logic.

## 2. Constants in `Logic/Data.cs`

Verdict: none of the game-wide constants are exposed. Most are `const`, which means an asset cannot change them without editing Logic (not allowed).

| Constant | Line | Kind | Reachable from an asset without editing Logic? |
|---|---|---|---|
| `Budget = 12`, `Run = 3`, `MegaEvery = 4`, `BrkFrac/BrkAb/BrkVuln`, `BrkMoves`, `ConMax`, `ScoreBase`, `RevNeed`, `Gemc`, `Cine`, `CineHit`, `MinPlays`, `TickS`, `PieceMax/PieceFuse/ShellHits`, `ShellCharge` | 53, 119, 144-146, 185-186, 206-212 | `const` | No. Compile-time constants. Changing them is a Logic edit plus HTML-first plus new parity recordings. |
| `TeamupAuto`, `TeamupTap`, `TeamupFinisher` | 205 | `static` mutable | Yes, could be written at start like the catalog does. |
| `BoostAt` | 206 | `static readonly` array (elements mutable) | Yes. |
| `Boosts`, `Shapes`, `Wants`, `Contracts`, `Cols`, `Rar` | 54-57, 129-162 | `static readonly` with public fields | Yes (fields, not the arrays). |
| Board size | `Logic/Game.cs:89` `public int GR = 5` | instance field | Set per game in Rules, 5x5 is also baked into `HeroesGame.cs` (`cells = new CellView[25]`, `CellPitch = 200`, `BoardX`, `BoardTop`). Not a designer knob. Treat as fixed. |

`Data.Cine` and `CineHit` (1.2 s and 0.3 s) also drive the Presentation cutscene clock (`Cutscene.cs:133,144`), so they are the one set of cine timings that cannot be tuned from the Inspector. Presentation could scale its own animation but not the rules clock.

The honest note for the owner: the `const` values are exactly the ones a designer might want most (revive need 12, piece fuse 3, score base, mega every 4). They are locked by the parity rule, not by missing plumbing. Making any of them tunable means a deliberate Logic edit with HTML first, so I do not propose it here.

## 3. Settings

Good. `HeroesSettings.asset` in `Resources/` holds one `SettingInfo` per setting: key, label, help, kind, group, favourite, min/max, defaults, choices (`Presentation/Settings/HeroesSettings.cs:13-31`). Label, help, group and favourite are editable in the Inspector and drive the panels. Menu commands `Heroes/Settings/Open settings asset`, `Sync favourites from code`, `Clear saved player settings` exist (`Editor/HeroesDataMenu.cs:35,48,67`).

Traps:

- The `Favourites` list in code (`HeroesSettings.cs:~95`) and the `CodeOwnedDefaults = { "preview" }` list (`HeroesDataMenu.cs:~64`) override the asset when someone runs `Sync favourites from code`. A designer who ticks favourite in the Inspector and later runs the menu loses the tick. The menu name does not warn.
- If a key is added in code later, the asset only gets the new row after `Build assets from code defaults`. Fine, but not discoverable.
- A player's saved choices live in PlayerPrefs and beat the asset default, so changing a default in the Inspector looks like it did nothing on a machine that already ran the game. The clear command exists but is only mentioned in README.
- Non-setting rule: `Mode`/`Level`/`Rank` are Debug group and hidden by default.

## 4. Art slots

`Resources/HeroArtLibrary.asset` is a `HeroArtLibrary` with a list of `Entry` objects, each with plain `Sprite` fields (bg, char, fx, figure, cutin, splash, bust, broken) (`Presentation/HeroArtLibrary.cs:15-23`). In the Inspector you can drag a sprite into any slot. The game reads those fields at runtime. So a drag works, but:

1. **The importer wipes the library.** `ArtImport.Rebuild` does `lib.heroes.Clear(); lib.bosses.Clear();` then rebuilds from folders (`Editor/ArtImport.cs:~55`). Anything dragged into the asset by hand that is not also in `Art/Cutscenes/<slug>/`, `Art/Portraits/` or `Art/Bosses/<slug>/` with the exact `slug-slot.png` name is lost the next time anybody drops a file in the inbox. This is the sharpest edge in the project for a designer.
2. **Heroes with only a bust get no library entry.** The hero loop iterates directories in `Art/Cutscenes` only (`ArtImport.cs:~58`). A bust dropped in the inbox goes to `Art/Portraits/<slug>.png` (`ArtInbox.cs:~93`) but no `Cutscenes/<slug>/` folder exists, so no entry is built and the card shows an initial. Needs checking in Unity, but the code reads that way. State.md says 5 of 17 heroes have art, which matches heroes that already had a Cutscenes folder.
3. **Slot name mismatch.** Inbox boss slots are `bg, figure, break, cutin, fx, splash` (`ArtInbox.cs:~30`); `HeroArtLibrary.BossSlots` lists `bg, figure, broken, cutin, fx` (no splash) (`HeroArtLibrary.cs:28`). `Rebuild` maps `-break.png` to the `broken` field. Harmless today, confusing to extend. Boss `splash` and `bust` are loaded but are not in the declared list.
4. **Sprite import settings are only applied by `Rebuild`.** There is no `AssetPostprocessor.OnPreprocessTexture`. A PNG dragged straight into `Art/Cutscenes/...` in the Project window keeps default import (not a Sprite, mipmaps on, no alpha-is-transparency), so assigning it to the slot may fail or look wrong until `Heroes/Setup/Import Art` runs.
5. `Heroes/Setup/Import Art` (`Run`) copies from a hard-coded `C:/Users/pvpro/Documents/lane-game-vfx/art` and only for two hero slugs (`ArtImport.cs:14-19`). Fine for the owner's PC, wrong name for a designer on another machine, and the label does not say it is a one-off.
6. Inbox drop works well: `Process Art Inbox` plus auto-trigger on import (`ArtInbox.cs:33-50`), keeps old files in `Inbox/Replaced/`. That is the only fully safe path today.

## 5. Presentation timings and feel

Rough scan of `Presentation/` and `VFX/` (counts are matches, not exact):

- 384 `new Vector2(<int>, <int>)` literals (layout and effect positions), 134 hex colour strings, 333 `new Color(` calls, 105 shake / hit-stop / punch call sites.
- Per file, numeric literals (floats and 2+ digit ints): `Boss/Colossus.cs` ~930, `Boss/RimeWarden.cs` ~780, `Boss/VeilTyrant.cs` ~610, `Boss/CinderSwarm.cs` ~500, `BoardLook.cs` ~400, `HeroesGame.Hud.cs` ~390, `RareKit.cs` ~340, `HeroesGame.cs` ~320, `Cutscene.cs` ~220, then each file in `Abilities/` at 120-230 (`Forge.cs`, `Shield.cs`, `SelfShield.cs`, `Revive.cs`, `Rally.cs`, `Frenzy.cs`).
- Layout is constants in code: `HeroesGame.cs` has `const int W = 1080, H = 2400, N = 5, CellPitch = 200, BoardX = 40, BoardTop = 1600`. HUD rows are placed with literal anchors in `HeroesGame.Hud.cs` and `BuildUi`.
- Cutscene timings: one window of `Data.Cine` and per-kind scripted keyframes in each `Abilities/*.cs` (the literals above). `Cutscene.cs` also holds the hold-lead-in logic.
- Boss views are code-drawn with their own colours and animation numbers. Random timers sit in the views (`RimeWarden.cs:236` 3.5 to 6.5 s snap, `VeilTyrant.cs:270` chime timer).

What is already exposed (and mostly live):

| Asset | Where | What it controls | Dead or unwired fields |
|---|---|---|---|
| `VFX/FxFeel.asset` via `Resources/HeroesFxAssets.asset` | `VFX/FxFeel.cs` | shake tiers and decay, hit-stop tiers, camera punch, bloom, chroma, vignette, flash cap, particle budget, reduced motion | none found: every field has at least one reader |
| `Presentation/HeroesFeel.asset` | `Presentation/HeroesFeel.cs`, assigned on the `HeroesGame` component in `Main.unity` | flash time, banner time, floater time, speed, size, drag threshold, max step | `hurtFlashTime` and `bigHitScale` have zero readers outside the class. Dead |
| `Screens/UiTheme.cs` | `Resources/UiTheme.asset` (does not exist) | menu colours, font sizes, spacing | The asset has not been created, so every screen uses code defaults. The class is a ready-made designer surface that nobody can open yet |
| `HeroesPalette.cs` | `Resources/HeroesPalette.asset` (does not exist) | element core/glow/shadow, rarity colours, per-boss body/accent/second/outline | Same: defaults live in code; this is what boss views actually read. It duplicates the dead `BossAsset` colours |

Two confusions to fix for a designer: (a) the boss colour fields on `BossAsset` look editable but do nothing, while the real ones are in a `HeroesPalette` asset that is not in the project; (b) `HeroesFeel.asset` sits in `Presentation/`, not `Resources/`, and the `HeroesGame` fxFeel slot is empty in the scene (it falls back to `HeroesFxAssets`). Both work, but they are in different places with similar names.

## 6. Scene and prefabs, fight launching

- `Scenes/Main.unity` is 590 lines of YAML with seven root objects: Main Camera, Global Volume, Canvas, EventSystem, `HeroesGame`, `HeroesApp`, plus scene settings. Canvas has no children saved. `HeroesGame.Start` builds all UI in code (`HeroesGame.cs:68-79`, `BuildUi`), and `HeroesApp.Init` builds every menu screen in code (`HeroesApp.cs:~55-70`). Nothing about the HUD, cards, board or menus is visible or movable in edit mode. There are no prefabs.
- `HeroesGame` exposes `seed`, `team`, `boss`, `lab` in the Inspector (`HeroesGame.cs:20-22`) which looks like exactly the "pick a boss and team" feature, but `ShouldAutoStart()` returns false whenever a `HeroesApp` is in the scene (`HeroesGame.Flow.cs:35-38`), and Main.unity has one. So those fields are ignored in the normal scene. A designer who sets `boss = 1` and presses Play lands on the boss select anyway.
- `Heroes/` menu has: Setup (Run All, TMP, URP, Player Settings, Create Main Scene, Add Heroes Game, Import Art, Fx Assets, Process Art Inbox), Data (Build assets, Reset to code defaults), Settings (Open, Sync favourites, Clear saved), Scene (Add app to Main), Build (Windows Playtest). No play, test-fight or preview command.
- There is no Editor way to start a fight against a chosen boss with a chosen team. The PlayMode tests do it in code (`Tests/PlayMode`), the Lab and team screens do it in play mode by hand.
- Cutscene preview buttons exist in the Dev section of the settings panel at runtime (State.md), so each ability cutscene can be seen in play mode, but only after navigating menus.

## 7. Docs for a designer

README "Common changes" covers hero or boss numbers, ability numbers, settings, art inbox, effect feel in one paragraph each. There is no "how do I change X" guide beyond that. Gaps: which fields are dead, where boss colours really live, what `kind` words are valid and what each does, how the pattern list works with the mega, what Inspector vs code owns, how to preview a cutscene or a fight, how Reset and Build interact with edits, PlayerPrefs override of defaults, and the art library trap. `docs/` holds parity checklist, art inventory and ChatGPT prompts, not designer help. `Editor/README.md`, `Presentation/README.md` and `Scenes/README.md` are one-liners.

## Proposed changes, ranked by value to the owner

Constraint on all of them: per AGENTS.md, new assets must be created by an Editor menu method run in Unity, never hand-written `.asset` or `.meta`. Every item that adds an asset below is therefore "script plus one menu click". "Parity risk" is about `ParityTests.cs`.

| # | Change | What to add | Files | Effort | Parity risk |
|---|---|---|---|---|---|
| 1 | **Fight launcher window.** One Editor window: boss dropdown (from the catalog), five team dropdowns (one per colour, names from the catalog), seed field, Lab switch toggles, level and rank, then a Play button that enters Play mode and starts that fight, skipping menus. | New `Editor/HeroesFightLauncher.cs` (EditorWindow, `Heroes/Play/Fight Launcher`). Store the choice in `EditorPrefs`. On play, set a static `HeroesApp.PendingOptions` (a `GameOptions`) that `HeroesApp.Init` reads and passes to `Host.StartWith`, falling through to the boss select when null. Fix the dead `HeroesGame.boss/team/lab` fields at the same time or hide them. | new `Editor/`, small edit in `Screens/HeroesApp.cs` | Medium | None. Uses the existing `StartWith` path the menus already use. |
| 2 | **Stop the art library being wiped, and make drag-and-drop safe.** Change `ArtImport.Rebuild` to merge into existing entries (fill empty slots from folders, never clear a slot that holds a sprite that is not in the folders), add an `OnPreprocessTexture` postprocessor that applies the sprite import settings to anything under `Art/Cutscenes`, `Art/Portraits`, `Art/Bosses` (so dragging a PNG into the Project window just works), create entries for busts with no Cutscenes folder, and unify boss slot names (`break` vs `broken`, add `splash`, `bust` to `BossSlots`). Add a custom inspector on `HeroArtLibrary` that shows a name-sorted grid of heroes and bosses with slot thumbnails and a "which slots are empty" tag. | `Editor/ArtImport.cs`, `Editor/ArtPostprocessor.cs` (new), `Editor/HeroArtLibraryEditor.cs` (new), `Presentation/HeroArtLibrary.cs` (slot list) | Medium | None. Art is not read by Logic. |
| 3 | **Create the missing designer assets and remove the confusion.** Menu `Heroes/Data/Create missing assets` that creates `Resources/UiTheme.asset`, `Resources/HeroesPalette.asset`, moves `HeroesFeel.asset` to `Resources/` and wires the empty `fxFeel` slot. Delete the dead `BossAsset` colour fields (or make `HeroesPalette.Boss(...)` read them, which gives the owner per-boss colours on the boss asset; I would do the latter because that is where a designer looks). Delete the dead `HeroesFeel` fields `hurtFlashTime` and `bigHitScale`, or wire them (hurt flash is a natural fit in `HeroesGame.Hud.cs`). Keep one place per kind of tunable. | `Editor/HeroesDataMenu.cs`, `Presentation/HeroesPalette.cs`, `Presentation/Data/BossAsset.cs`, `Presentation/HeroesFeel.cs`, `HeroesGame.Hud.cs` | Small to medium | None. Presentation and data plumbing only. `BossAsset.WriteTo` must keep round-tripping. |
| 4 | **Designer guide `docs/designer-guide.md`.** A short "how to change X" page: hero, ability, boss and attack pattern (valid words, how pattern and mega interact), settings, art (the one safe path), effects feel, colours, where each thing really lives, what is locked by the parity rule and why (the `const` list from section 2), how to run a test fight (links to #1), troubleshooting (PlayerPrefs override, Reset vs Build). Mirror the dead-field list so nobody edits it. Link it from the README. | `docs/designer-guide.md`, one line in `README.md` | Small | None |
| 5 | **Make free-text rule words safe.** Add `[CustomPropertyDrawer]` or enum-backed dropdowns for `ability.kind`, `passive`, `want`, `pattern[]` entries, `mega.kind`, `pieces[]`, `rule`. Keep storage as strings so `WriteTo` and the test parity stay untouched; the drawer only offers the valid words and flags unknown ones in red. Add a "validate catalog" menu item (and a PlayMode-start check) that logs unknown kinds and zero-length patterns. | `Editor/RuleWordDrawers.cs` (new), `Editor/HeroesDataMenu.cs`. Valid word lists can be read from existing `Data` and `Rules` switch cases or kept as one small table in Editor. | Small to medium | None |
| 6 | **Expose the mutable rules data that is not `const`.** One new `RulesTuningAsset` (Boosts, Shapes numbers and text, Wants text, Rarity costs and names, `TeamupAuto/Tap/Finisher`, `BoostAt`, contract text), applied beside the catalog in `ApplyToLogic`, snapshot and restore for tests exactly like `Snapshot()` does today. Built by a `Heroes/Data/Build rules tuning` menu item. Do not touch the `const` list. | `Presentation/Data/RulesTuning.cs`, `HeroesCatalog.cs` (apply + snapshot), `Editor/HeroesDataMenu.cs` | Medium | Low but real: the parity test must run with defaults, and the snapshot must restore `Data.*` after tests. Add one parity test that applies a default-built asset and replays a recorded game. Never touch Logic. |
| 7 | **Edit-mode preview of the fight screen.** `[ExecuteAlways]` is wrong here (the UI is built in Start and is large). Instead add menu `Heroes/Play/Play from Main` (auto-opens Main.unity and enters Play, so the designer is never in the wrong scene) and a toolbar toggle that sets the Game view to 1080x2400. Optionally a `Heroes/Play/Snapshot HUD` that runs the fight for one frame and saves a PNG into `_run/fx/` for visual tweaking without a full session. | `Editor/HeroesPlayMenu.cs` | Small (menu and game view size) / large (a true edit-mode HUD) | None |
| 8 | **Move presentation magic numbers into three more data assets, in this order by payoff.** (a) `HudLayout` for the fixed positions in `HeroesGame.cs` and `HeroesGame.Hud.cs` (card sizes, board offset, font sizes); (b) `CutsceneTimings` per ability kind (lead-in, hold, flash times), starting with the six `Abilities/*.cs` over 150 literals; (c) `BossViewTuning` for the four boss views (colours first, then idle motion speeds). Do these one file at a time with a screenshot check after each (`Menus` and `Showcase` PlayMode categories), because these are the files with 300 to 900 literals each and it is easy to change the look by accident. | new asset classes under `Presentation/Data/`, `Editor/HeroesDataMenu.cs` (create), edits to the named files | Large | None for Logic. Visual regressions possible, so screenshot compare. |
| 9 | **Small traps to fix while there.** (a) Make `Sync favourites from code` ask first and say it overwrites Inspector ticks, or retire it now the favourites are decided. (b) Add a menu `Heroes/Settings/Clear saved player settings` button into the settings asset's custom inspector, with the note that PlayerPrefs beat defaults. (c) Rename `ArtImport.Run` menu label to `Import Art (one-off copy from lane-game-vfx)` or remove the hard-coded slugs. (d) Add `OnValidate` to `HeroAsset` and `BossAsset` that warns when `heroName` or `bossName` no longer matches a rules entry. | `Editor/HeroesDataMenu.cs`, `Editor/ArtImport.cs`, `Presentation/Data/*.cs` | Small | None |

If the owner can only fund two, take #1 (fight launcher) and #2 (art library safety), then #4 (the guide). They remove the most friction for someone who does not read code.

## What to avoid

- Do not try to make the `Data.cs` `const` values tunable. That is a Logic edit (forbidden) and would need the HTML game changed first plus new parity recordings.
- Do not add custom `[ExecuteAlways]` UI builders for the HUD: the HUD is built from code in `Start`, with layout interleaved with game state. Rewriting that to prefabs is a large rewrite for modest gain. Moving the numbers into a layout asset (#8a) gets most of the benefit.
- Do not hand-write any `.asset` or `.meta` for the new assets. Every proposal that adds an asset does so through a `[MenuItem]` method that creates it in Unity.
