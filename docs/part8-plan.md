# Part 8 plan: release quality in Editor Play mode, and a hand-over

Written 14 Dec 2026 on main at 5fd98a2. Target: Unity Editor Play mode, nothing else. The user's goal: "setting up unity
to perfection and handing everything over, implementing art, vfx, etc". At the end the user can run, tune and extend the
game alone from the designer guide, without a coding agent for routine changes.

The script is `docs/part8/workflow.js`. It runs in three stages, each a separate Workflow call with its own go, because
each stage needs the output of the one before it and the lead's judgment in between (and each stays under 10 agents):

| Stage | What | Agents | Unity |
|---|---|---|---|
| `prep` | baseline screenshots twice (noise floor), two effect judges, tuning framework, hero art prompts, parity re-audit | 6 | about 25 min |
| `polish` | fix the judged polish list and the part 7 loose ends, merge, one Unity pass | up to 9 | about 20 min |
| `migrate` | move hard-coded numbers into tuning assets one file at a time, merge, Unity pass with screenshot diff, final docs | up to 10 | about 20 min |

Art runs beside the stages as ChatGPT sessions in the user's Chrome, not as workflow agents (section 2).

## Start here

1. User: answers to the decisions in section 8 (defaults are in the script) and the go for `prep`.
2. Close the Unity Editor and tell any session working in this checkout.
3. `Workflow({ scriptPath: "C:/Users/pvpro/Documents/heroes-unity/docs/part8/workflow.js", args: { stage: "prep" } })`.
4. Lead after `prep`: read the noise report, trim and approve `docs/part8/polish-list.md`, review and merge the framework
   branch, review the prompt doc, copy script, `shotdiff.py` and parity sections, and commit all of it by path before the
   next go: worktree workers only see committed main. Polish rows that change a value already held in an asset
   (`UiTheme`, `HeroesPalette`, `RulesTuning`, `HeroesFxAssets`, `HeroesFeel`, `FxFeel`) are the lead's asset edits in
   Unity, not worker rows. Tell the user the art prompts are ready.
5. Go for `polish` (`args: { stage: "polish" }`), then judge `_run/p8/polish-diff.md` and the `p8_*` shots, one fix
   round, rerun PlayMode and copy `_run/fx/` over `_run/p8/polish/` (the migrate diff compares against it), commit metas
   by path.
6. Go for `migrate` (`args: { stage: "migrate" }`), then judge the diff report, commit assets and metas by path,
   update the handover.

## 1. Where things stand

Done in parts 1 to 7: rules port (parity-proven), data assets, settings, menus, HUD, input, effects, a cutscene for every
ability kind, painted fight views for all four bosses, the Editor tools (Fight Launcher, art library inspector, rule-word
dropdowns, Validate catalog, `RulesTuning`, `UiTheme`, `HeroesPalette`). EditMode 35/35, PlayMode Part7;Menus 26/26.

Open, from `State.md` and the part 8 handover:

| ID | Item | Stage |
|---|---|---|
| A1 | 12 of 17 heroes have no art at all: Commons Dawn Kestrel, Moss Tender, Pell Shoreling, Pyra Flint, Vey Duskling; Rare Orrin Stonevow; Epics Lio Briarshot, Oska Deepfang, Quill Marrow; Legendaries Brann Ashward, Garro Sunhammer, Ione Duskward. | prep (prompts), art sessions |
| A2 | Effects never judged by screenshot against the HTML game. | prep (judges), polish |
| A3 | Hard-coded layout, cutscene and boss-view numbers: about 1,780 `new Vector2(`, `new Color(` and hex literals in `Presentation/` and `VFX/`. | prep (framework), migrate |
| A4 | Parity checklist sections 1 to 3 still carry 13 Dec status on rows parts 5 to 7 built. | prep |
| A5 | Part 7 board effects (f0c00aa) merged with no worker notes; judge `_run/fx/pieces_*.png`. | prep (judge), polish W6 |
| A6 | Lab previews only work mid-fight; from boss select the buttons do nothing. | polish W7 (D4) |
| A7 | Cinder mega cutin shows a stray white arc at the top (`_run/fx/part7_cinder_mega_cutin.png`). | polish W4 |
| A8 | `-fx` art unused on Rime, Veil, Cinder; `BossAsset` rim read by no view. `-splash` may already show: the menus read `splash` for any boss (`Screens/BossSelectScreen.cs:63`, `BossInfoModal.cs:63`, `TeamPickScreen.cs:31`), so the judge confirms by screenshot before anyone builds. | prep (judge), polish W2 to W4 |
| A9 | Designer guide and README final; State.md and the handover match the code. | migrate (docs) |

One correction to the brief: `docs/rare-heroes-chatgpt-messages.md` holds prompts for Mirel, Sola and Wren only, and all
three already have their 7 files. No prompts exist for the 12 heroes in A1. Their design notes are in
`C:/Users/pvpro/Documents/lane-game-vfx/docs/art-direction.md` lines 76 to 238 (read only), so `prep` writes the
messages from those.

## 2. Art: the 12 heroes

**Prompts (prep, P5, Opus).** New `docs/hero-art-chatgpt-messages.md` in the exact format and style block of
`docs/rare-heroes-chatgpt-messages.md` (v2 splash style, one chat per hero, message 1 is the card bust, fix messages at
the end, style traits only, never a game, studio, artist or character name). Design notes per hero first: how each reads
apart at card size from the others of its colour and rarity. Scope by decision D2: message 1 for all 12 by default, the
other six messages only for the heroes D2 names. Plus `Tools/hero-art/copy_picks.py`, the hero version of
`Tools/boss-art/copy_picks.py`: picks JSON in, checks aspect and alpha per hero slot (from the rare doc), copies into
`Assets/Heroes/Art/Inbox/` named `slug.png` or `slug-slot.png`, so `Editor/ArtInbox.cs` routes them on import.

**Sessions (after prep, when the user says the PC is free).** One session at a time drives ChatGPT in the user's Chrome
(one browser, one signed-in account, so never parallel). Per hero: a new chat, message 1, three to four variants, saved
from Downloads into `C:/Users/pvpro/Documents/heroes-art-raw/<slug>/`, a contact sheet with
`heroes-art-raw/_tools/sheet.py`. Batches of four heroes per session keep each session short. Picks by decision D3 (the
user picks from the contact sheets by default). Then `copy_picks.py`, and the next Unity run processes the inbox (or
**Heroes > Setup > Process Art Inbox** in the Editor). Cards already fall back to an initial, so busts can land at any
time without code changes; a hero with only a bust keeps the code-drawn cutscene.

## 3. Effects polish

**Judges (prep, P2 and P3, Opus).** Each reads the fresh baseline PNGs in `_run/p8/base-a/` against the HTML game:
`git -C C:/Users/pvpro/Documents/lane-game show heroes-vfx:heroes.html` (read only; copy to the scratchpad, never switch
that repo's branch) plus `lane-game-vfx/docs/vfx-spec.md` and `cutscene-storyboards.md`. Where a still from the HTML
helps, they open the scratch copy in Playwright (it has `?fxslow` for slow effects); if that fails they judge from code
and say so. Split:
- P2 effects: board gems and specials, boss pieces (A5), damage numbers, impact frames, loss drain, all 17 cutscenes and
  the finisher, cutin beats.
- P3 stage: the four painted boss views and their attacks, marker and boss line, break and death, the `-fx` and
  `-splash` question (A8), Cinder's white arc (A7), HUD and menus at 1080 x 2400.

Each writes rows into its own file, `docs/part8/polish-effects.md` and `docs/part8/polish-stage.md`, with the columns
ID, track (W1 to W7 from section 5), tier (Must, Should, Later), file, problem, evidence (PNG name and `heroes.html:LINE`),
fix. The lead merges them into `docs/part8/polish-list.md`, cuts what is not worth it, and the `polish` stage builds the
Must and Should rows (D5). Nothing in `Logic/`, no rules timing: effects hold what is shown (`HeroesFx.Hold*`).

## 4. Numbers into assets

**What moves.** A tunable is a value a designer would change to alter the look or feel without redrawing anything:
positions and sizes of HUD and menu elements, timings and delays, colours and alphas, scales, counts, dim levels,
painted-art landmarks (eyes, feet, halo, fist as UV points) and figure placement. What stays in code: vertices of
code-drawn bodies and shapes, anchors and pivots, maths constants, and anything `Logic/` owns. Moving landmarks matters
most for the hand-over: today new boss art "needs a programmer to place its landmarks" (designer guide, Art).

**Priority, by designer value** (literal counts from a grep on 14 Dec; boss files are mostly fallback geometry):
1. HUD and menus: `HeroesGame.Hud.cs` (98), `HeroesGame.cs` (54), `Screens/UiKit.cs` (19), into `UiTheme` or a new HUD
   tuning.
2. Cutscenes: `Cutscene.cs` (50), `CutinBeat.cs` (72), the `Abilities/*.cs` files (about 355 together).
3. Painted boss placement: the painted path of `Colossus.cs`, `RimeWarden.cs`, `VeilTyrant.cs`, `CinderSwarm.cs`
   (landmarks, figure scale and offset, `-bg` dim and tint, cutin band, break timing), plus `BossStage.cs` (45).
4. Board and kit: `BoardLookGems.cs` (50), `BoardFx.cs` (33), `BoardLook.cs` (27), `RareKit.cs` (44), `DamageNumbers.cs`
   (25), `HeroesFx.cs` (18), `VFX/*.cs`.
`HeroesPalette.cs` (39 hex) is already an asset and stays as it is.

**Framework (prep, P4, Opus, worktree).** New `Presentation/Tuning/TuningAsset.cs`: a base `ScriptableObject` with the
`UiTheme.I` load pattern made generic (`Tuning<T>.I` loads `Resources/Tuning/<TypeName>` once, else an in-memory default
instance with `HideFlags.DontSave`), so code runs the same before any asset exists. New `Editor/TuningMenu.cs`: creates
every missing `Resources/Tuning/<TypeName>.asset` for each non-abstract subclass found by reflection (never overwrites),
and a **Reset to code defaults** context item per asset. `HeroesDataMenu.BuildAll` calls it: that one line is the only
edit to `HeroesDataMenu.cs` in part 8, so no migration worker ever touches it. New EditMode test `TuningTests.cs`: every
subclass makes a default instance with no null fields. New `docs/part8/tuning-pattern.md`: the recipe the migrate workers
follow, with one worked example class.

**The rules every migrate worker follows.**
- One new tuning class file per source file (`Presentation/Tuning/<Source>Tuning.cs`), so no two workers share a file.
  `UiTheme` may take HUD and menu fields instead (W7 only).
- Field initializers copy the literal text exactly (`0.35f` stays `0.35f`), so the defaults equal today's values and the
  screenshots do not change. `[Header]`, `[Tooltip]` in plain words, `[Range]` where a range is obvious.
- One commit per source file, message "Tuning: <file> numbers into <Class>".
- No polish in this stage. Behaviour must not change; the screenshot diff checks it.

**Why polish comes first.** Once an asset exists on disk it beats the code default, and workers may not write asset
YAML. A value fixed in code after the migration does nothing until someone resets that asset. So every look change lands
in `polish`, the migration copies the final values, and from then on values change in the assets (the designer guide and
the handover say so).

**The check.** Step P1 runs the same PlayMode categories twice on unchanged main and diffs them with a new
`Tools/shotdiff/shotdiff.py` (per PNG: share of pixels over a channel threshold, and the largest difference). That gives a
noise floor per shot; captures already run at a fixed 60 fps and fixed seed (`Tests/PlayMode/FxCapture.cs`). After
`migrate`, the same diff runs against the `polish` captures. A shot above its noise floor is a regression to look at.
If P1 shows the captures are too noisy to diff (unseeded particles), the check falls back to contact sheets judged by
the lead, and the migrate verify says so instead of passing.

## 5. Tracks and files

The same seven file groups serve `polish` and `migrate`, so no two workers in a stage share a file. Paths are under
`Assets/Heroes/Presentation/` unless they start with `Editor/`, `Tests/` or `VFX/` (under `Assets/Heroes/`).

| Track | Side | Polish | Migrate | Edits only |
|---|---|---|---|---|
| W1 boss stage | effects | boss shared and Colossus rows; rim colour read (A8) | painted Colossus placement, `BossStage` | `Boss/BossView.cs`, `Boss/BossStage.cs`, `Boss/BossPaint.cs`, `Boss/Colossus.cs` |
| W2 Rime | effects | Rime rows; `-fx` used (masked) or written down as unused; rim | painted Rime placement | `Boss/RimeWarden.cs` |
| W3 Veil | effects | Veil rows; `-fx`; rim | painted Veil placement | `Boss/VeilTyrant.cs` |
| W4 Cinder | effects | Cinder rows; white arc (A7); `-fx`; rim | painted Cinder placement | `Boss/CinderSwarm.cs` |
| W5 cutscene | effects | cutscene and finisher rows | cutscene and ability numbers | `Cutscene.cs`, `CutinBeat.cs`, `Abilities/*.cs` |
| W6 board and kit | effects | board, pieces (A5), damage numbers, director rows | board and kit numbers | `BoardFx.cs`, `BoardLook.cs`, `BoardLookGems.cs`, `DamageNumbers.cs`, `HeroesFx.cs`, `RareKit.cs`, `VFX/*.cs` |
| W7 HUD and menus | game flow | HUD and menu rows; Lab previews from boss select (A6, D4) | HUD and menu numbers | `HeroesGame.cs`, `HeroesGame.Hud.cs`, `HeroesGame.Input.cs`, `HeroesGame.Flow.cs`, `HeroesFeel.cs`, `Screens/*.cs`, `Settings/*.cs` |

Every track may also add its own new files: `Tests/PlayMode/Part8<Track>.cs` with `[Category("Part8")]` (2 to 4 shots,
pattern in `Tests/PlayMode/FxCapture.cs`), and in `migrate` its own `Presentation/Tuning/*Tuning.cs`.

Contracts, so parallel workers never wait on each other:
- W1 adds members to `BossView` and `BossStage` but renames nothing and changes no signature the three boss files use.
- A6 lives in W7 alone: `Screens/LabPanel.cs` and `FightHostAdapter.cs` start a quiet stand-in fight behind the panel when
  a preview is pressed with no fight running (D4), using only the existing `IFightHost` and `PreviewAll`, `Preview`,
  `BossStage.PreviewAttack`.
- Boss views read the rim colour through the existing `HeroesPalette` boss entry (fed by `BossAsset`, part 7 D3), so W1 to
  W4 never touch `Data/` or `HeroesPalette.cs`.
- Migrate workers start from main after the framework and the polish merges, so `Tuning<T>` exists for all of them.
- Nobody but P4 edits `Editor/HeroesDataMenu.cs`.

A track with nothing in the polish list for it (and no loose end) is skipped with a log line, not run.

## 6. Parity re-audit and final docs

**Re-audit (prep, P6, Sonnet).** Rewrites only sections 1 to 3 of `docs/parity-checklist.md` (screens and flow, settings
and storage, fight screen visuals and input). For every row it checks the Unity side in code, starting from the audited
tables in `docs/part7/sweep-menus-settings.md` and `sweep-fight-hud.md` and the part 7 merges, and writes the status with
a Unity `path:line`. Rows it cannot prove from code are marked "needs a screenshot", never guessed. Sections 4 to 7 are
left as they are.

**Final docs (migrate, last agent, Opus).** From the merged code:
- `docs/designer-guide.md` final: a new "Layout and timing" section (the tuning assets, what each holds, reset to code
  defaults, why code changes no longer reach a value once its asset exists), boss landmarks now in assets, the art steps
  for a new hero (prompt doc, sessions, copy script, inbox), Lab previews from boss select, a short "when something looks
  wrong" list.
- `README.md` final: what the project is, how to open and play it, where everything lives, links to the designer guide,
  State.md and the docs. No build instructions: Editor Play mode is the only target.
- `State.md` matches the code. Plain words, no em dashes, short.

## 7. Models, cost, time

| Agent | Model | Why |
|---|---|---|
| P1 baseline, polish verify, migrate verify | Sonnet, low effort | Runs Unity commands, copies folders, runs the diff script. |
| P2, P3 judges | Opus | Visual judgment against the HTML. |
| P4 framework | Opus | Design that every migrate worker copies, next to the asset and Editor plumbing. |
| P5 hero art prompts | Opus | Creative writing in a fixed house format; quality of the art depends on it. |
| P6 parity re-audit | Sonnet | Row by row check against existing audited tables. |
| W1 to W7 polish | Sonnet | Specced rows with evidence and a file list. |
| W1 to W7 migrate | Sonnet | Mechanical, against `tuning-pattern.md`. |
| Integrate (polish, migrate) | Sonnet | Merges of disjoint files. |
| Final docs | Opus | The hand-over the user works from. |
| Polish list trim, screenshot judging, fix rounds, art picks routing | Lead (Opus) | Judgment. |

Rough tokens: prep about 1.5M, polish about 2.5M, migrate about 3M. Wall clock per stage about an hour plus the lead's
review. Art sessions: about 10 minutes of ChatGPT time per bust with variants, so about two hours for 12 busts.

## 8. Decisions for the user

Each has a default the script uses unless the user says otherwise (pass `args.decisions`).

- **D1 Go**, per stage: `prep` now, `polish` and `migrate` after the lead's review of the stage before.
- **D2 Art scope.** Decided 14 Dec, the user: "all art will come from chatgpt, for now we can stick with 4 heroes of the
  same rarity just to have it in the game", then picked 4 Commons. So: full 7-slot sets for Pyra Flint, Pell Shoreling,
  Moss Tender and Dawn Kestrel (Ember, Tide, Grove, Sun); Vey Duskling and the other 7 wait. Prep was already running
  with bust messages for all 12; the lead adds messages 2 to 7 for the four after prep. Old default: busts only for all 12 (`artFull: []`). Alternative: name heroes for the full 7-slot set, for
  example the three Legendaries; each full set is about seven more images and a cutscene that uses them.
- **D3 Art picks.** Default: the user picks from contact sheets. Alternative: the session picks and the user vetoes.
- **D4 Lab previews from boss select.** Default: start a quiet stand-in fight behind the Lab panel. Alternative: hide the
  preview buttons outside a fight.
- **D5 Polish scope.** Default: Must and Should rows after the lead's trim. Alternative: Must only.
- **D6 Boss views in `migrate`.** Default: painted placement only (landmarks, figure, bg, cutin, break timing); fallback
  geometry stays in code. Alternative: skip boss views in this part.
- **D7 Unity closed.** Three windows: about 25 minutes in `prep`, about 20 each in `polish` and `migrate`.
- **Still waiting from before:** Sola Brightstep as the Sun Rare over Orrin Stonevow. Both stay in the game either way;
  Orrin gets a bust in A1.

Not in part 8: `?fxslow` and `?fxdebug` in Unity, OS reduced motion, the adaptive low-effects mode, Android.
