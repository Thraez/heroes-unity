# State

What is done, what is open, what is next. Update it when a stage lands. Detail per HTML feature is in
`docs/parity-checklist.md`. Editor Play mode is the only target.

## Done

- **Rules port** (`Assets/Heroes/Logic/`): the whole HTML rules engine, proven by the EditMode parity tests (bot games
  fingerprinted against the HTML game).
- **Balance, 17 Dec** (`docs/balance-report-17dec.md`): a boss gets angry after 35 moves and hits 5% harder every move
  after that, so stalling loses; a Rush no longer charges its own caster; single fights have more health and damage.
- **Lab switch "Wounded heroes", 17 Dec** (on in every fight since 30 Dec, with harder boss hits): a hero at 0 health stays, hits at half strength and cannot cast;
  6 matches of its colour or a heal bring it back until the boss is angry (`Data.WoundHit`, `WoundNeed`).
- **Lab switch "Boss counter", 17 Dec** (on by default since 30 Dec, with the four boss rules): a charging mega marks a patch of six squares, two by
  three. Clear the gem on each one (a match, a blast or an ability) before it lands and it is stopped and the boss dazed. Each
  square left costs the target a third of its health, or every hero a sixth when the mega sweeps (`RulesTuning.counterHit`,
  `counterSweep`). Damage no longer stops a mega, and a full Daze meter only holds it back. Bot, single fights, 150 each: stops
  76% of megas and wins 96%; ignoring the boss 62% and 89%; only chasing damage 50% and 79%; without the switch 61% and 84%.
  So it rewards attention but makes fights easier; if it stays, the ordinary hits need to go up. Asking for a colour instead
  was tried and dropped: bots that went all out stopped 58%, bots that ignored it 53%, so it was luck.
- **Falling and the Revive meter, 17 Dec**: a hero that falls keeps its bar, and a cast that was waiting goes back into it and
  fires once the hero is up. The Revive meter (Lab, off) needs 6 matches, was 12 (`RulesTuning.reviveNeed`). Bot with bosses
  hitting twice as hard: 59% won without the meter, 90% with it. With the meter on, a team that only stalls can outlast the
  angry Veil Tyrant, as it nearly could at 12.
- **Harder bosses, 17 Dec** (owner: "Yes, 50% harder"; no hero had died in a run of all four): single fights hit 1.5 times as
  hard (`Solo.Dmg` 3.9, 4.35, 4.05, 3). Several bosses in a row hit 2.5 times as hard (`runDmg` 1.4 to 3.5), because 1.5 times
  changed little there and the number was about half the single one. Bot, owner's team: single 96% to 75% won; four in a row
  98% to 89%, with a hero falling in 34% of them (was 5%); run of three 98% to 93%.
- **Owner's word, 17 Dec, afternoon**: Brisk hero casts is on by default (a save from before today takes the new default
  once), and "Light hero pieces" is gone again: it did not say why it was there and changed several heroes at once. If one
  piece is too much, change that one piece.
- **Pieces from move 1, and what a swap is worth, 17 Dec, evening** (owner: chains should always pay most, hero pieces are a
  bonus, and fights should be more engaging, not longer):
  - Hero pieces start on the board (`hpstart`, default on; older saves take it once).
  - A match of 6 pays 4 times a match of 3, and 7 or more 5 times. Before, both paid 3 times, like a 5.
  - Boss health stays. Boss damage went up to take back the help: single 7, 8.5, 7.7 and 4.8, several in a row 5. Bot, owner's
    team: single 93% won in about 36 moves, four in a row 83% (before all this 84%, 83% and about 45 moves).
  - Combo meter (`combo`, Lab, default on; owner: "total damage unmultiplied and a growing multiplier"): right of the boss the
    move's plain damage adds up and each link raises one multiplier (x1.15, x1.3 and so on). When the chain ends the last
    multiplier counts for the whole move, and what it adds lands as one last hit (`Rules.ComboEnd`). Abilities are not in it. Bot:
    singles 95% won, about 3 moves shorter; four in a row 96%. So chains pay more than before.
  - Turning "Pieces start on the board" off makes fights much harder now: the bot wins 53% of single fights.
  - "Show what a swap does" (`swapworth`, Lab, off: the owner found the number on a held swap strange): drag and hold, and the gems slide over with the damage and what
    goes off on a plate. Letting go swaps, pulling back drops it, a quick flick swaps as before. `Logic/SwapWorth.cs` plays the
    swap on a copy and counts only gems on the board now, never the ones that fall in.
- **Six ideas to try, 17 Dec, night** (owner: "build all of the 6 ideas excluding manual casting but make it toggleable"; the
  reasons are in `docs/design-guidelines.md`). All six are Lab switches, off, first under "Trying now". Off, the fight plays
  exactly as before: the recordings still match.
  - Landing preview (`landing`, looks only): hold a swap and the gems on the board glide, faint, to where the first match will
    drop them. New gems and later links are not shown. A blast or prism the match makes pulses.
  - Casts read the board (`boardcast`): Vessa hits 20% harder for each blast on the board (4 count), Thorne shields 15% more
    for each row his piece sits below the top. The strip shows the bonus. Mirel stays out: her heal already counts Tide gems.
  - Hero and blast combos (`specialcombo`): a hero piece caught by a blast or a prism does something extra (`Rules.PieceCombo`).
  - Colossus roots (`roots`): its big attack grows four roots on the board and one more each move, up to six; a shoot shows where
    the next one goes, and clearing the root it comes from kills it. No roots left: the attack stops and it is dazed. It places
    no spikes meanwhile. Works with or without Boss counter.
  - Boss breaks at half health (`bossbreak`, looks only): one big beat, then glowing cracks until it falls (`BossView.Cracks`).
  - Loudness ladder (`ladder`, looks and sound only): one table, `LadderTuning`; small matches get quieter, kills louder.
  - How to play them: `docs/play-the-six-ideas.md`. Bot numbers and the test player (greedy, chain hunter, planner):
    `docs/test-player-17dec.md`. The owner plays first and reads the numbers after.
- **Art to make next, 17 Dec**: `docs/art-requests-2.md`.
- **Boss effect sheets, 17 Dec** (`Boss/BossSheets.cs`, numbers in `BossSheetsTuning`): a burst for every boss death and
  broken mega, a swirl behind a charging boss, roots for the Colossus, frost and a slash for the Rime Warden, a gold bolt
  for the Veil Tyrant, a fire burst for the Cinder Swarm. What a fight loads now is in `docs/flipbook-plan.md`.
- **Data**: one ScriptableObject per hero (17) and boss (4) in `Assets/Heroes/Data/`, applied to the rules at play
  start through `Resources/HeroesCatalog`. A test compares these files with the code, hero by hero.
- **Settings**: `Resources/HeroesSettings` (every setting with label, help, default and group) and `SettingsStore`
  (PlayerPrefs, same keys as the HTML game). The user's favourites (13 Dec) are on by default and are the only rows in
  the short Settings panel: wait for boss hits, elements, team-up, break meter, boss pieces, special fusion, next-gem
  preview. Everything else is off and sits in Lab and advanced; hero level, rank, mode and the timed button are in its
  Dev section.
- **Menus** (`Presentation/Screens/`): boss select, team pick, short settings, Lab and advanced, pause, boss info,
  results, daily fight. They reach the fight only through `IFightHost`.
- **Fight flow** (`HeroesGame.Flow.cs`): `StartWith(GameOptions)` carries seed, team (incl. free picks), boss, Lab,
  contracts, level, rank and mode; real pause; no bare fight under the menus; the app's results screen replaces the
  fight's own end panel, shown once the cutscene has ended; reduced motion reaches the effects live. The app remembers
  team, boss, mode and contracts between launches (the HTML forgets them on reload; a deliberate difference).
- **Fight HUD** (`HeroesGame.Hud.cs`): hp bar in the top row, boss caption, element tag, status tags (plus ban and forge
  tags), break bar, boost tick, next-attack line with the HTML wording and mega numbers, strip row, card states, busts,
  dead-colour and gate dimming, rush border, preview row, ice counts, piece overlays, toasts, blocked-move banner, cast
  note under the boss.
- **Fight input** (`HeroesGame.Input.cs`): tap and swipe swaps, the input gate with the 1.5 s held swap, blocked
  messages, tap to fire, swap places drag, stash drop. Input is dropped during a cutscene or a Lab preview.
- **Effects**: effect kit (`VFX/`), director (`HeroesFx.cs`), a cutscene for every ability kind (`Abilities/`), board gem
  tweens and looks, piece effects, damage numbers, loss drain, effects frozen while paused, reduced motion.
- **Bosses** (`Boss/`): all four paint their fight (figure, break pose, backdrop, cutin band) from the art library, with
  the code body as the fallback. Boss stage has the strike impact frame, the Fire marker with aim line and kind icon.
- **Art**: all 17 heroes have a card bust. Five (Vessa Coalheart, Thorne Mossback, Mirel Tidecall, Sola Brightstep,
  Orrin Stonevow) have every slot, Wren Gloamweaver has her cutscene set, and the four bosses have their slots. The drop
  folder `Art/Inbox/` routes new files (in batchmode run `-executeMethod Heroes.Editor.ArtInbox.Process`).
- **Editor tools**: Fight Launcher, art library inspector, `UiTheme` and `HeroesPalette`, rule-word dropdowns and
  **Validate catalog**, `RulesTuning` with a parity test, **Play from Main**, Lab previews that also work from boss select
  (a quiet stand-in fight).
- **Part 8 polish** (14 Dec, `docs/part8/polish-list.md`): every Must and Should row. Parity sections 1 to 3 re-audited.
- **Part 8 migrate** (14 Dec): the look and feel numbers of 34 source files moved into tuning assets, one class per file
  in `Presentation/Tuning/`, one asset each in `Resources/Tuning/`. That covers the fight screen and HUD, menu kit, board
  looks and effects, damage numbers, the effects director, the Rare kit, the shared cutscene layers and cutin beat, all
  17 ability cutscenes, the boss stage and the painted placement and landmarks of all four bosses. Defaults equal the old
  code values. `TuningTests` checks every class. Steps are in `docs/designer-guide.md`, "Layout and timing".
- **Verify after migrate**: EditMode 38/38 (`_run/p8-migrate-edit.xml`), PlayMode 87/87 (`_run/p8-migrate-play.xml`).
  The lead judged the side by side sheets (`_run/p8/migrate-sheets/`): no change came from migrate, only shake, a one
  frame impact flash landing a frame apart, and random boards. Tuning assets and metas committed (c4db508). Reset to
  code defaults now has a test (dd41bbd), EditMode 39/39.
- **Docs**: README.md, AGENTS.md, this file, `docs/designer-guide.md` (final for part 8).
- **Part 9** (14 Dec, `docs/part9-plan.md`, verdicts in `docs/part9/judge-*.md`): a signature payoff after the cut-in for
  one hero per element (Kiln Burst fire slam, Undertow droplets and wave, Bark Ward roots and ring, Quickstep sun rays
  and Rush rim, Eclipse moon and veiled gems; each in `Abilities/<Kind>Sig.cs`). Boss attacks have a wind-up, a
  travelling body, an impact and an aftermath, with the boss `-fx` images in the megas, a stronger lock telegraph, the
  guard chip, the hex overlay and the boss flash lengths. Board, director and HUD juice: landing squash, pops by match
  size, match orbs, card shove by hit weight, hero damage numbers, button and screen motion, results stars drawn in code.
  The soak test `Soak` (was `Part9Soak`) plays whole fights through the menus for every boss and hero; run it after every merge.
  `TuningMenu.ResetAllToCodeDefaults` makes changed code defaults reach the tuning assets. After the first fix round:
  EditMode 39/39, PlayMode 136/136, Part9Soak 10/10.
- **Part 10** (15 Dec, verdicts in `docs/part10/judge-*.md`): a signature payoff for the other 12 ability kinds (burn,
  siphon, rally, stun, hex, nukex, convert, stash, revive, forge, lastx, selfshield), so every kind has a `Sig.cs`.
- **Sound** (15 Dec, `docs/audio.md`): 34 sounds and 3 music loops made in code (`Presentation/Audio/`), hooked to
  matches, casts, boss telegraphs and hits, results stars and the menus. Music follows the screen and is off by default.
  Settings sit in the Lab under Sound, with a Sound row on the pause panel. Numbers in `AudioTuning`.
- **Tutorial** (15 Dec, `docs/tutorial-judge.md`): the first launch starts a guided fight of up to 8 steps, and the
  first 5 fights show one-line hints. The Lab has Replay tutorial and Reset first run. Off under tests
  (`TutorialGate`); numbers in `TutorialTuning`; shots from PlayMode category `Tutorial`.
- **Invalid AABB** (15 Dec): the stash ink circle took the square root of a tiny negative number and gave a NaN width.
  Fixed in `StashSig.cs`; `FxMeshGuard` in `VFX/FxStage.cs` now drops any code-drawn effect mesh with a bad vertex and
  logs one named error. Full pass after it: EditMode 49/49, PlayMode 167/167, `Part9Soak;AudioSoak` 11/11 twice.
- **Cinder Moth, dropped 18 Dec** (`docs/cinder-moth.md`): a Lab switch where the Cinder Swarm's Wildfire sent a moth to
  kill, first over a column, then on one inner square. It failed the bot luck test both times (at best 84% going for it
  against 74% ignoring it), and the only fix, the swap's own match must hit first, is a hidden condition. The owner: "Drop it,
  try spreading embers". Removed; `PlayerBot.MegaCare` and `MegaStopBotReport` stay for the next idea.
- **Spreading embers, built 18 Dec, fails the bot test** (`docs/spreading-embers.md`): Lab switch `spread` (off). The Cinder
  Swarm lights 2 embers each Wildfire cycle, they spread a move at a time with a spark shown ahead, a match next to one puts
  it out, and Wildfire takes a share per ember left (arm A 1 a move at 10% cap 6, arm B 2 a move at 5% cap 12, both data).
  At 100 fights the bot ignoring the embers still stops 97 to 99% of Wildfires: cascades douse them by accident. All out
  against ignoring cuts damage by 0.1 to 0.2 points, the counter by 2.2 (82%/79% stopped in the same run, not 76/62).
  Neither arm to keep as is; the doc lists rework ideas. Owner to decide.
- **Owner's playtest verdicts, 18 Dec:** Landing preview: no ("messy, too much information, and removes player discovery"); keep off. Colossus roots: "cool". Boss counter: "cool". Boss breaks at half health: "can work". Wounded heroes: "might be nice". Not sure yet: Casts read the board, Hero and blast combos, Loudness ladder (explained to the owner, to be played again).
- **Owner, 18 Dec, later:** Casts read the board: drop ("doesnt sound like a cool effect anyways"; it was also not in the ability text, so it could not be planned around). Hero and blast combos: drop as a third effect ("adding a 3rd effect to heroes is too much"); a blast that clears a hero piece already does that piece's match effect, which is all the owner wants. Loudness ladder: "we might use" it. Both dropped switches stay in code, off.
- **Owner on Boss counter, 18 Dec:** "it feels rewarding and especially when doing a huge combo to do it when it is really hard to pull off". Keep that payoff in any mega answer (roots, minions).


- **Night of 15 Dec** (`docs/overnight-plan.md`, feedback in `docs/feedback-15dec.md`):
  - **Fight screen B**: heroes stand as hips-up figures behind a stone ledge, with strips for hp, charge segments and
    ability name; boss plate with a framed hp bar, daze meter, trait and intent boxes; a talk-style ability bar; the
    Alegreya Sans font; a painted UI kit loaded by `UiArt` from `Resources/UI` (list in `docs/ui-art-list.md`).
    Numbers in `HeroStageTuning` and `BossPlateTuning`; shots from PlayMode category `ScreenB`.
  - **Art**: all 17 heroes have a hips-up image in the figure slot. 47 painted effect textures load through `FxArt`
    from `Resources/VFX` (`docs/vfx-art-list.md`), each with a code-drawn fallback.
  - **Rules round 1** (Unity leads now, see `AGENTS.md`): special gems go off one at a time, Rush is 8 s (Sola) and
    7 s (Garro) and waits while gems fall, each boss has one board action (root shells, chill, veil, embers), hero
    and boss numbers from `docs/balance-proposal.md`, boss hp raised (commit 3a794c9, one unit). Report in
    `docs/balance-report-15dec.md`; `Heroes.Editor.BalanceMenu` writes the report and prints the fingerprints.
  - **Abilities batch 1** (`docs/abilities-new.md`): Lio feed, Wren shatter, Mirel wash, Garro temper, Brann
    rekindle; Oska has no heal. The old kinds stay; Heroes > Data > Abilities switches every hero between the sets.
  - **Abilities ramp round** (`docs/abilities-new.md`, "Ramp round"): new defaults Oska surge (Riptide that builds),
    Pyra stoke, Mirel swell, Lio bloom, Wren banish. Lab variants only: Orrin's Shield Bash, Dawn's Sunspot. The Lab's
    Abilities section picks any old or new ability per hero for the next fight; Lab switch `boardonly` makes board
    abilities skip their hit. Hashes re-recorded.
  - **Hero pieces** (`docs/hero-piece-mode-built.md`): Lab switch `heropieces`, off by default. Each hero is a gem
    with its face on it; ten heroes have a piece power; side by side pieces team up. Shots from category `PieceMode`.
  - **Menus** in the new look (`docs/mockups/menus/`): boss select, team pick by element, boss info, results with
    damage per hero, pause, settings, Lab, tutorial panel. Numbers in `MenuTuning` (no asset yet, on purpose).
  - **Polish round 2** (`docs/polish-judge-2.md`): 15 fixes for boss telegraphs, payoffs and feel (softer hit flash,
    row telegraph for sweeps, painted frost front, sun rays and hammer, drain shown on the charge row, Bark Ward without
    the root cage). Art rerolls: Pell and Quill splashes, Vessa's figure, shell and sweep icons.
  - **Polish round 3**: the Cinder Swarm's strike, sweep and Wildfire rebuilt with painted moths and a fire wall; a
    line and glow when a boss's locked target changes; the Colossus warning now names the hero the hit will land on
    (`Rules.TopDealer` counted a move the hit no longer did); a feel pass on swaps, matches, cascades and charge
    (`HeroesFx.HoldFx`, shots from category `Feel`).
  - **Polish round 4** (`docs/polish-judge-3.md`): the judge's fixes for hit tint, stray bubbles and effect shapes;
    PlayMode tests now expect the Unity-MCP plugin's connect error (`PlayModeSetup.cs`), so the full pass is clean
    again. Eight art pieces redone: figures for Orrin, Wren and Dawn, splashes for Orrin, Lio, Moss and Pyra, Thorne's
    portrait.
  - **Tests**: the audit (`docs/test-audit.md`) cut 50 PlayMode tests and added a `Quick` category.
    `-testCategory` is a regex, so write `^Part9$`.
- **15 Dec evening, after the first playtest** (all on main):
  - Phone support (`PhoneSupport.cs`): 60 fps, safe area, touch, back button, focus loss, ASTC textures. Not tried on a phone.
  - Moving cutscenes (`HeroBand.cs`, `docs/vfx-ideas-1.md`): every hero has a painted figure that moves, real particle
    trails, own storyboards for Vessa, Mirel, Thorne, Sola and Wren. Ratings in `docs/polish-judge-8.md`.
  - 43 new painted effects and icons (`docs/vfx-art-list.md`).
  - Balance (`docs/balance-report-15dec-2.md`): a line of waiting blasts no longer feeds itself for ever, chains no longer
    multiply charge, abilities fire about twice as often at half strength, bosses start softer and grow 3% an attack.
    Bots say 38 to 41 moves a boss for a good player. The owner has not played it yet.
  - Hero pieces (Lab) arrive after their hero's first cast; a switch starts them on the board.
- **Rounds 9 to 13** (15 and 16 Dec, verdicts in `docs/polish-judge-9.md` to `-12.md`):
  - Painted poses in fights for Vessa, Mirel, Thorne, Sola and Wren and for all four bosses (`Presentation/Poses/`,
    `Resources/Poses/`, imported by `Tools/pose-art/import_poses.py`). More heroes since, see 16 and 17 Dec.
  - Simulated effect sheets and trails (`FxFlip.cs`, `FxTrail.cs`, `docs/flipbook-plan.md`) on hero hits and board blasts.
    Boss attacks and deaths do not use the second batch of sheets yet.
  - Cast windups, falls, get-ups and cheers. EditMode 297/297, PlayMode 213 passed and 37 skipped, clips 37/37.
- **16 and 17 Dec** (all on main):
  - Hero pieces are on by default. A hero's piece now converts a gem of the hero's own colour, else one of the next five.
    Wren's piece is Moth: cleared, she sets off the nearest blast gem. Quickstep lasts 6 seconds.
  - Boss picker (`BossSelectScreen.cs`, `BossSet.cs`): pick one boss or any set up to all four, fought in list order. The
    `boss` setting holds `run` (the first three), one number, or a set such as `0,3`. Each set keeps its own best result.
  - Seven new abilities to try in the Lab's Abilities section, all off. They borrow effects until the owner picks.
  - Lab look switches, all off: four hit feel tests, Brisk hero casts (each hero's first cast full, repeats 1.2 s) and
    Readable chains (the last two by ChatGPT).
  - Painted poses for Pyra, Garro, Brann, Orrin and Ione too. Oska, Lio, Quill and Tamsin since 28 Dec. Halda and Linnea too, Pell and Vey since 29 Dec, Moss and Dawn since 30 Dec: every hero has them now.

- **Full test run, 17 Dec, 10:20, on `630e23b`**: fxcheck OK, EditMode 330 of 330, PlayMode 237 passed, 0 failed, 62 skipped (60 are
  clip recorders that only run when asked for, 2 are hero pose tests). No graphics driver loss this time.

- **Iteration round 1, 22 Dec** (`docs/iteration-plan.md`, Results; how to try each bet is there in two lines each): special gems that
  touch reach for each other, and a fusion is its own scene (`fuselink`: `BoardFx.Reach.cs`, `FusionFx.cs`, three Blender sheets); long
  chains speed up (`quickchain`); a Discoveries page and ribbon (`discoveries`); phone vibration (`Haptics.cs`, a row beside Sound, on).
  The three switches are off, first under "Trying now", and with them off the recorded fights play as before.
  Open: the owner has not played it; vibration was never felt on a phone; the fusion sound was never listened to; the rule change
  "blast + blast leaves one blast behind" waits for the owner. Effect memory with `fuselink` on is 36.8 MB of 40 in the worst fight.
  Tests: fxcheck OK, EditMode 437 of 438 (1 skipped), PlayMode 264 passed, 0 failed, 82 skipped, Soak 10 of 10. The six play logs
  replay the same as with the rules before the round.
- Round 2 of `docs/iteration-plan.md`, first part (22 Dec): the Rime Warden's ice wall, Lab switch `icewall`, off. While Whiteout charges, a wall
  stands between two rows or columns, and each link of a chain from a swap across it breaks one of three layers. Rules in `Rules.cs` (`WallOn`,
  `CrackWall`), drawing in `Boss/IceWall.cs`. Bots: 84% stopped when going for it, 57% when ignoring it. EditMode 441, PlayMode 265 and Soak
  10 passed, 0 failed. Worst fight with `fuselink` and `icewall` on: 37.6 MB of 40. Nobody has heard its sounds yet. Questions for the
  owner after playing: did you know what broke the first layer before reading anything; did a match across the ice that didn't crack
  it feel fair; was looking for another swap fun or a chore? The Swarm's fires and the Tyrant's veils wait for those answers.
- **The five Rares are finished, 22 Dec** (`docs/hero-roster.md`, "Rares"): Vessa Kiln Pressure, Mirel High Tide with Buoy, Thorne Living Wall (Gate Slam since 29 Dec), Sola
  Double Step, Wren Eclipse with Afterimage and a bar of 9; Pell casts Cast Net. These are the defaults, the old abilities stay in the Lab. Each has its
  own Blender sheets and cutscene, and falling and standing up, daze, counter, team-up and roots were filmed with them. Bot, 400 fights: 31 moves and
  92.5% won, about as before; Double Step wins in fewer counted moves than Quickstep but with the same number of swaps. The worst fight loads
  38.9 MB of sheets; 40 is the ceiling.
  Open: the owner has not played them. "Casts read the board" only does something with the old Kiln Burst and Bark Ward. The running total beside the
  boss can differ from a cast's big number (it adds the match too).
  Tests: fxcheck OK, EditMode 458 of 459 (1 skipped), PlayMode 275 passed, 142 skipped (they only film when asked), Soak 10 of 10.
- **Four Epics are finished, 28 Dec** (`docs/hero-roster.md`, "Epics"): Oska Riptide with Ambush (Hook is the other choice; Dive is out), Lio Longshot with Graft, Quill Reread
  (bar 7) with Ditto, and Orrin, now an Epic, with the new Shield Bash and Cover. Each has effects of its own; Pell's Cast Net has too. All four
  have battle poses, and Oska's shark is painted.
- **All 20 heroes are in the menus, 28 Dec**, four of each colour. The last three are Tamsin Slowfuse (Ember, Epic), Halda Fathombell (Tide,
  Legendary) and Linnea Firstbloom (Grove, Legendary), with figure and battle poses. Halda's and Linnea's effects are a first pass. No menu
  offers a hero until its set is whole; a name in `Data.NoFigureYet` hides one, and the list is empty now.
- **Effect memory, 28 Dec**: 27.1 MB in the worst fight, was 38.9; sheets are packed smaller on a phone (`docs/flipbook-plan.md`).
- **First chapter, 22 Dec** (`docs/iteration-plan.md`, "Round 3"; Lab switch `chapter`, off): ten short fights that each add one thing, on a path
  reached from the boss page, with stars, one line the first time a new thing appears, and "Easier: boss health -15%" after two losses.
  Fights in `Resources/Chapter1.asset` (`ChapterData`), save in `ChapterProgress` (key `heroes.chapter`), page `Screens/ChapterScreen.cs`, lines in
  `TutorialCoach.BeginLesson`, sizes in `ChapterTuning`. The rules can now hold things back (`Lab.noblasts`, `noprisms`, `nocasts`, `nomega`, `nochill`) and
  take a boss's own numbers (`GameOptions.Tweaks`). Bots: the smart one wins 74% of the hard fight and 90% or more of the rest. Run the table
  again with `ChapterReport.BotsPlayEveryFight` whenever the default abilities change.
  Open: the owner has not played it, and no beginner has. It loads no effect sheets of its own; the memory of the hard fight was not measured apart.
  Tests: fxcheck OK, EditMode 484 passed, 0 failed, 3 skipped; PlayMode 281 passed, 0 failed, 142 skipped (they only film when asked).
- **Iteration round 4, 28 Dec** (`docs/iteration-plan.md`, Results, "Round 4"):
  - Casts that wait for the end of the chain (`castfinale`): dropped before drawing. Long chains with casts got 13% shorter and the line was 25%.
  - "Two blasts leave one behind" (`fuseleft`, Lab, off): kept. Blast + blast is the best move on 62% of the boards where it is the best fusion, up from
    39%. Bot wins move less than 3 points. Rule in `Rules.ResolveStep`, drawing in `FusionFx.Leave`.
  - Share play logs: the last row in Settings (`PlayLogShare.cs`, `Assets/Plugins/Android/HeroesShare.androidlib`). Fields shared: `docs/play-logs.md`.
  - Smoothness: the game's own garbage is 47 to 81% lower in five heavy scenes, with the same pictures. Frame time on a PC did not change.
    Meter: `Tests/PlayMode/Smooth.cs`.
  Open: the owner has not played `fuseleft`; sharing was never tried on a phone (only the APK was built); smoothness was never measured on a phone.
  The bot and log numbers were measured before the three rules fixes of 28 Dec (Reread's shields, Daze, the bench's revive share) were merged in.
  Tests on `b6093ff`, those fixes included: fxcheck OK, EditMode 497 passed, 3 skipped; PlayMode 283 passed, 152 skipped (they only film or measure
  when asked); Soak 10 of 10; 0 failed.
- **Journey, chapter 3** (29 Dec, `docs/journey.md`): ten steps, four of them forks where the player chooses which boss to face
  (`ChapterFight.sides`). Both ways share one set of stars; the way first won is saved and orders the last fight (`GameOptions.InOrder`). Each
  boss's own rule is a field (`ChapterBoss.rule`); all four stand in `ChapterData.Asks` (`roots`, `icewall`, `curtain`, `lure`).
- **The Last Folio, a fifth boss, 30 Dec** (Free play only, with the setting `names`, off; `docs/dusk-boss.md`). `Data.Bosses[4]`; its view is `Boss/LastFolio.cs`. Its rule comes with `BossDef.Pages`, not with a switch: while Final Page charges, three pages lie
  on the board, each wanting a gem of one hero's colour. Rules in `Rules.cs` (`LayPages`, `GiveNames`), pages in `BoardFx.Pages.cs`. The journey, today's fight and the run use `Data.MainBosses` (4). A new boss gets its files from `HeroesDataMenu.AddNewBosses`.
  Open: the owner has not played it; two poses, the page art and five effect sheets come from `docs/chatgpt-jobs-6.md`.
- **Owner's first playtest, 15 Dec, build 3 (read this before any balance work; later rounds changed the numbers)**. The game was far too easy. With one
  Rare hero of every element (Vessa, Mirel, Thorne, Sola, Wren) the owner beat the Hollow Colossus in 6 moves, the Veil
  Tyrant in 16, the Cinder Swarm in 23 and the Rime Warden in 25. Target for that team: about 35 to 50 moves a boss.
  What the owner saw: cascades are "just win the game crazy" (blasts set each other off in chains); Vessa (Kiln Burst)
  does far more damage than anyone else in the post-game stats; banishing a colour (Wren) may be too strong because
  four colours on a 5x5 board chain far more often. The owner likes how the big chains look and feel and wants the
  game balanced around them, not the chains removed. Chains also stack many animations; fine for now, maybe too much
  for an average player. Ideas the owner raised for hero pieces, to try as variants: pieces only appear after the
  hero's ability was used once; a piece only charges its hero when it is matched; different or fixed spawn places
  (for example always the top row). The owner likes swapping heroes' places for a move.
  Ability cutscenes read as "2 pictures switched between each other": the owner wants real particle work there.
  Settings in those fights: the owner says "switching hero places" was on. The saved best for the Colossus is 6 moves with
  a longest chain of 11 and 16666 points. Whether Hero pieces was on is not certain, so measure with it on and off.
  **Variants to try are built** (`docs/variants-15dec.md`): six Lab switches, all off by default, for chain taper,
  blasts not chaining, a banish that only blocks new gems, late hero pieces, piece-only charge, and one that stops a
  bug found on the way: a line of waiting blasts of one colour feeds itself and never runs out. Since then the loop fix
  is the plain rule, and `hpstart` starts the hero pieces on the board (the default since 17 Dec).
  **Second balance round done** (`docs/balance-report-15dec-2.md`): the player bot needs 38 to 41 moves a boss with this
  team, was 26 to 31, and every hero casts about twice a fight. The report ends with the decisions made. Waiting on Unity:
  run `HeroesDataMenu.BuildAll`, `HeroesDataMenu.ResetRulesTuning`, then `AbilitySetsMenu.UseNew`.
- **Menu shots are not a clean diff**: the fight behind the menus starts on a random seed (`HeroesGame.seed` 0), so its
  board and strike target change between runs. The migrate diff flagged three "stable" menu shots for that reason only;
  every panel matched pixel for pixel. Seeding that fight in `MenuShots.cs` would make the menu diff usable.
- **Not seen by the owner yet**: everything from the night of 15 Dec. Look first at the fight screen with both
  teams, the five new abilities, hero pieces with the Lab switch on, and each menu.
- **Balance**: after the second round Ione deals 27% of her team's damage, Orrin, Sola and Wren 15 to 16%. With Hero pieces on,
  single fights are 11 to 16% shorter and the run of three 22%. Oska's Riptide now counts at most 8 gems (`RulesTuning.riptideCap`).
- **Ramp round, not yet seen in Unity**: the effects, the running count in the boss plate's status row, the Lab's
  Abilities rows and the `Abilities2` shots only passed the compile check. Wren's asset needs
  `AbilitySetsMenu.UseNew`; the new `.cs` files and tuning assets need their `.meta` from a Unity run. Sunspot has no
  mark on the board yet, only a status line.
- **Later, owner's word 17 Dec**: "eventually we will balance power around level rank and rarity". The numbers now are for
  level 1, rank 0.
- **The seven Lab abilities**: the owner picks which stay, then those get their own effects.
- **Strength of free picks with hero pieces**: the owner finds the two together too strong and wants it tuned later.
- **Core loop**: `docs/core-loop-17dec.md` has what is dull, what a match is worth and how far hero pieces mislead. Open: pieces
  on the board from the start, with more boss health.
- **Battle poses**: `docs/chatgpt-poses-orrin-ione.md` is the prompt that worked for Orrin and Ione; reuse it for the other seven.
- **Effect numbers set by hand** against the older hero head line may sit a little high or low after the figures were
  made smaller (list in the polish fixer's notes, `docs/polish-judge.md`).
- **Sound has not been heard**: it was measured, never listened to. `docs/audio.md` has a list of what to listen for.
- **Bug hunt on the new code not run**: `docs/bug-hunt-spec.md` is the spec; the owner runs it.
- **Still in code**: the menu screens' own layout beyond `UiTheme` and `UiKitTuning`, the fight flow and input files,
  the effect kit in `VFX/` (its feel is in `FxFeel`), and the code-drawn boss bodies.
- **Boss rim colour**: stored on each boss asset but no boss view reads it.
- **Debug only**: `?fxslow`, `?fxdebug` have no Unity version.
- **Decided, not gaps**: OS reduced motion is dropped (the in-game setting stays). The finisher hold is left undefined,
  as in the HTML.

## Next

**Direction since 31 Dec** (owner: "focusing on making the core loop satisfying and good is more important"): the core loop
first, then special levels and board heights (`docs/board-sizes.md`), and the fourth chapter after that. To try in Free
play now: Lab switches `sixrows` and `fourrows`, and `names` for the Last Folio. The Sealed Vault (Lab `vault`, chapter 2) has a door and no boss: `docs/bosses-and-levels.md`. Two special levels use another height since 31 Dec: The Narrow Pass (chapter 1, four rows) and The Flood (chapter 2,
six rows), beside the path (`docs/journey.md`). The Missing Friend (chapter 3, Lab `friend`) starts with one hero in a cage on the board. ChatGPT's open work is `docs/chatgpt-jobs-7.md`.

Older list. The owner plays, in this order, and says what stays:
1. A normal fight with nothing changed in the Lab: stall past move 35 once to see the angry boss, and watch the new
   attack and death effects.
2. The Revive meter at 6 matches, and then "Wounded heroes", in a fight where a hero really falls.

After that: the seven Lab abilities (which stay, then their own effects), and the balance of free picks with hero pieces.
If fights are still never lost, lower `rageAfter` (35) first. "Wounded heroes" should only become the default together with
harder bosses, since it makes the game easier.
