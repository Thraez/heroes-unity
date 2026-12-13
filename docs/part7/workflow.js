export const meta = {
  name: 'heroes-part7',
  description: 'Heroes part 7: eight worktree tracks, merge and wire, one Unity verification',
  whenToUse: 'Run once after step 0 in docs/part7-plan.md is committed and the user has said go.',
  phases: [
    { title: 'Build', detail: 'T1 to T8 in parallel worktrees, fxcheck only' },
    { title: 'Integrate', detail: 'merge the branches, wire cross-track hooks, designer guide' },
    { title: 'Verify', detail: 'one Unity pass: BuildAll, EditMode, PlayMode Part7;Menus' },
  ],
}

// The spec is docs/part7-plan.md (sections 1 to 3 hold every gap, file list and contract). Evidence with file:line on
// both sides is in docs/part7/sweep-*.md. The HTML reference is `git -C C:/Users/pvpro/Documents/lane-game show
// heroes-vfx:heroes.html` (read only, never switch that repo's branch).
// args (optional): { decisions: { D2: 'full', D3: 'feed', D4: true, D5: 'keep', D6: 'drop', D7: true } }

const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const D = Object.assign({ D2: 'full', D3: 'feed', D4: true, D5: 'keep', D6: 'drop', D7: true }, (args && args.decisions) || {})

const RESULT = {
  type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'notes'],
  properties: {
    branch: { type: 'string', description: 'your worktree branch name (git branch --show-current)' },
    commit: { type: 'string', description: 'your last commit hash' },
    files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string', description: 'the last line check.sh printed' },
    notes: { type: 'string', description: 'what you did not finish, what to look at in the screenshots, ideas you did not build' },
  },
}

const COMMON = `You are one worker of eight on the Heroes Unity project (a match-3 hero boss fight ported from one HTML file).
You run in your own git worktree of ${REPO}. Read in this order: AGENTS.md, docs/part7-plan.md sections 1 to 3 (your
track's rows and the contracts), then the sweep file your brief names in docs/part7/ for file:line evidence.

Rules, each with its reason:
- Edit only the files your brief lists. Seven other workers edit the rest in parallel and the merge must be conflict free.
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port; the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
  New .cs files are fine without a .meta.
- Never use Time.timeScale and never hold the rules: effects hold what is shown (HeroesFx.Hold*), see AGENTS.md.
- Never launch Unity: one instance per project, and the lead runs a single Unity pass after the merge.
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx (read only references).
- Read a file before you Write or Edit it, since the tool refuses otherwise. Skip update_plan and wrap_up; they only work
  in the main session.
- Code comments and any in-game text: plain words, no em dashes.

Done means: from your worktree root,
  HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh
prints "fxcheck OK" (it compiles VFX, Presentation, Editor and the test assemblies). Keep going until it does; stop early
only if blocked. Then stage your files by path (never git add -A) and commit on your worktree branch with a plain message
ending in the line "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>". Return branch, commit, files, the
fxcheck line and notes. Mention extra ideas in notes instead of building them.

Screenshot tests: your new PlayMode file uses [Category("Part7")] and follows the pattern in
Assets/Heroes/Tests/PlayMode/ShowcaseColossus.cs and FxCapture.cs (PNG into _run/fx/, named after your track). Keep it to
2 to 4 shots; the lead judges them after the single Unity run.
`

const PAINTED = (boss, file, slug, test, extra) => `Track: painted ${boss} fight view (gap G1${extra ? ', ' + extra.gaps : ''}).
Edit only: Assets/Heroes/Presentation/Boss/${file}; new Assets/Heroes/Tests/PlayMode/${test}.
Sweep: docs/part7/sweep-effects.md section 2 ("Painted art, what the other three need").
The art is imported: Assets/Heroes/Art/Bosses/${slug}/ (bust, -splash, -cutin, -figure, -fx, -bg, -break) and reached in
code through HeroArtLibrary.BossArt(BossName) exactly as Boss/Colossus.cs does. Copy Colossus.cs's painted path into your
file (do not edit Colossus.cs, BossView.cs, BossStage.cs or BossPaint.cs; another worker owns them): a static UseArt flag
(tests flip it for a fallback capture), the figure as one posed body in a holder under BossPose, landmark UV constants read
from the PNG (open the images with Read and measure; contact sheet C:/Users/pvpro/Documents/heroes-art-raw/${slug}-contact-sheet.png),
markers and impacts placed at those landmarks, the -break image swapped in on mega break for about 1.6 s and on death, the
-bg dimmed and tinted behind the boss, and a 0.6 s -cutin band at mega start. Keep the code-drawn body as the fallback
when an image is missing. Keep every attack's four beats (target, warning, shot, impact) reading on the painting.
${extra ? extra.text : ''}
Screenshots: idle, a telegraph, mega start with the cutin band, and the break pose.`

const TRACKS = [
  { key: 'T1-rime', model: 'sonnet', brief: PAINTED('Rime Warden', 'RimeWarden.cs', 'rime-warden', 'ShowcasePaintedRime.cs', {
      gaps: '', text: "Art notes: the -fx wall covers the right 40% of the frame fully opaque; leave it unused unless you mask it. The break pose holds a short broken blade." }) },
  { key: 'T2-veil', model: 'sonnet', brief: PAINTED('Veil Tyrant', 'VeilTyrant.cs', 'veil-tyrant', 'ShowcasePaintedVeil.cs', null) },
  { key: 'T3-cinder', model: 'sonnet', brief: PAINTED('Cinder Swarm', 'CinderSwarm.cs', 'cinder-swarm', 'ShowcasePaintedCinder.cs', {
      gaps: 'G14 Cinder part', text: "Also: the mega release dims the background to 60 percent like Rime and Veil do (Fx.Dim); the moths are 30 to 46 px and do not read, make them about 1.5x and brighter. Art notes: the bust reads as a cloud more than a fist and the break pose is sparse, so keep code embers around the break pose." }) },

  { key: 'T4-bossstage', model: 'sonnet', brief: `Track: boss stage, marker and Colossus polish (gaps G3 strikes, G7, G14 Colossus, G15 boss kinds).
Edit only: Assets/Heroes/Presentation/Boss/BossView.cs, BossStage.cs, BossPaint.cs, Colossus.cs; new Assets/Heroes/Tests/PlayMode/ShowcaseStrikes.cs.
Sweeps: docs/part7/sweep-effects.md (gaps 1, 4, 11 and section 2), docs/part7/sweep-fight-hud.md (boss line row).
Do:
1. Plain strikes and slashes land with an impact frame like the HTML FX_T (strike 2 frames), in BossView.Land, for all four bosses.
2. The target marker gets the HTML's three states Watch, Lock, Fire (heroes.html fxDrawMarker ~1114): the Fire state, an
   aim line from boss to target, and a kind icon (fxIcon ~1086, the colour-blind cue).
3. Add public static string BossStage.InFlight (read only): the label of the attack whose beat is showing, null otherwise,
   worded like heroes.html fxBossLine (~1080). Do not wire it into the HUD; the integrate step does.
4. Add public static bool BossStage.PreviewAttack(string kind) for kind strike, sweep, open or piece: plays that attack's
   beats on the current boss view without touching the rules; false when no fight or view. Do not add Lab buttons.
5. Colossus: mega release dims the background to 60 percent like Rime and Veil (Fx.Dim); use the unused -fx image
   (art.fx) as an overlay where the HTML or docs/boss-chatgpt-messages.md says it belongs, or as the mega glow.
Contract: three other workers subclass BossView in parallel. Add members, but rename nothing and change no signature they
use. Screenshots: a strike impact frame, the marker in Fire with its aim line, Colossus mega dim.` },

  { key: 'T5-director', model: 'sonnet', brief: `Track: effects director and kit (gaps G3 down, G4, G8, G13, G20, impact-frame capture).
Edit only: Assets/Heroes/Presentation/HeroesFx.cs, DamageNumbers.cs, RareKit.cs, Assets/Heroes/VFX/*.cs; new Assets/Heroes/Tests/PlayMode/ShowcaseLoss.cs.
Sweep: docs/part7/sweep-effects.md (gaps 1, 2, 10, 11, 12, 13 and section 5).
Do:
1. A downed hero ("down" event): H4 hit-stop, S4 shake and an impact frame, like the HTML.
2. Loss drain: on a lost fight ("over" with won false), after the killing beat ends, the screen drains to grey over 600 ms
   (heroes.html fxDrawLoss ~1143). Build it in FxStage (a saturation or grey overlay layer) and trigger it from HeroesFx.
3. The effects clock pauses with the game: FxStage.cs:102 ticks regardless. Freeze FxClock while HeroesGame.Paused (read it
   through HeroesFx's game reference), so effects do not finish behind the pause menu. Keep HeroesFx.HoldRules working.
4. Small event looks the HTML has: unhush, rushhit, unban, places rings, team-up member rings, the nextboss flash and card
   rings, the damage multiplier chip (DamageNumbers), frost hit-stop. See the sweep rows for the HTML lines.
5. Reduced motion turns impact frames into a local flash at the target instead of a full-screen frame.
6. In the showcase file, one capture exactly at an ability impact frame so the lead can judge stroke strength (State.md
   calls the strokes faint; that is unproven).
Do not edit Cutscene.cs, BoardFx.cs, BoardLook*.cs or Boss/ (other workers). Screenshots: loss drain mid-way and done, a
downed hero impact, the impact-frame capture.` },

  { key: 'T6-board-cutscene', model: 'sonnet', brief: `Track: board effects and cutscene (gaps G10, G11, G12, G15 play all and finisher).
Edit only: Assets/Heroes/Presentation/BoardFx.cs, BoardLook.cs, BoardLookGems.cs, Cutscene.cs, CutinBeat.cs, Abilities/*.cs; new Assets/Heroes/Tests/PlayMode/ShowcasePieces.cs.
Sweep: docs/part7/sweep-effects.md (gaps 5, 6, 8 and the board and cutscene rows).
Do:
1. Boss pieces: distinct looks for place, dent, crack, clear and defuse (now one shared ring); a spike boom with a spear and
   an impact frame; fix "piece free" ringing cell 0 (it must use the event's cell).
2. Board specials one tier heavier to match the HTML: blast impact frames and name stamps; hit-stop on chain and 5-match.
3. Cutscene name card gets the effect line (ability text) like heroes.html cdNameCard (~1371); full-mode camera push 1.14
   instead of 1.06 (heroes.html cdCamera ~1331).
4. Add public bool CutsceneDirector.PreviewAll(): queues every kind as previews one after another; make Preview("finisher")
   play the nuke shot as the finisher preview (heroes.html cdStartTest ~1226). Cine.Active stays true during previews. Do
   not add Lab buttons; the integrate step does.
Do not edit HeroesFx.cs, Boss/ or VFX/ (other workers). Screenshots: a piece spike boom, a crack, a blast with its stamp,
the name card with the effect line.` },

  { key: 'T7-flow-hud', model: 'sonnet', brief: `Track: fight flow, HUD, input, menus and the fight launcher (gaps G2, G5, G6, G9, G16 to G19, G21; editability E1, E7).
Edit only: Assets/Heroes/Presentation/HeroesGame.cs, HeroesGame.Hud.cs, HeroesGame.Input.cs, HeroesGame.Flow.cs, HeroesFeel.cs,
Screens/*.cs, Settings/*.cs; new Assets/Heroes/Editor/HeroesFightLauncher.cs; Assets/Heroes/Tests/PlayMode/MenuShots.cs; new Assets/Heroes/Tests/PlayMode/ShowcaseHud.cs.
Sweeps: docs/part7/sweep-fight-hud.md and docs/part7/sweep-menus-settings.md.
Do:
1. G2: blocked-move banners are white on white (HeroesGame.Input.cs passes Color.white; Hud.cs:460 uses it as the box
   colour). Give the banner a dark box and readable text, like the HTML message line.
2. G5: the results screen opens after the cutscene ends plus UiTheme.resultsDelay, not 1.1 s after g.over
   (Screens/FightHostAdapter.cs:48, HeroesApp.cs:250). Use the existing game.Director.Cine.Active.
3. G6: no swap or tap while game.Director.Cine.Active (this covers previews); add IFightHost.Busy (boost offer or cutscene
   showing) and ignore the boss-info tap while busy (HeroesApp.cs:114, 212).
4. G9: the one-line note after a cast like heroes.html 1651-1664 ("Rush! Swap fast", "Boss burning", "Healed 24%").
5. G16 (decision D7 = ${D.D7}): ${D.D7 ? 'a Settings button on boss select that opens the short Settings panel.' : 'skip.'}
6. G17 (decision D2 = ${D.D2}): ${D.D2 === 'full' ? 'hero busts with art at full opacity on cards (HeroesGame.cs:370, Hud.cs:514).' : 'leave bust opacity.'}
7. G18: HUD status tags for ban and forge as well as hex and burn, lasting as long as the effect does in the rules.
8. G19: unban toast; the pause gate switch greyed in timed mode; a queued hero pulses instead of glowing once; in Lab, move
   Fast effects and Reduced motion out of "Rules switches" into their own small heading.
9. G21: boss hp bar in the top row of the boss panel like the HTML (cosmetic; keep it clear of the boss views).
10. E7: read HeroesFeel.hurtFlashTime and bigHitScale where HeroesGame hard-codes those values today.
11. E1: Editor window Heroes > Fight Launcher (new Editor/HeroesFightLauncher.cs): boss dropdown (the run or one boss),
    five team slots (pick per colour, names from the catalog), seed, the Lab switches, level, rank, mode, and a Play button.
    It stores a static HeroesApp.PendingOptions (GameOptions) and enters Play mode; HeroesApp starts that fight instead of
    boss select when PendingOptions is set, then clears it. Opening Main.unity first if it is not open.
12. Decision D5 = ${D.D5}: ${D.D5 === 'keep' ? 'team, boss, mode and contracts stay remembered between launches; no change.' : 'stop persisting team, boss, mode and contracts.'}
Do not edit HeroesFx.cs, Cutscene.cs, Boss/, Board*.cs or Data/ (other workers). Screenshots: a blocked-move banner, boss
select with the Settings button, the cast note line.` },

  { key: 'T8-data-editor', model: 'opus', brief: `Track: data and Editor tools for a designer (editability E2 to E6).
Edit only: Assets/Heroes/Presentation/Data/*.cs, HeroesPalette.cs, HeroArtLibrary.cs, Assets/Heroes/Editor/HeroesDataMenu.cs,
ArtImport.cs, ArtInbox.cs, HeroesSceneMenu.cs; new Assets/Heroes/Editor/RuleWordDrawer.cs, HeroArtLibraryEditor.cs,
ArtPostprocessor.cs, Assets/Heroes/Presentation/Data/RulesTuning.cs, Data/RuleWordAttribute.cs, Assets/Heroes/Tests/EditMode/RulesTuningTests.cs.
Sweep: docs/part7/sweep-editability.md (every row has file:line evidence).
Do:
1. E2 art library safety: ArtImport.Rebuild merges into the existing lists instead of clearing them (hand-set sprites
   survive); an AssetPostprocessor gives any PNG under Assets/Heroes/Art/ sprite import settings; a custom inspector on
   HeroArtLibrary lists every hero and boss from the catalog with each slot and empty slots marked; heroes with only a bust
   get entries. Keep HeroArtLibrary's public field names and methods unchanged: the boss views compile against them.
2. E3 colour assets: a menu method, called from HeroesDataMenu.BuildAll, creates Resources/UiTheme.asset and
   Resources/HeroesPalette.asset from the code defaults when missing (never overwrite an existing one). Decision D3 = ${D.D3}:
   ${D.D3 === 'feed' ? 'BossAsset body, rim, accent and core colours feed HeroesPalette boss colours (asset wins over code default).' : 'delete the unread BossAsset colour fields.'}
   Tooltip or remove the unread BossAsset.logicBody and logicRim. Keep HeroesPalette's public API unchanged.
3. E4 rule words: a [RuleWord("kind")] style attribute (runtime assembly) on HeroAsset and BossAsset string fields kind,
   passive, want, pattern[], mega.kind, pieces[], rule, and an Editor drawer offering the valid words read from Logic at
   edit time (storage stays a string). Heroes > Data > Validate catalog reports unknown words and names that match no
   rules entry; OnValidate warns on a name mismatch.
4. E5 (decision D4 = ${D.D4}): ${D.D4 ? `a RulesTuning ScriptableObject for the mutable rules data in Logic/Data.cs (boosts, shape numbers and text,
   wants text, rarity costs, TeamupAuto, TeamupTap, TeamupFinisher, BoostAt), applied beside the catalog with snapshot and
   restore the same way HeroesCatalog applies hero and boss data; BuildAll creates Resources/RulesTuning.asset from the code
   values. New EditMode test RulesTuningTests.cs: with the default asset applied, the parity bot fingerprint still matches
   (reuse the helpers in Tests/EditMode/ParityTests.cs, do not edit that file). Const values stay locked.` : 'skip.'}
5. E6: Heroes > Play > Play from Main (opens Assets/Heroes/Scenes/Main.unity and enters Play); add a 1080 x 2400 Game view
   size if the Editor API allows it from a menu; Sync favourites asks before overwriting favourite ticks set in the Inspector.
New assets can only be made inside Unity, so make sure BuildAll calls every creation step; the lead runs it once in the
Verify phase. Screenshots: none needed; list in notes what the lead should click to check.` },
]

phase('Build')
const built = await parallel(TRACKS.map(t => () =>
  agent(COMMON + '\n' + t.brief, { label: t.key, phase: 'Build', isolation: 'worktree', model: t.model, schema: RESULT })))
const ok = [], dropped = []
built.forEach((r, i) => (r && /fxcheck OK/.test(r.fxcheck) ? ok : dropped).push(r ? { ...r, key: TRACKS[i].key } : { key: TRACKS[i].key }))
log(`${ok.length}/${TRACKS.length} tracks passed fxcheck` + (dropped.length ? `; left out of the merge: ${dropped.map(d => d.key).join(', ')}` : ''))

phase('Integrate')
const MERGE = {
  type: 'object', required: ['merged', 'commit', 'fxcheck', 'notes'],
  properties: { merged: { type: 'array', items: { type: 'string' } }, commit: { type: 'string' }, fxcheck: { type: 'string' }, notes: { type: 'string' } },
}
const merged = await agent(`You integrate part 7 of the Heroes Unity project in ${REPO} (main checkout, branch main).
Read AGENTS.md and docs/part7-plan.md sections 3 and 4. Never push, stash, reset or switch branches; stage by path, never
git add -A; never edit Assets/Heroes/Logic/; never write .meta or asset YAML; never launch Unity. Other sessions may share
this checkout: if git status shows changes that are not yours before you start, leave them alone and report them.
1. Merge these worktree branches into main one at a time with git merge --no-ff, message "Merge part 7 <key>". The file
   sets are disjoint, so a conflict means something went wrong: stop that merge (git merge --abort), skip that branch and
   report it. Branches: ${JSON.stringify(ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit, notes: r.notes })))}
2. Wire the cross-track hooks, only for branches that merged:
   - HeroesGame.Hud.cs boss line: while BossStage.InFlight is not null, show it instead of the next plan (heroes.html fxBossLine).
   - Lab Dev "Cutscene preview": buttons for "Play every cutscene" (CutsceneDirector.PreviewAll), "Preview finisher"
     (Preview("finisher")) and the boss kinds strike, sweep, open, piece (BossStage.PreviewAttack), through new IFightHost
     methods implemented in Screens/FightHostAdapter.cs. Previews may stay mid-fight only; note it if so.
3. Write docs/designer-guide.md from the merged code, for the owner who edits in the Unity Editor without reading code:
   how to change heroes, bosses, abilities, attack patterns, rules tuning, settings, colours, art (inbox and library
   inspector), effect feel; the valid rule words; which values are locked by the parity tests and why; the Fight Launcher
   and Play from Main; that saved PlayerPrefs beat asset defaults and how to clear them. Plain words, no em dashes, short.
   Link it from README.md "Common changes".
4. Run sh Tools/fxcheck/check.sh until it prints fxcheck OK, then commit your changes by path ending in
   "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Return the merged keys, your commit, the fxcheck line and notes (skipped branches, anything unwired).`,
  { label: 'integrate', phase: 'Integrate', model: 'sonnet', schema: MERGE })

phase('Verify')
const VERIFY = {
  type: 'object', required: ['buildAll', 'editMode', 'playMode', 'errors', 'pngs', 'notes'],
  properties: {
    buildAll: { type: 'string' }, editMode: { type: 'string', description: 'passed/total and any failing test names' },
    playMode: { type: 'string', description: 'passed/total and any failing test names' },
    errors: { type: 'array', items: { type: 'string' }, description: 'error CS and Shader error lines' },
    pngs: { type: 'array', items: { type: 'string' } }, notes: { type: 'string' },
  },
}
const verified = await agent(`You run the single Unity verification for part 7 in ${REPO} (Git Bash). Unity allows one
instance per project: first check tasklist for Unity.exe with this project open; if it is open, stop and report that
instead of running anything. Never push, stash, reset or switch branches.
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)" from the repo root. Run in order, each
with a 600000 ms timeout:
1. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/p7-build.log"
2. "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/p7-edit.xml" -logFile "$P/_run/p7-edit.log"
3. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Part7;Menus" -testResults "$P/_run/p7-play.xml" -logFile "$P/_run/p7-play.log"
After each, grep its log for "error CS" and "Shader error" (a run can exit 0 with compile errors). On a compile error,
fix only that error in the file it names (never in Assets/Heroes/Logic/, never .meta or asset YAML), run
sh Tools/fxcheck/check.sh, and rerun that step; at most two fix rounds, then report. Do not fix failing tests or visuals:
report them. Commit any fix by path. Do not commit the new .meta files or assets; the lead reviews and commits them.
Return the results, every error line, the PNG paths written to _run/fx/ during step 3 (newer than the run start), notes.`,
  { label: 'unity', phase: 'Verify', model: 'sonnet', effort: 'low', schema: VERIFY })

return { built: ok, dropped, merged, verified }
