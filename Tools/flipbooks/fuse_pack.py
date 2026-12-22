"""Turns what fuse_sim.py wrote into the three fusion sheets: python fuse_pack.py folder [fuse-cross] [fuse-rain] [fuse-wave]

All are grey light on black: the game gives them the colours of the two gems. The simulation moves every bit; here it is
only drawn: how much liquid lies over a pixel, where it piles up, and a short streak behind whatever is fast."""
import os, sys
import numpy as np
from kit import *

SRC = sys.argv[1]


def lay(p, amount, box, w, h):
    """Adds amount for every point of p to a w x h picture of box (x0, x1, y0, y1), shared between the four nearest pixels."""
    x = (p[:, 0] - box[0]) / (box[1] - box[0]) * w - .5; y = (box[3] - p[:, 1]) / (box[3] - box[2]) * h - .5; a = np.zeros(w * h, np.float64)
    i = np.floor(x).astype(int); j = np.floor(y).astype(int); fx, fy = x - i, y - j
    for di, dj, k in ((0, 0, (1 - fx) * (1 - fy)), (1, 0, fx * (1 - fy)), (0, 1, (1 - fx) * fy), (1, 1, fx * fy)):
        ok = (i + di >= 0) & (i + di < w) & (j + dj >= 0) & (j + dj < h); a += np.bincount(((j + dj) * w + i + di)[ok], (k * amount)[ok], w * h)
    return a.reshape(h, w).astype(np.float32)


def soft(a, px):
    """blur() without the wrap: the light on one side must not show on the other."""
    m = int(px * 3) + 1; return blur(np.pad(a, m), px)[m:-m, m:-m]


def grey(a): return np.repeat(np.clip(a, 0, 1)[..., None], 3, -1)


def fuse_cross():
    z = np.load(os.path.join(SRC, "cross.npz")); W, H = 768, 480; box = (0.1, 8.1, -2.5, 2.5); out = []; n = 20
    for i in range(n):
        k0 = 2 + int(round(i * .85)); p, v = z[f"p{k0}"], z[f"v{k0}"]; a = np.zeros((H, W), np.float32)
        for k in range(12): a += lay(p - v * (k * .045), np.full(len(p), (1 - k * .075) / 7 * (1 + 1.6 * i / n)), box, W, H)
        thick = soft(a, 1.3); body = 1 - np.exp(-thick * .55); wide = soft(a, 7)
        gy, gx = np.gradient(soft(a, 2.2)); rim = np.hypot(gx, gy); rim = 1 - np.exp(-rim * 1.5)
        t = i / (n - 1); late = 1 - smooth(.62, 1, t)
        tone = steps(np.clip(body * (.34 + .30 * (1 - np.exp(-wide * .16))) + .55 * rim * body, 0, 1), 6, .6)
        glow = .16 * (1 - np.exp(-soft(a, 16) * .5))
        x, y = grid(W, H); side = smooth(0, 60, np.minimum(y, H - y)) * smooth(0, 90, W - x)     # nothing is cut off straight at the far end or the sides
        out.append(grey((tone ** 1.5 * .95 + glow * 1.1) * side * late ** .7))
    return out


def fuse_wave():
    z = np.load(os.path.join(SRC, "wave.npz")); R = 576; box = (-5.1, 5.1, -5.1, 5.1); out = []; n = 20
    x, y = grid(R); x = (x / R - .5) * 10.2; y = (.5 - y / R) * 10.2; r = np.hypot(x, y) + 1e-5
    for i in range(n):
        p, v = z[f"p{i + 2}"], z[f"v{i + 2}"]; ones = np.ones(len(p)); fast = np.hypot(v[:, 0], v[:, 1]) * 30
        m = lay(p, ones, box, R, R); cover = soft(m, 1.4) + 1e-3
        high = soft(lay(p, np.clip(p[:, 2] - .16, 0, 1.0), box, R, R), 1.5) / (.35 * cover + .65 * np.median(cover))      # water standing over the floor
        run = soft(lay(p, np.clip(fast - .6, 0, 14), box, R, R), 2) / cover                 # how fast it goes there
        rr = np.hypot(p[:, 0], p[:, 1]); front = np.percentile(rr[p[:, 2] > .3], 80); t = i / (n - 1)      # where the wave is now
        near = np.exp(-(np.clip(front - r, 0, None) / 1.35) ** 1.6)                         # the light goes on with the wave; the middle is left empty
        gy, gx = np.gradient(soft(high + run * .05, 1.6)); lit = np.hypot(gx, gy)            # edges of the folds catch the light
        crest = 1 - np.exp(-high * 2.4); fold = 1 - np.exp(-lit * 22); wash = 1 - np.exp(-run * .42)
        tone = steps(np.clip((.52 * crest + .62 * fold * (.25 + .75 * crest) + .15 * wash) * near, 0, 1), 6, .6)
        glow = .30 * soft((crest * .6 + wash * .4) * near, 12)
        out.append(grey((tone ** 1.45 * 1.0 + glow * .8) * (1 - smooth(.74, 1.02, t))))
    return out


def fuse_rain():
    z = np.load(os.path.join(SRC, "rain.npz")); R = 512; box = (-3.4, 3.4, -2.6, 4.2); out = []; n = 20
    x, y = grid(R)
    for i in range(n):
        q = z[f"p{i + 1}"]; q = q[q[:, 7] > 0]; a = np.zeros((R, R), np.float32); b = np.zeros((R, R), np.float32); t = i / (n - 1)
        if len(q):
            p, v = q[:, [0, 2]], q[:, [3, 5]]; big = np.clip(q[:, 6] / .06, .3, 1.8)
            for k in range(26):
                u = k / 25; lay_ = lay(p - v * (u * .085), big * (1 - u) ** 1.3, box, R, R); a += lay_
                if k < 5: b += lay_
        streak = 1 - np.exp(-(soft(a, 1.1) * 1.5 + soft(b, 2.6) * 3.2)); glow = .5 * (1 - np.exp(-soft(a, 9) * 2.2))
        side = smooth(0, 60, np.minimum(np.minimum(x, R - x), np.minimum(y, R - y)))
        out.append(grey((steps(np.clip(streak, 0, 1), 7, .7) + glow) * side * (1 - smooth(.7, 1.0, t))))
    return out


if __name__ == "__main__":
    want = sys.argv[2:] or ["fuse-cross", "fuse-rain", "fuse-wave"]
    if "fuse-cross" in want: pack("fuse-cross", fuse_cross(), 5, 48, cell=(256, 160))
    if "fuse-rain" in want: pack("fuse-rain", fuse_rain(), 5, 40, cell=(256, 256))
    if "fuse-wave" in want: pack("fuse-wave", fuse_wave(), 5, 48, cell=(288, 288))
