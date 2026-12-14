# Agent SDK runner

Runs Heroes Unity tasks with the Claude Agent SDK on an API key, so they bill the Max plan's monthly API credit instead
of the Max usage limit. Each task works in its own git worktree beside the repo (`../heroes-unity-sdk/<task>`) on its own
branch (`sdk/<task>`). Nothing touches `main` until you or the lead session merge it.

## Before the first run

- The workspace ID defaults to this project's (`wrkspc_01T4w4asAHEQtMPGQjNzd7om`, set in `run.py`), so there is no
  need to pass `--workspace`. With a key scoped to a workspace, pass `--workspace ''` to skip the header.
- Save the key once in the user variable `HEROES_SDK_KEY` and the runner reads it from there; otherwise it asks with a
  hidden prompt. Don't save it as `ANTHROPIC_API_KEY`: Claude Code reads that name too and would try to bill the key,
  which this credit does not cover. To save it, run this in PowerShell, then open a new terminal:
  `[Environment]::SetEnvironmentVariable("HEROES_SDK_KEY", (Read-Host "API key" -MaskInput), "User")`.
  To remove it later, set it to `$null` the same way.
- Run `python Tools/sdk-runner/run.py run smoke` first, and run nothing else until it prints `auth source:
  ANTHROPIC_API_KEY`, `guard PASS` and `API OK`. It costs a few cents. Then check the Console's Usage page shows the
  request, so you know it billed the credit and not your Max limit.

## Order

1. `run --batch audit` (parity sections 4 to 7, a bug review of the part 8 polish). Docs only, runs any time.
2. `run --batch polish` (Later rows E17, E18, E19, S17). Then merge the `sdk/polish-*` branches and run Unity
   (PlayMode `Part8`, check the `p8_later_*` shots).
3. `run --batch migrate`, only after step 2 is merged: once a tuning asset exists, code edits to its values do nothing.
   This replaces the part 8 workflow's migrate stage; don't run both. To skip waiting, merge the polish branches into a
   branch of their own and pass it: `--base sdk/polish-merged`. Then merge, run Unity, and compare the shots with
   `_run/p8/polish/` as `docs/part8-plan.md` section 4 describes.

## Models and caps

Each task has its own model: Sonnet for the specced work (polish rows, migrate, parity audit), Opus for the bug review.
`--model` sets one model for all. Caps: $40 per migrate track, $20 for the rest (`--budget` overrides). A task that
hits its cap stops; run it again and it picks up from its branch.

## Commands

```
python Tools/sdk-runner/run.py list
python Tools/sdk-runner/run.py run --batch polish            # 3 at a time
python Tools/sdk-runner/run.py run migrate-w5 --model opus --budget 60
python Tools/sdk-runner/run.py run audit-review --dry-run    # print the brief, spend nothing
python Tools/sdk-runner/run.py spent                         # cost per run and total
```

Logs go to `_run/sdk/<task>.log` and `_run/sdk/summary.jsonl` (git-ignored). Running a task again reuses its worktree and
branch, and the brief tells the agent to continue from the work already there.

## What keeps it safe

- A hook refuses edits outside the worktree, in `Assets/Heroes/Logic/`, in `.meta` or asset files, and in lane-game.
  It also refuses git push, reset, stash, checkout, switch, rebase, `git add -A`, and launching Unity.
- After each task, the runner lists every changed file, flags forbidden ones, and runs fxcheck itself.
- Agents never run Unity. You or the lead session merge, run Unity and judge screenshots.

Clean up merged worktrees with `git worktree remove ../heroes-unity-sdk/<task>`.
