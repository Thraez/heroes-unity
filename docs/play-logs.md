# Play logs

Every real fight saves one file, so a later session can read how the owner plays and with which settings. Files stay on
the device. Nothing is uploaded, and nothing personal goes in beyond what the game knows (no paths, no device name).

## Where

- Editor: `<project>/_run/playlogs/` (`_run/` is git-ignored, so logs are never committed).
- Windows and Android builds: `Application.persistentDataPath/playlogs/`.
- One file per fight, `yyyyMMdd-HHmmss-fff-<seed>.jsonl`. A run of bosses is one fight, so one file. The oldest files go
  once there are 500.

Setting: **Save play logs** in Settings, on by default. Logs are off in batchmode and under tests unless a test sets
`PlayLog.Force` (and then `PlayLog.FolderOverride` to a temp folder). The Lab's stand-in fight is never logged.

Pulling the folder from a phone. The APK writes to the app's external files folder, which adb can read without a
debuggable build (`run-as` fails with "package not debuggable"). From Git Bash, stop it rewriting the phone path:

```
export MSYS_NO_PATHCONV=1
adb shell ls /sdcard/Android/data/com.thraez.heroes/files/playlogs
adb pull /sdcard/Android/data/com.thraez.heroes/files/playlogs _run/playlogs-phone
```

Script reloads: Unity reloads scripts when a file changes on disk, and a reload wipes the log's state. While the Editor is
playing, `Editor/PlayReloadLock.cs` holds reloads back until play stops, so other sessions' commits no longer cut a run's
log short. If a reload happens anyway, the log writes a `reload` note and closes with the reason `reload`. Any other error
while writing stops that fight's log with one warning in the console, never silently.

There is no Share button yet: Android sharing needs a file
provider and is more than a few lines.

## Format

JSON Lines: one object per line, the kind in `k`. Lines are buffered and written when each move settles, so a crash or a
quit loses at most the move in play. A file with no `end` line was cut off.

- `head`: local time and UTC, `kind` (single, run, daily, tutorial, launcher), `version`, `commit` (Editor only),
  `platform`, `screen`, `dt` (the rules step), `options` (seed, team, boss list, lab switches, contracts, level, rank, every
  Lab ability pick with its full numbers, piece powers: all a replay needs), `bosses` by name, `labOn`, `team` (slot,
  colour, name, rarity, health, attack, bar size, ability, power), and `settings`, every setting key with its value.
- `act`: a player action as it reaches the rules. `kind` is swap, places (Swap places), fire (tap to fire), stash, boost or
  cheat (a test button). `step` is the count of rules steps before it, `ok` whether the rules took it. Swaps add
  `board` (25 colour digits, before the move), `sg`/`ice`/`hpc` when set, the colours `ca`/`cb`, `heroPiece`, `special`,
  `quick` (during Quickstep), `held` (waited for a boss hit), `preview` (the swap preview was on), `press` (seconds the
  finger was down) and `sinceLast` (seconds since the last move settled).
- `ev`: every rules event, as the rules wrote it (`t` is the event: match, chain, bosshit, hurt, bossatk, special for a
  cast, megabreak, megafizz, break, rage, down, revive, ramp, marks, rootgrow, nextboss, over and the rest).
- `move`: when the board is still again. Damage dealt, boss health, timer and next attack, mega progress or squares left,
  daze meter, `angry`, links and longest chain, the match groups, gems per colour (`own`), blasts, casts, combo pot, and for
  each hero health, shield and charge with their change, damage dealt, queued, wounded and down. `rng` and `board` let a
  replay find the first move that parts ways.
- `note`: player intent outside the rules: pause, resume, settings, lab, team, bossSelect, restart, away (the app lost
  focus).
- `end`: `reason` (won, lost, quit, restart, left, reload), moves, seconds, stars, score, damage, best hit, longest chain, breaks,
  megas landed, fizzled, broken and countered, Quickstep and Swap places counts, refused swaps, pauses, `cheated`, and each
  hero's health, falls, when and to what attack they fell, damage dealt and casts.

## Reading them

```
python Tools/playlogs/summary.py              # _run/playlogs
python Tools/playlogs/summary.py some/folder
```

Prints per fight and overall: switches, win rate, moves per boss, seconds between moves, chain lengths, hero piece,
Quickstep and Swap places use, megas broken and countered, heroes fallen.

## Replay

`Heroes.Logic.PlayReplay.Load(path)` then `PlayReplay.Run(data)` rebuilds the fight from the header and plays every action
in at its step. A log from the same build ends the same way (`Matches`). After a rules or data change an old log may part
ways; `FirstDiff` names the move. Test buttons are not rules, so pass a `cheat` callback (`FightCheats.Apply`) or treat a
log with `cheated` as not replayable. `Tests/EditMode/PlayLogTests.cs` records a bot fight and replays it.
