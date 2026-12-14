export const meta = {
  name: 'heroes-part9-fix',
  description: 'Heroes part 9 fix round: three judges read the screenshots, one fixer per track with findings, merge, one Unity pass',
  phases: [
    { title: 'Judge', detail: 'heroes, bosses, juice: verdict and fix rows per track from the contact sheets' },
    { title: 'Fix', detail: 'one worktree worker per track that has rows' },
    { title: 'Integrate', detail: 'merge into main' },
    { title: 'Verify', detail: 'one Unity pass, soak, new sheets' },
  ],
}
const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const P = 'Assets/Heroes/Presentation'
const RULES = `Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
- Never use Time.timeScale and never hold the rules (AGENTS.md).
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx except to read.
- Never push, stash, reset or switch branches in ${REPO}; stage files by path, never git add -A. Other sessions share it.
- Read a file before you Write or Edit it. Skip update_plan and wrap_up; they only work in the main session.
- Comments, docs and in-game text: plain words, no em dashes. Editor Play mode is the only target.`

const FILES = {
  H1: [`${P}/Abilities/Nuke.cs`, `${P}/Abilities/NukeSig.cs`, `${P}/Tuning/NukeTuning.cs`],
  H2: [`${P}/Abilities/HealX.cs`, `${P}/Abilities/HealXSig.cs`, `${P}/Tuning/HealXTuning.cs`],
  H3: [`${P}/Abilities/Shield.cs`, `${P}/Abilities/ShieldSig.cs`, `${P}/Tuning/ShieldTuning.cs`],
  H4: [`${P}/Abilities/Frenzy.cs`, `${P}/Abilities/FrenzySig.cs`, `${P}/Tuning/FrenzyTuning.cs`],
  H5: [`${P}/Abilities/Ban.cs`, `${P}/Abilities/BanSig.cs`, `${P}/Tuning/BanTuning.cs`],
  B1: [`${P}/Boss/BossStage.cs`, `${P}/Boss/BossView.cs`, `${P}/Boss/BossPaint.cs`, `${P}/Boss/Colossus.cs`, `${P}/Tuning/BossStageTuning.cs`, `${P}/Tuning/ColossusTuning.cs`],
  B2: [`${P}/Boss/RimeWarden.cs`, `${P}/Tuning/RimeWardenTuning.cs`],
  B3: [`${P}/Boss/VeilTyrant.cs`, `${P}/Tuning/VeilTyrantTuning.cs`],
  B4: [`${P}/Boss/CinderSwarm.cs`, `${P}/Tuning/CinderSwarmTuning.cs`],
  J1: [`${P}/BoardFx.cs`, `${P}/BoardLook.cs`, `${P}/BoardLookGems.cs`, `${P}/Tuning/BoardFxTuning.cs`, `${P}/Tuning/BoardLookTuning.cs`, `${P}/Tuning/BoardLookGemsTuning.cs`],
  J2: [`${P}/HeroesFx.cs`, `${P}/DamageNumbers.cs`, 'Assets/Heroes/VFX/*.cs', `${P}/Tuning/HeroesFxTuning.cs`, `${P}/Tuning/DamageNumbersTuning.cs`],
  J3: [`${P}/HeroesGame.cs`, `${P}/HeroesGame.Hud.cs`, `${P}/HeroesGame.Input.cs`, `${P}/HeroesGame.Flow.cs`, `${P}/HeroesFeel.cs`, `${P}/Screens/*.cs`, `${P}/Settings/*.cs`, `${P}/Tuning/HeroesGameHudTuning.cs`, `${P}/Tuning/HeroesGameTuning.cs`, `${P}/Tuning/UiKitTuning.cs`],
}

const JUDGE_SCHEMA = {
  type: 'object', required: ['file', 'tracks'],
  properties: {
    file: { type: 'string' },
    tracks: { type: 'array', items: {
      type: 'object', required: ['key', 'verdict', 'summary', 'fixes'],
      properties: {
        key: { type: 'string', description: 'H1..H5, B1..B4, J1..J3' },
        verdict: { type: 'string', enum: ['ship', 'fix', 'rework'] },
        summary: { type: 'string', description: 'two or three sentences: what the pictures show and what is wrong' },
        fixes: { type: 'array', items: { type: 'string' }, description: 'concrete fixes, each naming the shot, what is wrong, and the change with sizes, times or colours' },
      } } },
  },
}

const judge = (group, keys, extra) => agent(`You judge new effects of the Heroes Unity project (the user's own match-3 hero boss fight) by looking at
screenshots. Work in ${REPO} (main checkout). Read docs/part9-plan.md whole: section 1 says what was weak before, section
3 gives the picture each track had to reach.
${RULES}
- Never launch Unity. Write only docs/part9/judge-${group}.md. Do not commit.
Your tracks: ${keys.join(', ')}.
Evidence: contact sheets in _run/p9/sheets/ (p9_<track>.jpg for each track's own shots; ba_<name>.jpg are before and after
pairs, before on the left). The sheets are small: for every track open at least four of its full-size shots in
_run/p9/shots/ (names start p9_<track lower case>_) with Read, and more when a shot looks wrong; crop and enlarge
with PIL in your scratchpad when detail matters. Each worker's own notes say what each shot should show and what they
could not check: python -c can pull them from _run/p9/workflow-results.json (a JSON list of {label, result}; the
result has notes; the first 12 entries are the tracks in order H1..H5, B1..B4, J1..J3; print only your tracks).
The workers could not see their results, so expect: effects too faint or too small to notice, wrong position or
layer (behind the boss backdrop, off the card, over the name card), plates stretched or washed out by additive glow,
colour that does not say the element, shots taken at the wrong moment (then judge from neighbouring Showcase frames in
_run/p9/shots/ and ask for a better capture time), and things covering the board or HUD text. ${extra}
Judge as a player and as an art lead: would one frame tell you the element and the hero or boss? Does the attack have a
wind-up, a travelling body, an impact and an aftermath you can see? Is it bold enough for a phone screen at 1080 x 2400?
Be strict; "fine" is not the bar, "a player would notice and like it" is. Also name anything that got worse than before.
verdict: ship (no change needed), fix (the listed changes), rework (the approach does not read; say what to build
instead, concretely). Every fix names the shot, the problem and the change with numbers (sizes in canvas px, times,
alphas, colours, layer). At most 8 fixes per track, most important first.
Write docs/part9/judge-${group}.md (a short table per track: verdict, summary, fixes) and return the same data.`,
  { label: `judge:${group}`, phase: 'Judge', model: 'opus', schema: JUDGE_SCHEMA })

const RESULT = {
  type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'notes'],
  properties: { branch: { type: 'string' }, commit: { type: 'string' }, files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string' }, notes: { type: 'string' } },
}

const fixer = (t) => agent(`You are one worker of several on the Heroes Unity project (the user's own match-3 hero boss fight in Unity
6000.3.6f1), in your own git worktree of ${REPO}. Your worktree may start on an old commit: first run
git merge --ff-only main (or git merge main) inside your worktree so you have today's code, and check that
docs/part9-plan.md exists. Read AGENTS.md, docs/part9-plan.md (sections 1, 2 and your track ${t.key}) and
docs/part8/tuning-pattern.md.
${RULES}
- Never launch Unity: a single verify agent runs it after the merge.
- Edit only: ${FILES[t.key].join(', ')}, and Assets/Heroes/Tests/PlayMode/Part9${t.key}.cs (your capture test). Other
  workers edit the rest in parallel.
Track ${t.key} was built yesterday without anyone seeing it. A judge has now looked at the screenshots. Verdict: ${t.verdict}.
${t.summary}
Fixes, most important first:
${t.fixes.map((f, i) => `${i + 1}. ${f}`).join('\n')}
Open the shots the fixes name before changing code: ${REPO}/_run/p9/shots/ (git-ignored, only in the main checkout).
Do every fix. Where a fix is about a capture taken at the wrong moment, change the capture time in your test so the
next run shows the effect at full size. You still cannot see results, so check each change by arithmetic in canvas
pixels (1080 x 2400), layer order and time. Numbers stay in the tuning class; the verify run resets every tuning asset
to the code defaults, so changed defaults do reach the screen. Keep the rules timing, hit times and public members as
they are.
Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK". If it fails on a missing or locked DLL rather than your code, wait a few minutes and retry. Then stage
your files by path and commit on your worktree branch, message ending
"Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>". Return branch, commit, files, the fxcheck line and notes
(what changed per fix, anything not done and why).`,
  { label: `fix:${t.key}`, phase: 'Fix', isolation: 'worktree', model: 'opus', schema: RESULT })

phase('Judge')
const judged = (await parallel([
  () => judge('heroes', ['H1', 'H2', 'H3', 'H4', 'H5'], 'H2 and H3 were merged by taking the worker files whole over a newer main: check their other shots (healx_, shield_, rares_hit_mirel, rares_hit_thorne) for anything lost.'),
  () => judge('bosses', ['B1', 'B2', 'B3', 'B4'], 'B3 and B4 had hand-merged conflicts: check the painted Veil and Cinder views (part7_veil, part7_cinder, veil_, cinder_ shots) for anything lost. Also judge the shared telegraph: can you tell at a glance who will be hit and how soon?'),
  () => judge('juice', ['J1', 'J2', 'J3'], 'For J3 also open the menu shots (menu-*.png) and the hud shots: a menu at rest must look finished, text must not be clipped or overlapped.'),
])).filter(Boolean)
const tracks = judged.flatMap(j => j.tracks).filter(t => FILES[t.key])
const todo = tracks.filter(t => t.verdict !== 'ship' && t.fixes.length)
log(`Verdicts: ${tracks.map(t => `${t.key} ${t.verdict}`).join(', ')}`)
if (!todo.length) return { tracks, note: 'nothing to fix' }

phase('Fix')
const out = await parallel(todo.map(t => () => fixer(t)))
const ok = [], left = []
out.forEach((r, i) => {
  if (r && /fxcheck OK/.test(r.fxcheck) && r.commit) ok.push({ ...r, key: todo[i].key })
  else left.push({ key: todo[i].key, why: r ? r.fxcheck : 'agent returned nothing' })
})
log(`${ok.length} fixes ready` + (left.length ? `; left out: ${left.map(l => l.key).join(', ')}` : ''))
if (!ok.length) return { tracks, left }

phase('Integrate')
const merged = await agent(`You merge part 9 fix branches of the Heroes Unity project into main in ${REPO} (the main checkout).
${RULES}
- Never launch Unity. If git status shows changes that are not yours before you start, leave them and report them
  (docs/part9/judge-*.md are untracked on purpose).
1. Merge these worktree branches into main one at a time with git merge --no-ff -m "Merge part 9 fix <key>". File sets
   are disjoint. On a conflict: resolve it if small and the intent of both sides is clear, else git merge --abort, skip
   that branch and report it. Branches: ${JSON.stringify(ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit })))}
2. Run sh Tools/fxcheck/check.sh until it prints fxcheck OK; smallest fix if needed, committed by path, message ending
   "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Return merged keys, skipped keys, the last commit, the fxcheck line and notes.`,
  { label: 'fix:integrate', phase: 'Integrate', model: 'sonnet', schema: {
    type: 'object', required: ['merged', 'skipped', 'commit', 'fxcheck', 'notes'],
    properties: { merged: { type: 'array', items: { type: 'string' } }, skipped: { type: 'array', items: { type: 'string' } },
      commit: { type: 'string' }, fxcheck: { type: 'string' }, notes: { type: 'string' } } } })

phase('Verify')
const verified = merged ? await agent(`You run the single Unity verification for the part 9 fix round in ${REPO} (main checkout).
${RULES}
Unity allows one instance per project: first check tasklist for Unity.exe; if one is running, wait (check every few
minutes, up to 30 minutes), then report instead of running anything. From the repo root in Git Bash:
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)". Start each Unity command with
run_in_background and wait until the Unity process has exited (and, for test runs, the -testResults XML exists). After
each run grep its log for "error CS" and "Shader error". Empty _run/fx/ before each PlayMode run.
1. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/p9f-build.log"
2. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.TuningMenu.ResetAllToCodeDefaults -logFile "$P/_run/p9f-reset.log"
3. "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/p9f-edit.xml" -logFile "$P/_run/p9f-edit.log"
4. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Showcase;Part7;Part8;Part9;Menus" -testResults "$P/_run/p9f-play.xml" -logFile "$P/_run/p9f-play.log"
   then copy _run/fx/ to _run/p9f/shots/ (make the folder; empty it first if it exists).
5. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Part9Soak" -testResults "$P/_run/p9f-soak.xml" -logFile "$P/_run/p9f-soak.log"
6. Contact sheets with PIL into _run/p9f/sheets/ as JPG (quality 82): for each track prefix p9_h1 ... p9_j3, one sheet
   with every shot of that prefix from _run/p9f/shots/ in name order, each 360 px wide, at most 4 per row, the file name
   drawn under each shot. And one sheet "overview.jpg": for each of the 12 tracks the two shots with the most non-dark
   pixels, 270 px wide, 6 per row.
On a compile error, fix only that error in the file it names (never in Assets/Heroes/Logic/, never .meta or asset YAML),
run sh Tools/fxcheck/check.sh, rerun that step; at most two fix rounds, then report. Do not fix failing tests or
visuals: report them with the test name and first error line. Commit a fix by path, message ending
"Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>". Do not commit .meta files or assets.`,
  { label: 'fix:unity', phase: 'Verify', model: 'sonnet', schema: {
    type: 'object', required: ['buildAll', 'editMode', 'playMode', 'soak', 'errors', 'notes'],
    properties: { buildAll: { type: 'string' }, editMode: { type: 'string' }, playMode: { type: 'string' }, soak: { type: 'string' },
      errors: { type: 'array', items: { type: 'string' } }, notes: { type: 'string' } } } }) : null

return { verdicts: tracks.map(t => ({ key: t.key, verdict: t.verdict, summary: t.summary, fixes: t.fixes.length })), fixed: ok.map(r => ({ key: r.key, notes: r.notes.slice(0, 600) })), left, merged, verified }
