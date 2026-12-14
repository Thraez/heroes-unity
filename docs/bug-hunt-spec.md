# Bug hunt spec: everything built on 14 and 15 Dec

For a bug hunt run by agents. It lists what to test, how, and what to hand back. Part 10, sound and the tutorial are on
`main` as of 15 Dec, so the code can be read as it stands. The last section has one ready brief per agent.

## Why

Parts 9 and 10, sound and the tutorial were written by workers that could not run Unity. They were then fixed from
screenshots. So the looks were judged, the tests pass, and nobody has read the code for correctness. The risks are the
ones screenshots and short tests do not show: leaks over a long session, effects that outlive their fight, and states
the capture tests never reach.

## Scope

Baseline: everything changed since commit `3d548d1`. List it with `git diff --stat 3d548d1 HEAD -- Assets/Heroes`.

| Area | Files | Built in |
|---|---|---|
| A. Signature ability payoffs (17 kinds) | `Assets/Heroes/Presentation/Abilities/*.cs` and `*Sig.cs`, their classes in `Presentation/Tuning/` | parts 9, 10 |
| B. Bosses and telegraph | `Presentation/Boss/*.cs`, `Tuning/BossStageTuning.cs` and the four boss tuning classes | part 9 |
| C. Board | `Presentation/BoardFx.cs`, `BoardLook.cs`, `BoardLookGems.cs` and their tuning | part 9 |
| D. Director, numbers, kit | `Presentation/HeroesFx.cs`, `DamageNumbers.cs`, `Assets/Heroes/VFX/*.cs` | part 9 |
| E. HUD, input, flow, menus | `Presentation/HeroesGame*.cs`, `HeroesFeel.cs`, `Presentation/Screens/*.cs`, `Settings/*.cs` | part 9 |
| F. Sound | `Presentation/Audio/*.cs`, `Tuning/AudioTuning.cs`, the one-line hooks in areas B to E | sound |
| G. Tutorial | `Presentation/Screens/Tutorial*.cs`, hooks in `HeroesGame*.cs`, `HeroesApp.cs`, `LabPanel.cs` | tutorial |
| H. Tuning and editor | `Presentation/Tuning/TuningAsset.cs`, `Editor/TuningMenu.cs`, `Resources/Tuning/*.asset` | part 8 migrate |

Out of scope: `Assets/Heroes/Logic/` (parity proven; report a suspected rules bug, never edit it) and art files.

## What to look for

Read the code around each change, not only the diff. For every area:

1. **Things never cleaned up.** GameObjects, meshes, materials, `Texture2D` and `RenderTexture` made per cast, per hit
   or per frame and never destroyed or released. The Sig files feather painted plates through `Graphics.Blit` and
   `ReadPixels`: check each one caches per sprite and frees its temporary RenderTexture. Check `OnDestroy` and
   fight-end paths.
2. **Effects that outlive their moment.** Still running after the fight ends, after Restart or Change team from pause,
   after the next fight starts, after a boss dies mid-attack, or when Fast effects cuts the cutscene at 1.2 s. Lasting
   states (burn flames, hex mark, stash pocket, Rush rim, forge glow, ban veil, shield frames, silence padlock) must
   end when the rules state ends, and must be rebuilt or cleared correctly on a new fight.
3. **Null and missing things.** A hero with no painted plates (11 heroes have none), a team of fewer than five, a
   downed or benched hero in the slot an effect aims at, no boss view, the director or audio object absent (batchmode,
   tests), the art library missing a slot.
4. **Clock rules.** Effects run on the effect clock so hit-stop and pause freeze them. Flag `Time.deltaTime`,
   `Time.time` or coroutine `WaitForSeconds` in effect code where the kit clock is meant, any `Time.timeScale`, and any
   hold of the rules outside `HeroesFx.HoldRules` (AGENTS.md).
5. **Settings.** Reduced motion, Fast effects and the flash cap must reach every new effect. No full-screen flash
   outside `ImpactFrame`.
6. **Per-frame cost.** Allocation in `Update` paths (LINQ, string building, `new` lists, `GetComponent` each frame),
   `Resources.Load` or `Tuning<T>.I` lookups per frame per field, unbounded particle or object counts on long chains.
7. **Assumptions.** Coordinates that assume five heroes, slot order, a 5 x 5 board or the 1080 x 2400 canvas without
   going through the layout; colours picked by hero name instead of element.
8. **Dead tuning.** Tuning fields no code reads, and code that still uses a literal where its tuning field exists.
9. **Shared file hooks.** Sound and tutorial hooks in effects and HUD files: one call per event, never inside a loop
   that runs every frame, safe when the target object is absent.

Area notes:

- **A.** Each kind must work for any hero that has it, with and without plates, in full and Fast effects. Check the
  cutscene's hit time and length are unchanged against `docs/designer-guide.md`, "Locked values".
  A known lead: the first Unity pass of part 10 failed 26 PlayMode tests with `[Assert] Invalid AABB inAABB` from
  `Canvas.SendWillRenderCanvases`, which means a UI Graphic got a NaN or infinite size or position. It started in the
  Stun and Stash effects and then failed unrelated tests after them. It stopped after the fix round, and nobody traced
  the cause. Look for divisions by a zero length or duration and normalised zero vectors in `StunSig.cs`, `StashSig.cs`
  and the helpers they share.
- **B.** `judge2-bosses.md` saw a Colossus fist land on a different card than the brackets and label named: check that
  every boss's travelling body, impact and marker use the same target (`nextTarget`, parity row "Slot-aimed
  targeting"). Check the guard bend (Orrin) and the break and death paths clear all attack objects.
- **C.** Gem tweens are display only: confirm no new code delays or reorders what the rules resolved, and that input
  gating matches `HeroesGame.Input.cs`. Failed-swap shake: the judges found it is never called.
- **D.** Hit-stop must never stack (longest remaining wins). The flash cap is 3 per second. Public members other files
  call must keep their meaning.
- **E.** Menus reach the fight only through `IFightHost`. Check pause, resume, restart, change team, boss info and Lab
  previews mid-fight and from boss select. Results screen: shows once, after the cutscene.
- **F.** No clip over peak 0.9, voice limit holds on a long chain, nothing plays when Sound is off, music stops and
  starts with its setting, no audio call throws headless. Sound must follow what is shown, not the rules.
- **G.** The tutorial must stay off under tests and after it has been finished or skipped. Skip on every step. It must
  never leave input blocked, also when the player does something else than asked, pauses, or the fight ends early.
- **H.** `ResetAllToCodeDefaults` keeps each asset's GUID and name. A tuning class with no asset must run on defaults.

## Runtime checks

One Unity instance per project: close the Editor first. From Git Bash in the repo:

```
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)"
"$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/hunt-build.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/hunt-edit.xml" -logFile "$P/_run/hunt-edit.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Showcase;Part7;Part8;Part9;Part10;Menus;Tutorial" -testResults "$P/_run/hunt-play.xml" -logFile "$P/_run/hunt-play.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Part9Soak;AudioSoak" -testResults "$P/_run/hunt-soak.xml" -logFile "$P/_run/hunt-soak.log"
```

Grep every log for `error CS`, `Shader error`, `Exception`, `NullReference` and `MissingReference`; a run can exit 0
with errors in the log. Screenshots land in `_run/fx/`.

Tests worth adding during the hunt (new files under `Assets/Heroes/Tests/PlayMode/`, category `Hunt`):

- **Leak test.** Play 5 bot fights in a row in one session, every ability cast. After each fight ends and the next
  starts, count live GameObjects under the effects roots, and `Resources.FindObjectsOfTypeAll` for `Mesh`, `Material`,
  `Texture2D` and `RenderTexture`. Fail when a count keeps growing fight over fight.
- **Interrupt test.** For each ability kind and each boss attack: start it, then at three points (wind-up, travel,
  just after the hit) do each of: pause and resume, Restart, Change team, end the fight. Assert no exception, no
  leftover effect objects two seconds later, input works again.
- **Odd teams.** Teams of 1, 2 and 3 heroes, a team of all 11 plate-less heroes in turn, a team with a downed hero in
  slot 0 and slot 4, each against all four bosses.
- **Settings matrix.** One fight each with Reduced motion on, Fast effects on, both on, Sound off, Music off.
- **Tutorial paths.** Finish it, skip at every step, pause during a step, do a wrong move during a swap step.

## Hand back

One file per area, `docs/hunt/<area letter>-<name>.md`: a short intro, then one table sorted bugs first.

| Column | Content |
|---|---|
| file:line | where |
| severity | bug (a player hits it), risk (needs an odd path), nit |
| problem | one sentence |
| failure scenario | concrete steps or state that triggers it |
| proof | the failing test name, a log line, or "read only" |
| fix | specific enough to apply without design work |

Only findings that can be pointed at in code or reproduced. Say plainly when an area is clean. Fixes are a second pass,
one worker per file group so merges stay clean; after it, rerun the runtime checks and the new `Hunt` tests.

## Known leads (start here, these are real)

1. **Invalid AABB (fixed 15 Dec, commits 4186431 and 0e9286a).** The stash ink circle took `Mathf.Sqrt` of
   `Mathf.Sin(Mathf.PI)`, which is a tiny negative float, and gave a NaN ribbon width (`StashSig.cs`, `FillCircle`).
   `FxMeshGuard` in `VFX/FxStage.cs` now drops a code-drawn effect mesh with a non-finite vertex and logs one named
   error. Still to do: read the other custom mesh graphics (about 18) for the same class of bug, which the fixer did
   not do line by line, and treat any `[FxMeshGuard]` line in a log as a finding.
2. **Boss hit sound (test fixed 15 Dec, commit 132bad9).** The hook was fine; the soak fight ended before the boss
   struck. The test now waits for a hit, but it asserts only `HeroHurt` or `ShieldBlock`, not `BossHit`. Check that the
   boss hit sound itself is asked for when an attack lands, light, normal and heavy.
3. **Telegraph and hit disagree.** In `_run/p9g/shots/p9_b1_strike_after.png` the Colossus fist lands on Sola (x 740)
   while the brackets, label and chip name Thorne (x 540). Check every boss: marker, travelling body, impact and the
   damage number must use the same slot.
4. **Failed swap shake is never called.** `BoardFx.SwapFail` exists; the judges found no caller. Find where a refused
   swap is decided (`HeroesGame.Input.cs`, the new `SwapRefused` event) and whether the shake and its sound play.
5. **Stale card effects.** Judges saw a blue ellipse under Mirel's card after Quickstep ended, and a second pale copy of
   the boss name bar during Eclipse. Both were "fixed" unseen. Look for effect objects parented to cards or the boss bar
   that are not cleared when the cutscene ends.
6. **Music state (changed 15 Dec, commit 132bad9).** Music now follows the screen: `HeroesApp.ShowOnly` asks for the
   menu track, `FightHostAdapter.StartFight` for the fight track, and the Lab stand-in fight keeps the menu track. None
   of it has been heard. Check every screen change, the mega loop starting and ending, and a fight started any other
   way than through the adapter (it would get no fight music).
7. **Tutorial and saved state.** The tutorial fight records a best score and results like a normal Colossus fight, and
   its first-run flag lives in PlayerPrefs. Check a first launch with existing saves, a launch after "Reset first run",
   and that Fight Launcher fights never trigger it.

## Order and cost

Read-only review first (cheap, parallel, no Unity), then the runtime tests (one Unity at a time), then fixes.

| Step | Agents | Model | Needs Unity | Rough size |
|---|---|---|---|---|
| 1. Code review, areas A1, A2, B, C+D, E, F, G+H | 7 in parallel | Opus (judgment: is this a real bug) | no | 1 to 3 hours each of agent time |
| 2. Write the five `Hunt` tests | 1 or 2 | Sonnet (the spec below is complete) | fxcheck only | small |
| 3. Run everything, collect failures | 1 | Sonnet | yes | 30 to 40 minutes of Unity |
| 4. Triage: merge the review tables and test failures into one ranked list | 1 | Opus | no | small |
| 5. Fix, one worker per file group | up to 8 in parallel | Sonnet for fixes the table spells out, Opus for the AABB class of bug | fxcheck only | medium |
| 6. Rerun step 3 | 1 | Sonnet | yes | 30 to 40 minutes |

The repo has a runner for the API credit: `python Tools/sdk-runner/run.py` (see its README). It gives each task its own
worktree and branch `sdk/<task>`, refuses edits to `Logic/`, `.meta` and asset files, and never launches Unity. New
tasks go in `Tools/sdk-runner/tasks.py`; the batch `review9` there is an older, narrower version of step 1. On 14 Dec
every task failed with "Invalid API key", so check the key in `HEROES_SDK_KEY` first with `run.py run smoke`.

## Ready briefs

Each brief stands alone. Give every agent this header first:

> You are an unattended reviewer on the Heroes Unity project: the owner's own match-3 hero boss fight, ported from one
> HTML file to Unity 6000.3.6f1, repo `C:/Users/pvpro/Documents/heroes-unity`. Nobody will answer questions. Read
> `AGENTS.md`, then `docs/bug-hunt-spec.md` whole: "What to look for" applies to you, "Known leads" may sit in your
> area, "Hand back" is your output format. Never edit `Assets/Heroes/Logic/`, never write `.meta` or asset files, never
> launch Unity, never push, stash, reset or switch branches. Write only your one output file and commit it by path.
> Baseline for "what changed": `git diff 3d548d1 HEAD -- <your paths>`; read the code around each change. Report only
> what you can point at in code, with a concrete way to trigger it and a fix another worker can apply without design
> work. Say plainly when something is clean.

**A1. Abilities, first half.** Paths: `Assets/Heroes/Presentation/Abilities/` files Nuke, NukeSig, HealX, HealXSig,
Shield, ShieldSig, Frenzy, FrenzySig, Ban, BanSig, Burn, BurnSig, Siphon, SiphonSig, Rally, RallySig, and their tuning
classes. Output `docs/hunt/A1-abilities.md`. Extra checks: every `Graphics.Blit`, `RenderTexture.GetTemporary`, `new
Texture2D`, `new Mesh` and `new Material` has a matching release or a cache keyed by sprite; every effect made at the
impact ends on its own when the Fast effects cutscene stops 0.45 s after the hit; lasting states (Rush rim, ban veil,
shield frames, burn flames) are removed when the rules state ends and when a new fight starts; nothing divides by a
duration, distance or count that can be zero; the cutscene hit time and length match the Locked values in
`docs/designer-guide.md`; the kind works for a hero with no plates.

**A2. Abilities, second half.** Same as A1 for Stun, StunSig, Hex, HexSig, Nukex, NukexSig, Convert, ConvertSig, Stash,
StashSig, Revive, ReviveSig, Forge, ForgeSig, Lastx, LastxSig, SelfShield, SelfShieldSig, plus `KindsBKit.cs`,
`RareKit.cs`, `Cutscene.cs`, `CutinBeat.cs`. Output `docs/hunt/A2-abilities.md`. Known lead 1 started in StunSig and
StashSig. Extra: Stash holds a gem across moves, so check the held gem's display against the rules state on pause,
restart and fight end; Convert and Nukex walk the board, so check an empty colour and a board mid-cascade; Revive with
nobody down; SelfShield's guard links with Orrin in slot 0 and slot 4.

**B. Bosses.** Paths: `Assets/Heroes/Presentation/Boss/`, the boss tuning classes. Output `docs/hunt/B-bosses.md`.
Known lead 3. Extra: for each boss and each attack kind, follow the target from the rules event to the marker, the
travelling body, the impact and the number; attack objects are cleared on break, mega break, boss death, the next-boss
transition and restart; the code-body fallback still works with no art; the guard bend with a downed guard; the hex
overlay ends with the hex; boss flash lengths.

**C+D. Board, director, numbers, kit.** Paths: `BoardFx.cs`, `BoardLook.cs`, `BoardLookGems.cs`, `HeroesFx.cs`,
`DamageNumbers.cs`, `Assets/Heroes/VFX/`. Output `docs/hunt/CD-board-director.md`. Known leads 2 and 4. Extra: gem
tweens never change what the rules resolved or how long input is gated; hit-stop takes the longest remaining and never
adds; the flash cap of 3 per second; number stacks and chips are capped on a 10-chain; pooled objects are reset before
reuse; `ResetFight` clears everything a previous fight left, including audio and holds.

**E. HUD, input, flow, menus.** Paths: `HeroesGame.cs`, `HeroesGame.Hud.cs`, `HeroesGame.Input.cs`,
`HeroesGame.Flow.cs`, `HeroesFeel.cs`, `HeroesApp.cs`, `Screens/` (not Tutorial files), `Settings/`. Output
`docs/hunt/E-hud-menus.md`. Extra: every path between screens (boss select, team pick, fight, pause, restart, change
team, results, daily, Lab from boss select and from pause, boss info) leaves no tween running, no input gate set and no
stand-in fight alive; menus touch the fight only through `IFightHost`; saved choices survive; card pulse, ready rim, hp
lag and bar flash never hide names or numbers and stop when the fight ends; results count-up runs once.

**F. Sound.** Paths: `Presentation/Audio/`, `Tuning/AudioTuning.cs`, every `HeroesAudio.` call site (`grep -rn
"HeroesAudio\." Assets/Heroes`), `Tests/EditMode/AudioTests.cs`, `Tests/PlayMode/AudioSoak.cs`, `docs/audio.md`. Output
`docs/hunt/F-sound.md`. Known leads 2 and 6. Extra: every call site fires once per event and never per frame or per
gem; the voice and same-sound limits hold; Sound off and volume 0 make nothing play and build nothing costly; clips are
built once, off the main thread or spread over frames, and the first cast does not hitch; pause silences fight sounds
and resume does not replay them; the director survives scene reload without doubling; the listener it adds does not
clash with a scene listener; music loops have no seam and stop with their setting.

**G+H. Tutorial, tuning, editor.** Paths: `Screens/Tutorial*.cs`, `Tuning/TutorialTuning.cs`, the tutorial hooks (`git
log --grep -i tutorial`), `Tests/PlayMode/TutorialShots.cs`, `Tuning/TuningAsset.cs`, `Editor/TuningMenu.cs`,
`Tests/EditMode/TuningTests.cs`. Output `docs/hunt/GH-tutorial-tuning.md`. Known lead 7. Extra: the input gate is
always cleared (skip, finish, fight end, restart, pause then change team, a step that times out); the dim and pointers
follow the layout on other aspect ratios; a step whose subject is missing (break meter setting off, a downed hero) is
skipped cleanly; hints fire once each and never during a cutscene; `TutorialGate` keeps it off in batchmode and tests;
`ResetAllToCodeDefaults` keeps GUIDs and touches only `Resources/Tuning`.

**Test writer (step 2).** Model Sonnet. Write the five tests of "Runtime checks" as
`Assets/Heroes/Tests/PlayMode/HuntLeak.cs`, `HuntInterrupt.cs`, `HuntTeams.cs`, `HuntSettings.cs`, `HuntTutorial.cs`,
category `Hunt`, reusing the helpers and bot in `Part9Soak.cs` and `TutorialShots.cs`. A test fails on any exception,
`LogType.Error` or `Assert` log, including the Invalid AABB one. Done when `sh Tools/fxcheck/check.sh` prints `fxcheck
OK`. These tests are expected to fail where the game has a bug: do not weaken them to pass.

**Runner (step 3).** Model Sonnet, the only agent that launches Unity. Run the commands under "Runtime checks", plus
`-testCategory "Hunt"`, plus the two soak categories three times in a row. Report every failure with the test name, the
first error line and the log file; fix nothing.

## Rules for the agents

From `AGENTS.md`: never edit `Assets/Heroes/Logic/`; never hand-write `.meta` files or asset YAML; never use
`Time.timeScale`; never push, stash, reset or switch branches; stage files by path; plain words with no em dashes.
Editor Play mode is the only target.
