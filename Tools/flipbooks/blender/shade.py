"""flip-shade: the afterimage of a cleared gem, a shape of living shadow with wisps that lick up off it (Wren's piece, ShadeCut).

    blender -b --python shade.py                            renders and packs

A closed loop of 12 frames: every wave runs a whole number of times round, so the last frame meets the first. Straight
alpha, 4 x 3 cells of 128. The shape sits in the lower part of the cell so its wisps have room."""
import math, os, random, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wren_kit as kit

FRAMES, CELL, VIEW = 12, 128, 2.9
R = random.Random(5); TAU = 2 * math.pi
OUT = np.array([(0, .92), (-.72, .30), (-.52, -.42), (0, -.92), (.52, -.42), (.72, .30)]); LOW = -.18
DARK, MID, EDGE = (*kit.lin((.06, .025, .12)),), (*kit.lin((.2, .08, .36)),), (*kit.lin((.62, .34, .98)),)
kit.scene(CELL * 3, VIEW)
rim, body, back, front = (kit.mesh(n, kit.vertex(n), z) for n, z in (("rim", -.2), ("body", 0), ("back", -.5), ("front", .3)))

def outline(t, k, n=96):
    """The gem's outline with soft corners, its edge running in small waves."""
    p = []
    for i in range(n):
        a = i / n * 6; q = int(a); w = a - q; p.append(OUT[q] * (1 - w) + OUT[(q + 1) % 6] * w)
    p = np.array(p)
    for _ in range(4): p = (np.roll(p, 1, 0) + p * 2 + np.roll(p, -1, 0)) / 4
    i = np.arange(n) / n * TAU
    w = 1 + .03 * np.sin(5 * i - TAU * t) + .022 * np.sin(9 * i + TAU * 2 * t)
    return p * (w * k)[:, None] + (0, LOW)

def ring_fill(ob, t, stops):
    n = 96; vs, cs, f = [], [], []
    for s, (k, c, a) in enumerate(stops):
        vs.append(outline(t, k, n)); cs.append(np.tile((*c, a), (n, 1)))
        if s: f += [((s - 1) * n + i, s * n + i, s * n + (i + 1) % n, (s - 1) * n + (i + 1) % n) for i in range(n)]
    kit.fill(ob, np.concatenate(vs), f, np.concatenate(cs))

wisps = [(R.random(), R.uniform(-1, 1), R.uniform(.55, 1), R.uniform(.09, .2), R.choice([1, 1, 2]), R.random() * TAU) for _ in range(20)]
def tongues(ob, t, part, hot):
    vs, f, cs, base = [], [], [], 0
    for i, (ph, x, tall, wide, turns, sway) in enumerate(wisps):
        if (i % 3 == 0) != part: continue
        life = (t * turns + ph) % 1                                       # born on the shape, rises and thins, then again
        x0 = x * .6; top = .92 - abs(x0) * .86; y0 = LOW + top * .75 - .35 + life * .55; L = tall * (.35 + .9 * math.sin(math.pi * life) ** .7)
        u = np.linspace(0, 1, 14); bend = .16 * np.sin(3.2 * u + sway - TAU * t) * u + .1 * x * u
        spine = np.stack([x0 + bend, y0 + L * u], 1); w = wide * np.sin(np.pi * np.clip(u * .88 + .1, 0, 1)) ** .8 * (1 - .35 * life)
        a = math.sin(math.pi * life) ** .6 * (1 - u ** 2.2)
        c = np.array(MID)[None] * (1 - u[:, None]) + np.array(EDGE)[None] * u[:, None] * (.9 if hot else .5) + np.array(DARK)[None] * (1 - u[:, None]) * .3
        v, ff, cc = kit.ribbon(spine, w, np.concatenate([c, (a * (.8 if hot else .9))[:, None]], 1), base); vs.append(v); f += ff; cs.append(cc); base += len(v)
    kit.fill(ob, np.concatenate(vs), f, np.concatenate(cs))

def pose(f):
    t = f / FRAMES; beat = 1 + .02 * math.sin(TAU * t)
    ring_fill(rim, t, [(.82 * beat, EDGE, 1), (1.0 * beat, EDGE, .95), (1.08 * beat, EDGE, .35), (1.2 * beat, MID, 0)])
    ring_fill(body, t + .1, [(.01, DARK, .9), (.5, DARK, .92), (.86, MID, .96), (.96, MID, .9), (1.0, EDGE, 0)])
    tongues(back, t, False, False); tongues(front, t, True, True)

kit.render("shade", FRAMES, 4, CELL, pose, alpha=True)
