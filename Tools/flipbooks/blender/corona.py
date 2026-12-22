"""flip-corona: the light that stands out round the moon when it covers the sun (Wren's Eclipse, Banish.cs).

    blender -b --python corona.py                           renders and packs

A closed loop of 12 frames, bright on black for an additive material, 4 x 3 cells of 176. The moon's edge is at 0.60 of the
half cell (Banish.MoonEdge); inside it the picture is black, so the painted moon can lie on it."""
import math, os, random, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wren_kit as kit

FRAMES, CELL, VIEW, EDGE = 12, 176, 2.0, .60
R = random.Random(3); TAU = 2 * math.pi
kit.scene(CELL * 2, VIEW)
haze, long, fine, hoop = (kit.mesh(n, kit.vertex(n, True), z) for n, z in (("haze", -1), ("long", -.6), ("fine", -.3), ("hoop", 0)))
VIOLET, LILAC, GOLD, WHITE = (np.array(kit.lin(c)) for c in ((.42, .16, .86), (.72, .48, 1), (1, .72, .36), (1, .93, .9)))

def streams(n, lo, hi, wide):
    return [(i / n * TAU + R.uniform(-.5, .5) * TAU / n, R.uniform(lo, hi), wide * R.uniform(.6, 1.3), R.random(), R.choice([1, 1, 2]), R.uniform(-1, 1)) for i in range(n)]
LONG, FINE = streams(34, .16, .4, .07), streams(90, .06, .2, .02)

def rays(ob, t, list, bright, tip):
    vs, f, cs, base = [], [], [], 0
    for a, L, w, ph, turns, curl in list:
        beat = .5 + .5 * math.sin(TAU * (t * turns + ph)); u = np.linspace(0, 1, 12); reach = L * (.62 + .38 * beat)
        ang = a + curl * .32 * u ** 1.6 + .07 * u * np.sin(TAU * (t - ph) + 4 * u); r = EDGE - .03 + reach * u
        spine = np.stack([np.cos(ang) * r, np.sin(ang) * r], 1); ww = w * (1 - u) ** .8 * (1 + .6 * u)
        c = (GOLD * .35 + LILAC * .65)[None] * (1 - u[:, None]) + tip[None] * u[:, None]; s = bright * (.55 + .45 * beat) * (1 - u) ** 1.1
        v, ff, cc = kit.ribbon(spine, ww, np.concatenate([c, s[:, None]], 1), base); vs.append(v); f += ff; cs.append(cc); base += len(v)
    kit.fill(ob, np.concatenate(vs), f, np.concatenate(cs))

def ring(ob, t, stops, wave):
    n = 120; a = np.arange(n) / n * TAU; vs, cs, f = [], [], []
    for s, (r, c, k) in enumerate(stops):
        rr = r + wave * (r - EDGE) * (np.sin(3 * a - TAU * t) + .6 * np.sin(5 * a + TAU * t + 1)); vs.append(np.stack([np.cos(a) * rr, np.sin(a) * rr], 1))
        cs.append(np.concatenate([np.tile(c, (n, 1)), np.full((n, 1), k)], 1))
        if s: f += [((s - 1) * n + i, s * n + i, s * n + (i + 1) % n, (s - 1) * n + (i + 1) % n) for i in range(n)]
    kit.fill(ob, np.concatenate(vs), f, np.concatenate(cs))

def pose(f):
    t = f / FRAMES
    ring(haze, t, [(EDGE - .02, VIOLET, 0), (EDGE, VIOLET, .6), (EDGE + .06, VIOLET, .24), (EDGE + .16, VIOLET, .07), (EDGE + .32, VIOLET, 0)], .06)
    rays(long, t, LONG, 1.0, VIOLET); rays(fine, t, FINE, 1.1, LILAC)
    ring(hoop, t, [(EDGE - .022, LILAC, 0), (EDGE - .004, WHITE, 1), (EDGE + .008, WHITE, .9), (EDGE + .03, GOLD, .3), (EDGE + .07, GOLD, 0)], .05)

def black(a):                                   # light on black: the see-through part is only how the renderer kept it
    y, x = np.mgrid[0:CELL, 0:CELL]; d = np.hypot(x - CELL / 2 + .5, y - CELL / 2 + .5) / (CELL / 2)
    a[..., :3] *= (np.clip((1 - d) / .06, 0, 1) * np.clip((d - EDGE + .05) / .03, 0, 1))[..., None]; return a

kit.render("corona", FRAMES, 4, CELL, pose, alpha=False, keep=black)
