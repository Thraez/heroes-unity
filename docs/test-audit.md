# Test audit, 15 Dec 2026

| | Tests before | Tests after | Seconds before | Seconds after | Shots before | Shots after |
|---|---|---|---|---|---|---|
| EditMode | 55 | 53 | 16 | 16 | 0 | 0 |
| PlayMode, each test once | 182 | 132 | 356 | about 231 | 789 | 315 |
| PlayMode as the workflows run it | 189 runs | 132 | 411 | about 231 | 789 | 315 |

"Before" is the 15 Dec 03:03 run (`bugs-edit.xml`, `bugs-play.xml`, `bugs-soak.xml`), plus `play-all.xml` for the two files
that run skipped. "After" was worked out, not measured: the old times, less 0.2 s for each screenshot removed. A full
Unity run has passed since. This table is the first pass; a second pass is described further down.

## Where the time really goes

**The tests are not 30 to 40 minutes.** One whole pass is about 7 minutes of test time, and Unity adds roughly 10 to 20
seconds each time it starts. The 14 Dec pass ran build, tuning, EditMode, PlayMode and one soak in about 8 minutes on the
clock. Anything past that comes from running the pass more than once, or from waiting. The 03:04 PlayMode log was created
six minutes before its first test began; I could not tell why from the log (a rerun or a wait for another Unity would both
look like that). This cleanup saves about 2 minutes a pass, and 3 with the next fix.

**The soak fights run twice in every pass.** Unity reads `-testCategory` as a pattern, not a name, so `Part9` also matches
`Part9Soak` (now `Soak`). The play pass ran all ten soak tests (48 s), then the soak pass ran them again. Use one run with no
category filter, or write `^Part9$`.

**One inconclusive test failed the whole run.** `HuntMenusFlow.BackToTheFightBringsTheFightMusicBack` had no sound
director in batchmode, so it gave up, and Unity exited with code 2 although nothing had failed. It now turns the director on
the way `AudioSoak` does. It has passed in Unity since.

A test costs about 0.8 s to load the scene and 0.2 s a screenshot. Screenshots were 160 of the 356 seconds.

## Which command to run

After each merge, the fast tier: all of EditMode, then 23 PlayMode tests (about 37 s of tests, under 2 minutes with both
Unity starts). It covers the core swap, every `Hunt` effects fix and three of the four flow fixes, all menus, tutorial
skip, the full-mode rules hold, a win on each boss with all 17 heroes between them, and one loss.

```
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/edit.xml" -logFile "$P/_run/edit.log"
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "^Quick$" -testResults "$P/_run/quick.xml" -logFile "$P/_run/quick.log"
```

Once at the end of a workflow, everything in one start. No filter means nothing runs twice and nothing is missed:

```
"$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testResults "$P/_run/play.xml" -logFile "$P/_run/play.log"
```

Then look for `error CS` and `Shader error` in the log, and check the total in the XML: a filter that matches nothing can
look like a pass. If a workflow only changed one area, run `^Quick$` plus that area's category, not the full set.

## EditMode, file by file

| File | Category | Tests | Seconds | Shots | What only it covers | Verdict |
|---|---|---|---|---|---|---|
| AudioTests | none | 10 to 9 | 7.2 to 7.2 | 0 to 0 | every generated sound is clean, short and in tune; music loops have no seam; sound settings exist | trim: removed SoundSettingsSaveAndLoad, StoreRoundTripsEveryKey already saves and loads every key |
| FlowTests | none | 2 | 1.5 | 0 | mode, contracts, level and rank reach the fight; the catalog on disk equals the code | keep OptionsReachTheGame; the parity half was replaced in the second pass |
| HuntEffectsTests | none | 3 | 0.0 | 0 | lag bars, ghost holds and the damage total reset | keep: pins fixed bugs |
| HuntMenuTests | none | 3 | 0.1 | 0 | stepper value, launcher fights leave saved bests alone | keep: pins fixed bugs |
| ParityTests | none | 7 | 2.6 | 0 | bot fight fingerprints for each boss and the run | left alone, the rules work owns it; once re-recorded from Unity it is a useful "did the rules move" alarm |
| RulesTuningTests | none | 3 | 4.2 | 0 | tuned numbers reach the rules and restore | keep TunedValuesReachRulesThenRestore; the two parity tests were replaced in the second pass |
| ScreensTests | none | 14 | 0.0 | 0 | daily seed, par, stars, result text, settings panels | keep: names say "MatchesTheHtml" but they pin what players see |
| SettingsAndDataTests | none | 8 | 0.0 | 0 | settings save, load, reset, bests and feats, catalog apply | keep |
| SmokeTests | none | 1 to 0 | 0.0 to 0.0 | 0 to 0 | nothing: asserts 2 + 2 is 4 | remove: 52 real tests prove the runner works |
| TuningTests | none | 4 | 0.1 | 0 | every tuning class builds, resets and caches | keep |

## PlayMode, file by file

| File | Category | Tests | Seconds | Shots | What only it covers | Verdict |
|---|---|---|---|---|---|---|
| AudioSoak | AudioSoak | 1 | 11.2 | 0 | a fight with the sound director on asks for every sound kind | keep: the only one with sound on |
| CoverageTests | Quick (had none) | 2 | 0.0 | 0 | every ability kind and boss has its own class | keep, tagged: no filtered run ever picked it up |
| HuntEffects | Hunt, Quick | 6 | 3.8 | 0 | six fixed effects bugs | keep |
| HuntMenusFlow | Hunt, three Quick | 4 | 2.8 | 0 | four fixed flow bugs | keep; the music test was inconclusive in every batch run and now turns the sound director on |
| MenuShots | Menus, Part7, two Quick | 3 to 3 | 5.2 to 4.8 | 11 to 9 | every menu screen; real clicks through the EventSystem | trim: two shots that repeat menu-1 and menu-3, asserts stay |
| Part10Burn | Part10 | 2 | 3.2 | 6 | Kindle (burn), plus one frame in full mode | keep |
| Part10Convert | Part10 | 2 to 1 | 3.3 to 2.0 | 6 to 5 | Overgrowth (convert), full mode | trim: removed the Fast repeat |
| Part10Forge | Part10 | 2 to 1 | 4.2 to 3.1 | 6 to 5 | Sunforge (forge), rim asserts | trim: removed the Fast repeat |
| Part10Hex | Part10 | 2 | 3.0 | 6 | Shade Mark (hex), plus full mode | keep |
| Part10Lastx | Part10 | 4 | 5.1 | 6 | Night Cut (lastx) at one, two and three cuts | keep: the cut count is a real branch |
| Part10Nukex | Part10 | 2 | 3.8 | 6 | Riptide (nukex), small and flooded board | keep |
| Part10Rally | Part10 | 2 | 4.0 | 6 | Rally, plus one frame in full mode | keep |
| Part10Revive | Part10 | 3 to 2 | 4.6 to 3.2 | 7 to 6 | Rekindle (revive), somebody down and nobody down | trim: removed the Fast repeat |
| Part10SelfShield | Part10 | 3 | 4.5 | 7 | Bulwark (selfshield), with and without plates | keep: no soak plays it in Fast effects |
| Part10Siphon | Part10 | 2 | 3.3 | 6 | Siphon, plus full mode's stretched ribbons | keep |
| Part10Stash | Part10 | 2 | 3.3 | 7 | Stash, plus one frame in full mode | keep |
| Part10Stun | Part10 | 2 to 1 | 3.2 to 2.0 | 6 to 5 | Glare (stun) and the next-attack line count-up | trim: removed the Fast repeat |
| Part8LaterE17 | Part8 | 1 | 0.9 | 2 | shell dent, spike defuse, eye clear | keep: only capture of the three |
| Part8LaterE18 | Part8 | 1 | 0.9 | 1 | team-up stamp | keep: only capture |
| Part8LaterE19 | Part8 | 1 | 1.5 | 3 | burn and hex marks that stay on the boss | keep |
| Part8LaterS17 | Part8 | 1 to 0 | 0.8 to 0.0 | 1 to 0 | nothing: the boss info panel again | remove: same picture as menu-7-boss-info |
| Part8W1 | Part8 | 3 to 1 | 2.9 to 0.8 | 3 to 1 | piece-turn chip | trim: mega ring and break are in ShowcaseColossus |
| Part8W2 | Part8 | 2 to 0 | 3.0 to 0.0 | 2 to 0 | Rime frost lock, 24 and 30 frames in | merge into Part9B2.Frost as its lock shot: the two pictures differ by six frames of glow |
| Part8W4 | Part8 | 2 to 0 | 2.3 to 0.0 | 4 to 0 | Cinder strike lock and Wildfire wind-up | remove: the lock is Part9B4's; the wind-up is now a shot in ShowcasePaintedCinder |
| Part8W5 | Part8 | 3 to 0 | 6.6 to 0.0 | 30 to 0 | nothing: nuke, shield and stun strips | remove: shield and stun repeat Part9H3 and Part10Stun, and "nuke" loaded Pyra, so its ten pictures show Kindle |
| Part8W6 | Part8 | 3 to 2 | 2.7 to 1.8 | 4 to 3 | piece placed, shell crack, boss damage numbers | trim: removed the spike boom, ShowcasePieces has it |
| Part8W7 | Part8 | 2 to 2 | 2.3 to 2.1 | 3 to 2 | spike frame on a piece; Lab preview from boss select | trim: boss row shot repeats menu-5-fight |
| Part9B1 | Part9 | 3 | 4.0 | 7 | Colossus strike, sweep and mega in flight, guard chip | keep |
| Part9B2 | Part9 | 6 to 6 | 9.3 to 9.7 | 9 to 11 | Rime strike, frost, slash, sweep, Whiteout; code body plays all five | keep, gained two shots |
| Part9B3 | Part9 | 2 to 2 | 5.7 to 5.9 | 6 to 7 | Veil strike, silence, drain, mega; code body mega | keep, gained one shot |
| Part9B4 | Part9 | 3 | 4.7 | 6 | Cinder strike, sweep, Wildfire | keep |
| Part9H1 | Part9 | 1 | 2.9 | 8 | Kiln Burst (nuke), with and without plates | keep |
| Part9H2 | Part9 | 2 | 3.2 | 6 | Undertow (healx), with and without plates | keep |
| Part9H3 | Part9 | 2 | 2.8 | 6 | Bark Ward (shield), with and without plates | keep |
| Part9H4 | Part9 | 2 | 3.6 | 6 | Quickstep (frenzy) and the Rush rim | keep |
| Part9H5 | Part9 | 3 | 4.5 | 10 | Eclipse (ban), fast, full and without plates | keep |
| Part9J1 | Part9 | 5 | 4.7 | 8 | match of five, failed swap, blast, prism, board clear on hand-set boards | keep: the same board every run |
| Part9J2 | Part9, one Quick | 5 | 4.3 | 7 | match orbs, card hits, hero numbers, chain counter, hit-stop assert | keep; re-judge the card shots after the stage lands |
| Part9J3 | Part9 | 5 | 6.3 | 6 | card pulse, ready rim, hit bars, pause press, results stars | keep; re-judge the card shots after the stage lands |
| Part9Soak | Part9Soak, six Quick | 10 to 9 | 47.7 to 45.1 | 0 to 0 | whole bot fights through the app: all 17 heroes, all 4 bosses, daily, Lab switches | trim: removed the Cinder loss. Losing runs the same code for every boss, and Cinder still has two soak fights |
| PlayTests | Quick (had none) | 1 | 0.4 | 0 | a swap hurts the boss, real time, no capture clock | keep, tagged; dropped its screenshot |
| ShowcaseBoard | Showcase | 5 to 2 | 6.1 to 1.6 | 19 to 4 | plain gems, special gems, a real match and cascade | trim: blast and prism are in Part9J1, frost in Part9B2; one frame per moment |
| ShowcaseCinder | Showcase | 1 to 0 | 5.4 to 0.0 | 25 to 0 | nothing: 25 frames of the three Cinder attacks | remove: Part9B4 shoots all three |
| ShowcaseColossus | Showcase | 6 to 6 | 11.0 to 8.1 | 36 to 22 | the only boss death, break and return, mega band, code body | trim from 36 shots to 22 |
| ShowcaseCutin | Showcase | 6 to 6 | 22.7 to 12.5 | 90 to 38 | the eyes band for every hero | trim to two frames a hero, Vessa keeps the full strip; Quill and Orrin added because their only band shots were in the removed strips |
| ShowcaseFullMode | Showcase, Quick | 1 | 3.4 | 10 | asserts that full mode holds the rules before and after the hit | keep: the only test of the rules hold |
| ShowcaseHud | Part7 | 2 | 1.4 | 2 | blocked-move banner, cast note text | keep |
| ShowcaseKindsA | Showcase | 9 to 0 | 19.3 to 0.0 | 90 to 0 | nothing: ten frames each of nine kinds | remove: Part9H5 and Part10 shoot all nine |
| ShowcaseKindsB | Showcase | 7 to 0 | 16.1 to 0.0 | 70 to 0 | nothing: ten frames each of seven kinds | remove: Part9H2 to H4 and Part10 shoot all seven |
| ShowcaseLoss | Part7 | 3 | 3.5 | 6 | loss drain assert, a hero going down, the ability impact frame | keep |
| ShowcasePaintedCinder | Part7 | 4 to 3 | 4.2 to 3.4 | 5 to 5 | painted idle, code body, mega band, break | trim: the locked strike is Part9B4's; gained the Wildfire wind-up |
| ShowcasePaintedRime | Part7 | 4 to 2 | 4.0 to 2.3 | 5 to 3 | painted idle, mega band, break | trim: the lock and the code body are in Part9B2 |
| ShowcasePaintedVeil | Part7 | 4 to 3 | 3.8 to 3.0 | 5 to 4 | painted idle, locked strike, mega band, break | trim: the code body shot moved to Part9B3 |
| ShowcasePieces | Part7 | 4 to 2 | 3.6 to 1.8 | 5 to 3 | spike boom, heavy blast stamp | trim: shell crack is in Part8W6, the name card is in ShowcaseCutin |
| ShowcaseRares | Showcase | 2 to 2 | 15.2 to 6.5 | 64 to 22 | rare card idle, ready, cast and hit looks | trim from 64 shots to 22, then to 12 in the second pass |
| ShowcaseRimeVeil | Showcase | 2 to 0 | 15.9 to 0.0 | 74 to 0 | nothing: 74 frames of nine attacks | remove: Part9B2 and Part9B3 shoot all nine |
| ShowcaseStrikes | Part7 | 2 to 0 | 3.0 to 0.0 | 5 to 0 | nothing: Colossus strike and mega landing | remove: same frames as ShowcaseColossus, checked side by side |
| FxShowcase | none (was Showcase) | 4 to 0 | 11.6 to 0.0 | 38 to 0 | no tests left; holds Fire, CineStrip and BossAttack for the others | trim: removed Smoke and Tonemap (a settled choice), NukeVessa (Part9H1) and BossColossus (Part9B1, ShowcaseColossus) |
| TutorialShots | Tutorial, one Quick | 3 | 9.6 | 16 | every tutorial step and hint, skip, replay from the Lab | keep |

`FxCapture` and `PlayModeSetup` are helpers and stay as they are.

## Why most Fast repeats went and the Full ones stayed

Seven kinds shoot their main strip in Fast effects and one frame in full mode. Full mode is what players get by default, so
those single frames stay. Four kinds (convert, forge, revive, stun) had it the other way round: the main strip
in full mode and one Fast frame the test itself called the same picture. Those went. The soak fights still play all 17
abilities, 12 of them in Fast effects and Team C's five in full, so an exception would still surface for convert, forge,
revive and stun in Fast. Selfshield has the same shape,
but no soak plays it in Fast, so its Fast frame stays.

## Second pass, 15 Dec afternoon

The owner's answer to the open questions: judge the tests by our own workflows, code-drawn bosses do not matter, and
tests that only serve the HTML game can go. The tables above describe the first pass; this section says what changed since.

| | Before | After |
|---|---|---|
| EditMode | 160 tests, 20 s | 157 tests, about 14 s |
| PlayMode | 169 tests, 372 s | 144 tests, about 318 s |

"Before" is the 15 Dec 12:17 run (`p5-edit.xml`, `p5-play.xml`), which passed in full. It is larger than the first pass
left it because the night's work added tests for the new abilities, the new fight screen, game feel and hero pieces. "After" is
worked out, not measured: Unity has not run on these changes.

**Removed**
- **Code-drawn bosses** (four tests): every boss is painted, so nobody sees that version. The four mega tests now fail if a
  boss loads without its painting.
- **Abilities with their art taken away** (five tests and half of `Part9H1`): each of these abilities belongs to one hero, and
  that hero has the art.
- **HTML game checks:** two tests that compared number functions with JavaScript, and the retired scripts in
  `Tools/parity`. Four tests named after the HTML game stay under plain names, because they check what players see.
- **Repeats from the night's work:**
  - four boss idle pictures (`ScreenBBoss` shoots every boss idle)
  - Fast runs of Feed and Shatter (`Abilities2Shots` shoots them in Fast)
  - the failed swap, five-match and ready-rim pictures (`FeelShots` has them)
  - ten of the fifteen `ShowcaseRares` hit pictures

**Replaced:** three tests checked the data files by playing whole bot fights (6 s), so one rules change broke them all. Two
new ones compare the files with the code directly and name what differs. They are `CatalogOnDiskMatchesTheCode` and
`RulesTuningTests.AssetOnDiskMatchesTheCode`.

**Renamed:** `Part9Soak` is now `Soak`. Filter with `^Soak$`, because plain `Soak` also matches `AudioSoak`. The old workflow
scripts in `docs/part9`, `docs/part10` and `docs/audio-workflow.js` still say `Part9Soak` and would run nothing if reused.

**Kept on purpose:** the card pictures in `ShowcaseRares`, `ShowcaseHud`, `Part9J2` and `Part9J3` that show something the new
fight screen tests do not. The five `ParityTests` stay too: they are Unity's own recordings and the alarm for a rules change
nobody meant.

**Old abilities:** the old abilities of Lio, Wren, Mirel, Garro and Brann are out of play since 15 Dec, so their tests are not
worth running. Their eight picture tests went (`Part10Convert`, `Part10Forge`, `Part10Revive`, `Part9H2`, `Part9H5`), and so did the old
Eclipse cast in `ShowcaseFullMode`. `Part10Nukex` now shows Oska's current Riptide, which no longer heals. **Keep the old
ability code** and the few rules tests that use it. The owner, 15 Dec: "keep the code because maybe we will use them or
iterate on them, unless you're refactoring the system for abilities". If one comes back, its picture tests are in git
history before 4ccd75a. The new
Undertow, Sunforge and Rekindle are only pictured in Fast effects (`Abilities2Shots`), not in full mode.

## Rules for new tests

- **Look for an existing capture first.** Search this table for the ability, attack or screen. If a test already reaches
  that moment, move its frame or add one; do not add a file. Add a capture test only for something no test shows yet.
- **Replace, do not stack.** A round that re-shoots an effect deletes the older shots in the same commit.
- **One to three frames per effect**, each with a reason in the comment: what the judge should see there. Never shoot the
  same moment twice a few frames apart. Wait on the cutscene clock or an event, not a guessed frame count.
- **One mode.** Shoot full mode, the default. Add Fast only if the code draws something different there.
- **Check the hero.** Assert the ability kind before shooting. `Part8W5` judged Kindle as the nuke because it did not.
- **Name it after the thing, not the round:** `AbilityBurn`, `BossRimeFrost`, shot `burn_catch`. `Part10Burn` tells the next
  worker nothing, and they write another.
- **Every bug fix test must be seen failing first**, against the code before the fix. Say so in the commit.
- **No filler.** No `Assert.Pass()` at the end: a test that returns has passed. No `Assert.Inconclusive` for something
  batchmode can never do; set the test up so it can. A capture test should at least assert that its moment was reached.
- **Fixed seeds and hand-set boards.** Never depend on an unseeded random.
- **Test through the public way in.** Reflection on a private field or method breaks on any rename.
- **Every PlayMode test needs a category**, or filtered runs skip it without a word. `Quick` is for tests under about 5
  seconds that assert something a player would notice. Keep the whole tier under 90 seconds of test time.
