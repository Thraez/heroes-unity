export const meta = {
  name: 'heroes-part10',
  description: 'Heroes part 10: signature payoffs for the 12 remaining ability kinds; build, merge, Unity pass, judge, fix, merge, Unity pass',
  phases: [
    { title: 'Build', detail: '12 ability kinds in worktrees' },
    { title: 'Integrate', detail: 'merge into main' },
    { title: 'Verify', detail: 'Unity pass and contact sheets' },
    { title: 'Judge', detail: 'three judges read the shots' },
    { title: 'Fix', detail: 'one fixer per kind with findings' },
  ],
}
const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const P = 'Assets/Heroes/Presentation'
const RULES = `Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
- Never use Time.timeScale and never hold the rules (AGENTS.md).
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx except to read. The HTML game is:
  git -C C:/Users/pvpro/Documents/lane-game show heroes-vfx:heroes.html (copy it to your scratchpad to read it).
- Never push, stash, reset or switch branches in ${REPO}; stage files by path, never git add -A. Other sessions share it.
- Read a file before you Write or Edit it. Skip update_plan and wrap_up; they only work in the main session.
- Comments, docs and in-game text: plain words, no em dashes. Editor Play mode is the only target.`

const KINDS = [
  { k: 'Burn', who: 'Pyra Flint, Kindle (Ember, Common)', pic: 'Her flint gauntlet strikes: a spray of sparks, a thrown ember that catches on the boss, and flames that keep licking the boss for the moves the burn lasts, with a burn tick you can see each move.' },
  { k: 'Siphon', who: 'Pell Shoreling, Siphon (Tide, Common)', pic: 'A reed-pipe water jet hits the boss, then a ribbon of blue-green life flows back from the boss to every hero card and each card shows the small heal.' },
  { k: 'Rally', who: 'Moss Tender, Rally (Grove, Common)', pic: 'Her watering can pours an arc of lime drops over the other cards; a sprout pops on each card and its ability bar visibly fills by the 30%.' },
  { k: 'Stun', who: 'Dawn Kestrel, Glare (Sun, Common)', pic: 'Her mirror shield flashes one hard white-gold beam into the boss eyes; the boss is dazzled (stars or a sun glint circling its head) and the next-attack line visibly gains the 2 moves.' },
  { k: 'Hex', who: 'Vey Duskling, Shade Mark (Dusk, Common)', pic: 'A crescent doodle drawn in the air flies to the boss and brands it: a violet mark that stays on the boss while it takes 50% more damage, pulsing when hit.' },
  { k: 'Nukex', who: 'Oska Deepfang, Riptide (Tide, Epic)', pic: 'Each Tide gem on the board throws a tooth-shaped shard of water; they gather into a hooked riptide wave that tears across the boss, bigger with more gems; the team heal shows on the cards.' },
  { k: 'Convert', who: 'Lio Briarshot, Overgrowth (Grove, Epic)', pic: 'A thorn arrow lands in the board and vines race cell to cell; every gem of the converted colour is wrapped and blooms into a Grove gem, in a wave outward from the arrow.' },
  { k: 'Stash', who: 'Quill Marrow, Stash (Dusk, Epic)', pic: 'His quill draws a violet circle round the lifted gem, the gem floats up into a small pocket of ink and stars by his card and waits there, clearly held, until it drops back.' },
  { k: 'Revive', who: 'Brann Ashward, Rekindle (Ember, Legendary)', pic: 'His lantern lifts and a warm light sweeps the card row; fallen cards catch like coals being blown on, stand up in a column of embers rising upward, and the living ones get a soft amber heal glow.' },
  { k: 'Forge', who: 'Garro Sunhammer, Sunforge (Sun, Legendary)', pic: 'The sun-disc hammer comes down on the board frame: a white-gold shock ring, sparks, and for as long as Rush lasts the board edge glows like hot metal and matches throw forge sparks.' },
  { k: 'Lastx', who: 'Ione Duskward, Night Cut (Dusk, Legendary)', pic: 'The screen dims to dusk, one long silver crescent cut crosses the boss, a beat of stillness, then the cut opens with violet light; bigger and more cuts the more the team is hurt.' },
  { k: 'SelfShield', who: 'Orrin Stonevow, Bulwark (Sun, Rare)', pic: 'His tower shield slams down in front of his card: sandstone slabs rise around it with glowing gold cracks, and a guard link (a short gold arc) shows to each neighbour he protects.' },
]
const files = (k) => [`${P}/Abilities/${k}.cs`, `${P}/Tuning/${k}Tuning.cs`, `${P}/Abilities/${k}Sig.cs`, `Assets/Heroes/Tests/PlayMode/Part10${k}.cs`]

const LESSONS = `Lessons from part 9, where five kinds got this treatment and two judge rounds found the same faults again and again
(read docs/part9/judge-heroes.md and judge2-heroes.md, and read ${P}/Abilities/NukeSig.cs, HealXSig.cs and FrenzySig.cs as
working examples, with their capture tests Assets/Heroes/Tests/PlayMode/Part9H1.cs and Part9H2.cs):
- Additive materials brighter than about 1 clip every colour to white or lemon. Keep element colour: alpha blend for
  bodies, additive only for small highlights at brightness near 1.
- No plain white rings, discs or bars. Shapes should be the element's own: flame tongues, droplets, leaves, rays, moths.
- Nothing may hide hero names, hp numbers, the boss name bar or the heal and damage numbers. Keep effects off text or
  under it.
- A painted plate needs feathered edges (see how NukeSig and HealXSig feather theirs); a hard rectangle edge shows.
- Shapes must be big and bold enough for a phone: think 150 px and up for a main body on the 1080 x 2400 canvas.
- Capture shots at the moment each effect is at full size; a shot taken early or late shows nothing.`

const builder = (t) => agent(`You are one worker of twelve on the Heroes Unity project (the user's own match-3 hero boss fight in Unity
6000.3.6f1), in your own git worktree of ${REPO}. Your worktree may start on an old commit: first run
git merge --ff-only main (or git merge main) inside your worktree and check docs/part9-plan.md exists. Read AGENTS.md,
docs/part9-plan.md sections 1 and 2 (the rules there apply to you too) and docs/part8/tuning-pattern.md.
${RULES}
- Never launch Unity: a single verify agent runs it after the merge.
- Edit only: ${files(t.k).slice(0, 2).join(', ')}; new files allowed: ${files(t.k).slice(2).join(', ')}. Eleven other
  workers edit the other ability files in parallel. Cutscene.cs, CutinBeat.cs, KindsBKit.cs, RareKit.cs, HeroesFx.cs
  and the VFX kit are shared: call what exists, change nothing there.
Your ability kind: ${t.k}. Hero: ${t.who}.
Build its signature payoff, the part after the cut-in band, so that one frame tells a player the element and the hero.
The picture to reach: ${t.pic}
Keep the cutscene's length and hit time, the name card and the numbers as they are; the payoff must also read in the
short Fast effects version. The hero may have no painted plates (only Orrin has -fx, -char and -bg; a splash and cut-in
may arrive later), so the code-drawn effect must stand on its own; if a plate exists in the art library, use it as an
extra layer. Where the effect lasts beyond the cutscene (burn, hex mark, stash, forge), find how the HUD shows that
state today and build what your files can reach; name any hook you wanted in another file in notes.
${LESSONS}
You cannot see your result: reason in canvas pixels, layers and time. New numbers go in your tuning class with [Header]
and [Tooltip]; the verify run resets every tuning asset to the code defaults.
Your capture test Part10${t.k}.cs ([Category("Part10")], shots named p10_${t.k.toLowerCase()}_...) is how the result is
judged: 4 to 6 shots at the best frames, including one in Fast effects.
Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK"; if it fails on a missing or locked DLL rather than your code, wait a few minutes and retry. Then stage
your files by path and commit on your worktree branch, message ending
"Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>". Return branch, commit, files, the fxcheck line and notes
(what you built, what each shot should show, anything not done).`,
  { label: `p10:${t.k}`, phase: 'Build', isolation: 'worktree', model: 'opus', schema: RESULT })

const RESULT = {
  type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'notes'],
  properties: { branch: { type: 'string' }, commit: { type: 'string' }, files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string' }, notes: { type: 'string' } },
}
const MERGE = {
  type: 'object', required: ['merged', 'skipped', 'commit', 'fxcheck', 'notes'],
  properties: { merged: { type: 'array', items: { type: 'string' } }, skipped: { type: 'array', items: { type: 'string' } },
    commit: { type: 'string' }, fxcheck: { type: 'string' }, notes: { type: 'string' } },
}
const VERIFY = {
  type: 'object', required: ['buildAll', 'editMode', 'playMode', 'soak', 'errors', 'notes'],
  properties: { buildAll: { type: 'string' }, editMode: { type: 'string' }, playMode: { type: 'string' }, soak: { type: 'string' },
    errors: { type: 'array', items: { type: 'string' } }, notes: { type: 'string' } },
}

const integrate = (round, ok) => agent(`You merge part 10 ${round} branches of the Heroes Unity project into main in ${REPO} (the main checkout).
${RULES}
- Never launch Unity. If git status shows changes that are not yours before you start, leave them and report them.
1. Merge these worktree branches into main one at a time with git merge --no-ff -m "Merge part 10 ${round} <key>". File
   sets are disjoint. On a conflict: resolve it if small and the intent of both sides is clear, else git merge --abort,
   skip that branch and report it. Branches: ${JSON.stringify(ok.map(r => ({ key: r.key, branch: r.branch, commit: r.commit })))}
2. Run sh Tools/fxcheck/check.sh until it prints fxcheck OK; smallest fix if needed, committed by path, message ending
   "Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>".
Return merged keys, skipped keys, the last commit, the fxcheck line and notes.`,
  { label: `p10:${round}:integrate`, phase: round === 'build' ? 'Integrate' : 'Fix', model: 'sonnet', schema: MERGE })

const verify = (round, out) => agent(`You run the single Unity verification for part 10 (${round}) in ${REPO} (main checkout).
${RULES}
Unity allows one instance per project: first check tasklist for Unity.exe; if one is running, wait (check every few
minutes, up to 40 minutes), then report instead of running anything. From the repo root in Git Bash:
U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)". Start each Unity command with
run_in_background and wait until the Unity process has exited (and, for test runs, the -testResults XML exists). After
each run grep its log for "error CS" and "Shader error". Empty _run/fx/ before each PlayMode run. Log and XML names
start with _run/${out}-.
1. -batchmode -quit -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll
2. -batchmode -quit -executeMethod Heroes.Editor.TuningMenu.ResetAllToCodeDefaults
3. -batchmode -runTests -testPlatform EditMode
4. -batchmode -runTests -testPlatform PlayMode -testCategory "Showcase;Part7;Part8;Part9;Part10;Menus", then copy
   _run/fx/ to _run/${out}/shots/ (empty that folder first if it exists).
5. -batchmode -runTests -testPlatform PlayMode -testCategory "Part9Soak"
6. Contact sheets with PIL into _run/${out}/sheets/ as JPG (quality 82): one per ability kind with every shot whose
   name starts p10_<kind lower case>_ in name order, each 360 px wide, at most 4 per row, the file name drawn under
   each; and overview.jpg with the two shots per kind that have the most non-dark pixels, 270 px wide, 6 per row.
On a compile error, fix only that error in the file it names (never in Assets/Heroes/Logic/, never .meta or asset YAML),
run sh Tools/fxcheck/check.sh, rerun that step; at most two fix rounds, then report. Do not fix failing tests or
visuals: report them with the test name and first error line. Commit a fix by path, message ending
"Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>". Do not commit .meta files or assets; the lead does that.`,
  { label: `p10:${round}:unity`, phase: round === 'build' ? 'Verify' : 'Fix', model: 'sonnet', schema: VERIFY })

const gate = (list, out) => {
  const ok = [], left = []
  out.forEach((r, i) => {
    if (r && /fxcheck OK/.test(r.fxcheck) && r.commit) ok.push({ ...r, key: list[i].k || list[i].key })
    else left.push({ key: list[i].k || list[i].key, why: r ? r.fxcheck : 'agent returned nothing' })
  })
  return { ok, left }
}

phase('Build')
const b = gate(KINDS, await parallel(KINDS.map(t => () => builder(t))))
log(`${b.ok.length} kinds built` + (b.left.length ? `; left out: ${b.left.map(l => l.key).join(', ')}` : ''))
if (!b.ok.length) return { left: b.left }
phase('Integrate')
const merged1 = await integrate('build', b.ok)
phase('Verify')
const verified1 = await verify('build', 'p10')

phase('Judge')
const groups = [KINDS.slice(0, 4), KINDS.slice(4, 8), KINDS.slice(8, 12)]
const judged = (await parallel(groups.map((g, gi) => () => agent(`You judge new ability effects of the Heroes Unity project (the user's own match-3 hero boss fight) by looking at
screenshots. Work in ${REPO} (main checkout).
${RULES}
- Never launch Unity. Write only docs/part10/judge-${gi + 1}.md (make the folder). Do not commit.
Your ability kinds, with the hero and the picture each had to reach:
${g.map(t => `- ${t.k}: ${t.who}. ${t.pic}`).join('\n')}
Evidence: contact sheets in _run/p10/sheets/ (one JPG per kind, named after the p10_<kind> prefix). The sheets are
small: for every kind open at least four full-size shots from _run/p10/shots/ (names start p10_<kind lower case>_) with
Read, and crop and enlarge with PIL in your scratchpad when detail matters. The standard to hold them to is the five
kinds finished in part 9: look at _run/p9g/sheets/overview.jpg first, and read docs/part9/judge2-heroes.md to see how
faults were written up. The workers could not see their results, so expect effects that are faint, small, white or
lemon instead of the element colour, misplaced, covering names or numbers, hard rectangle edges, or captured at the
wrong moment (then ask for a better capture time).
Judge as a player and an art lead: would one frame tell you the element and the hero? Is it bold enough for a phone at
1080 x 2400? Be strict. verdict: ship, fix (the listed changes) or rework (say what to build instead, concretely).
Every fix names the shot, the problem and the change with numbers (canvas px, times, alphas, colours, layer). At most 8
fixes per kind, most important first. Write the file (a short table per kind) and return the same data.`,
  { label: `p10:judge:${gi + 1}`, phase: 'Judge', model: 'opus', schema: {
    type: 'object', required: ['tracks'],
    properties: { tracks: { type: 'array', items: { type: 'object', required: ['key', 'verdict', 'summary', 'fixes'],
      properties: { key: { type: 'string', description: 'the kind name exactly as given, for example Burn' },
        verdict: { type: 'string', enum: ['ship', 'fix', 'rework'] }, summary: { type: 'string' },
        fixes: { type: 'array', items: { type: 'string' } } } } } } } })))).filter(Boolean)
const tracks = judged.flatMap(j => j.tracks).filter(t => KINDS.some(k => k.k === t.key))
const todo = tracks.filter(t => t.verdict !== 'ship' && t.fixes.length)
log(`Verdicts: ${tracks.map(t => `${t.key} ${t.verdict}`).join(', ')}`)
if (!todo.length) return { merged1, verified1, tracks }

phase('Fix')
const f = gate(todo, await parallel(todo.map(t => () => agent(`You are one worker of several on the Heroes Unity project (the user's own match-3 hero boss fight in Unity
6000.3.6f1), in your own git worktree of ${REPO}. First run git merge --ff-only main (or git merge main) inside your
worktree so you have today's code. Read AGENTS.md, docs/part9-plan.md section 2 and docs/part8/tuning-pattern.md.
${RULES}
- Never launch Unity: a single verify agent runs it after the merge.
- Edit only: ${files(t.key).join(', ')}. Other workers edit the other ability files in parallel.
The ${t.key} signature effect was built without anyone seeing it. A judge has now looked at the screenshots.
Verdict: ${t.verdict}. ${t.summary}
Fixes, most important first:
${t.fixes.map((x, i) => `${i + 1}. ${x}`).join('\n')}
Open the shots the fixes name before changing code: ${REPO}/_run/p10/shots/ (git-ignored, only in the main checkout).
Do every fix. Where a capture was taken at the wrong moment, change the capture time in your test. You still cannot
see results, so check each change by arithmetic in canvas pixels (1080 x 2400), layer order and time.
${LESSONS}
Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK" (wait and retry on a locked DLL). Then stage your files by path and commit on your worktree branch, message
ending "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>". Return branch, commit, files, the fxcheck line and
notes (what changed per fix, anything not done and why).`,
  { label: `p10:fix:${t.key}`, phase: 'Fix', isolation: 'worktree', model: 'opus', schema: RESULT }))))
const merged2 = f.ok.length ? await integrate('fix', f.ok) : null
const verified2 = merged2 ? await verify('fix', 'p10f') : null
return { left: b.left, merged1, verified1, verdicts: tracks.map(t => ({ key: t.key, verdict: t.verdict, summary: t.summary })), fixLeft: f.left, merged2, verified2 }
