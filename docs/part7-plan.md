# Part 7 plan: the whole game in Unity Play mode, editable in the Editor

Written 14 Dec 2026 on main at a1af7ae. Target: Unity Editor Play mode (no standalone builds). The user's goal: the
whole game plays as well as the HTML did, with all settings and design plans, organized so they can edit it themselves,
done in one workflow without slow test loops.

## Start here (15 Dec)

1. Get the user's answers to the decisions in section 7 (defaults are written into the script).
2. Step 0 (section 4): extend `Tools/fxcheck/check.sh` to compile `Heroes.Editor` and both test assemblies, run it on main,
   commit. The worker briefs say check.sh covers those, so this must land first.
3. Close the Unity Editor; tell any session working in this checkout.
4. Run the workflow: `Workflow({ scriptPath: "C:/Users/pvpro/Documents/heroes-unity/docs/part7/workflow.js" })`, or with
   `args: { decisions: { D2: "full", D3: "feed", D4: true, D5: "keep", D6: "drop", D7: true } }` changed to the user's answers.
5. After it returns: judge the PNGs in `_run/fx/`, one fix round, commit new `.meta` files and assets by path, update
   `State.md` and `docs/parity-checklist.md`.

The full sweep tables, with `heroes.html:LINE` and Unity `path:LINE` evidence for every row, are in `docs/part7/`:
`sweep-menus-settings.md`, `sweep-fight-hud.md`, `sweep-effects.md`, `sweep-editability.md`. This file is the summary
and the plan. Four Sonnet readers wrote the sweeps from code only (no Unity run); the rows marked unverified need a
screenshot.

## 1. Parity table and gap list

### Where things stand

| Area | Rows | Done | Partial | Missing | Notes |
|---|---|---|---|---|---|
| Screens, settings, Lab switches, contracts, storage | 82 | 71 | 6 | 5 | All 15 Lab switches and 4 contracts reach the rules. Level, rank, timed mode, daily fight, records, the five `heroes.*` keys are in. |
| Fight screen: HUD, input, flow | 66 | 49 | 12 | 5 | No dead end found: a fight, the three-boss run, daily and timed all finish. |
| Effects, cutscenes, boss behaviour, events | 114 | 64 | 37 | 13 | All 17 ability kinds have a cutscene; all 40 event types are handled or deliberately silent. |

Boss art is done for all four bosses (a1af7ae: 7 slots each, the art library has 4 bosses). Menus already show the
busts and splashes. Only `Boss/Colossus.cs` paints its fight view; the other three are still code-drawn.

Not gaps, drop from State.md (two sweeps found this on their own):
- **Finisher hold.** The HTML leaves `fin_start` undefined on purpose (`heroes.html:3513`), so `cdExt` is always 0.
- **`nextboss` deferral.** The boss swap and death already wait for the cutscene through state (`HeroesFx.cs:314, 319`,
  `BossStage.cs:63`).

Unverified, needs a screenshot rather than a fix: impact-frame stroke strength (T5 adds a one-frame capture), and
whether hero cards stay held until a killing cast ends.

### Gap list, tiered

Track letters point to section 3.

**Must (a player notices in the first fights)**

| ID | Gap | Evidence | Track |
|---|---|---|---|
| G1 | Rime Warden, Veil Tyrant and Cinder Swarm fight views ignore their painted art. | `Boss/Colossus.cs:66-171` is the pattern | T1, T2, T3 |
| G2 | Blocked-move messages are white text on a white box ("No match there", ice, shells, swap places). | `HeroesGame.Input.cs:62-182` pass `Color.white`; `HeroesGame.Hud.cs:460-461` | T7 |
| G3 | Plain boss strikes and slashes land with no impact frame; a downed hero gets no H4, S4 or impact frame. | `heroes.html` FX_T; `Boss/BossView.cs` `Land`; `HeroesFx.cs` case "down" | T4, T5 |
| G4 | No grey loss drain on a defeat. | `heroes.html:1143-1147`; nothing in Unity | T5 |
| G5 | Results open 1.1 s after `g.over`, not after the cutscene ends, so after an ability kill they can cover the boss death. | `Screens/FightHostAdapter.cs:48`, `Screens/HeroesApp.cs:250` | T7 |
| G6 | Cutscene previews and running cutscenes do not lock input; boss info opens during a boost offer or a cutscene. | `HeroesGame.Input.cs:84, 164`; `Screens/HeroesApp.cs:114, 212` | T7 |
| G7 | Target marker never shows Fire, no aim line, no kind icon; the boss line names the next plan while the current attack plays. | `heroes.html:1080, 1114`; `Boss/BossStage.cs`; `HeroesGame.Hud.cs` HudBoss | T4, then integrate |
| G8 | The effects clock runs while paused, so effects finish behind the pause menu. | `VFX/FxStage.cs:102` | T5 |
| G9 | No one-line note after a cast ("Rush! Swap fast", "Boss burning", "Healed 24%"). | `heroes.html:1651-1664` | T7 |

**Should (polish the HTML had)**

| ID | Gap | Track |
|---|---|---|
| G10 | Boss pieces share one ring for place, dent, crack, clear, defuse; no spike spear or boom impact frame; `piece free` rings cell 0 by mistake. | T6 |
| G11 | Board blasts one tier lighter than the HTML, no impact frames or name stamps; chain and 5-match lack hit-stop. | T6 |
| G12 | Cutscene name card has no effect line; full-mode camera push 1.06 instead of 1.14. | T6 |
| G13 | Small event looks: `unhush`, `rushhit`, `unban`, `places` rings, team-up member rings, nextboss flash and card rings, damage multiplier chip, frost hit-stop. | T5 |
| G14 | Mega release background dim missing on Colossus and Cinder; Colossus `-fx` image unused; Cinder moths small (30 to 46 px). | T4, T3 |
| G15 | Lab previews lack "Play every cutscene", "Preview finisher" and the boss kinds strike, sweep, open, piece, and only work mid-fight. | T4, T6, then integrate |
| G16 | Short Settings panel cannot be opened from boss select (only team pick and pause). | T7 |
| G17 | Hero busts with art are drawn at 55% opacity on cards. | T7 (see decision D2) |
| G18 | Hex, burn, ban and forge readouts vanish with the shot; HUD tags carry hex and burn only. | T7 |
| G19 | Small HUD items: no `unban` toast, pause gate switch not greyed in timed mode, queued hero glows once instead of pulsing, Lab puts Fast effects and Reduced motion under "Rules switches". | T7 |
| G20 | Reduced motion does not turn impact frames into local flashes. | T5 |
| G21 | Boss hp bar sits in the boss panel; the HTML has it in the top row. Cosmetic. | T7 |

**Not now (listed so nobody thinks they were missed)**
- 12 of 17 hero busts: art, not code. Needs ChatGPT art sessions when the PC is free.
- OS reduced motion: Unity has no API for the Windows setting; the player setting works (decision D6).
- Adaptive low-effects mode, `?fxslow`, `?fxdebug`, `?gate=timed`: debug tools.
- Top-bar Team button: reachable through pause, "Change team".
- Daily copy text lists Lab switches in a fixed order. Cosmetic.
- Standalone Windows build is broken. Set aside by the user on 14 Dec ("ignore the playtest build not working"); Editor
  play is the target. What a dev build from a1af7ae showed, for whoever picks it up: run
  `Builds/Windows/Heroes.exe -heroes-selftest <folder> -logFile <file>` (`Presentation/PlayerSelfTest.cs` clicks boss
  select, team pick and Fight with a virtual mouse, shoots each step and logs a canvas diagnosis). Clicks work and it
  reaches team pick, but after Fight `HeroesGame.Started` stays false, and 114 of 380 TMP texts have no font and no
  material (the pause screen's buttons among them). Suspects: TMP texts built before `TMP_Settings` loads in a player,
  and the fight start path (`FightHostAdapter` pendingStart waits on `game.Started`). Not investigated further.

## 2. Editability changes

Today: hero and boss numbers, abilities and patterns are in `Data/Heroes` and `Data/Bosses` and do reach the rules
through `HeroesCatalog`; settings are in `Resources/HeroesSettings` with label, help and group. What a designer cannot
do today without code (detail in `docs/part7/sweep-editability.md`):

- Start a chosen fight from the Editor. The `HeroesGame` boss, team and Lab Inspector fields are ignored whenever
  `HeroesApp` is in the scene (`HeroesGame.Flow.cs:35`).
- Drag art into the library safely. `ArtImport.Rebuild` clears the lists, wiping hand-set sprites; a PNG dropped
  outside `Art/Inbox/` gets no sprite settings.
- Change menu or boss colours. `UiTheme` and `HeroesPalette` have no assets, so the code defaults are used.
- Type rule words safely. `kind`, `passive`, `want`, `pattern[]`, `mega.kind`, `pieces[]`, `rule` are free text; a typo is
  accepted silently.
- Tune boosts, shape bonuses, wants text, rarity costs, team-up numbers. They are mutable statics in `Logic/Data.cs`
  with no asset.
- Dead fields: `BossAsset` body, rim, accent, core colours, `logicBody`, `logicRim`; `HeroesFeel.hurtFlashTime`,
  `bigHitScale`.
- Layout, cutscene and boss-view numbers are hard-coded (about 380 `Vector2` literals, 330 `new Color(`, 130 hex strings).

Changes in part 7:

| ID | Change | Files | Track |
|---|---|---|---|
| E1 | Fight launcher window: **Heroes > Fight Launcher** with boss, five team slots, seed, Lab switches, level, rank, mode, and a Play button. It sets `HeroesApp.PendingOptions` and enters Play mode; `HeroesApp` starts that fight instead of boss select. | new `Editor/HeroesFightLauncher.cs`, `Screens/HeroesApp.cs` | T7 |
| E2 | Art library safety: `Rebuild` merges instead of clearing; an `AssetPostprocessor` gives any PNG under `Art/` sprite settings; a `HeroArtLibrary` inspector shows every hero and boss with empty slots marked; bust-only heroes get entries. Field names on `HeroArtLibrary` stay as they are. | `Editor/ArtImport.cs`, `Editor/ArtInbox.cs`, `HeroArtLibrary.cs`, new `Editor/HeroArtLibraryEditor.cs`, new `Editor/ArtPostprocessor.cs` | T8 |
| E3 | Colour assets: a menu method (called from `BuildAll`) creates `Resources/UiTheme.asset` and `Resources/HeroesPalette.asset` from the code defaults. `BossAsset` colours feed `HeroesPalette` boss colours (D3). Remove or tooltip the dead `logicBody`, `logicRim`. | `Editor/HeroesDataMenu.cs`, `HeroesPalette.cs`, `Data/BossAsset.cs` | T8 |
| E4 | Rule-word dropdowns: a `[RuleWord("kind")]` attribute on those string fields and a drawer that offers the valid words read from `Logic` at edit time; storage stays a string. A **Heroes > Data > Validate catalog** menu reports unknown words and name mismatches; `OnValidate` warns on a name that matches no rules entry. | new `Data/RuleWordAttribute.cs`, new `Editor/RuleWordDrawer.cs`, `Data/HeroAsset.cs`, `Data/BossAsset.cs`, `Editor/HeroesDataMenu.cs` | T8 |
| E5 | `RulesTuning` asset for the mutable rules data: boosts, shape numbers and text, wants text, rarity costs, `TeamupAuto`, `TeamupTap`, `TeamupFinisher`, `BoostAt`. Applied beside the catalog with snapshot and restore, like the catalog does now. A new EditMode test proves parity with the default asset applied (D4). The `const` values stay locked. | new `Data/RulesTuning.cs`, `Data/HeroesCatalog.cs`, `Editor/HeroesDataMenu.cs`, new `Tests/EditMode/RulesTuningTests.cs` | T8 |
| E6 | Play helpers: **Heroes > Play > Play from Main** (opens `Main.unity` and enters Play) and a 1080 x 2400 Game view size. **Sync favourites** warns before overwriting Inspector ticks. | `Editor/HeroesSceneMenu.cs`, `Editor/HeroesDataMenu.cs` | T8 |
| E7 | `HeroesFeel.hurtFlashTime` and `bigHitScale` read where the fight hard-codes them today. | `HeroesFeel.cs`, `HeroesGame.cs` | T7 |
| E8 | `docs/designer-guide.md`: how to change each kind of tunable, the valid rule words, which values are locked by parity, the launcher, the art paths, PlayerPrefs beating asset defaults. README links it. | new `docs/designer-guide.md`, `README.md` | Integrate |

Not in part 7: moving the hard-coded layout, cutscene and boss-view numbers into assets. It touches almost every file
the gap tracks touch, so it would serialize the whole workflow. Do it as part 8, one file at a time, checked by
screenshot.

## 3. Worker tracks and files

Every track lists the only files it may edit. No file appears in two tracks. New files are new to that track only.
Workers never write `.meta` files or asset YAML, never edit `Assets/Heroes/Logic/`, never launch Unity.

| Track | Side (AGENTS.md) | Gaps | Edits only |
|---|---|---|---|
| T1 Rime painted | effects | G1 | `Boss/RimeWarden.cs`; new `Tests/PlayMode/ShowcasePaintedRime.cs` |
| T2 Veil painted | effects | G1 | `Boss/VeilTyrant.cs`; new `Tests/PlayMode/ShowcasePaintedVeil.cs` |
| T3 Cinder painted | effects | G1, G14 (Cinder dim, moths) | `Boss/CinderSwarm.cs`; new `Tests/PlayMode/ShowcasePaintedCinder.cs` |
| T4 Boss stage | effects | G3 (strikes), G7, G14 (Colossus), G15 (boss kinds) | `Boss/BossView.cs`, `Boss/BossStage.cs`, `Boss/BossPaint.cs`, `Boss/Colossus.cs`; new `Tests/PlayMode/ShowcaseStrikes.cs` |
| T5 Director and kit | effects | G3 (down), G4, G8, G13, G20, impact-frame capture | `HeroesFx.cs`, `DamageNumbers.cs`, `RareKit.cs`, `VFX/*.cs`; new `Tests/PlayMode/ShowcaseLoss.cs` |
| T6 Board and cutscene | effects | G10, G11, G12, G15 (play all, finisher) | `BoardFx.cs`, `BoardLook.cs`, `BoardLookGems.cs`, `Cutscene.cs`, `CutinBeat.cs`, `Abilities/*.cs`; new `Tests/PlayMode/ShowcasePieces.cs` |
| T7 Flow, HUD, menus | game flow | G2, G5, G6, G9, G16 to G19, G21, E1, E7 | `HeroesGame.cs`, `HeroesGame.Hud.cs`, `HeroesGame.Input.cs`, `HeroesGame.Flow.cs`, `HeroesFeel.cs`, `Screens/*.cs`, `Settings/*.cs`; new `Editor/HeroesFightLauncher.cs`; `Tests/PlayMode/MenuShots.cs`; new `Tests/PlayMode/ShowcaseHud.cs` |
| T8 Data and Editor tools | data | E2 to E6 | `Data/*.cs`, `HeroesPalette.cs`, `HeroArtLibrary.cs`, `Editor/HeroesDataMenu.cs`, `Editor/ArtImport.cs`, `Editor/ArtInbox.cs`, `Editor/HeroesSceneMenu.cs`; new `Editor/RuleWordDrawer.cs`, `Editor/HeroArtLibraryEditor.cs`, `Editor/ArtPostprocessor.cs`, `Data/RulesTuning.cs`, `Data/RuleWordAttribute.cs`, `Tests/EditMode/RulesTuningTests.cs` |

Paths are under `Assets/Heroes/Presentation/` unless they start with `Editor/`, `Tests/` or `VFX/`, which are under
`Assets/Heroes/`.

Contracts, so parallel tracks never need each other's code to compile:
- T1 to T3 copy the painted-art steps from `Colossus.cs` into their own file (holder under `BossPose`, landmarks as UV
  constants read from the PNG, break pose, tinted dimmed `-bg`, 0.6 s `-cutin` band at mega start, `UseArt` flag for a
  fallback capture). No shared extraction: that would make them wait on one file. They do not edit `BossView.cs`,
  `BossStage.cs`, `BossPaint.cs` or `Colossus.cs`. Landmarks are estimated from the images (contact sheets in
  `C:\Users\pvpro\Documents\heroes-art-raw\<slug>-contact-sheet.png`), so expect one fix round after the screenshots.
  Art notes: Rime's `-fx` wall covers the right 40% fully opaque, so leave it unused unless masked; Rime's break pose
  holds a short broken blade; Cinder's bust reads as a cloud and its break pose is sparse.
- T4 may add members to `BossView` and `BossStage` but renames nothing and changes no signature the three boss files
  use. T4 adds `BossStage.InFlight` (static, read only: the label of the attack whose beat is showing, else null) and
  `BossStage.PreviewAttack(string kind)` (plays strike, sweep, open or piece beats on the current view without touching
  the rules; false when no fight).
- T6 adds `CutsceneDirector.PreviewAll()` (queues every kind, one after another) and makes `Preview("finisher")` play
  the nuke shot as a finisher. `Cine.Active` stays true during previews.
- T7 locks input on the existing `Director.Cine.Active`, adds `IFightHost.Busy` (offer or cutscene showing) and gates the
  results timer on the cutscene end plus `UiTheme.resultsDelay`.
- T8 keeps the public API of `HeroesPalette` and the field names of `HeroArtLibrary` unchanged, so the boss tracks
  compile against either version. T8 owns `HeroesDataMenu.BuildAll` and adds the asset creation there, because new
  assets can only be made inside Unity.

## 4. Parallel and sequence

- **Step 0, lead, before the workflow (about 15 minutes, no agent).** Extend `Tools/fxcheck/check.sh` to also compile
  `Heroes.Editor` (against `UnityEditor.dll`) and the two test assemblies (against the NUnit and TestRunner DLLs in
  `Library/`). Today it compiles only `VFX/` and `Presentation/`, so T7's launcher, all of T8's Editor code and every new
  showcase file would otherwise be unchecked until the final Unity pass. Commit it so every worktree starts with it.
  Inputs, checked on 14 Dec: `Editor/Data/Managed/UnityEditor.dll`, the 110 `Managed/UnityEngine/*Editor*` module DLLs
  (check.sh skips them today, keep skipping them for VFX and Presentation), `Library/ScriptAssemblies/UnityEngine.TestRunner.dll`
  and `UnityEditor.TestRunner.dll`, `Library/PackageCache/com.unity.ext.nunit@*/net40/unity-custom/nunit.framework.dll`.
  Heroes.Editor references Logic, Presentation, VFX, InputSystem, TextMeshPro, ugui and both URP runtimes (its asmdef);
  build it against the freshly built Presentation and VFX DLLs from the same run, then EditMode and PlayMode tests
  against all of them. Prove it by planting one deliberate error in an Editor file and a test file (it must fail), then
  removing it (it must print `fxcheck OK`).
- **Phase Build: T1 to T8 all in parallel.** Section 3 makes their file sets disjoint and the contracts remove compile
  dependencies, so nothing waits. Each runs in its own worktree from main and only runs
  `HEROES_SA=C:/Users/pvpro/Documents/heroes-unity/Library/ScriptAssemblies sh Tools/fxcheck/check.sh` until it prints
  `fxcheck OK`, then commits by path on its own branch.
- **Phase Integrate: one agent, after Build.** It needs every branch: merge the eight branches into main (no conflicts
  expected; it stops and reports on any), then wire the cross-track bits (Hud boss line reads `BossStage.InFlight`; Lab
  buttons for `PreviewAll`, finisher and `PreviewAttack` through `IFightHost`; Lab previews work from boss select by
  starting a quiet stand-in fight if that is the only way), write `docs/designer-guide.md` from the merged code, run
  check.sh once, commit by path.
- **Phase Verify: one agent, after Integrate.** It needs the merged tree and the only Unity instance. Confirm the Editor
  is closed, then three batchmode runs in order: `-executeMethod Heroes.Editor.HeroesDataMenu.BuildAll` (creates the new
  assets and every missing `.meta`), EditMode tests (parity bot fingerprint plus settings and data tests, about a
  minute), and one PlayMode run with `-testCategory "Part7;Menus"` that writes the screenshots. Grep each log for
  `error CS` and `Shader error`. On a compile error it fixes only that error and reruns that step, at most twice, then
  reports.
- **After the workflow, lead.** Judge the PNGs in `_run/fx/`, one fix round inline for what they show (landmarks most
  likely), commit the new `.meta` files and assets by path, update `State.md` and `docs/parity-checklist.md`.

Why not more phases: per-worker Unity runs would serialize on the one Unity instance and cost 3 to 5 minutes each; the
parity tests only guard `Logic/` and the data plumbing, and only T8 touches the plumbing. So one Unity pass at the end
covers it.

## 5. The workflow script

The full, ready-to-run script with every worker brief is `docs/part7/workflow.js`. Change a brief there, not here.
Shape:

```js
export const meta = {
  name: 'heroes-part7',
  description: 'Heroes part 7: eight worktree tracks, merge and wire, one Unity verification',
  phases: [{ title: 'Build' }, { title: 'Integrate' }, { title: 'Verify' }],
}
const RESULT = { type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'notes'], properties: {
  branch: { type: 'string' }, commit: { type: 'string' }, files: { type: 'array', items: { type: 'string' } },
  fxcheck: { type: 'string' }, notes: { type: 'string' } } }
const COMMON = `...house rules: edit only your listed files; read a file before editing it; no .meta or asset YAML;
never touch Assets/Heroes/Logic, lane-game or lane-game-vfx; no Time.timeScale; no Unity; plain words, no em dashes;
done = HEROES_SA=C:/Users/pvpro/Documents/heroes-unity/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
fxcheck OK; then git add your files by path and commit on your worktree branch; return branch, commit, files...`
const TRACKS = [ /* T1..T8: { key, model, brief } with the gap rows and file list from sections 1 to 3 */ ]

phase('Build')
const built = await parallel(TRACKS.map(t => () =>
  agent(COMMON + t.brief, { label: t.key, phase: 'Build', isolation: 'worktree', model: t.model, schema: RESULT })))
const ok = built.filter(Boolean)
log(`${ok.length}/${TRACKS.length} tracks returned`)

phase('Integrate')
const merged = await agent(INTEGRATE_BRIEF + JSON.stringify(ok), { label: 'integrate', phase: 'Integrate', model: 'sonnet', schema: MERGE })

phase('Verify')
const verified = await agent(VERIFY_BRIEF, { label: 'unity', phase: 'Verify', model: 'sonnet', effort: 'low', schema: VERIFY })
return { built: ok, merged, verified }
```

Build uses a `parallel` barrier on purpose: the merge needs every branch. A track that returns null or without
`fxcheck OK` is logged and left out of the merge, never merged half done; the lead redoes it inline.

## 6. Models and cost

| Agent | Model | Why |
|---|---|---|
| T1, T2, T3 | Sonnet | Copying a proven pattern (`Colossus.cs`) and reading landmarks off images. |
| T4, T5, T6, T7 | Sonnet | Specced gap rows with file:line evidence on both sides. |
| T8 | Opus, medium | Data plumbing next to the parity-proven rules (snapshot and restore) and designer-facing inspector design. |
| Integrate | Sonnet | Merges of disjoint files, small specced wiring, a doc from code. |
| Verify | Sonnet, low effort | Runs three commands and greps logs. |
| Screenshot judging, fix round, State | Lead (Opus) | Judgment. |

Ten agents in total, the session's guideline ceiling. Rough cost: 200K to 400K tokens per build worker (mostly reading),
about 3M across the workflow, plus about 15 minutes of Unity time in Verify. Wall clock: about 45 minutes for Build
(the slowest worker), 15 for Integrate, 15 for Verify, then the lead's review.

## 7. Decisions for the user

Each has a default the workflow uses unless the user says otherwise.

- **D1 Go.** Run the workflow as planned.
- **D2 Bust opacity.** Heroes with art show their bust at 55% on fight cards. Default: full opacity.
- **D3 BossAsset colours.** Default: they feed the boss colours (so editing the asset changes the fight). Alternative:
  delete the fields.
- **D4 RulesTuning asset (E5).** Default: in. It exposes boosts, shapes, wants, rarity costs and team-up numbers for
  editing, with a parity test on the defaults.
- **D5 Saved choices.** Unity remembers team, boss, mode and contracts between launches; the HTML forgets them. Default:
  keep remembering, and say so in State.md.
- **D6 OS reduced motion.** Default: drop it; the in-game setting stays.
- **D7 Settings from boss select.** Default: add a Settings button there.
- **D8 Unity closed.** The Verify phase needs the Editor closed for about 15 minutes. Tell any session working in this
  checkout (heroes-boss-art was last seen working here) before it starts.
- **Part 8 later.** Moving hard-coded layout, cutscene and boss-view numbers into assets; the 12 missing hero busts
  (art sessions).
