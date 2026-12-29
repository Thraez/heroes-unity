"""Tables from hl.dll's CSV files.
ladder.py all.csv               every hero against the Common of its colour, fight by fight
ladder.py base.csv one.csv ...  each file's hero against base's hero, fight by fight (variants of one hero)
The numbers after +- are one standard error of the difference, from the same seeds."""
import csv, math, sys
from collections import defaultdict
NAMES = [["Pyra", "Vessa", "Brann", "Tamsin"], ["Pell", "Mirel", "Oska", "Halda"], ["Moss", "Thorne", "Lio", "Linnea"], ["Dawn", "Sola", "Garro", "Orrin"], ["Vey", "Wren", "Ione", "Quill"]]
RARITY = [[0, 1, 3, 2], [0, 1, 2, 3], [0, 1, 2, 3], [0, 1, 3, 2], [0, 1, 3, 2]]
WHERE = {"n0": "Colossus", "n1": "Warden", "n2": "Tyrant", "n3": "Swarm", "j10": "1.10", "j17": "2.7", "j18": "2.8", "j20": "2.10"}
def load(path):
    """{(colour, hero): {fight: {(others, seed): row}}}"""
    o = defaultdict(lambda: defaultdict(dict))
    for r in csv.DictReader(open(path)):
        o[int(r["colour"]), int(r["hero"])][r["fight"]][r["others"], int(r["seed"])] = r
    return o
def mean(l): return sum(l) / len(l) if l else 0
def gap(a, b, key, others=None):
    """mean and standard error of a - b over the seeds both have"""
    d = [float(a[k][key]) - float(b[k][key]) for k in a if k in b and (others is None or k[0] == others)]
    if len(d) < 2: return 0, 0
    m = mean(d); return m, math.sqrt(sum((x - m) ** 2 for x in d) / (len(d) - 1) / len(d))
def won(rows, key): return mean([float(r[key]) for r in rows.values() if r["won"] == "1"])
def line(name, rows, base, fights):
    o = f"{name:<16}"
    for f in fights:
        m, e = gap(rows[f], base[f], "won"); o += f" {100 * mean([int(r['won']) for r in rows[f].values()]):5.1f} {100 * m:+5.1f}+-{100 * e:.1f}"
    return o
def table(rows, base, fights, name):
    print(line(name, rows, base, fights))
def detail(name, rows, fights, key, k=1, d=1): print(f"{name:<16}" + "".join(f" {k * won(rows[f], key):15.{d}f}" for f in fights))
if __name__ == "__main__":
    files = [load(p) for p in sys.argv[1:]]; first = files[0]; fights = list(next(iter(first.values())))
    print(" " * 16 + "".join(f" {WHERE.get(f, f):>15}" for f in fights))
    if len(files) > 1:
        base = next(iter(first.values())); print("wins, and points above or below the first file")
        rows = [(p.replace("\\", "/").split("/")[-1][:-4], next(iter(f.values()))) for p, f in zip(sys.argv[1:], files)]
        for n, r in rows: table(r, base, fights, n)
        for title, key, k, d in (("moves in won fights", "made", 1, 1), ("swaps in won fights", "swaps", 1, 1), ("boss attacks in won fights", "attacks", 1, 1), ("team health left in won fights, %", "hp", 100, 1), ("casts in won fights", "casts", 1, 2), ("free matches in won fights", "free", 1, 2), ("free steps in won fights", "steps", 1, 2)):
            print(title)
            for n, r in rows: detail(n, r, fights, key, k, d)
    else:
        for title, key, k in (("wins, and points above or below the Common", None, 1), ("moves in won fights", "made", 1), ("boss attacks in won fights", "attacks", 1), ("team health left in won fights, %", "hp", 100)):
            print("\n" + title)
            for c in range(5):
                for p in sorted(range(4), key=lambda p: RARITY[c][p]):
                    if (c, p) not in first: continue
                    n = NAMES[c][p] + " " + "CREL"[RARITY[c][p]]
                    if key is None: table(first[c, p], first[c, 0], fights, n)
                    else: detail(n, first[c, p], fights, key, k)
        print("\nmean gap in wins to the Common: normal, journey; with Commons, with random others")
        for c in range(5):
            for p in sorted(range(1, 4), key=lambda p: RARITY[c][p]):
                if (c, p) not in first: continue
                o = f"{NAMES[c][p]:<8}"
                for fs in ([f for f in fights if f[0] == "n"], [f for f in fights if f[0] == "j"]):
                    for ot in ("commons", "random", None):
                        g = [gap(first[c, p][f], first[c, 0][f], "won", ot) for f in fs]
                        if g: o += f"  {100 * mean([x[0] for x in g]):+6.1f}+-{100 * math.sqrt(sum(x[1] ** 2 for x in g)) / len(g):.1f}"
                print(o)
