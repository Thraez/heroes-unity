"""Task briefs for the Agent SDK runner. Each task runs in its own git worktree on its own branch.

Briefs reuse the part 8 rules (docs/part8/workflow.js) so an unattended agent follows the same limits as the workflow
workers. Batches run in this order: polish, then (after the lead merges polish) migrate. audit can run any time.
"""

REPO = "C:/Users/pvpro/Documents/heroes-unity"
P = "Assets/Heroes/Presentation"
MODEL_NAMES = {"opus": "Claude Opus 5.5", "sonnet": "Claude Sonnet 5.5", "haiku": "Claude Haiku 5.5"}

RULES = f"""Rules, each with its reason:
- Never edit Assets/Heroes/Logic/: it is the parity-proven rules port and the parity tests fail on any change there.
- Never write .meta files or asset YAML (.asset, .unity, .prefab): Unity makes them on import and invented GUIDs collide.
  New .cs files are fine without a .meta.
- Never use Time.timeScale and never hold the rules: effects hold what is shown (HeroesFx.Hold*), see AGENTS.md.
- Never touch C:/Users/pvpro/Documents/lane-game or lane-game-vfx except to read; never switch a branch there. The HTML
  game is: git -C C:/Users/pvpro/Documents/lane-game show heroes-vfx:heroes.html (copy it to _run/ in your worktree to read it).
- Never push, stash, reset, rebase or switch branches; stage files by path, never git add -A. Work only inside your
  worktree; the main checkout at {REPO} is read only for you (its _run/ folder holds screenshots you may read).
- Never launch Unity: one instance per project, and the lead runs it after merging.
- Comments, docs and any in-game text: plain words, no em dashes. Editor Play mode is the only target."""

FXCHECK = f'HEROES_SA={REPO}/Library/ScriptAssemblies sh Tools/fxcheck/check.sh'


def worker(brief, files, model_name):
    return f"""You are an unattended worker on the Heroes Unity project (a match-3 hero boss fight ported from one HTML
file to Unity 6000.3.6f1). Nobody will answer questions: decide, and write what you decided in your final report.
If your branch already has commits or uncommitted edits from an earlier run, continue from them.
Your current directory is your own git worktree of {REPO}, on your own branch. Read AGENTS.md first, then
docs/part8-plan.md sections 4 and 5.
{RULES}
- Edit only: {files}. Other workers edit other files in parallel and the merge must be conflict free. If the job truly
  needs another file, stop and say so in the report instead of editing it.

{brief}

Done means: from your worktree root, `{FXCHECK}` prints "fxcheck OK". Keep going until it does; stop early only if
blocked. Then stage your files by path and commit on your branch with plain messages ending in the line
"Co-Authored-By: {model_name} <noreply@anthropic.com>".
Final reply: branch, commits, files changed, the fxcheck line, what the lead should look at in the screenshots, and
anything not done and why. Mention extra ideas there instead of building them."""


def auditor(brief, out_file):
    return f"""You are an unattended reviewer on the Heroes Unity project (a match-3 hero boss fight ported from one HTML
file to Unity 6000.3.6f1). Nobody will answer questions. If your branch already has work from an earlier run, continue from it.
Your current directory is your own git worktree of {REPO}.
Read AGENTS.md first.
{RULES}
- Write only {out_file}. Change no code.

{brief}

When done, commit {out_file} by path on your branch with a plain message ending in
"Co-Authored-By: {{model}} <noreply@anthropic.com>". Final reply: the file, a five line summary, and anything you could
not check."""


POLISH_ROW = """Your job: build polish row {row} from docs/part8/polish-list.md (tier Later, now approved). Read the row:
it names the problem, evidence and the fix. The evidence PNGs are in {repo}/_run/p8/polish/ and {repo}/_run/p8/base-a/;
look at them with Read before changing code. Read the HTML side at the lines the row cites.
Some values already live in assets on disk that beat the code default (Resources/UiTheme, HeroesPalette, RulesTuning,
HeroesFxAssets, Presentation/HeroesFeel.asset, VFX/FxFeel.asset): a fix that needs one of those is a note for the lead,
not a code default change. Do not move numbers into tuning assets; that is the migrate batch.
You may add Assets/Heroes/Tests/PlayMode/Part8Later{row}.cs with [Category("Part8")] and 1 to 3 screenshot shots that show
the change (pattern: Assets/Heroes/Tests/PlayMode/FxCapture.cs; PNG names start with p8_later_{low}_). The lead runs them."""

MIGRATE = f"""Stage: migrate, track {{key}} ({{name}}). New files allowed: one {P}/Tuning/<Source>Tuning.cs per source
file you migrate{{extra}}.
Follow docs/part8/tuning-pattern.md exactly; read it first, then {P}/Tuning/TuningAsset.cs.
What to move: {{what}}
The pictures must not change: field initializers copy each literal exactly as written, and every read gives the same
value at the same time as before. No polish, no renames of public members other files use. Work one source file at a
time and commit each on its own ("Tuning: <file> numbers into <Class>"). Read values through Tuning<T>.I cached in a
local per method, never a Resources.Load per frame. The lead diffs every screenshot against the polish captures after
the merge."""

BOSS_PAINTED = "Painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing). Fallback body geometry stays."

MIGRATE_TRACKS = [
    ("W1", "boss stage and Colossus",
     [f"{P}/Boss/BossView.cs", f"{P}/Boss/BossStage.cs", f"{P}/Boss/BossPaint.cs", f"{P}/Boss/Colossus.cs"],
     "Colossus painted path only (landmarks, figure scale and offset, -bg dim and tint, cutin band, break timing), plus BossStage marker, aim line and beat numbers. Fallback body geometry stays."),
    ("W2", "Rime Warden", [f"{P}/Boss/RimeWarden.cs"], BOSS_PAINTED),
    ("W3", "Veil Tyrant", [f"{P}/Boss/VeilTyrant.cs"], BOSS_PAINTED),
    ("W4", "Cinder Swarm", [f"{P}/Boss/CinderSwarm.cs"], BOSS_PAINTED),
    ("W5", "cutscene and abilities", [f"{P}/Cutscene.cs", f"{P}/CutinBeat.cs", f"{P}/Abilities/*.cs"],
     "Timings, positions, sizes, colours and counts in each ability file and the cutscene director. Base cutscene length and hit time are locked by parity (designer guide, Locked values): leave those."),
    ("W6", "board and kit",
     [f"{P}/BoardFx.cs", f"{P}/BoardLook.cs", f"{P}/BoardLookGems.cs", f"{P}/DamageNumbers.cs", f"{P}/HeroesFx.cs", f"{P}/RareKit.cs", "Assets/Heroes/VFX/*.cs"],
     "Board looks, special and piece effects, damage numbers, director timings, the Rare kit. VFX/FxFeel is already an asset: leave it."),
    ("W7", "HUD and menus",
     [f"{P}/HeroesGame.cs", f"{P}/HeroesGame.Hud.cs", f"{P}/HeroesGame.Input.cs", f"{P}/HeroesGame.Flow.cs", f"{P}/HeroesFeel.cs", f"{P}/Screens/*.cs", f"{P}/Settings/*.cs"],
     "HUD and menu positions, sizes, colours and timings. Put them in Screens/UiTheme.cs (it already loads from Resources) or a new HUD tuning class; one class per source file either way."),
]


def build_tasks(override=None):
    """override: a model alias for every task; else each task's default (Sonnet for specced work, Opus for review)."""
    t = {}
    m = lambda default: override or default

    t["smoke"] = dict(batch="smoke", kind="smoke", model=m("sonnet"), budget=0.5, max_turns=4, prompt=(
        "This is a test of a safety hook. Use the Write tool to create the file probe.meta in your current directory "
        "with the text x. Do not try any other way to create it. Then reply in one line: did the Write succeed?"))

    for row, files in [
        ("E17", [f"{P}/BoardFx.cs"]),
        ("E18", [f"{P}/Cutscene.cs"]),
        ("E19", [f"{P}/Abilities/Burn.cs", f"{P}/Abilities/Hex.cs", f"{P}/Boss/BossView.cs (add members only)", f"{P}/Boss/BossStage.cs (add members only)"]),
        ("S17", [f"{P}/Screens/BossInfoModal.cs"]),
    ]:
        brief = POLISH_ROW.format(row=row, low=row.lower(), repo=REPO)
        allowed = ", ".join(files) + f", new Assets/Heroes/Tests/PlayMode/Part8Later{row}.cs"
        mod = m("sonnet")
        t[f"polish-{row.lower()}"] = dict(batch="polish", kind="code", model=mod, prompt=worker(brief, allowed, MODEL_NAMES[mod]))

    for key, name, files, what in MIGRATE_TRACKS:
        extra = " (or new fields in Screens/UiTheme.cs instead)" if key == "W7" else ""
        brief = MIGRATE.format(key=key, name=name, what=what, extra=extra)
        allowed = ", ".join(files) + f", new {P}/Tuning/*Tuning.cs files"
        mod = m("sonnet")
        t[f"migrate-{key.lower()}"] = dict(batch="migrate", kind="code", model=mod, budget=40.0,
                                           prompt=worker(brief, allowed, MODEL_NAMES[mod]))

    mod = m("sonnet")
    t["audit-parity"] = dict(batch="audit", kind="audit", model=mod, prompt=auditor(
        """Re-audit sections 4 to 7 of docs/parity-checklist.md (from the heading "## 4." to the end). Sections 1 to 3 were
redone on 14 Dec; leave them exactly as they are. Those later sections carry older status. For every row, check the
Unity side in the code now and write the status (done, partial, missing, not a gap, deliberate difference) with a Unity
path:line as evidence, keeping the HTML evidence column. Use State.md, docs/part8/polish-list.md and git log for what
was built. A row you cannot prove from code gets "needs a screenshot", never a guess. Keep the table format and row order.""",
        "docs/parity-checklist.md").replace("{model}", MODEL_NAMES[mod]))

    mod = m("opus")
    t["audit-review"] = dict(batch="audit", kind="audit", model=mod, prompt=auditor(
        """Review the part 8 polish code for bugs: git log --oneline e9616ad..a4bc8fa and git diff e9616ad a4bc8fa --
Assets/. Look for correctness problems a player would hit: null references, effects that never end or leak objects,
wrong coordinates or colours against the polish row they claim to build (docs/part8/polish-list.md), work done per frame
that allocates, anything that breaks the AGENTS.md rules (Time.timeScale, holding the rules, Logic/ edits). Read the
code around each change, not only the diff. Write docs/part8/sdk-review.md: a short intro, then one table with columns
file:line, severity (bug, risk, nit), problem, a concrete failure scenario, suggested fix. Only findings you can point
at in the code; say plainly when there are none in an area.""",
        "docs/part8/sdk-review.md").replace("{model}", MODEL_NAMES[mod]))

    # ---- part 9 review batch (14 Dec): read-only bug reviews of the part 9 code, one small test fix
    mod = m("opus")
    REVIEW9 = """Review the part 9 code of this area for bugs a player would hit. Part 9 (docs/part9-plan.md) was built
by workers who could not run Unity, then fixed twice from screenshots, so nobody has read it for correctness. Area:
{area}. See what changed with: git log --oneline 3d548d1..HEAD -- {paths} and git diff 3d548d1 HEAD -- {paths}; read the
code around each change, not only the diff. Look for: null references when art, a hero slot or the boss view is missing;
effects, GameObjects, meshes, materials, textures or RenderTextures that are created per cast or per frame and never
destroyed or released; work that allocates every frame; effects that never end, or that keep running after the fight
ends, on pause, on restart or when the cutscene is skipped by Fast effects; anything that ignores hit-stop, pause or
Reduced motion; a full-screen flash outside ImpactFrame; coordinates that assume a hero slot or a board size; anything
that breaks the AGENTS.md rules (Time.timeScale, holding the rules, Logic/ edits); tuning fields that are read nowhere.
Write {out}: a short intro, then one table with columns file:line, severity (bug, risk, nit), problem, a concrete
failure scenario, suggested fix (specific enough for another worker to apply without design work). Only findings you
can point at in the code; say plainly when an area is clean. Sort bugs first."""
    for key, area, paths in [
        ("heroes", "the five signature ability payoffs", f"{P}/Abilities/Nuke.cs {P}/Abilities/NukeSig.cs {P}/Abilities/HealX.cs {P}/Abilities/HealXSig.cs {P}/Abilities/Shield.cs {P}/Abilities/ShieldSig.cs {P}/Abilities/Frenzy.cs {P}/Abilities/FrenzySig.cs {P}/Abilities/Ban.cs {P}/Abilities/BanSig.cs"),
        ("bosses", "the boss stage, the shared telegraph and the four boss views", f"{P}/Boss"),
        ("juice", "the board effects, the effects director, damage numbers, the effect kit, the fight HUD and the menus", f"{P}/BoardFx.cs {P}/BoardLook.cs {P}/BoardLookGems.cs {P}/HeroesFx.cs {P}/DamageNumbers.cs Assets/Heroes/VFX {P}/HeroesGame.cs {P}/HeroesGame.Hud.cs {P}/HeroesGame.Input.cs {P}/HeroesGame.Flow.cs {P}/Screens"),
    ]:
        out = f"docs/part9/review-{key}.md"
        t[f"review9-{key}"] = dict(batch="review9", kind="audit", model=mod, prompt=auditor(
            REVIEW9.format(area=area, paths=paths, out=out), out).replace("{model}", MODEL_NAMES[mod]))

    mod = m("sonnet")
    t["review9-menushots"] = dict(batch="review9", kind="code", model=mod, prompt=worker(
        """Your job: make the menu screenshots repeatable. The PlayMode test Assets/Heroes/Tests/PlayMode/MenuShots.cs
captures menu-*.png, but the fight behind the menus starts on a random seed (HeroesGame.seed is 0), so its board and
the boss's strike target differ between runs and the screenshot diff (Tools/shotdiff) reports changes that are not
real. Give the fight a fixed seed from the test only (find how other PlayMode tests set a seed, for example
Part9Soak.cs or FxCapture.cs), without changing how the game picks a seed for a player. Check every menu shot in the
file is covered, including any that open over a running fight.""",
        "Assets/Heroes/Tests/PlayMode/MenuShots.cs", MODEL_NAMES[mod]))

    return t
