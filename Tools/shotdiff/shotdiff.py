#!/usr/bin/env python3
"""Compare two folders of PNG screenshots.

  shotdiff.py A B --make-noise NOISE.csv [--out REPORT.md]
  shotdiff.py A B [--noise NOISE.csv] --out REPORT.md

Per PNG: share of pixels whose largest channel difference is over 8, and the
largest difference. With --noise, a PNG counts as changed only when its share is
over twice its noise share plus 0.001. A PNG missing from the noise file uses the
median noise share. A size mismatch counts as share 1.0.
"""
import argparse, csv, os, statistics, sys
from PIL import Image, ImageChops

THRESH = 8


def compare(pa, pb):
    a = Image.open(pa).convert("RGBA")
    b = Image.open(pb).convert("RGBA")
    if a.size != b.size:
        return 1.0, 255
    d = ImageChops.difference(a, b)
    chans = d.split()
    mx = chans[0]
    for c in chans[1:]:
        mx = ImageChops.lighter(mx, c)
    hist = mx.histogram()
    total = a.size[0] * a.size[1]
    over = sum(hist[THRESH + 1:])
    largest = max((i for i, n in enumerate(hist) if n), default=0)
    return over / total if total else 0.0, largest


def pngs(folder):
    return {f for f in os.listdir(folder) if f.lower().endswith(".png")}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("a")
    ap.add_argument("b")
    ap.add_argument("--noise")
    ap.add_argument("--make-noise")
    ap.add_argument("--out")
    args = ap.parse_args()

    fa, fb = pngs(args.a), pngs(args.b)
    both = sorted(fa & fb)
    only_a, only_b = sorted(fa - fb), sorted(fb - fa)
    res = {n: compare(os.path.join(args.a, n), os.path.join(args.b, n)) for n in both}

    if args.make_noise:
        with open(args.make_noise, "w", newline="") as f:
            w = csv.writer(f)
            w.writerow(["name", "share", "max"])
            for n in both:
                w.writerow([n, "%.6f" % res[n][0], res[n][1]])

    noise = {}
    if args.noise:
        with open(args.noise, newline="") as f:
            for r in csv.DictReader(f):
                noise[r["name"]] = float(r["share"])
    med = statistics.median(noise.values()) if noise else 0.0

    changed = []
    for n in both:
        share, mx = res[n]
        if args.noise:
            limit = 2 * noise.get(n, med) + 0.001
            if share > limit:
                changed.append((n, share, mx))
        elif share > 0:
            changed.append((n, share, mx))
    changed.sort(key=lambda t: -t[1])

    lines = []
    if args.make_noise and not args.noise:
        nz = [n for n in both if res[n][0] > 0]
        lines.append("# Noise between %s and %s" % (args.a, args.b))
        lines.append("")
        lines.append("%d PNGs compared, %d differ at all, %d differ over 1%% of pixels, %d only in one folder."
                     % (len(both), len(nz), sum(1 for n in both if res[n][0] > 0.01), len(only_a) + len(only_b)))
        lines.append("")
        lines.append("Noisiest PNGs (share of pixels over %d):" % THRESH)
        lines.append("")
        for n in sorted(nz, key=lambda n: -res[n][0])[:40]:
            lines.append("- %s: %.4f%%, max diff %d" % (n, res[n][0] * 100, res[n][1]))
    else:
        lines.append("# Screenshot diff %s vs %s" % (args.a, args.b))
        lines.append("")
        lines.append("%d PNGs compared, %d changed, %d only in A, %d only in B."
                     % (len(both), len(changed), len(only_a), len(only_b)))
        lines.append("")
        lines.append("## Changed (worst first)")
        lines.append("")
        lines += ["- %s: %.4f%% of pixels, max diff %d" % (n, s * 100, m) for n, s, m in changed] or ["none"]
    lines += ["", "## Only in A", ""] + (["- " + n for n in only_a] or ["none"])
    lines += ["", "## Only in B", ""] + (["- " + n for n in only_b] or ["none"])
    text = "\n".join(lines) + "\n"
    if args.out:
        with open(args.out, "w", encoding="utf-8") as f:
            f.write(text)
    else:
        sys.stdout.write(text)


if __name__ == "__main__":
    main()
