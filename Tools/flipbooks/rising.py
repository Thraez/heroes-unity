"""heal-bloom: soft light that rises with curling ribbons and motes, and loops. Grey to be tinted, additive.

The air is the plume sim of fire-stream, slower and wider. The motes ride a screw path round it: dimmer and smaller behind,
brighter and bigger in front. Every mote makes a whole number of trips a loop, so the loop closes by itself."""
import numpy as np
from kit import *
from plume import plume
R = 512
GLOW = [(0, (0, 0, 0)), (.1, (18, 18, 19)), (.25, (54, 55, 57)), (.45, (108, 110, 113)), (.65, (172, 174, 177)), (.85, (232, 233, 235)), (1.1, (255, 255, 255))]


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


if __name__ == "__main__":
    heal()
