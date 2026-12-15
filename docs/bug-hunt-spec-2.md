# Bug hunt spec 2: what was built on the night of 15 Dec

For a read-only bug hunt by agents. `docs/bug-hunt-spec.md` is the first spec; its sections "What to look for" and
"Hand back" apply here unchanged, so this file only lists the new scope, the leads and the briefs.

## Why

About 250 commits landed in one night from workers that could not run Unity. The tests pass (EditMode 153, PlayMode
165) and the looks were judged from screenshots. Nobody has read the new code for correctness, nobody has played it by
hand, and the rules changed in several places for the first time since the port.

Baseline: `git diff --stat b5d5877 HEAD -- Assets/Heroes`. Unlike the first hunt, `Assets/Heroes/Logic/` is in scope
for reading: Unity leads the rules now. Reviewers still never edit it.

A polish round is still landing on `Presentation/Boss/`, `HeroStage.cs`, `Presentation/Abilities/`, `BoardLook.cs` and
the Rime frost rules. Run areas 4 and 6 after it lands, or have those reviewers pull `main` first.

## Areas, most valuable first

| Area | Files | What is new |
|---|---|---|
| 1. Rules changes | `Logic/Rules.cs`, `Logic/Data.cs`, `Logic/Game.cs`, `Logic/Bots/`, `Tests/EditMode/` | rules round 1, five new ability kinds (feed, shatter, wash, temper, rekindle), Riptide cap, the Colossus target window (`TopDealer`, `BossTarget` with `atHit`), Rime frost cells picked at plan time |
| 2. Hero pieces mode | `Logic/HeroPieces.cs`, `Presentation/HeroesGame.Pieces.cs`, `HeroPieceFx.cs`, the `heropieces` Lab switch | a whole second way to play: hero pieces on the board, queued to respawn, cast by falling or matching, team-up side by side |
| 3. Fight screen B | `Presentation/HeroStage.cs`, `BossPlate.cs`, `HeroesGame.Hud.cs`, `FightLayout`, `Tuning/HeroStageTuning.cs` | heroes on a stage, new HUD, charge segments, Rush box, downed and silenced states, breathing |
| 4. Bosses and telegraphs | `Presentation/Boss/*.cs`, `BossStage.cs`, `BossView.cs` | Cinder Swarm rebuilt, row lock rims, `TargetJump`, `ClipFade` mesh effect, frost cell outline |
| 5. Menus and settings | `Presentation/Screens/*.cs`, `Settings/*.cs`, `Tuning/MenuTuning.cs`, `UiArt.cs` | painted UI kit, new team pick, results, boss info, `SettingText`, Lab rows |
| 6. Effects, feel, new abilities' effects | `Presentation/Abilities/Feed*.cs`, `Shatter*.cs`, wash, temper, rekindle, `BoardFx.cs`, `BoardLook.cs`, `HeroesFx.cs`, `DamageNumbers.cs`, `VFX/FxArt.cs` | `HeroesFx.HoldFx`, swap overshoot, sparks, painted VFX textures with code fallbacks |
| 7. Editor, art pipeline, tests | `Editor/ArtInbox.cs`, `ArtPostprocessor.cs`, `AbilitySetsMenu.cs`, `BalanceMenu.cs`, `Tools/hero-art/`, `Tests/PlayMode/PlayModeSetup.cs` | ability set switch, fingerprints, the MCP plugin log filter |

## What to look for, beyond the first spec

1. **Rules that disagree with their own text or warning.** Every ability text, cast note and boss telegraph must name
   what the rules then do. One such bug was real: the Colossus warning counted a move the hit no longer counted.
2. **Determinism.** Anything in `Logic/` that reads a clock, `UnityEngine.Random`, dictionary order or float math that
   differs from `JsMath`. Same seed and same moves must give the same fight; the fingerprint tests only cover five bot
   fights with hero pieces off.
3. **State that a new field forgot.** Each new rules field (planned frost cells, queued hero pieces, shield, temper and
   rekindle state, the damage history window) must be copied by clone or snapshot code, reset on a new fight, and
   handled by the bots' look-ahead. A field missing from a copy gives bots and previews a different game.
4. **Old and new ability sets.** `AbilitySetsMenu.UseNew` and `UseOld` swap kinds on the data assets. Check both sets
   run, that a save or tutorial made under one set survives the other, and that old kinds still have effects.
5. **Hero pieces with everything else.** Boss board attacks (frost, embers, bans, converts, shatter, wash) on a cell
   holding a hero piece; a hero piece in a match of 4 or 5; the respawn queue when the hero is downed, silenced or
   revived; a board with no legal move; the mode switched while a fight runs.
6. **Effects that read a destroyed object.** Two such crashes were found by soak tests (a late Rime callback on a
   destroyed boss body, the results screen measuring hidden text). Look for delayed callbacks, coroutines and tweens
   in the new boss, stage and screen code that run after the fight or screen is gone.
7. **Hand-set coordinates.** Figures shrank twice during the night. Flag effect code that still uses literal screen
   positions where `HeroesFx.Card`, `CardHead`, `CardFeet`, `FigureGlow` or `FightLayout` exist.
8. **The test filter.** `PlayModeSetup.cs` marks the Unity-MCP plugin's connection error as expected. Check it cannot
   swallow one of our own errors, and say whether the race its author named (a log landing as a test ends) is real.

## Known leads (start here)

1. **Burn can move the Colossus target inside one step** (`Rules.cs`, `Tick`, the burn ticks run after the history
   shifts and before the attack). The warning can then name the wrong hero with no frame to correct it.
2. **Swap and match resolve in the same frame** (`Rules.cs` sets `T = 0` on a swap). The feel worker says the matching
   gem pops before its slide shows. Is that a display bug to fix in `BoardFx` or a rules timing question?
3. **Rime frost cells are now stored at plan time.** What happens when a stored cell is matched, converted, banned or
   holds a hero piece before the hit, and when the boss is stunned or dies in between.
4. **Riptide cap.** `Data.RiptideCap = 8`, `RulesTuning.riptideCap`, 0 means no cap. The ability text still says "for
   every Tide gem on the board". Check the cast note, the preview and the bots all use the capped count.
5. **A struck hero turned white or pink on hits** through several rounds of fixes. Several code paths tint or cover a
   figure (`HeroStage`, `HeroesFx`, `BossView`, each boss file, the figure shader's flash). Find any left that can
   stack to a full cover.
6. **The lock named one hero and the hit landed on another** in a showcase capture (`Tests/PlayMode/ShowcaseColossus.cs`
   plans the mega with a fixed target, then a swap changes the top dealer). Judged a test artifact. Confirm no real
   fight can do the same without the jump line showing.
7. **Balance numbers that smell like bugs.** A careful bot wins 91 to 100% of fights; Ione's team wins 32% where Orrin's
   and Sola's win 15% (`docs/balance-report-15dec.md`). Check whether a rules bug explains either before anyone tunes.
8. **Wildfire and a hero that dies from the hit.** The Cinder worker was unsure whether `Standing()` still sees the
   pre-hit hp when the per-hero impacts are built; a hero killed by the hit might get no impact.
9. **`ClipFade`** rebuilds a 24 x 24 vertex grid every frame for the Wildfire vortex. Check cost, and that it is
   removed with the attack.
10. **Never heard.** No sound was listened to all night. Check each new event (hero pieces, new abilities, target jump,
    frost outline, swap refuse buzz) asks for a sound once, and none plays with Sound off.

## Runtime checks

As in the first spec, with today's categories. One Unity instance at a time.

```
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/hunt2-edit.xml" -logFile "$P/_run/hunt2-edit.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testResults "$P/_run/hunt2-play.xml" -logFile "$P/_run/hunt2-play.log"
```

Do not run `HeroesDataMenu.BuildAll`: it writes `MenuTuning.asset`, which is unwanted.

Tests worth adding (category `Hunt2`):

- **Seed replay.** For each boss and both ability sets, with hero pieces off and on: play a bot fight, record every
  move, replay the moves on a fresh game with the same seed, and compare a hash of the rules state after each move.
- **Clone equals original.** After each move of a bot fight, clone the rules state the way the bots do, apply the same
  next move to both, compare the hashes.
- **Hero pieces soak.** Twenty bot fights with the mode on, all four bosses, both ability sets; no exception, the
  board never ends with no legal move and no reshuffle, each hero's piece count stays within its limit.
- **Interrupts on the new screens.** Pause, Restart and Change team during each Cinder attack, during a target jump,
  during a frost warning, and with the results screen about to show; no exception and no leftover effect objects two
  seconds later.
- **Text matches rules.** For every ability kind in both sets, cast it on a prepared board and assert the number in
  the cast note equals the damage, heal or count the rules applied.

## Ready briefs

Header for every agent: the one in `docs/bug-hunt-spec.md`, "Ready briefs", with two changes. The baseline is
`git diff b5d5877 HEAD -- <your paths>`. `Assets/Heroes/Logic/` may be read and reported on, and still never edited.
Each agent writes one file, `docs/hunt2/<number>-<name>.md`, in the first spec's table format.

- **1. Rules.** Paths and leads 1, 3, 4, 6, 7 above; checks 1 to 4. Read every changed branch of `Rules.cs` against
  its EditMode test and the ability text in the data assets. Output `docs/hunt2/1-rules.md`.
- **2. Hero pieces.** Area 2, check 5, and `docs/hero-piece-mode-built.md` for what was meant. Output
  `docs/hunt2/2-hero-pieces.md`.
- **3. Fight screen.** Area 3, lead 5, checks 6 and 7; teams of 1 to 5, a downed hero in slot 0 and slot 4.
  Output `docs/hunt2/3-fight-screen.md`.
- **4. Bosses.** Area 4, leads 5, 8, 9, checks 6 and 7; follow each attack's target from the rules event to marker,
  travelling body, impact and number. Output `docs/hunt2/4-bosses.md`.
- **5. Menus.** Area 5, check 6; every screen change, back button and modal, a first launch, a loss, a daily run of
  three. Output `docs/hunt2/5-menus.md`.
- **6. Effects and feel.** Area 6, lead 2, lead 10; `HoldFx` must never stack with or outlast the other holds, and
  must be off under Reduced motion and Fast effects. Output `docs/hunt2/6-effects.md`.
- **7. Editor and tests.** Area 7, check 8; `ArtInbox.Process` on a bad file, a missing slot, a file replaced twice.
  Output `docs/hunt2/7-editor.md`.

Areas 1 and 2 are the ones I would pay for first: they are rules, they are new, and screenshots cannot show their bugs.
