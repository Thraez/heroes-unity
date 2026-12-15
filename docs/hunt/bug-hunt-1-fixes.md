# Bug hunt 1: what was fixed

The report (`bug-report.md`, read at commit `b5d5877`) against the code on 15 Dec, branch
`claude/bug-hunt-1-fixes-5fbde3`. Two earlier commits on `main`, `6b8668f` and `7767bf4`, had already fixed about half
of it. Each row was checked by reading today's code, not the commit message.

Nothing here was run in Unity. The only check is `Tools/fxcheck/check.sh`, which compiles every assembly and prints
`fxcheck OK` at the branch tip. The two new tests were never run.

## Confirmed bugs

| # | Finding | Status | Where today | Commit | Needs a Unity run |
|---|---|---|---|---|---|
| 1 | Menu music over the fight after Change team, Back | fixed | `HeroesApp.Resume` | `6b8668f`, then `9adad7a` | Hunt test `PlainResumeKeepsTheMegaLoop` (new) and `BackToTheFightBringsTheFightMusicBack` |
| 2 | Guarded strike drawn on the wrong card | fixed | `CinderSwarm.Strike`, `RimeWarden.Lance` and `Whiteout`, `VeilTyrant.Judgment` and `Verdict`, `BossView.HitSlot` | `7767bf4`, then `91e9f65` | Look at a guarded Void Verdict: chain and flash on the guard, padlock on the marked hero |
| 3 | Stepper steps from an old value after Reset | already fixed | `UiStepperRow.Current`, `UiParts.StepperRow` | `6b8668f` | no, EditMode test exists |
| 4 | Shake jitters behind the pause menu | already fixed | `FxStage.UpdateCamera` | `7767bf4` | no, Hunt test exists |
| 5 | Restart during a wind-up carries the attack over | already fixed | `HeroesFx.ResetFight` | `7767bf4` | no, Hunt test exists |
| 5a | `BossStage.Reset` keeps the beat, guard plan and marker | already fixed | `BossStage.Reset` | `7767bf4` | no |
| 5b | `StartWith` keeps the cast note, toast and input gate | already fixed | `HeroesGame.StartWith` | `6b8668f` | no, Hunt test exists |
| 6 | Stand-in fight treated as a real fight | already fixed | `HeroesApp.DropStandIn`, called from `CloseLab` | `6b8668f` | no, Hunt test exists |
| 7 | Burn tick numbers go stale | already fixed | `BurnSig` `Blaze.Tick` | `7767bf4` | no |
| 8 | Particle budget passed when several start in one frame | already fixed | `FxStage.Track` | `7767bf4` | no, Hunt test exists |
| 9 | Launcher fights write bests and feats | already fixed | `ResultsScreen.Tally`, `HeroesApp.saveResults` | `6b8668f` | no, EditMode tests exist |
| 10 | Colossus sweep craters downed heroes | fixed | `Colossus.Sweep` | `445b0f3` | Look at a sweep with one hero down, and one that fells a hero |
| 11 | Broken mega still shows the warning crack | fixed | `Colossus.Telegraph` | `445b0f3` | Look at a broken Hollow Crush on its turn |
| 12 | Ghost bars drain in 1 s | already fixed | `Shown.DrainGhosts`, `Shown.GhostDrainTime` | `7767bf4` | no, EditMode test exists |
| 13 | Riptide spray bobs through hit-stop and pause | fixed | `NukexSig` wave `Show` | `02f0ed1` | Compiled only, no test. Look at Undertow's wave while paused |
| 14 | `speeds` table grows all session | fixed | `FxStage.Update`, `FxStage.Clear` | `880bc42` | Hunt test `SpeedTableDropsDeadSystems` (new) |
| 15 | Crack glow tied to the second mote | fixed | `BoardFx`, shell crack case | `05ef461` | Compiled only, no test |
| 16 | Rekindle makes one particle at count 0 | fixed | `ReviveSig.Scaled` | `1956bbb` | Hunt test `ScaledKeepsACountOfZero` (new) |
| 17 | Crashes with no FxStage | fixed | `BoardFx.MatchBasic`, `BoardFx.BlastBasic`, `DamageNumbers.AddTotal` | `05ef461` | Compiled only, no test. The EditMode run covers it if any test plays a match with no stage |

Counts: 9 fixed, 10 already fixed.

Where a fix differs from the report:

- **1.** The earlier fix asked for the fight loop on every Resume. A plain pause and resume during a mega warning then
  swapped the mega loop for the fight loop, because `BossStage.UpdateMega` asks for the mega loop only once. `Resume`
  now acts only when the menu loop is the one asked for, as the report wrote it. It also picks the mega loop when the
  boss's planned attack is an unbroken mega, so Change team and Back during a warning ends on the right loop.
- **2.** Rime Warden and the rebuilt Cinder Swarm were already right. Veil Tyrant's Judgment was right too, but Void
  Verdict was not: `Rules.StrikeHero` sends a mega strike to a guard, and Verdict drew everything on the marked card.
  The silence stays on the marked hero, because that is who the rules silence. Rime's Slash cannot be guarded.
- **10.** The report tests `Hp <= 0`. The rules have already taken the damage when the attack is drawn, so that would
  also skip a hero this sweep fells. The loop tests the shown bar instead (`fx.shown.hp`), which still holds the value
  from before the attack. The hit stop and shake were tied to slot 0; they now go with the first card that is hit.
- **14.** `Clear` now takes cut systems off the list at once instead of waiting for Unity to null them.

## Suspicions not checked

The task brief says eight items. The report has seven bullets that hold twelve separate claims.

| Claim | Status | Reason or commit |
|---|---|---|
| Results never show if a menu is open when the delay ends (`HeroesApp.Update`) | rejected | No menu can open then: pause and boss info both need a game that is not over, and a held fight cannot end |
| Sound off during pause, voices play again on resume | fixed | `e12459f`, `HeroesAudio.Tick` |
| Fast effects cut-off counts paused time | fixed | `e12459f`, same place |
| Frenzy and Forge rims run on `RealDt`, not frozen by pause | rejected | `FxStage.Update` ticks the clock with 0 while paused, so `RealDt` is 0 too |
| Frenzy rim follows Forge's Rush | fixed | `9da5070`, `FrenzySig` `Rim.Tick` |
| `StashSig.Pocket` on an in-place restart | rejected | `FxStage.Clear` destroys its item, and `StartPocket` and `PocketShowing` both cope with the stale reference |
| `Feathered` leaks on error paths (Stash, Convert, HealX) | rejected | Convert and HealX release in `finally`. Stash is the same code as Nukex, which the report itself rejected: the catch is never reached |
| Reduced motion does not gate `FxClock.Slow` | fixed | `c1f9be2`, `Cutscene` |
| Rares are never reset | rejected | `RareKit.Tick` resolves each slot by hero name every frame and null-checks its images; only a glow fade carries over |
| `DamageNumbers.Reset` keeps `totalHits` | already fixed | `7767bf4`, EditMode test exists |
| `StunTuning` dead fields | fixed | `6e324a7`, tooltips only: `orbitRadiusX`, `orbitRadiusY`, `orbitDelay`, `orbitIn` |
| `ShieldTuning.barkDark` dead field | fixed | `6e324a7`, tooltips only: `barkDark`, and `afterThick` found beside it |

Counts: 6 fixed, 5 rejected, 1 already fixed.

Three of these change what the player sees or hears and have no test. They need a look in Unity:

- `c1f9be2`: a cutscene with Reduced motion on. Effect items in the 0.45 to 0.9 s wind-up window now run at full speed
  instead of half, so check nothing arrives before its hit.
- `9da5070`: cast Sunforge during a Quickstep Rush. One rim should be left, the forge one.
- `e12459f`: turn Sound off in the pause menu and resume (no fight sound should restart), and with Fast effects on,
  pause for a few seconds mid-cutscene and resume (the cast sound should carry on, not cut at once).

## Tests

Three new PlayMode tests in category `Hunt`, added to the existing files because a new file needs a `.meta` that only
Unity may write: `PlainResumeKeepsTheMegaLoop` (HuntMenusFlow.cs), `SpeedTableDropsDeadSystems` and
`ScaledKeepsACountOfZero` (HuntEffects.cs). None has been run. Findings 2 (Verdict), 10, 11, 13, 15 and 17 have no
test: each needs a boss attack or a cutscene on screen, and a test written blind for those is more likely to be wrong
than the one-line fix it guards.

## Outside the report

- `7f92fac` fixes the same `Scaled()` helper as finding 16 in five more files (Burn, Hex, Nuke, Stash, Stun). It is its
  own commit so it can be dropped. Every caller loops up to the count, so a count of 0 divides by nothing.

## Left open

- `BoardFx` called `S.Shake` with no stage check in four more places (shell dent and crack, spike boom, ember boom).
  Fixed after polish round 5 landed: all four sit under `BoardFx.Piece`, which now returns early with no stage.
- `HeroStage.cs` read `Time.deltaTime` and `Time.time`. Fixed after round 5. An earlier version of this note said
  they move during pause; that was wrong. `HeroesGame.Update` returns early while paused, so the HUD is not redrawn.
  The one visible fault was the breath jumping to a new phase on resume. It now runs on `hudClock`; the down pose, hit
  age and charge sweep use `FxClock.RealDt`. Compiled only: look at a hit reaction and a charge fill once in Unity.
- Known lead 1 (division by a tuning value of 0) was only partly guarded in `7767bf4` and was not rechecked here.
  Known lead 2 (BossHit sound) is still unchecked.
- The dead tuning fields the report listed over its cap (`ForgeTuning.rainCount` and the rest) were not touched.
- No suspected rules bug came up. Nothing in `Assets/Heroes/Logic/` was changed.
