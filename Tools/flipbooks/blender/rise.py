"""flip-rise: wings of light that open behind a hero who stands up again (FeatureFx.Revive).

    blender -b --python rise.py                             renders and packs

12 frames, grey-white on black for an additive tint in the hero's colour, 4 x 3 cells of 200. The feathers unfold from the
shoulder one after another, the long ones last, hold for a beat, then let go: each drifts off along its own way in a slow
turning wind and burns up from its tip."""
import math, os, random, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wren_kit as kit

FRAMES, CELL = 12, 200
R = random.Random(8)
kit.scene(CELL * 2, 2.0)
vane, shaft, spark = (kit.mesh(n, kit.vertex(n, True), z) for n, z in (("vane", -.6), ("shaft", -.3), ("spark", 0)))
ROOT = np.array([.07, -.34])

# three rows of feathers a wing: long ones behind, short ones over them. (row, place 0 top to 1 bottom, length, width, noise)
FEATHERS = []
for row, (n, lo, hi, wide, top, low) in enumerate([(11, .34, 1.16, .10, 68, -34), (9, .24, .74, .085, 62, -26), (7, .15, .40, .07, 54, -14)]):
    for i in range(n):
        u = i / (n - 1); L = lo + (hi - lo) * (1 - u) ** .85 * (.88 + .12 * math.sin(math.pi * min(1, u * 2.4)))
        FEATHERS.append((row, u, L * R.uniform(.95, 1.05), wide * R.uniform(.85, 1.1), top + (low - top) * u + R.uniform(-2, 2), R.random(), R.uniform(-1, 1)))
SPARKS = [(R.uniform(.12, .95), R.uniform(-.35, .75), R.uniform(.25, .8), R.random(), R.uniform(.008, .02), R.choice([-1, 1])) for _ in range(70)]

def out_back(x, s=1.3):
    x = min(1, max(0, x)) - 1; return x * x * ((s + 1) * x + s) + 1
def clamp(x): return min(1., max(0., x))
def wind(p, t):                                 # a slow curl of the air, so no two feathers leave the same way
    return np.array([.5 + .5 * math.sin(3 * p[1] + 2.1 * t), .75 + .35 * math.cos(3.4 * p[0] - 1.7 * t)])

def feather(t, f, vs, fs, cs, sv, sf, sc, mirror):
    row, u, L, w, deg, ph, curl = f
    open_ = out_back((t - .02 - .05 * u - .03 * (2 - row)) / .40, 1.1); go = clamp((t - .44 - .16 * ph - .05 * row) / .5)
    if open_ <= .02: return
    a = math.radians(96 + (deg - 96) * open_); length = L * (.35 + .65 * min(1.05, open_))
    k = np.linspace(0, 1, 14); bend = (.34 + .16 * (1 - open_) * 3) * (-1)
    ang = a + bend * k ** 1.4 + .10 * go * np.sin(5 * k + 6 * ph + 7 * t) + .5 * curl * go
    step = length / 13; pts = np.cumsum(np.stack([np.cos(ang), np.sin(ang)], 1) * step, 0)
    base = ROOT + np.array([.05 * row, .05 * (1 - u) - .03 * row]); drift = np.zeros(2); p = base + pts[7]
    for _ in range(8): drift = drift + wind(p + drift, t) * go * go * .085
    pts = pts + base + drift; pts[:, 0] *= mirror
    width = w * np.sin(np.pi * np.clip(k * .93 + .05, 0, 1)) ** .62 * (1 - .55 * go)
    burn = np.clip((1.12 - go * 1.35 - k) / .22, 0, 1)                           # burns up from the tip
    edge = np.exp(-((1.12 - go * 1.35 - k) / .1) ** 2) * (go > .02)
    show = clamp(open_ * 1.3) * (.30 if row == 0 else .27) * (1 - .35 * go)
    barbs = .78 + .22 * np.sin(k * 44 + 9 * ph)
    s = show * (.12 + 1.15 * k) * barbs * burn + .8 * edge * (1 - go)
    white = np.ones((14, 3)) * (.9, .9, .9)
    v, ff, c = kit.ribbon(pts, width, np.concatenate([white, s[:, None]], 1), sum(len(x) for x in vs)); vs.append(v); fs += ff; cs.append(c)
    s2 = (1.15 * np.minimum(1, k * 2.6 + .12) * (1 - k * .75) * burn * clamp(open_ * 1.2) * (1 - .5 * go) + .7 * edge)
    v, ff, c = kit.ribbon(pts, np.full(14, .011) * (1.25 - k), np.concatenate([white, s2[:, None]], 1), sum(len(x) for x in sv)); sv.append(v); sf += ff; sc.append(c)

def blob(ob, list):
    vs, fs, cs, n = [], [], [], 14; b = 0
    for x, y, r, s in list:
        ring = np.arange(n) / n * 2 * math.pi; vs.append(np.concatenate([[[x, y]], np.stack([x + np.cos(ring) * r * .45, y + np.sin(ring) * r * .45], 1), np.stack([x + np.cos(ring) * r, y + np.sin(ring) * r], 1)]))
        c = np.ones((1 + 2 * n, 4)); c[:, 3] = [s] + [s * .36] * n + [0] * n; cs.append(c)
        for i in range(n):
            j = (i + 1) % n; fs += [(b, b + 1 + i, b + 1 + j), (b + 1 + i, b + 1 + n + i, b + 1 + n + j, b + 1 + j)]
        b += 1 + 2 * n
    kit.fill(ob, np.concatenate(vs), fs, np.concatenate(cs))

def pose(f):
    t = f / (FRAMES - 1) * .98 + .03
    vs, fs, cs, sv, sf, sc = [], [], [], [], [], []
    for m in (-1, 1):
        for x in FEATHERS: feather(t, x, vs, fs, cs, sv, sf, sc, m)
    kit.fill(vane, np.concatenate(vs), fs, np.concatenate(cs)); kit.fill(shaft, np.concatenate(sv), sf, np.concatenate(sc))
    l = []
    for x, y, sp, ph, r, side in SPARKS:
        q = (t - .3 - .3 * ph) / .55
        if 0 < q < 1: l.append((side * (x + .06 * math.sin(6 * q + 9 * ph)), y + sp * .5 * q, r * (1.6 - q), 1.3 * math.sin(math.pi * q ** .6)))
    blob(spark, l or [(5, 5, .01, 0)])

def black(a):                                   # nothing touches the cell's edge
    y, x = np.mgrid[0:CELL, 0:CELL]; d = np.minimum(np.minimum(x, y), CELL - 1 - np.maximum(x, y)) / (CELL * .06); a[..., :3] *= np.clip(d, 0, 1)[..., None]; return a

kit.render("rise", FRAMES, 4, CELL, pose, alpha=False, keep=black)
