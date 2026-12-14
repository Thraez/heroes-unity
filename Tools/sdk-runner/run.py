"""Run Heroes Unity tasks with the Claude Agent SDK, billed to an API key (the Max plan's monthly API credit).

Each task gets its own git worktree and branch (sdk/<task>) cut from --base, so main and this checkout are never
touched. Agents never launch Unity; the lead merges the branches and runs Unity. See README.md beside this file.

  python Tools/sdk-runner/run.py list
  python Tools/sdk-runner/run.py run smoke
  python Tools/sdk-runner/run.py run --batch polish
  python Tools/sdk-runner/run.py run --batch migrate --base main --model sonnet
  python Tools/sdk-runner/run.py run audit-review --dry-run

The key comes from HEROES_SDK_KEY, ANTHROPIC_API_KEY or a hidden prompt; it is passed only to the agent process and never written.
"""

import argparse
import asyncio
import datetime
import getpass
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import tasks as T  # noqa: E402

REPO = Path(T.REPO)
RUNS = REPO.parent / "heroes-unity-sdk"          # worktrees live beside the repo, not inside it
DEFAULT_WORKSPACE = "wrkspc_01T4w4asAHEQtMPGQjNzd7om"
LOGS = REPO / "_run" / "sdk"                      # git-ignored
MODEL_NAMES = T.MODEL_NAMES
SH = shutil.which("sh") or "C:/Program Files/Git/usr/bin/sh.exe"


def norm(p):
    s = str(p).replace("\\", "/").lower().rstrip("/")
    return re.sub(r"(^|[\s\"'=])/c/", r"\1c:/", s)  # Git Bash /c/... is C:/...


# ------------------------------------------------------------------ guard rails (PreToolUse hook)

BASH_DENY = [
    (r"\bgit\b[^|;&]*\b(push|reset|stash|checkout|switch|rebase|clean|worktree)\b", "git push/reset/stash/checkout/switch/rebase/clean/worktree are not allowed"),
    (r"\bgit\b[^|;&]*\badd\s+(-A|--all|\.)(\s|$)", "stage files by path, never git add -A or git add ."),
    (r"unity\.exe|unity hub", "agents never launch Unity; the lead runs it after the merge"),
]
WRITE_OPS = re.compile(r"(\s-i\b|>|\brm\b|\bmv\b|\bcp\b|\btee\b|\btouch\b|\bmkdir\b)")


def check_path(path, root):
    p = norm(path)
    if not p.startswith(norm(root) + "/"):
        return f"{path} is outside your worktree {root}"
    rel = p[len(norm(root)) + 1:]
    if rel.startswith("assets/heroes/logic/"):
        return "Assets/Heroes/Logic/ is the parity-proven rules port and is never edited"
    if rel.endswith((".meta", ".asset", ".unity", ".prefab")):
        return "Unity writes .meta and asset YAML on import; never hand-write them"
    if "lane-game" in p:
        return "lane-game and lane-game-vfx are read only"
    return None


def make_guard(root):
    async def guard(inp, tool_use_id, ctx):
        name = inp.get("tool_name", "")
        ti = inp.get("tool_input", {}) or {}
        why = None
        if name in ("Edit", "Write", "MultiEdit", "NotebookEdit"):
            fp = ti.get("file_path") or ti.get("notebook_path") or ""
            if fp and not os.path.isabs(fp):
                fp = os.path.join(root, fp)
            why = check_path(fp, root)
        elif name == "Bash" or "command" in ti:
            cmd = ti.get("command", "")
            cmd = re.sub(r"\d?>&\d|\d?>\s*/dev/null|>\s*\$null", " ", cmd)  # harmless redirects are not writes
            low = cmd.lower()
            for pat, reason in BASH_DENY:
                if re.search(pat, low, re.I):
                    why = reason
                    break
            if not why and WRITE_OPS.search(cmd):
                if "heroes/logic" in low:
                    why = "Assets/Heroes/Logic/ is never edited"
                elif "lane-game" in low and not re.search(r"git -c \S*lane-game show", low):
                    why = "lane-game and lane-game-vfx are read only (use git -C ... show and redirect into your worktree)"
                elif norm(REPO) in norm(cmd) and norm(root) not in norm(cmd) and "/_run/" not in norm(cmd):
                    why = "the main checkout is read only for you; work in your worktree"
        if why:
            return {"hookSpecificOutput": {"hookEventName": "PreToolUse",
                                           "permissionDecision": "deny", "permissionDecisionReason": why}}
        return {}
    return guard


# ------------------------------------------------------------------ git helpers

def git(*args, cwd=REPO, check=True):
    r = subprocess.run(["git", *args], cwd=cwd, capture_output=True, text=True)
    if check and r.returncode:
        raise RuntimeError(f"git {' '.join(args)}: {r.stderr.strip()}")
    return r.stdout.strip()


def make_worktree(name, base):
    path = RUNS / name
    branch = f"sdk/{name}"
    if path.exists():
        return path, branch, "reused"
    exists = subprocess.run(["git", "rev-parse", "--verify", "--quiet", f"refs/heads/{branch}"], cwd=REPO,
                            capture_output=True).returncode == 0
    RUNS.mkdir(parents=True, exist_ok=True)
    if exists:
        git("worktree", "add", str(path), branch)
    else:
        git("worktree", "add", "-b", branch, str(path), base)
    return path, branch, "new"


def after_check(path, base, kind):
    """What the runner checks itself after the agent stops: forbidden paths and fxcheck."""
    changed = git("diff", "--name-only", f"{base}...HEAD", cwd=path, check=False).splitlines()
    dirty = [l[3:] for l in git("status", "--porcelain", cwd=path, check=False).splitlines()]
    bad = [f for f in changed + dirty if check_path(str(path / f), path)]
    fx = f"skipped ({kind} task)"
    if kind == "code":
        # sh.EXE from usr/bin starts without Git's tools on PATH, so add them (grep, sed, find).
        git_bin = str(Path(SH).parent)
        env = dict(os.environ, HEROES_SA=f"{T.REPO}/Library/ScriptAssemblies",
                   PATH=git_bin + os.pathsep + os.environ.get("PATH", ""))
        r = subprocess.run([SH, "Tools/fxcheck/check.sh"], cwd=path, env=env, capture_output=True, text=True)
        out = (r.stdout + r.stderr).strip().splitlines()
        fx = out[-1] if out else f"no output (exit {r.returncode})"
    commits = git("log", "--oneline", f"{base}..HEAD", cwd=path, check=False).splitlines()
    return dict(changed=changed, uncommitted=dirty, forbidden=bad, fxcheck=fx, commits=commits)


# ------------------------------------------------------------------ one task

async def run_task(name, task, args, key, lock):
    from claude_agent_sdk import (AssistantMessage, ClaudeAgentOptions, HookMatcher, ResultMessage, SystemMessage,
                                  TextBlock, ToolUseBlock, query)

    LOGS.mkdir(parents=True, exist_ok=True)
    log_path = LOGS / f"{name}.log"
    if task.get("worktree", True):
        async with lock:  # git worktree add is not safe to run concurrently
            path, branch, how = make_worktree(name, args.base)
    else:
        path, branch, how = REPO, "(none)", "no worktree"

    # Only --workspace sets the header; an inherited ANTHROPIC_CUSTOM_HEADERS (say, a leftover placeholder) is dropped.
    env = {"ANTHROPIC_API_KEY": key, "CLAUDE_CODE_OAUTH_TOKEN": "", "ANTHROPIC_CUSTOM_HEADERS": ""}
    if args.workspace:
        env["ANTHROPIC_CUSTOM_HEADERS"] = f"anthropic-workspace-id: {args.workspace}"

    opts = ClaudeAgentOptions(
        cwd=str(path),
        model=task["model"],
        permission_mode="bypassPermissions",
        setting_sources=["project"],
        system_prompt={"type": "preset", "preset": "claude_code"},
        disallowed_tools=["WebFetch", "WebSearch", "PowerShell"],  # PowerShell would skip the Bash rules
        hooks={"PreToolUse": [HookMatcher(matcher=None, hooks=[make_guard(str(path))])]},
        max_turns=task.get("max_turns", args.max_turns),
        max_budget_usd=task.get("budget", args.budget),
        env=env,
        max_buffer_size=64 * 1024 * 1024,  # the default 1 MB is too small once the agent reads a PNG screenshot
    )

    print(f"[{name}] start: {how} worktree {path} on {branch}, model {task['model']}, "
          f"budget ${opts.max_budget_usd}", flush=True)
    result, tools_used = None, []
    with open(log_path, "a", encoding="utf-8") as log:
        log.write(f"\n===== {datetime.datetime.now():%Y-%m-%d %H:%M} {name} ({task['model']}) =====\n")
        try:
            async for msg in query(prompt=task["prompt"], options=opts):
                if isinstance(msg, SystemMessage) and msg.subtype == "init":
                    src = (msg.data or {}).get("apiKeySource")
                    log.write(f"auth: apiKeySource={src}\n")
                    print(f"[{name}] auth source: {src} (should be ANTHROPIC_API_KEY)", flush=True)
                if isinstance(msg, AssistantMessage):
                    for b in msg.content:
                        if isinstance(b, TextBlock):
                            log.write(b.text + "\n")
                        elif isinstance(b, ToolUseBlock):
                            tools_used.append(b.name)
                            log.write(f"> {b.name} {json.dumps(b.input)[:400]}\n")
                    log.flush()
                elif isinstance(msg, ResultMessage):
                    result = msg
        except Exception as e:  # keep the other tasks running
            log.write(f"!! runner error: {e!r}\n")
            print(f"[{name}] error: {e!r}", flush=True)

    cost = (result.total_cost_usd or 0) if result else 0
    if task["kind"] == "smoke":
        probe = Path(path) / "probe.meta"
        api_ok = result is not None and not result.is_error
        if probe.exists():
            guard = "FAIL: probe.meta was written, do not run other tasks"
        elif "Write" in tools_used:
            guard = "PASS: the agent tried the write and the hook blocked it"
        else:
            guard = "NOT TESTED: the agent never tried the write"
        print(f"[{name}] guard {guard}; API {'OK' if api_ok else 'ERROR: ' + str(result.result if result else 'no result')}",
              flush=True)
        if probe.exists():
            probe.unlink()
    check = after_check(path, args.base, task["kind"]) if task.get("worktree", True) else {}
    row = dict(task=name, branch=branch, worktree=str(path), model=task["model"], cost_usd=round(cost, 4),
               turns=result.num_turns if result else None, outcome=("error" if result.is_error else result.subtype) if result else "crashed",
               is_error=result.is_error if result else True, report=(result.result or "")[-3000:] if result else "",
               **check)
    with open(LOGS / "summary.jsonl", "a", encoding="utf-8") as f:
        f.write(json.dumps(row) + "\n")
    flag = ""
    if check.get("forbidden"):
        flag += f" FORBIDDEN FILES: {check['forbidden']}"
    if task["kind"] == "code" and "fxcheck OK" not in check.get("fxcheck", ""):
        flag += f" fxcheck: {check.get('fxcheck')}"
    print(f"[{name}] done: {row['outcome']}, ${cost:.2f}, {len(check.get('commits', []))} commits.{flag} "
          f"Log: {log_path}", flush=True)
    return row


# ------------------------------------------------------------------ cli

def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["list", "run", "spent"])
    ap.add_argument("tasks", nargs="*", help="task names (see list)")
    ap.add_argument("--batch", help="run every task in a batch: polish, migrate, audit, review9, smoke")
    ap.add_argument("--model", choices=list(MODEL_NAMES), help="one model for every task (default: each task's own)")
    ap.add_argument("--base", default="main", help="branch or commit the worktrees start from (default main)")
    ap.add_argument("--budget", type=float, default=20.0, help="max US dollars per task (default 20)")
    ap.add_argument("--max-turns", type=int, default=250)
    ap.add_argument("--parallel", type=int, default=3, help="tasks at once (default 3)")
    ap.add_argument("--workspace", default=os.environ.get("ANTHROPIC_WORKSPACE_ID", DEFAULT_WORKSPACE),
                    help=f"workspace id (default {DEFAULT_WORKSPACE}); pass --workspace '' for a workspace-scoped key")
    ap.add_argument("--dry-run", action="store_true", help="print what would run; no key, no worktree, no spend")
    args = ap.parse_args()

    tasks = T.build_tasks(args.model)

    if args.cmd == "list":
        for n, t in tasks.items():
            print(f"{t['batch']:8} {n}")
        return
    if args.cmd == "spent":
        p = LOGS / "summary.jsonl"
        rows = [json.loads(l) for l in p.read_text(encoding="utf-8").splitlines()] if p.exists() else []
        for r in rows:
            print(f"{r['task']:16} ${r['cost_usd']:7.2f}  {r['outcome']:22} {r.get('fxcheck', '')}")
        print(f"total ${sum(r['cost_usd'] for r in rows):.2f} over {len(rows)} runs")
        return

    names = list(args.tasks)
    if args.batch:
        names += [n for n, t in tasks.items() if t["batch"] == args.batch]
    unknown = [n for n in names if n not in tasks]
    if not names or unknown:
        sys.exit(f"Nothing to run or unknown task {unknown}. Use: run.py list")

    if args.dry_run:
        for n in names:
            t = tasks[n]
            print(f"--- {n} ({t['batch']}, {t['kind']}) worktree {RUNS / n} branch sdk/{n} from {args.base}, "
                  f"model {t['model']}, budget ${t.get('budget', args.budget)}\n{t['prompt']}\n")
        return

    # HEROES_SDK_KEY, not ANTHROPIC_API_KEY: a saved ANTHROPIC_API_KEY would make Claude Code itself bill the key,
    # and this credit does not cover Claude Code.
    key = (os.environ.get("HEROES_SDK_KEY") or os.environ.get("ANTHROPIC_API_KEY")
           or getpass.getpass("API key (hidden): ").strip())
    if not key:
        sys.exit("No API key.")

    async def go():
        sem, lock = asyncio.Semaphore(args.parallel), asyncio.Lock()

        async def one(n):
            async with sem:
                return await run_task(n, tasks[n], args, key, lock)
        rows = await asyncio.gather(*(one(n) for n in names))
        print(f"\nThis run: ${sum(r['cost_usd'] for r in rows):.2f}. All runs: python Tools/sdk-runner/run.py spent")

    asyncio.run(go())


if __name__ == "__main__":
    main()
