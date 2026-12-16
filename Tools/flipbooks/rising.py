"""The two that rise and loop: heal-bloom (soft light, curling ribbons and motes, grey to be tinted) and ember-swirl (a loose
spiral of embers in warm smoke). Both additive.

The air is the plume sim of fire-stream, slower and wider. The motes ride a screw path round it: dimmer and smaller behind,
brighter and bigger in front. Every mote makes a whole number of trips a loop, so the loop closes by itself."""
import sys
import numpy as np
from kit import *
from plume import plume
R = 512
GLOW = [(0, (0, 0, 0)), (.1, (18, 18, 19)), (.25, (54, 55, 57)), (.45, (108, 110, 113)), (.65, (172, 174, 177)), (.85, (232, 233, 235)), (1.1, (255, 255, 255))]
SMOKE = [(0, (0, 0, 0)), (.1, (14, 7, 7)), (.3, (44, 19, 14)), (.5, (84, 36, 20)), (.7, (140, 62, 22)), (.9, (212, 104, 30)), (1.1, (255, 170, 70))]
EMBER = [(0, (0, 0, 0)), (.15, (70, 14, 4)), (.35, (170, 40, 2)), (.55, (246, 98, 4)), (.75, (255, 178, 40)), (.92, (255, 240, 150)), (1.1, (255, 255, 230))]


def dot(h, x, y, rad, lum, star=0.0, along=None, long=1.0):
    """A bright spot with a hard core, or a four-point star, or drawn out along a direction."""
    e = int(rad * 3.2 * max(1, long)) + 3; x0, x1, y0, y1 = max(0, int(x) - e), min(R, int(x) + e), max(0, int(y) - e), min(R, int(y) + e)
    if x0 >= x1 or y0 >= y1 or lum <= 0: return
    Y, X = np.mgrid[y0:y1, x0:x1].astype(np.float32); X += .5 - x; Y += .5 - y
    if along is not None: c, s = np.cos(along), np.sin(along); X, Y = (X * c + Y * s) / long, -X * s + Y * c
    d = np.hypot(X, Y) / rad; v = smooth(1.1, .7, d) + .30 * np.exp(-(d / 1.5) ** 2)
    if star: v = np.maximum(v * .8, np.clip(1.25 - (np.sqrt(np.abs(X) / rad) + np.sqrt(np.abs(Y) / rad)) / 1.32 , 0, 1) * star * 2)
    h[y0:y1, x0:x1] = np.maximum(h[y0:y1, x0:x1], np.clip(v, 0, 1.05) * lum)


def band(h, pts, wid, lum):
    """A brushed ribbon: one hard edge, one that fades."""
    for (x, y), w, l in zip(pts, wid, lum):
        if w > .6 and l > .02: dot(h, x, y, w, l)


def heal(frames=30, fps=20, seed=3):
    air = plume(frames, fps, [(0, (0, 0, 0)), (1, (255, 255, 255))], 105, 300, 2.2, .40, .62, 46, seed, 5, 40, 4, .10); r = np.random.default_rng(seed); out = []
    motes = [(r.random(), r.uniform(0, 6.283), r.uniform(44, 150), r.choice([5, 7, 10, 15], p=[.3, .3, .25, .15]), 1, 1, r.random() < .6) for _ in range(30)]
    for i in range(frames):
        t = i / frames; h = air[i][..., 0] * .34 * smooth(470, 300, np.mgrid[0:R, 0:R][0])
        y_, x_ = np.mgrid[0:R, 0:R].astype(np.float32); pool = np.hypot((x_ - 256) / 150, (y_ - 438) / 34); beat = .5 + .5 * np.cos(2 * np.pi * t); h = np.maximum(h, .85 * smooth(1.0, .0, pool) ** 1.6 * (.8 + .2 * beat)); h = np.maximum(h, .62 * np.exp(-((pool - .55 - .45 * t) / .05) ** 2) * (1 - t) * smooth(0, .15, t))
        ray = sum(w * np.cos(k * x_ / 512 * 6.283 * 2 + p + 2 * np.pi * n * t) for k, p, n, w in ((2, 0, 1, .5), (3, 2, -1, .5), (5, 4, 2, .4), (8, 1, -2, .25))); span = 1 + .9 * (440 - y_) / 400; col = smooth(1.0, .2, np.abs(x_ - 256) / (118 * span)) * smooth(30, 330, y_) ** 1.5 * smooth(452, 424, y_); h = np.maximum(h, col * np.clip(.26 + .36 * ray, 0, 1))
        for j in range(4):      # ribbons that climb and curl over
            p = (t + j / 4) % 1; q = np.linspace(0, 1, 150); head = p * 1.45; s = head - q * .42; ok = (s > 0) & (s < 1); a = j * 2.4 + s * 7.4; rad = (40 + 84 * np.sin(np.pi * np.clip(s, 0, 1)) ** .8) * (1 if j % 2 else .72); z = np.sin(a)
            x = 256 + np.cos(a) * rad * (1 if j % 2 else -1); y = 440 - 376 * s + z * 18; fade = np.sin(np.pi * np.clip(s, 0, 1)) ** .7; band(h, np.stack([x, y], 1), 14 * np.sin(np.pi * (1 - q) ** .7) ** .8 * (.8 + .35 * z) * ok * smooth(1, .72, s) * smooth(0, .14, s), fade * (.72 + .32 * z) * ok * (1.0 - .5 * q))
        for p0, a0, rad, sz, way, n, star in motes:
            s = (p0 + t * n) % 1; a = a0 + way * s * 5.2; z = np.sin(a); x = 256 + np.cos(a) * rad * (.6 + .5 * s); y = 446 - 400 * s + z * 14; k = smooth(0, .12, s) * smooth(1, .6, s); dot(h, x, y, sz * (.75 + .3 * z) * (.5 + .5 * k), k * (.78 + .24 * z), star=1.0 if star else 0)
        h = h + .10 * blur(h, 12); out.append(ramp(steps(np.clip(h, 0, 1.08), 9, .6), GLOW) * edge_fade(R, R, 22)[..., None])
    pack("heal-bloom", out, 6, fps, loop=True)


def ember(frames=30, fps=20, seed=8):
    air = plume(frames, fps, [(0, (0, 0, 0)), (1, (255, 255, 255))], 120, 520, 2.6, .30, .70, 34, 31, 8, 40, 5, .16); r = np.random.default_rng(seed); out = []
    bits = [(r.random(), (k % 2) * 3.14 + r.normal(0, .55), r.uniform(.55, 1.2), r.choice([2.2, 2.8, 3.6, 4.6, 6], p=[.28, .28, .24, .13, .07]), r.uniform(0, 6.283), r.integers(2, 5)) for k in range(78)]
    path = lambda s, a0, w: (256 + np.cos(a0 + s * 8.2) * (36 + 150 * s ** .8) * w * (1 - .25 * s), 452 - 412 * s + np.sin(a0 + s * 8.2) * (12 + 26 * s) * w)
    for i in range(frames):
        t = i / frames; a = np.clip(air[i][..., 0], 0, 1); smoke = ramp(steps(np.clip(a * .66 * smooth(474, 250, np.mgrid[0:R, 0:R][0]), 0, 1), 7, .5), SMOKE); h = np.zeros((R, R), np.float32)
        for p0, a0, w, sz, ph, f in bits:
            s = (p0 + t) % 1; x, y = path(s, a0, w); x2, y2 = path(max(0, s - .016), a0, w); z = np.sin(a0 + s * 8.2); k = smooth(0, .08, s) * smooth(1, .55, s); wink = .72 + .28 * np.sin(ph + 2 * np.pi * f * t)
            ln = np.hypot(x - x2, y - y2); dot(h, x, y, sz * (.8 + .3 * z) * (.45 + .55 * k), k * wink * (.86 + .22 * z), along=np.arctan2(y - y2, x - x2), long=1 + ln / sz * .42)
        for p0, a0, w, sz, ph, f in bits:      # each ember's tail bends along its own way
            s = (p0 + t) % 1; z = np.sin(a0 + s * 8.2)
            for b in np.linspace(0, 1, 46)[1:]:
                u = s - b * .055
                if u > 0: X_, Y_ = path(u, a0, w); dot(h, X_, Y_, max(.9, sz * .7 * (1 - b)), smooth(0, .08, s) * smooth(1, .55, s) * (.62 + .2 * z) * (1 - b) ** .8)
        e = ramp(steps(np.clip(h + .34 * blur(h, 7), 0, 1.08), 9, .6), EMBER); out.append(np.maximum(smoke, e) * edge_fade(R, R, 22)[..., None])
    pack("ember-swirl", out, 6, fps, loop=True)


if __name__ == "__main__":
    want = sys.argv[1:] or ["heal-bloom", "ember-swirl"]
    if "heal-bloom" in want: heal()
    if "ember-swirl" in want: ember()
