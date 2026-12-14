# Bug hunt spec: everything built on 14 and 15 Dec

For a bug hunt run by agents. It lists what to test, how, and what to hand back. Run it after part 10, sound and the
tutorial have landed on `main` (see `State.md`), so the code stands still while it is read.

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

## Rules for the agents

From `AGENTS.md`: never edit `Assets/Heroes/Logic/`; never hand-write `.meta` files or asset YAML; never use
`Time.timeScale`; never push, stash, reset or switch branches; stage files by path; plain words with no em dashes.
Editor Play mode is the only target.
