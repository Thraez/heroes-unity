export const meta = {
  name: 'heroes-sound',
  description: 'Heroes sound: a code-synthesised sound set and an audio director hooked to fight and menu events, then merge and a Unity pass',
  phases: [
    { title: 'Core', detail: 'audio director, synth clips, settings' },
    { title: 'Hooks', detail: 'wire events to sounds' },
    { title: 'Review', detail: 'independent read of the mix and the hooks' },
    { title: 'Land', detail: 'merge and Unity pass' },
  ],
}
const REPO = 'C:/Users/pvpro/Documents/heroes-unity'
const P = 'Assets/Heroes/Presentation'
const RULES = `Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
  So there are no audio files: every sound is an AudioClip built in code at start (AudioClip.Create with samples).
- Never use Time.timeScale and never hold the rules (AGENTS.md).
- Never push, stash, reset or switch branches in ${REPO}; stage files by path, never git add -A. Other sessions share it.
- Never launch Unity: a single verify agent runs it after the merge.
- Read a file before you Write or Edit it. Skip update_plan and wrap_up; they only work in the main session.
- Comments, docs and in-game text: plain words, no em dashes. Editor Play mode is the only target.
- Other workflows are editing ${P}/Abilities/*.cs, ${P}/Tuning/<ability kind>Tuning.cs, ${P}/HeroesGame*.cs,
  ${P}/HeroesApp.cs and ${P}/Screens/ (except UiKit.cs) right now: do not edit those.`
const WT = `You work in your own git worktree of ${REPO}. It may start on an old commit: first run git merge --ff-only main (or
git merge main) inside it. Read AGENTS.md and docs/part8/tuning-pattern.md.`
const DONE = `Done means: from your worktree root, HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh prints
"fxcheck OK" (wait and retry if it fails on a locked or missing DLL rather than your code). Then stage your files by
path and commit on your worktree branch, message ending "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>".`
const RESULT = {
  type: 'object', required: ['branch', 'commit', 'files', 'fxcheck', 'notes'],
  properties: { branch: { type: 'string' }, commit: { type: 'string' }, files: { type: 'array', items: { type: 'string' } },
    fxcheck: { type: 'string' }, notes: { type: 'string' } },
}

phase('Core')
const core = await agent(`You build the sound system of the Heroes Unity project (the user's own match-3 hero boss fight, Unity 6000.3.6f1).
The game has no sound at all today, and neither did the HTML game it was ported from, so this is new design: yours.
${WT}
${RULES}
Edit only new files under ${P}/Audio/ (runtime), ${P}/Tuning/AudioTuning.cs, Assets/Heroes/Tests/EditMode/AudioTests.cs,
and ${P}/Settings/*.cs for the settings below. A second worker wires the game's events to your API after you, so the
API is the contract: write it down in docs/audio.md (new file, yours).
Build:
1. A synth library: small pure functions that render float sample arrays (sine, triangle, noise, FM, pitch sweeps,
   envelopes, a simple low-pass and a short reverb tail or echo), and a sound set built from them at start, cached as
   AudioClips. 44.1 kHz mono. No clip may exceed peak 0.9; fades at both ends so nothing clicks.
2. The sound set, each with 2 to 4 pitch or timbre variants where it repeats often. A match-3 game lives on its match
   sounds, so spend care there: gem swap, failed swap, gem land, match (pitch rising with chain level, a musical scale
   over 8 steps, richer for 4 and 5 gems), special born, blast, prism, board clear, orb reaching a hero card, ability
   ready chime, ability cast (one voice per element: Ember crackle and whoosh, Tide swell, Grove wooden knock and leaf
   rustle, Sun bright bell, Dusk low hollow tone), boss telegraph lock (a warning tick that gets tenser), boss strike
   impact by weight (light, normal, heavy), mega warning and mega impact, hero hurt, shield block, hero down, revive,
   heal, boss break, boss death, win fanfare, loss sting, UI click, UI back, screen open, star earned on results.
   Pleasant, short, soft attack on the frequent ones; nothing harsh or loud on repeat.
3. HeroesAudio: a director (created at runtime, DontDestroyOnLoad, safe when absent) with a pool of AudioSources, a
   Play(id, pitch, volume, pan) call and helpers the hooks will use (for example Match(size, chain), Cast(element),
   BossHit(weight)), a limit on how many of the same sound play at once and a minimum gap so a big chain does not stack
   into noise, a master limiter by volume ducking, and it follows the game's pause and the Fast effects setting where
   that makes sense. It must do nothing and throw nothing in batchmode or when AudioListener is missing, since the
   tests run headless (create a listener on the director's object if none exists).
4. A quiet ambient music loop, generated in code: one slow pad progression of about 32 seconds that loops without a
   seam, a second calmer one for menus, tense variant for a mega charge if cheap. Off by default below sound volume.
5. Settings through HeroesSettings and SettingsStore as AGENTS.md says (label, help text, group): Sound on or off,
   Sound volume, Music on or off, Music volume. Look at how an existing toggle and an existing number setting are
   defined and read, and follow that; the short Settings panel shows the Settings group, so put them there only if
   that is how a setting gets into the short panel today. HeroesSettings is also an asset on disk: check how new
   settings reach it (BuildAll may add them) and say in notes what the verify run must do.
6. AudioTuning: volumes per sound group, the chain scale, the limits.
7. AudioTests (EditMode): every sound id builds a clip with samples, no NaN, peak at or under 0.9, length within a
   sane range, start and end near zero; the music loops' first and last samples match closely.
${DONE}
Return branch, commit, files, the fxcheck line and notes (the API in brief, what the hooks worker must know).`,
  { label: 'sound:core', phase: 'Core', isolation: 'worktree', model: 'opus', schema: RESULT })
if (!core || !/fxcheck OK/.test(core.fxcheck)) return { core, note: 'core failed' }

phase('Hooks')
const hooks = await agent(`You wire sound into the Heroes Unity project (the user's own match-3 hero boss fight, Unity 6000.3.6f1). Another
worker just built the sound system on branch ${core.branch} (commit ${core.commit}); its notes:
${core.notes}
${WT} Then merge that branch into your worktree branch (git merge ${core.branch}) and read docs/audio.md and
${P}/Audio/.
${RULES}
Edit only: ${P}/HeroesFx.cs, ${P}/BoardFx.cs, ${P}/BoardLook.cs, ${P}/DamageNumbers.cs, ${P}/Cutscene.cs,
${P}/Boss/BossStage.cs, ${P}/Screens/UiKit.cs, files under ${P}/Audio/, and new Assets/Heroes/Tests/PlayMode/AudioSoak.cs.
Those files are shared with effects work: add calls, change nothing else, and keep each hook to one line where the
effect already happens. If the right place for a hook is in a file you may not edit (the rules above list them), find
the nearest point in a file you may edit, or skip it and list it in notes.
Hook every sound in the set to the moment a player sees its event: swap, failed swap, land, match with size and chain,
special born, blast, prism, board clear, orb to card, ability ready, cast by element (at the cut-in start and again at
the hit), boss lock, boss hits by weight at the frame they land, mega warning and impact, hurt, block, down, revive,
heal, break, boss death, win, loss, UI click and back through the one place buttons are made, screen open, results
stars. Start the music loop with the app and switch it between menu and fight if you can reach that from your files.
Sound follows what is shown, not the rules: the effects director already delays events to their visible moment, so
hook there. Check pause, Fast effects and Reduced motion still behave.
AudioSoak.cs ([Category("AudioSoak")], PlayMode): play one bot fight through the existing test helpers (read
Assets/Heroes/Tests/PlayMode/Part9Soak.cs) and assert from counters on HeroesAudio that match, cast, boss hit and UI
sounds were each requested at least once, that no exception or error log happened, and that no more voices than the
limit played at once.
${DONE}
Return branch, commit, files, the fxcheck line and notes (hooks made, hooks skipped and why).`,
  { label: 'sound:hooks', phase: 'Hooks', isolation: 'worktree', model: 'opus', schema: RESULT })
const tip = (hooks && /fxcheck OK/.test(hooks.fxcheck)) ? hooks : core

phase('Review')
const review = await agent(`You review the new sound system of the Heroes Unity project before it merges. Nobody can listen to it, so you
check it by reading and by rendering. ${WT} Then merge branch ${tip.branch} into your worktree branch.
${RULES}
Edit only files under ${P}/Audio/, ${P}/Tuning/AudioTuning.cs and the two audio test files.
1. Port the synth functions' maths to a Python script in your scratchpad (numpy is installed; if not, plain Python) or
   read the C# closely, and render each sound's samples: check peak, RMS loudness, length, the spectrum's centre, and
   whether the frequent sounds (match, land, swap, click) are short (under 0.25 s), soft and not shrill (little energy
   above 6 kHz), and that the chain scale is in tune (equal-tempered steps of a real scale). Balance: frequent sounds
   well below the rare big ones; music below everything.
2. Read the hooks: a sound per event at the visible moment, no hook inside a per-frame loop, nothing that can fire
   dozens of times in one frame without the director's limit catching it, nothing that throws when the director is
   absent.
Fix what you find in the files you may edit; list the rest. Run
HEROES_SA=${REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh until it prints fxcheck OK, commit by path with a
message ending "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>". Return branch, commit, files, the fxcheck
line and notes (what you measured, what you changed, what is left).`,
  { label: 'sound:review', phase: 'Review', isolation: 'worktree', model: 'opus', schema: RESULT })
const fin = (review && /fxcheck OK/.test(review.fxcheck) && review.commit) ? review : tip

phase('Land')
const land = await agent(`You land the sound branch of the Heroes Unity project in ${REPO} (main checkout) and verify it.
${RULES.replace('- Never launch Unity: a single verify agent runs it after the merge.\n', '')}
1. git merge --no-ff ${fin.branch} -m "Merge sound: synth sound set, audio director, hooks". Other workflows merge into
   main too: if the merge conflicts in a shared file, keep both sides (the sound side is one-line calls); if that is
   not clear, git merge --abort and report. Run sh Tools/fxcheck/check.sh until fxcheck OK; smallest fix if needed.
2. Unity allows one instance per project: check tasklist for Unity.exe; if one is running, wait (check every few
   minutes, up to 60 minutes; other workflows run Unity passes too). From the repo root in Git Bash:
   U="/c/Program Files/Unity/Hub/Editor/6000.3.6f1/Editor/Unity.exe"; P="$(pwd -W)". Start each Unity command with
   run_in_background and wait for the process to exit; grep each log for "error CS" and "Shader error". Logs and XML
   as _run/sound-<step>.*.
   a. -batchmode -quit -executeMethod Heroes.Editor.HeroesDataMenu.BuildAll
   b. -batchmode -quit -executeMethod Heroes.Editor.TuningMenu.ResetAllToCodeDefaults
   c. -batchmode -runTests -testPlatform EditMode
   d. -batchmode -runTests -testPlatform PlayMode -testCategory "AudioSoak;Part9Soak;Menus"
   Workers' notes on settings: ${(core.notes || '').slice(0, 1500)}
On a compile error fix only that error in the file it names (never Logic, never .meta or asset YAML), at most two
rounds. Do not fix failing tests: report them with the first error line. Commit code fixes by path, message ending
"Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>". Do not commit .meta files or assets; the lead does.`,
  { label: 'sound:land', phase: 'Land', model: 'sonnet', schema: {
    type: 'object', required: ['merged', 'editMode', 'playMode', 'errors', 'notes'],
    properties: { merged: { type: 'string' }, editMode: { type: 'string' }, playMode: { type: 'string' },
      errors: { type: 'array', items: { type: 'string' } }, notes: { type: 'string' } } } })
return { core: { branch: core.branch, notes: core.notes }, hooks: hooks && hooks.notes, review: review && review.notes, land }
