# Agent rules for heroes-unity

Read `README.md` for the layout and `State.md` for what is open. These rules are for coding agents (Claude, Codex) and
anyone scripting the project.

## Never

- Edit anything in `C:/Users/pvpro/Documents/lane-game-vfx`: it is the HTML source, read only, owned by other work.
- Push, `git add -A`, stash, reset or switch branches. Stage files by path; other sessions may share this checkout.
- Hand-write `.meta` files or asset YAML. Unity writes them on import, and invented GUIDs collide.
- Use `Time.timeScale`, or hold the rules anywhere except the cutscene hold. Effects hold what is shown
  (`HeroesFx.Hold*`). The one exception matches the HTML game: `HeroesFx.HoldRules` skips whole fixed 1/60 rules steps
  for the full-mode lead-in (0.9 s) and after-hit beat (0.3 s), off with Fast effects. The user asked for it on 13 Dec:
  "unity should work the same way and be able to toggle the same settings".

## Do

- Treat Unity as the source of truth for the rules. The owner decided on 15 Dec: "Yes, Unity leads". `Assets/Heroes/Logic/`
  began as a line-by-line port of `heroes.html` and may now change on its own. A rules change is still a design
  change: do it on purpose, one change per commit, with an EditMode test for the new behaviour. When it breaks
  `Tests/EditMode/ParityTests.cs`, re-record that recording from Unity or retire it in the same commit and say which.
  Plain numbers still go through the data assets (`Data/Heroes`, `Data/Bosses`), not code.
- Run `sh Tools/fxcheck/check.sh` after any change to `Presentation/` or `VFX/`; it must print `fxcheck OK`. Then run
  Unity in batchmode for the real check (shaders, tests, asset references). Only one Unity instance can open the
  project, so close the Editor first and tell any other session working here.
- Check visual work by screenshot, not by reading code: PlayMode categories `Menus` and `Showcase` write PNGs into
  `_run/fx/`. Look at them.
- Put player-facing settings in `HeroesSettings` (with label, help text and group), read them through
  `SettingsStore.I`, and keep the short Settings panel short: only favourites and the Settings group.
- Talk to the fight only through `IFightHost` from the menus; `HeroesApp` never touches `HeroesGame` directly.
- Keep runtime copies of ScriptableObjects you write to at play time (`Instantiate`), so Play mode never changes an asset
  on disk.
- Android is part of the project since 15 Dec (the owner's word: "Install it"). `Heroes.Editor.HeroesAndroidBuild.Apk`
  writes `Builds/HeroesAndroid/Heroes.apk`, a debug-signed APK for testing on a phone.
- Write prose (docs, commits, in-game text) in plain words with no em dashes.

## Commands

From Git Bash in the repo:

```
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/edit.xml" -logFile "$P/_run/edit.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory Menus -testResults "$P/_run/menus.xml" -logFile "$P/_run/menus.log"
"$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/build.log"
```

Grep the log for `error CS` and `Shader error` after every run; a batchmode run can exit 0 with compile errors.

## Ownership

- `Presentation/HeroesFx.cs`, `Cutscene.cs`, `Abilities/`, `Boss/`, `Board*.cs`, `DamageNumbers.cs`, `VFX/`: effects.
- `Presentation/HeroesGame*.cs`, `Screens/`, `Settings/`, `Data/`, `Editor/ArtInbox.cs`: game flow, HUD, input, menus,
  data.
When two pieces of work run at once, split by these lines and say before editing the other side's files.
