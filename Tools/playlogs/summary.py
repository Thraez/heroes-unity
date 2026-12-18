"""Summary of Heroes play logs (docs/play-logs.md).

Usage: python Tools/playlogs/summary.py [folder or files...]   (default: _run/playlogs)
Prints one block per fight, then the totals. Reads logs with no end line or a cut-off last line.
"""
import glob
import json
import os
import statistics
import sys
from collections import Counter


def read(path):
    head, end, moves, acts, evs, notes = None, None, [], [], [], []
    with open(path, encoding="utf-8") as f:
        for line in f:
            try:
                o = json.loads(line)
            except ValueError:
                continue
            k = o.get("k")
            if k == "head": head = o
            elif k == "end": end = o
            elif k == "move": moves.append(o)
            elif k == "act": acts.append(o)
            elif k == "ev": evs.append(o)
            elif k == "note": notes.append(o)
    return head, end, moves, acts, evs, notes


def spread(xs):
    if not xs: return "-"
    xs = sorted(xs)
    return "min %s med %s max %s" % (fmt(xs[0]), fmt(statistics.median(xs)), fmt(xs[-1]))


def fmt(x):
    return ("%.2f" % x).rstrip("0").rstrip(".") if isinstance(x, float) else str(x)


def main(args):
    paths = []
    for a in args or ["_run/playlogs"]:
        paths += sorted(glob.glob(os.path.join(a, "*.jsonl"))) if os.path.isdir(a) else [a]
    if not paths:
        print("no play logs found"); return
    tot = Counter(); chains_all, secs_all = [], []; switches = Counter(); moves_by_boss = {}; fallen = Counter(); kinds = Counter()
    for p in paths:
        head, end, moves, acts, evs, notes = read(p)
        if head is None: continue
        swaps = [a for a in acts if a.get("kind") == "swap" and a.get("ok")]
        gaps = [a["sinceLast"] for a in swaps if a.get("sinceLast") is not None]
        chains = [m.get("chain", 0) for m in moves]
        hp = sum(1 for a in swaps if a.get("heroPiece")); quick = sum(1 for a in swaps if a.get("quick"))
        places = sum(1 for a in acts if a.get("kind") == "places" and a.get("ok"))
        fires = sum(1 for a in acts if a.get("kind") == "fire" and a.get("ok"))
        held = sum(1 for a in swaps if a.get("held")); prev = sum(1 for a in swaps if a.get("preview"))
        refused = sum(1 for a in acts if a.get("kind") == "swap" and not a.get("ok"))
        mbreak = sum(1 for e in evs if e.get("t") == "megabreak"); counter = sum(1 for e in evs if e.get("t") == "megabreak" and e.get("counter"))
        landed = sum(1 for e in evs if e.get("t") == "bossatk" and e.get("kind") == "mega")
        megas = landed + sum(1 for e in evs if e.get("t") == "megafizz")
        reason = end["reason"] if end else "cut off"
        lab = head.get("labOn", [])
        for s in lab: switches[s] += 1
        kinds[head.get("kind", "?")] += 1
        for m in moves: moves_by_boss.setdefault(head["bosses"][min(m.get("stage", 0), len(head["bosses"]) - 1)], Counter())[os.path.basename(p)] += 1
        fell = [h["name"] for h in (end or {}).get("heroes", []) if h.get("fell")]
        for n in fell: fallen[n] += 1
        notes_c = Counter(n["what"] for n in notes)
        print("%s  %s %s  %s  %s %d moves, %ss" % (os.path.basename(p), head.get("kind"), "/".join(head.get("bosses", [])), head.get("time", ""),
              reason, len(moves), fmt(end["secs"]) if end else "?"))
        print("  team: %s  level %s rank %s  mode %s  platform %s" % (", ".join(t["name"].split()[0] for t in head["team"]), head.get("level"), head.get("rank"), head.get("mode"), head.get("platform")))
        print("  switches: %s" % (", ".join(lab) or "none"))
        if head.get("contracts"): print("  contracts: %s" % ", ".join(head["contracts"]))
        print("  secs between moves: %s   chain: %s" % (spread(gaps), spread(chains)))
        print("  hero piece swaps %d, quickstep %d, swap places %d, fires %d, held %d, preview %d, refused %d" % (hp, quick, places, fires, held, prev, refused))
        print("  megas %d: landed %d, broken %d (counter %d)%s" % (megas, landed, mbreak, counter, ("   fallen: " + ", ".join(fell)) if fell else ""))
        if notes_c: print("  notes: " + ", ".join("%s %d" % kv for kv in notes_c.most_common()))
        tot["fights"] += 1; tot["won"] += 1 if end and end.get("won") else 0; tot["ended"] += 1 if end and end.get("over") else 0
        tot["moves"] += len(moves); tot["hp"] += hp; tot["quick"] += quick; tot["places"] += places; tot["swaps"] += len(swaps)
        tot["megas"] += megas; tot["broken"] += mbreak; tot["counter"] += counter
        chains_all += chains; secs_all += gaps
    print()
    print("ALL: %d fights (%s), won %d of %d finished (%d%%)" % (tot["fights"], ", ".join("%s %d" % kv for kv in kinds.most_common()), tot["won"], tot["ended"], 100 * tot["won"] // max(1, tot["ended"])))
    for b, c in moves_by_boss.items():
        print("  moves on %s: %s" % (b, spread(list(c.values()))))
    print("  secs between moves: %s" % spread(secs_all))
    print("  chain length: %s   chains of 3+: %d%%" % (spread(chains_all), 100 * sum(1 for c in chains_all if c >= 3) // max(1, len(chains_all))))
    sw = max(1, tot["swaps"])
    print("  of %d swaps: hero piece %d%%, quickstep %d%%; swap places %d times" % (tot["swaps"], 100 * tot["hp"] // sw, 100 * tot["quick"] // sw, tot["places"]))
    print("  megas %d: broken %d, by the boss counter %d" % (tot["megas"], tot["broken"], tot["counter"]))
    if fallen: print("  fallen: " + ", ".join("%s %d" % kv for kv in fallen.most_common()))
    print("  switches on: " + (", ".join("%s %d" % kv for kv in switches.most_common()) or "none"))


if __name__ == "__main__":
    main(sys.argv[1:])
