export const meta = {
  name: 'heroes-part8',
  description: 'Heroes part 8 in three stages (prep, polish, migrate): judge and polish effects, numbers into tuning assets, final docs',
  whenToUse: 'Run one stage per go, in order, with args.stage set; the lead reviews between stages (docs/part8-plan.md, Start here).',
  phases: [
    { title: 'Prep', detail: 'baseline screenshots twice, two judges, tuning framework, hero art prompts, parity re-audit' },
    { title: 'Build', detail: 'W1 to W7 in parallel worktrees, fxcheck only' },
    { title: 'Integrate', detail: 'merge the track branches into main' },
    { title: 'Verify', detail: 'one Unity pass with screenshot diff' },
    { title: 'Docs', detail: 'designer guide, README and State.md final (migrate stage only)' },
  ],
}

// Spec: docs/part8-plan.md. Sections 4 and 5 hold the tunables rule, file groups and contracts.
// args: { stage: 'prep' | 'polish' | 'migrate', decisions?: {...}, skip?: ['W2', ...] }
//   decisions defaults below; skip lists tracks the lead found nothing for (a track is also skipped when it reports
//   that the list has no rows for it).

const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const A = args || {}
const STAGE = A.stage || 'prep'
const D = Object.assign({
  artFull: [],            // D2: heroes (slugs) that get all seven art messages; the rest get the bust message only
  picks: 'user',          // D3: 'user' picks from contact sheets, or 'session'
  previews: 'standin',    // D4: 'standin' quiet fight behind the Lab panel, or 'hide' the buttons outside a fight
  polish: 'must+should',  // D5: or 'must'
  bossMigrate: 'painted', // D6: 'painted' placement only, or 'skip' boss views in migrate
}, A.decisions || {})
const SKIP = new Set(A.skip || [])
const CATS = 'Showcase;Part7;Part8;Menus'
const P = 'Assets/Heroes/Presentation'

const RULES = `Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
  New .cs files are fine without a .meta.
- Never use Time.timeScale and never hold the rules: effects hold what is shown (HeroesFx.Hold*), see AGENTS.md.
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx except to read; never switch a branch there. The HTML
  game is: git -C C:/Users/pvpro/Documents/lane-game show heroes-vfx:heroes.html (copy it to your scratchpad to open it).
- Never push, stash, reset or switch branches in ${REPO}; stage files by path, never git add -A. Other sessions share it.
- Read a file before you Write or Edit it, since the tool refuses otherwise. Take a screenshot before clicking by
  coordinate. Skip update_plan and wrap_up; they only work in the main session.
- Comments, docs and any in-game text: plain words, no em dashes. Editor Play mode is the only target; never add or
  mention a player build.`

const NO_UNITY = `- Never launch Unity: one instance per project, and a single verify agent runs it after the merge.`

const WORKER = (stageText, author = 'Claude Sonnet 5.5') => `You are one worker of up to seven on the Heroes Unity project (a match-3 hero boss fight
ported from one HTML file to Unity 6000.3.6f1). You run in your own git worktree of ${REPO}. Read AGENTS.md, then
docs/part8-plan.md sections 4 and 5 (your track, its files and the contracts).
${RULES}
${NO_UNITY}
- Edit only the files your track lists, plus new files the plan allows your track. The other workers edit the rest in
  parallel and the merge must be conflict free.
${stageText}
Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK" (it compiles VFX, Presentation, Editor and both test assemblies). Keep going until it does; stop early only
if blocked. Then stage your files by path and commit on your worktree branch with plain messages ending in the line
"Co-Authored-By: ${author} <noreply@anthropic.com>". Return branch, commit, files, the fxcheck line and notes.
Mention extra ideas in notes instead of building them. If the stage gives your track nothing to do, change nothing and
return skipped: true.`

const RESULT = {
  type: 'object', required: ['skipped', 'branch', 'commit', 'files', 'fxcheck', 'notes'],
  properties: {
    skipped: { type: 'boolean', description: 'true when there was nothing for this track and nothing changed' },
    branch: { type: 'string', description: 'git branch --show-current in your worktree' },
    commit: { type: 'string', description: 'your last commit hash, empty when skipped' },
    files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string', description: 'the last line check.sh printed' },
    notes: { type: 'string', description: 'rows not done and why, what to look at in the screenshots, ideas not built' },
  },
}

// The seven file groups, shared by polish and migrate (plan section 5).
const TRACKS = [
  { key: 'W1', name: 'boss stage and Colossus', files: [`${P}/Boss/BossView.cs`, `${P}/Boss/BossStage.cs`, `${P}/Boss/BossPaint.cs`, `${P}/Boss/Colossus.cs`],
    polish: 'Also: the painted views read the boss rim colour through the existing HeroesPalette boss entry (BossAsset feeds it) as a rim light or outline where it reads, for Colossus here. You may add members to BossView and BossStage but rename nothing and change no signature RimeWarden, VeilTyrant or CinderSwarm use.',
    migrate: 'Colossus painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing), plus BossStage marker, aim line and beat numbers. Fallback body geometry stays.' },
  { key: 'W2', name: 'Rime Warden', files: [`${P}/Boss/RimeWarden.cs`], boss: true,
    polish: 'Also: the -fx image (Art/Bosses/rime-warden/rime-warden-fx.png) covers the right 40% fully opaque; use it masked or faded where it belongs, or leave it unused and say why in a code comment. Read the rim colour from the HeroesPalette boss entry where it reads.',
    migrate: 'Painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing). Fallback body geometry stays.' },
  { key: 'W3', name: 'Veil Tyrant', files: [`${P}/Boss/VeilTyrant.cs`], boss: true,
    polish: 'Also: use the unused -fx image where docs/boss-chatgpt-messages.md says it belongs, or leave it unused and say why in a code comment. Read the rim colour from the HeroesPalette boss entry where it reads.',
    migrate: 'Painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing). Fallback body geometry stays.' },
  { key: 'W4', name: 'Cinder Swarm', files: [`${P}/Boss/CinderSwarm.cs`], boss: true,
    polish: 'Also: the stray white arc at the top of the mega cutin (${REPO}/_run/fx/part7_cinder_mega_cutin.png, or the same name under ${REPO}/_run/p8/base-a/; find what draws it and remove or tint it). Use the unused -fx image or say why not in a code comment. Read the rim colour from the HeroesPalette boss entry where it reads.',
    migrate: 'Painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing). Fallback body geometry stays.' },
  { key: 'W5', name: 'cutscene and abilities', files: [`${P}/Cutscene.cs`, `${P}/CutinBeat.cs`, `${P}/Abilities/*.cs`],
    polish: '', migrate: 'Timings, positions, sizes, colours and counts in each ability file and the cutscene director. Base cutscene length and hit time are locked by parity (designer guide, Locked values): leave those.' },
  { key: 'W6', name: 'board and kit', files: [`${P}/BoardFx.cs`, `${P}/BoardLook.cs`, `${P}/BoardLookGems.cs`, `${P}/DamageNumbers.cs`, `${P}/HeroesFx.cs`, `${P}/RareKit.cs`, 'Assets/Heroes/VFX/*.cs'],
    polish: 'Also: the part 7 board effects branch (commit f0c00aa) merged with no worker notes; the judge rows on pieces_*.png (in ${REPO}/_run/p8/base-a/) are yours.',
    migrate: 'Board looks, special and piece effects, damage numbers, director timings, the Rare kit. VFX/FxFeel is already an asset: leave it.' },
  { key: 'W7', name: 'HUD and menus', files: [`${P}/HeroesGame.cs`, `${P}/HeroesGame.Hud.cs`, `${P}/HeroesGame.Input.cs`, `${P}/HeroesGame.Flow.cs`, `${P}/HeroesFeel.cs`, `${P}/Screens/*.cs`, `${P}/Settings/*.cs`],
    polish: D.previews === 'standin'
      ? 'Also (decision D4): Lab preview buttons work from boss select. When no fight runs, Screens/LabPanel.cs and FightHostAdapter.cs start a quiet stand-in fight behind the panel (default boss and team, no saved choices touched), play the preview, and close it when the Lab closes. Use only IFightHost and the existing CutsceneDirector.PreviewAll, Preview and BossStage.PreviewAttack. HeroesApp never touches HeroesGame directly (AGENTS.md).'
      : 'Also (decision D4): hide the Lab preview buttons when no fight is running, with one line saying previews work from the pause menu.',
    migrate: 'HUD and menu positions, sizes, colours and timings. Put them in Screens/UiTheme.cs (it already loads from Resources) or a new HUD tuning class; one class per source file either way.' },
]

function trackList(tracks) {
  return tracks.filter(t => !SKIP.has(t.key) && !(STAGE === 'migrate' && t.boss && D.bossMigrate === 'skip'))
}

function filesText(t) { return `Edit only: ${t.files.join(', ')}.` }

async function build(stageBrief) {
  phase('Build')
  const run = trackList(TRACKS)
  const dropped = TRACKS.filter(t => !run.includes(t)).map(t => t.key)
  if (dropped.length) log(`Not run this stage: ${dropped.join(', ')}`)
  const out = await parallel(run.map(t => () =>
    agent(WORKER(stageBrief(t)), { label: `${STAGE}:${t.key}`, phase: 'Build', isolation: 'worktree', model: 'sonnet', schema: RESULT })))
  const ok = [], left = []
  out.forEach((r, i) => {
    const key = run[i].key
    if (r && r.skipped) left.push({ key, why: 'skipped: nothing to do' })
    else if (r && /fxcheck OK/.test(r.fxcheck) && r.commit) ok.push({ ...r, key })
    else left.push({ key, why: r ? `no fxcheck OK: ${r.fxcheck}` : 'agent returned nothing', notes: r && r.notes })
  })
  log(`${ok.length} tracks ready to merge` + (left.length ? `; left out: ${left.map(l => `${l.key} (${l.why})`).join(', ')}` : ''))
  return { ok, left }
}

const MERGE = {
  type: 'object', required: ['merged', 'skipped', 'commit', 'fxcheck', 'notes'],
  properties: {
    merged: { type: 'array', items: { type: 'string' } }, skipped: { type: 'array', items: { type: 'string' } },
    commit: { type: 'string' }, fxcheck: { type: 'string' }, notes: { type: 'string' },
  },
}

async function integrate(ok) {
  phase('Integrate')
  if (!ok.length) { log('Nothing to merge'); return null }
  return agent(`You merge part 8 ${STAGE} branches of the Heroes Unity project into main in ${REPO} (the main checkout).
Read AGENTS.md and docs/part8-plan.md section 5.
${RULES}
${NO_UNITY}
- If git status shows changes that are not yours before you start, leave them alone and report them.
1. Merge these worktree branches into main one at a time with git merge --no-ff -m "Merge part 8 ${STAGE} <key>". The
   file sets are disjoint, so a conflict means something went wrong: git merge --abort, skip that branch, report it.
   Branches: ${JSON.stringify(ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit })))}
2. Run sh Tools/fxcheck/check.sh until it prints fxcheck OK. If a fix is needed across two tracks' files, make the
   smallest fix and commit it by path, message ending "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Return merged keys, skipped keys, your last commit (or the last merge commit), the fxcheck line and notes.`,
    { label: `${STAGE}:integrate`, phase: 'Integrate', model: 'sonnet', schema: MERGE })
}

const VERIFY = {
  type: 'object', required: ['buildAll', 'editMode', 'playMode', 'errors', 'diff', 'notes'],
  properties: {
    buildAll: { type: 'string' },
    editMode: { type: 'string', description: 'passed/total and failing test names' },
    playMode: { type: 'string', description: 'passed/total and failing test names' },
    errors: { type: 'array', items: { type: 'string' }, description: 'error CS and Shader error lines' },
    diff: { type: 'string', description: 'path of the diff report and its headline: how many PNGs over their noise floor, which' },
    notes: { type: 'string' },
  },
}

const UNITY_HEAD = `Unity allows one instance per project: first check tasklist for Unity.exe with this project open; if it
is open, stop and report that instead of running anything. From the repo root in Git Bash:
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)". Give each Unity command a 600000 ms
timeout; a PlayMode run with Showcase writes about 540 PNGs and may take longer, so if a command can outlast that,
start it with run_in_background and wait until its -testResults XML exists and the Unity process has exited. After each run grep its log for "error CS" and "Shader error" (a run can exit 0 with compile errors).
_run/ is git-ignored scratch output: empty _run/fx/ before each PlayMode run so only fresh PNGs are copied.`

async function verify(out, compare) {
  phase('Verify')
  return agent(`You run the single Unity verification for part 8 ${STAGE} in ${REPO}.
${RULES}
${UNITY_HEAD}
1. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/p8-${STAGE}-build.log"
2. "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/p8-${STAGE}-edit.xml" -logFile "$P/_run/p8-${STAGE}-edit.log"
3. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "${CATS}" -testResults "$P/_run/p8-${STAGE}-play.xml" -logFile "$P/_run/p8-${STAGE}-play.log"
   then copy _run/fx/ to ${out}/.
4. python Tools/shotdiff/shotdiff.py ${compare} ${out} --noise _run/p8/noise.csv --out ${out}-diff.md
   ${STAGE === 'migrate'
     ? 'The migration must not change any picture: every PNG over its noise floor is a regression to list by name.'
     : 'Polish changes pictures on purpose: list the changed PNGs so the lead can check each against the polish list.'}
   If _run/p8/noise.csv says the captures are too noisy to diff, say so in diff and skip the verdict.
On a compile error, fix only that error in the file it names (never in Assets/Heroes/Logic/, never .meta or asset YAML),
run sh Tools/fxcheck/check.sh, and rerun that step; at most two fix rounds, then report. Do not fix failing tests or
visuals: report them. Commit any fix by path with a message ending "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Do not commit .meta files or assets; the lead reviews and commits them. Return the results, every error line, the diff
headline and notes.`,
    { label: `${STAGE}:unity`, phase: 'Verify', model: 'sonnet', effort: 'low', schema: VERIFY })
}

// ---------------------------------------------------------------- prep
if (STAGE === 'prep') {
  phase('Prep')
  const BASE = {
    type: 'object', required: ['ok', 'editMode', 'playMode', 'errors', 'noise', 'notes'],
    properties: {
      ok: { type: 'boolean', description: 'true when both PlayMode runs finished and _run/p8/base-a exists' },
      editMode: { type: 'string' }, playMode: { type: 'string' },
      errors: { type: 'array', items: { type: 'string' } },
      noise: { type: 'string', description: 'noise headline: how many PNGs differ between the two runs, worst ones, whether diffing is usable' },
      notes: { type: 'string' },
    },
  }
  const ROWS = {
    type: 'object', required: ['file', 'rows', 'htmlCaptured', 'notes'],
    properties: {
      file: { type: 'string' }, rows: { type: 'number', description: 'rows written' },
      htmlCaptured: { type: 'boolean', description: 'true if you got stills from the HTML game in Playwright' },
      notes: { type: 'string' },
    },
  }
  const DOC = {
    type: 'object', required: ['files', 'notes'],
    properties: { files: { type: 'array', items: { type: 'string' } }, notes: { type: 'string' } },
  }

  const judge = (key, out, scope) => `You judge the Heroes Unity effects against the HTML game they were ported from, by
looking at pictures. Read AGENTS.md and docs/part8-plan.md section 3.
${RULES}
${NO_UNITY}
- Write only ${out}. Do not commit; the lead reviews it.
Your scope: ${scope}
Unity side: the PNGs in _run/p8/base-a/ (fresh captures of main; fall back to _run/fx/ if that folder is missing, and say
so). Open them with Read; shrink to contact sheets with PIL in your scratchpad when there are many. HTML side: the game
code (see the rules for how to get it), lane-game-vfx/docs/vfx-spec.md and cutscene-storyboards.md. Where a still from the
HTML helps, open your scratch copy in Playwright (file URL; ?fxslow slows effects) and screenshot it; if that fails, judge
from the code and say so.
Write ${out}: a short intro, then one table with columns ID (${key}1, ${key}2, ...), track (W1 to W7, the file owner from
plan section 5), tier (Must: a player notices in the first fights; Should: polish the HTML had; Later), file, problem,
evidence (PNG name and heroes.html:LINE), fix (concrete: what changes, by how much). Only real differences you can point
at; nothing that would touch Assets/Heroes/Logic/ or rules timing. Return the file, the row count, whether you captured
HTML stills, notes.`

  const [baseAndJudges, framework, prompts, parity] = await parallel([
    async () => {
      const base = await agent(`You take the part 8 baseline screenshots of the Heroes Unity project in ${REPO}, twice, to
measure how much the captures change between identical runs.
${RULES}
${UNITY_HEAD}
0. Write Tools/shotdiff/shotdiff.py (Python 3.12 with PIL, both are installed): shotdiff.py A B [--noise CSV] --out REPORT.md.
   For every PNG name in both folders: share of pixels whose largest channel difference is over 8, and the largest
   difference. With --noise, a PNG counts as changed only when its share is over twice its noise share plus 0.001; a PNG missing
   from the noise file (new shots) uses the median noise share.
   Report: a headline, the changed PNGs sorted worst first, PNGs only in one folder. Also a mode
   shotdiff.py A B --make-noise CSV that writes the per-PNG noise shares. Test it on two copies of one folder (zero
   changes) and on one edited PNG (one change).
1. "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/p8-base-edit.xml" -logFile "$P/_run/p8-base-edit.log"
2. PlayMode run A: "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "${CATS}" -testResults "$P/_run/p8-base-a.xml" -logFile "$P/_run/p8-base-a.log", then copy _run/fx/ to _run/p8/base-a/.
3. PlayMode run B: the same command with base-b names, then copy _run/fx/ to _run/p8/base-b/.
4. python Tools/shotdiff/shotdiff.py _run/p8/base-a _run/p8/base-b --make-noise _run/p8/noise.csv, and a report to
   _run/p8/noise.md. Diffing is usable when nearly every PNG is identical or close; say plainly if it is not, and which
   tests are noisy.
Do not commit; the lead reviews shotdiff.py. Do not fix anything in the game. Return the results.`,
        { label: 'prep:baseline', phase: 'Prep', model: 'sonnet', effort: 'low', schema: BASE })
      const judges = await parallel([
        () => agent(judge('E', 'docs/part8/polish-effects.md', 'board gems and specials, boss pieces (the part 7 board branch f0c00aa had no worker notes: judge _run/fx/pieces_*.png closely), damage numbers, impact frames, loss drain, all 17 cutscenes and the finisher, cutin beats.'),
          { label: 'prep:judge-effects', phase: 'Prep', model: 'opus', schema: ROWS }),
        () => agent(judge('S', 'docs/part8/polish-stage.md', 'the four painted boss views and their attacks (target, warning, shot, impact), the marker and boss line, break and death, the stray white arc at the top of the Cinder mega cutin (part7_cinder_mega_cutin.png), whether each boss -splash already shows in the menus (BossSelectScreen.cs:63, BossInfoModal.cs:63, TeamPickScreen.cs:31) and where the unused -fx images on Rime, Veil and Cinder could go, the HUD and menus at 1080 x 2400.'),
          { label: 'prep:judge-stage', phase: 'Prep', model: 'opus', schema: ROWS }),
      ])
      return { base, judges }
    },

    () => agent(WORKER(`Track P4: the tuning framework every migrate worker will copy (plan section 4, "Framework").
Edit only: Assets/Heroes/Editor/HeroesDataMenu.cs (one call added in BuildAll, nothing else); new
${P}/Tuning/TuningAsset.cs, new Assets/Heroes/Editor/TuningMenu.cs, new Assets/Heroes/Tests/EditMode/TuningTests.cs, new
docs/part8/tuning-pattern.md.
1. TuningAsset.cs: an abstract ScriptableObject base and a generic accessor Tuning<T>.I that loads Resources/Tuning/<T name>
   once, else creates an in-memory default with HideFlags.DontSave (copy the pattern of Screens/UiTheme.cs I). Code must
   run the same with no asset on disk. Check the runtime asmdef so it lands in the Presentation assembly.
2. TuningMenu.cs: Heroes > Data > Create tuning assets makes Assets/Heroes/Resources/Tuning/<T name>.asset for every
   non-abstract TuningAsset subclass found by reflection in the Presentation runtime assembly only (so a test-only
   subclass never gets an asset), never overwriting; a "Reset to code defaults" context menu item
   on any TuningAsset (asks first). BuildAll calls the create step.
3. TuningTests.cs (EditMode): every subclass makes a default instance with no null reference fields; Tuning<T>.I returns
   non-null with no asset. Add one small example subclass inside the test file only if no real subclass exists yet.
4. tuning-pattern.md: the recipe for migrate workers. What counts as a tunable and what stays (plan section 4), naming
   (<Source>Tuning, one class per source file, in ${P}/Tuning/), copying literals exactly as written, [Header], [Tooltip]
   in plain words, [Range] when obvious, nested [Serializable] groups for repeated shapes, how the source reads a value
   (cache Tuning<T>.I in a local at the top of a method, not per frame per field), one commit per source file, and a
   worked before and after example on a real 10 to 20 line excerpt from DamageNumbers.cs (doc only: do not edit that
   file). Say why polish lands before migration (an asset on disk beats the code default).
A Unity batchmode run may be using the project while you work and can lock or rewrite Library/ScriptAssemblies: if
fxcheck fails on a missing or locked DLL rather than your code, wait a few minutes and retry.`, 'Claude Opus 5.5'),
      { label: 'prep:framework', phase: 'Prep', isolation: 'worktree', model: 'opus', schema: RESULT }),

    () => agent(`You write the ChatGPT image messages for the 12 Heroes heroes that have no art, and the script that copies
picked images into the Unity art inbox. Work in ${REPO} (main checkout); write only the two files below; do not commit.
${RULES}
${NO_UNITY}
Heroes (slug, rarity, colour): pyra-flint Common Ember; pell-shoreling Common Tide; moss-tender Common Grove; dawn-kestrel
Common Sun; vey-duskling Common Dusk; orrin-stonevow Rare Sun; oska-deepfang Epic Tide; lio-briarshot Epic Grove;
quill-marrow Epic Dusk; brann-ashward Legendary Ember; garro-sunhammer Legendary Sun; ione-duskward Legendary Dusk.
Their design notes: C:/Users/pvpro/Documents/lane-game-vfx/docs/art-direction.md lines 76 to 238 (read the whole file
for palette and style rules). Abilities and numbers: Assets/Heroes/Data/Heroes/<slug>.asset.
1. docs/hero-art-chatgpt-messages.md in exactly the format of docs/rare-heroes-chatgpt-messages.md (read it whole, and
   lane-game-vfx/docs/chatgpt-messages.md): the same STYLE block word for word, how-to-run steps, a design notes section
   saying how each hero reads apart at card size from the others of its colour, then one chat per hero. Message 1 (setup
   and card bust, square, transparent background) for all 12. The full set (messages 2 to 7) only for: ${D.artFull.length ? D.artFull.join(', ') : 'none (decision D2: busts only)'}.
   Then the fix messages. Prompts describe style traits only and never name a game, studio, artist or character. The save
   names are slug.png and slug-slot.png. Image saving path: C:/Users/pvpro/Documents/heroes-art-raw/<slug>/.
   Add a short "Art session steps" section: one chat per hero, three to four variants of message 1, a contact sheet with
   C:/Users/pvpro/Documents/heroes-art-raw/_tools/sheet.py, ${D.picks === 'user' ? 'the user picks' : 'the session picks and the user may veto'}, then the copy script.
2. Tools/hero-art/copy_picks.py: the hero version of Tools/boss-art/copy_picks.py (read it). Picks JSON slug -> slot ->
   source path; hero slots bust, splash, cutin, char, fx, bg, figure with the aspect and alpha each needs (from the rare doc
   and Editor/ArtInbox.cs); it checks each file, copies passing ones into Assets/Heroes/Art/Inbox/ as slug.png or
   slug-slot.png (ArtInbox routes them on import), handles curly apostrophes in ChatGPT titles, and accepts the 17 hero
   slugs from Assets/Heroes/Data/Heroes. Test it on a temporary picks file pointing at existing PNGs copied to your
   scratchpad, with the inbox target overridden by a --out flag so the real inbox stays untouched.
Return the files and notes (heroes whose notes were thin, choices you made).`,
      { label: 'prep:hero-prompts', phase: 'Prep', model: 'opus', schema: DOC }),

    () => agent(`You re-audit sections 1 to 3 of docs/parity-checklist.md for the Heroes Unity project in ${REPO} (main
checkout). Write only that file, only sections 1 to 3 (headings "## 1. Screens and flow" through the end of "## 3. Fight
screen visuals and input"); do not commit.
${RULES}
${NO_UNITY}
Those sections still carry 13 Dec status on rows parts 5 to 7 built. Start from the audited tables in
docs/part7/sweep-menus-settings.md and docs/part7/sweep-fight-hud.md, the part 7 closures in State.md ("Closed in part 7")
and git log since a73d90f. For every row, check the Unity side in the code now and write the status (done, partial,
missing, not a gap, deliberate difference) with a Unity path:line as evidence, keeping the HTML evidence column. A row you
cannot prove from code gets "needs a screenshot", never a guess. Keep the table format and the row order; update the
counts in the file's intro if it has them. Return the file and notes: rows that changed status, rows still missing.`,
      { label: 'prep:parity', phase: 'Prep', model: 'sonnet', schema: DOC }),
  ])

  return { stage: STAGE, decisions: D, baseAndJudges, framework, prompts, parity,
    next: 'Lead: read _run/p8/noise.md, merge the judge files into docs/part8/polish-list.md and trim it, review and merge the framework branch, review and commit the prompts doc, copy script, shotdiff.py and parity sections. Then ask the user for the polish go.' }
}

// ---------------------------------------------------------------- polish
if (STAGE === 'polish') {
  const tiers = D.polish === 'must' ? 'Must' : 'Must and Should'
  const built = await build(t => `Stage: polish. Track ${t.key} (${t.name}).
${filesText(t)} New files allowed: Assets/Heroes/Tests/PlayMode/Part8${t.key}.cs with [Category("Part8")] and 2 to 4 shots
that show your changes (pattern: Assets/Heroes/Tests/PlayMode/FxCapture.cs and ShowcaseColossus.cs; PNG names start with
p8_${t.key.toLowerCase()}_).
Your rows: every row in docs/part8/polish-list.md whose track is ${t.key} and whose tier is ${tiers}. Each row names the
problem, the evidence (PNG in ${REPO}/_run/p8/base-a/, which is git-ignored and so only in the main checkout, and heroes.html:LINE) and the fix. Look at the PNG before you change the code.
${t.polish}
Some values already live in assets on disk that beat the code default: Resources/UiTheme, HeroesPalette, RulesTuning,
HeroesFxAssets, Presentation/HeroesFeel.asset and VFX/FxFeel.asset. Changing a field initializer in those classes changes
nothing on screen; list such fixes in notes as an asset change for the lead instead of editing the default.
Change only what the rows and this brief ask. Do not move numbers into assets in this stage (that is the next stage).
If you have no rows and the brief adds nothing, return skipped: true.`)
  const merged = await integrate(built.ok)
  const verified = merged ? await verify('_run/p8/polish', '_run/p8/base-a') : null
  return { stage: STAGE, decisions: D, built, merged, verified,
    next: 'Lead: judge the changed PNGs in _run/p8/polish-diff.md and the p8_* shots against the polish list, one fix round, then rerun PlayMode "Showcase;Part7;Part8;Menus" and copy _run/fx/ over _run/p8/polish/ so migrate diffs against the final pictures; commit metas by path. Then ask the user for the migrate go.' }
}

// ---------------------------------------------------------------- migrate
if (STAGE === 'migrate') {
  const built = await build(t => `Stage: migrate. Track ${t.key} (${t.name}).
${filesText(t)} New files allowed: one ${P}/Tuning/<Source>Tuning.cs per source file you migrate${t.key === 'W7' ? ' (or new fields in Screens/UiTheme.cs instead)' : ''}.
Follow docs/part8/tuning-pattern.md exactly; read it first, then ${P}/Tuning/TuningAsset.cs.
What to move: ${t.migrate}
The pictures must not change: field initializers copy each literal exactly as written, and every read gives the same value
at the same time as before. No polish, no renames of public members other files use. Work one source file at a time and
commit each on its own ("Tuning: <file> numbers into <Class>"). Read values through Tuning<T>.I cached in a local per
method, never a Resources.Load per frame. The verify agent diffs every screenshot against the polish captures afterwards.`)
  const merged = await integrate(built.ok)
  const verified = merged ? await verify('_run/p8/migrate', '_run/p8/polish') : null

  phase('Docs')
  const DOCS = {
    type: 'object', required: ['files', 'commit', 'notes'],
    properties: { files: { type: 'array', items: { type: 'string' } }, commit: { type: 'string' }, notes: { type: 'string' } },
  }
  const docs = await agent(`You write the final hand-over docs for the Heroes Unity project in ${REPO} (main checkout), for
the owner, who will run, tune and extend the game in the Unity Editor alone, without reading code. Read AGENTS.md,
docs/part8-plan.md section 6, State.md, README.md, docs/designer-guide.md, docs/part8/tuning-pattern.md, the new
${P}/Tuning/*.cs files, docs/hero-art-chatgpt-messages.md and Tools/hero-art/copy_picks.py.
${RULES}
${NO_UNITY}
Edit only docs/designer-guide.md, README.md and State.md.
1. designer-guide.md final: a "Layout and timing" section listing each tuning asset in Resources/Tuning (and UiTheme),
   what it holds and which screen or effect it changes, Reset to code defaults, and that an asset on disk beats the code
   default, so code edits no longer reach a value once its asset exists. Boss landmarks are now in the boss view assets:
   rewrite the Art paragraph that says new boss art needs a programmer. Add the steps for art for a hero (prompt doc, one
   chat per hero, contact sheet, copy script, inbox). Update the Lab preview paragraph to match the code. End with a
   short "When something looks wrong" list (saved PlayerPrefs hiding a default, an asset shadowing a code value, Validate
   catalog, the parity tests).
2. README.md final: what the project is, how to open it and press Play, where things live, links to the designer guide,
   State.md and docs/. Editor Play mode is the only target: no build or export steps.
3. State.md: match the code after part 8 (verify result: ${verified ? JSON.stringify({ editMode: verified.editMode, playMode: verified.playMode, diff: verified.diff }) : 'not run'}).
Plain words, no em dashes, short sentences of varied length, no filler sections. Check with grep that the three files
have no em dash. Commit the three files by path, message ending "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>".
Return files, commit and notes.`,
    { label: 'migrate:docs', phase: 'Docs', model: 'opus', schema: DOCS })

  return { stage: STAGE, decisions: D, built, merged, verified, docs,
    next: 'Lead: judge _run/p8/migrate-diff.md (any PNG over noise is a regression), commit Resources/Tuning assets and metas by path, update the handover.' }
}

throw new Error(`Unknown stage "${STAGE}": use prep, polish or migrate`)
