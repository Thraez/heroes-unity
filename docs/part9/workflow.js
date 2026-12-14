export const meta = {
  name: 'heroes-part9',
  description: 'Heroes part 9: signature hero effects, readable boss attacks, juice and a soak test in 12 worktrees, then merge and one Unity pass',
  phases: [
    { title: 'Build', detail: '12 tracks in parallel worktrees, fxcheck only' },
    { title: 'Integrate', detail: 'merge the track branches into main' },
    { title: 'Verify', detail: 'one Unity pass, soak test, contact sheets' },
  ],
}

const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const P = 'Assets/Heroes/Presentation'
const ONLY = (args && args.only) ? new Set(args.only) : null

const RULES = `Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
  New .cs files are fine without a .meta.
- Never use Time.timeScale and never hold the rules: effects hold what is shown (HeroesFx.Hold*), see AGENTS.md.
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx except to read; never switch a branch there. The HTML
  game is: git -C C:/Users/pvpro/Documents/lane-game show heroes-vfx:heroes.html (copy it to your scratchpad to read it).
- Never push, stash, reset or switch branches in ${REPO}; stage files by path, never git add -A. Other sessions share it.
- Read a file before you Write or Edit it, since the tool refuses otherwise. Skip update_plan and wrap_up; they only work
  in the main session.
- Comments, docs and any in-game text: plain words, no em dashes. Editor Play mode is the only target.`

const NO_UNITY = `- Never launch Unity: one instance per project, and a single verify agent runs it after the merge.`

const WORKER = (t, author) => `You are one worker of twelve on the Heroes Unity project (the user's own match-3 hero boss fight, ported
from one HTML file to Unity 6000.3.6f1). You run in your own git worktree of ${REPO}. Read AGENTS.md, then
docs/part9-plan.md whole (sections 1 and 2 apply to everyone; your track is ${t.key} in section 3), then
docs/part8/tuning-pattern.md.
${RULES}
${NO_UNITY}
- Edit only: ${t.files.join(', ')}; plus the new files your track is allowed: ${t.newFiles.join(', ')}. Eleven other
  workers edit the rest in parallel and the merge must be conflict free. You may read everything.
Track ${t.key}: ${t.name}.
${t.brief}
How to work: look before you build. The current pictures are PNGs in ${REPO}/_run/fx/ (git-ignored, so only in the main
checkout; open a few with Read, names start with ${t.shots}). The HTML references are lane-game-vfx/docs/vfx-spec.md and
cutscene-storyboards.md plus heroes.html itself; the parity rows for your area are in docs/parity-checklist.md section 4.
Read how the effect kit works (Assets/Heroes/VFX/, ${P}/HeroesFx.cs, and a neighbouring file that already does something
close) before writing. You cannot see your result, so reason about each effect in canvas pixels of the 1080 x 2400
design, in layers and in time: what is on screen at each moment, how big, what colour, in front of what. Prefer a few
bold, readable shapes with good timing over many faint ones; an effect too faint or too short to see in a screenshot is
the usual failure here. The game must stay readable: never cover the board for longer than the existing cutscene does.
Numbers follow the plan's tuning rule: new fields in your tuning class with [Header] and [Tooltip]; when you change an
existing default, put the tuning class name in resetTuning.
Your capture test (Part9${t.key}.cs, [Category("Part9")], shots named p9_${t.key.toLowerCase()}_...) is how the lead will judge
your work: capture the best frames of each effect, at the moments they are at full size.
Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK" (it compiles VFX, Presentation, Editor and both test assemblies). A Unity batchmode run may be using the
main project and can lock Library/ScriptAssemblies: if fxcheck fails on a missing or locked DLL rather than your code,
wait a few minutes and retry. Keep going until it prints fxcheck OK; stop early only if blocked. Then stage your files
by path and commit on your worktree branch with plain messages ending in the line
"Co-Authored-By: ${author} <noreply@anthropic.com>". Return branch, commit, files, the fxcheck line, resetTuning and
notes (what you built, what each shot should show, anything not done and why, ideas not built).`

const RESULT = {
  type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'resetTuning', 'notes'],
  properties: {
    branch: { type: 'string', description: 'git branch --show-current in your worktree' },
    commit: { type: 'string', description: 'your last commit hash' },
    files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string', description: 'the last line check.sh printed' },
    resetTuning: { type: 'array', items: { type: 'string' }, description: 'tuning class names whose existing defaults you changed' },
    notes: { type: 'string' },
  },
}

const hero = (key, who, kind, file, tune, shots, extra) => ({
  key, name: `${who} (${kind})`, model: 'opus', shots,
  files: [`${P}/Abilities/${file}.cs`, `${P}/Tuning/${tune}.cs`],
  newFiles: [`${P}/Abilities/${file}Sig.cs`, `Assets/Heroes/Tests/PlayMode/Part9${key}.cs`],
  brief: `Build the payoff of this hero's ability, the part after the painted cut-in band, as the plan's table row for ${key}
describes. The hero's painted plates (-fx, -char, -bg, -figure) are in the art library (${P}/HeroArtLibrary.cs; see how
Cutscene.cs and the boss files draw a sprite from it) under Assets/Heroes/Art/Cutscenes/; open the PNGs to see what
they show. The same ability kind can belong to a hero with no plates: keep it working without them (the plate is an
extra layer, the code-drawn effect must stand on its own). Keep the cutscene's length and hit time, the name card and
the numbers as they are. Fast effects shortens the cutscene: the payoff must still read in the short version. ${extra}`,
})

const boss = (key, name, file, tune, shots, extra) => ({
  key, name, model: 'opus', shots,
  files: [`${P}/Boss/${file}.cs`, `${P}/Tuning/${tune}.cs`],
  newFiles: [`Assets/Heroes/Tests/PlayMode/Part9${key}.cs`],
  brief: `Give every attack of this boss the four readable steps in the plan (wind-up on the figure, a travelling body in the
boss's own material, an impact sized by weight, an aftermath), on the painted path first; keep the code-body fallback
working. Use the boss -fx image from the art library (Assets/Heroes/Art/Bosses/) in the mega; open the PNG to see what
it shows. Do not change when hits land or how long beats last: BossStage and the rules own the timing, you own the
picture inside it. BossStage.cs and BossView.cs belong to track B1, which only adds members; call only what exists
today. ${extra}`,
})

const TRACKS = [
  hero('H1', 'Vessa Coalheart, Kiln Burst', 'nuke, Ember', 'Nuke', 'NukeTuning', 'nuke_, full-nuke-, rares_hit_vessa, p8_w5_nuke', 'Pyra Flint has her own file (Burn.cs); leave it.'),
  hero('H2', 'Mirel Tidecall, Undertow', 'healx, Tide', 'HealX', 'HealXTuning', 'healx_, rares_hit_mirel, rares_cast_mirel', ''),
  hero('H3', 'Thorne Mossback, Bark Ward', 'shield, Grove', 'Shield', 'ShieldTuning', 'shield_, rares_hit_thorne, p8_w5_shield', ''),
  hero('H4', 'Sola Brightstep, Quickstep', 'frenzy, Sun', 'Frenzy', 'FrenzyTuning', 'frenzy_, rares_hit_sola, rares_cast_sola', 'The Rush state lasts beyond the cutscene: find how the HUD shows it today (rush border) and add your board rim through what your file can reach; if it needs a hook in HeroesGame.Hud.cs (track J3), build the effect so it works from your file alone and name the hook you wanted in notes.'),
  hero('H5', 'Wren Gloamweaver, Eclipse', 'ban, Dusk', 'Ban', 'BanTuning', 'ban_, full-ban-, rares_hit_wren, rares_cast_wren', ''),
  { key: 'B1', name: 'boss stage, shared telegraph and the Hollow Colossus', model: 'opus', shots: 'colossus_, colossus3_, strikes_',
    files: [`${P}/Boss/BossStage.cs`, `${P}/Boss/BossView.cs`, `${P}/Boss/BossPaint.cs`, `${P}/Boss/Colossus.cs`, `${P}/Tuning/BossStageTuning.cs`, `${P}/Tuning/ColossusTuning.cs`],
    newFiles: ['Assets/Heroes/Tests/PlayMode/Part9B1.cs'],
    brief: `Two jobs, in the plan's B1 row. (1) Colossus: every attack gets the four readable steps (wind-up on the figure, a
travelling body of bark and root, an impact sized by weight, an aftermath), on the painted path first, fallback kept.
(2) Shared telegraph in BossStage and BossView: the marker and aim line grow more urgent as the attack nears and the
last move before a hit is unmistakable; the guard chip and bend for Orrin, the hex cracked-glass overlay on the boss
while it is hexed or vulnerable, boss flash 0.3 s after a big hit and 0.08 s after a small one (parity rows "Guard chip
and bend", "Hex and vulnerable chip", "Boss flash", "Mega charge"). RimeWarden.cs, VeilTyrant.cs and CinderSwarm.cs are
edited by three other workers right now against today's BossStage and BossView: add members, never rename or change a
signature or the meaning of an existing member. Do not change when hits land.` },
  boss('B2', 'the Rime Warden', 'RimeWarden', 'RimeWardenTuning', 'rime_, paintedrime', 'Attacks: strike (ice lance), frost, slash, sweep, the Whiteout mega.'),
  boss('B3', 'the Veil Tyrant', 'VeilTyrant', 'VeilTyrantTuning', 'veil_, part7_veil', 'Attacks: strike (chain), silence, drain, the mega. Silence and drain must show what was taken and from whom.'),
  boss('B4', 'the Cinder Swarm', 'CinderSwarm', 'CinderSwarmTuning', 'cinder_, part7_cinder', 'Attacks: strike (coal moths), sweep, the Wildfire mega. The swarm should move as a swarm. The mega cutin shows a stray white arc at the top today (part7_cinder_mega_cutin.png): find and remove it if it is in your file.'),
  { key: 'J1', name: 'board juice', model: 'opus', shots: 'board_, pieces_, p8_w6',
    files: [`${P}/BoardFx.cs`, `${P}/BoardLook.cs`, `${P}/BoardLookGems.cs`, `${P}/Tuning/BoardFxTuning.cs`, `${P}/Tuning/BoardLookTuning.cs`, `${P}/Tuning/BoardLookGemsTuning.cs`],
    newFiles: ['Assets/Heroes/Tests/PlayMode/Part9J1.cs'],
    brief: `The plan's J1 row. The board is what the player touches every second, so this is where feel matters most: gems
that squash and settle on landing, pops that grow with match size and chain, a new special that gathers light and slams
in, blasts and prism rays with weight, a failed swap that shakes back. Gem motion is display only: the rules resolve at
once and the board view tweens; do not change how long the board is busy unless the HTML does the same (heroes.html
3330-3424). HeroesFx.cs and DamageNumbers.cs belong to track J2: call only what exists today.` },
  { key: 'J2', name: 'director, numbers and the effect kit', model: 'opus', shots: 'board_chain, board_match, t5_, rares_hit',
    files: [`${P}/HeroesFx.cs`, `${P}/DamageNumbers.cs`, 'Assets/Heroes/VFX/*.cs', `${P}/Tuning/HeroesFxTuning.cs`, `${P}/Tuning/DamageNumbersTuning.cs`],
    newFiles: ['Assets/Heroes/Tests/PlayMode/Part9J2.cs'],
    brief: `The plan's J2 row. Eleven other workers call HeroesFx, DamageNumbers and the VFX kit as they are today: keep every
public member and its meaning, add only. VFX/FxFeel is an asset on disk (Assets/Heroes/VFX/FxFeel.asset): a changed
default there does nothing, so list wanted value changes in notes instead. Work through the parity rows named in the
plan and close what a player would feel: match orbs to the hero card and on to the boss, hero card shove and tilt by
hit weight with the red tint and white flash lengths, hero damage numbers with the shield-blocked hex, the chain burst,
the aimed shake lean, hit-stop that never stacks.` },
  { key: 'J3', name: 'HUD and menus feel', model: 'opus', shots: 'menu, hud_, p8_w7, t5_',
    files: [`${P}/HeroesGame.cs`, `${P}/HeroesGame.Hud.cs`, `${P}/HeroesGame.Input.cs`, `${P}/HeroesGame.Flow.cs`, `${P}/HeroesFeel.cs`, `${P}/Screens/*.cs`, `${P}/Settings/*.cs`, `${P}/Tuning/HeroesGameHudTuning.cs`, `${P}/Tuning/HeroesGameTuning.cs`, `${P}/Tuning/UiKitTuning.cs`],
    newFiles: ['Assets/Heroes/Tests/PlayMode/Part9J3.cs'],
    brief: `The plan's J3 row. UiTheme and HeroesFeel are assets on disk: a changed default there does nothing, so add new
fields (they take the code default until the asset is saved again) and list wanted changes to existing values in notes.
Menu screenshots (category Menus) are compared between runs, so a menu at rest must look finished: animations play in
and then hold. Input rules do not change (gate, swipe distance, drops during a cutscene). The short Settings panel
stays short. Menus reach the fight only through IFightHost.` },
  { key: 'Q1', name: 'soak test and tuning reset', model: 'sonnet', shots: 'menu',
    files: ['Assets/Heroes/Editor/TuningMenu.cs'],
    newFiles: ['Assets/Heroes/Tests/PlayMode/Part9Soak.cs'],
    brief: `The plan's Q1 row. Read Assets/Heroes/Tests/PlayMode/PlayTests.cs, CoverageTests.cs, MenuShots.cs and PlayModeSetup.cs
first: reuse their way of starting the app, driving menus and playing bot moves. Category "Part9Soak" (not "Part9", so
the screenshot run stays short). Keep the whole category under about 8 minutes of run time; play with Fast effects for
most fights and full effects for one. Each fight is its own test case so a failure names the boss and team. A test
fails on any exception or LogType.Error or Assert, a fight that has not ended after a generous move cap, or a results
screen that does not show. Cover: all four bosses, teams that between them include all 17 heroes, every ability fired
at least once (assert it), a win and a loss, single fight and daily mode, pause and resume mid fight, boss info opened,
a Lab setting toggled. Fix nothing outside your files; your test may fail when the game has a real bug, and that is the
point: say in notes which you expect to fail and why. Your capture shots are not needed (no p9_ PNGs).
TuningMenu.ResetAllToCodeDefaults(): public static, callable with -executeMethod; for each asset in
Assets/Heroes/Resources/Tuning, copy the serialized values of ScriptableObject.CreateInstance of its type over it
(EditorUtility.CopySerialized keeps the asset and its GUID; keep the name), mark dirty, save assets, log one line per
asset. Also a variant ResetToCodeDefaults(params string[] classNames) used by a menu or by tests.` },
]

phase('Build')
const run = TRACKS.filter(t => !ONLY || ONLY.has(t.key))
const out = await parallel(run.map(t => () =>
  agent(WORKER(t, t.model === 'opus' ? 'Claude Opus 5.5' : 'Claude Sonnet 5.5'),
    { label: `p9:${t.key}`, phase: 'Build', isolation: 'worktree', model: t.model, schema: RESULT })))
const ok = [], left = []
out.forEach((r, i) => {
  const key = run[i].key
  if (r && /fxcheck OK/.test(r.fxcheck) && r.commit) ok.push({ ...r, key })
  else left.push({ key, why: r ? `no fxcheck OK: ${r.fxcheck}` : 'agent returned nothing', notes: r && r.notes })
})
log(`${ok.length} tracks ready to merge` + (left.length ? `; left out: ${left.map(l => `${l.key} (${l.why})`).join(', ')}` : ''))
if (!ok.length) return { ok, left }

phase('Integrate')
const merged = await agent(`You merge part 9 branches of the Heroes Unity project into main in ${REPO} (the main checkout).
Read AGENTS.md and docs/part9-plan.md section 2.
${RULES}
${NO_UNITY}
- If git status shows changes that are not yours before you start (untracked .meta files, Resources/Tuning assets,
  docs), leave them alone and report them.
1. Merge these worktree branches into main one at a time with git merge --no-ff -m "Merge part 9 <key>". The file sets
   are meant to be disjoint. On a conflict: if it is small and the intent of both sides is clear, resolve it keeping
   both; otherwise git merge --abort, skip that branch and report it.
   Branches: ${JSON.stringify(ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit })))}
2. Run sh Tools/fxcheck/check.sh until it prints fxcheck OK. If a fix is needed across two tracks' files, make the
   smallest fix and commit it by path, message ending "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Return merged keys, skipped keys, your last commit (or the last merge commit), the fxcheck line and notes.`,
  { label: 'p9:integrate', phase: 'Integrate', model: 'sonnet', schema: {
    type: 'object', required: ['merged', 'skipped', 'commit', 'fxcheck', 'notes'],
    properties: { merged: { type: 'array', items: { type: 'string' } }, skipped: { type: 'array', items: { type: 'string' } },
      commit: { type: 'string' }, fxcheck: { type: 'string' }, notes: { type: 'string' } } } })

phase('Verify')
const verified = merged ? await agent(`You run the single Unity verification for part 9 in ${REPO} (main checkout).
${RULES}
Unity allows one instance per project: first check tasklist for Unity.exe; if one has this project open, wait (check
every few minutes, up to 30 minutes) and then report instead of running anything. From the repo root in Git Bash:
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)". Start each Unity command with
run_in_background and wait until the Unity process has exited (and, for test runs, the -testResults XML exists). After
each run grep its log for "error CS" and "Shader error" (a run can exit 0 with compile errors). _run/ is git-ignored
scratch output: empty _run/fx/ before each PlayMode run.
1. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll -logFile "$P/_run/p9-build.log"
2. "$U" -batchmode -quit -projectPath "$P" -executeMethod Heroes.Editor.TuningMenu.ResetAllToCodeDefaults -logFile "$P/_run/p9-reset.log"
   (check the namespace and method name in Assets/Heroes/Editor/TuningMenu.cs; if track Q1 was not merged and the method
   is missing, skip this step and say so). The tuning assets were created today from code defaults and nobody has tuned
   them by hand, so this loses nothing; it makes the workers' changed defaults reach the screen.
3. "$U" -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults "$P/_run/p9-edit.xml" -logFile "$P/_run/p9-edit.log"
4. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Showcase;Part7;Part8;Part9;Menus" -testResults "$P/_run/p9-play.xml" -logFile "$P/_run/p9-play.log"
   then copy _run/fx/ to _run/p9/shots/.
5. "$U" -batchmode -projectPath "$P" -runTests -testPlatform PlayMode -testCategory "Part9Soak" -testResults "$P/_run/p9-soak.xml" -logFile "$P/_run/p9-soak.log"
6. Contact sheets for the lead, with PIL, into _run/p9/sheets/ as JPG (quality 80): one sheet per track prefix
   (p9_h1 ... p9_j3) with every shot of that prefix in name order, each shot 300 px wide, at most 5 per row, the file
   name drawn small under each shot. Also "before and after" sheets for these name prefixes, left from _run/p8/polish/
   and right from _run/p9/shots/, same frame names: nuke_, healx_, shield_, frenzy_, ban_, colossus_mega, rime_mega,
   veil_mega, cinder_mega, colossus_strike, rime_frost, veil_silence, cinder_sweep, board_match, board_chain,
   board_blast, board_prism. And python Tools/shotdiff/shotdiff.py _run/p8/polish _run/p9/shots --noise _run/p8/noise.csv --out _run/p9/diff.md
   for the menu shots.
On a compile error, fix only that error in the file it names (never in Assets/Heroes/Logic/, never .meta or asset YAML),
run sh Tools/fxcheck/check.sh, and rerun that step; at most two fix rounds, then report. Do not fix failing tests or
visuals: report them with the failing test name and its first error line. Commit any fix by path with a message ending
"Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>". Do not commit .meta files or assets; the lead does that.
Return the results.`,
  { label: 'p9:unity', phase: 'Verify', model: 'sonnet', schema: {
    type: 'object', required: ['buildAll', 'reset', 'editMode', 'playMode', 'soak', 'errors', 'sheets', 'notes'],
    properties: {
      buildAll: { type: 'string' }, reset: { type: 'string' },
      editMode: { type: 'string', description: 'passed/total and failing test names' },
      playMode: { type: 'string', description: 'passed/total and failing test names with first error line' },
      soak: { type: 'string', description: 'passed/total and each failing case with its first error line' },
      errors: { type: 'array', items: { type: 'string' }, description: 'error CS and Shader error lines' },
      sheets: { type: 'array', items: { type: 'string' }, description: 'paths of the contact sheets' },
      notes: { type: 'string' } } } }) : null

return { built: ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit, resetTuning: r.resetTuning, notes: r.notes })), left, merged, verified }
