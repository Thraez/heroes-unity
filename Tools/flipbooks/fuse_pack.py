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
    """One arm. The first frame stands still in the hit stop, so it must already be an arm: bright along its row, torn at the
    front and the sides, and pointed at the pair, where four arms meet without lying over each other."""
    z = np.load(os.path.join(SRC, "cross.npz")); W, H = 768, 480; box = (0.1, 8.1, -2.5, 2.5); out = []; n = 20
    x, y = grid(W, H); u = x / W * 8; w = (y / H - .5) * 5; far = np.abs(w)                # in units of the simulation: 2 are one cell of the board
    torn = Noise(W, H, 5, 7, octaves=4, stretch=(1.6, .35))(0)                             # long along the arm, thin across it
    for i in range(n):
        t = i / (n - 1); k0 = 7 + int(round(i * .68)); p, v = z[f"p{k0}"], z[f"v{k0}"]; a = np.zeros((H, W), np.float32)
        for k in range(16): a += lay(p + v * ((3 - k) * .05), np.full(len(p), (1 - k * .055) / 7 * (1 + 1.3 * t)), box, W, H)
        thick = soft(a, 1.3); body = 1 - np.exp(-thick * .5); gy, gx = np.gradient(soft(a, 2.6)); rim = 1 - np.exp(-np.hypot(gx, gy) * .9)
        reach = 3.6 + 5.4 * out_cubic(t * 2.6)                                             # how far the middle of the arm is by now
        blade = np.exp(-(far / (.24 * (1 + .35 * torn) * (1 - .7 * smooth(.1, .75, t)) + .03)) ** 2) * (1 - smooth(.55, 1, u / reach)) * (1 - smooth(.3, .8, t))
        streak = np.clip(.42 + .42 * torn, 0, 1) * np.exp(-(far / 1.7) ** 4) * (1 - smooth(.35, 1, u / (reach * (.82 + .13 * torn)))) * (1 - smooth(.15, .62, t))
        side = 1 - smooth(1.6, 2.4, far + .28 * torn)             # the sides fray, no straight edge
        wedge = smooth(-.35, .45, u + .25 - far)                                           # pointed at the pair
        tone = (body * (.34 + .22 * np.exp(-(far / .8) ** 2)) + .40 * rim * body) * side + .62 * streak
        tone = steps(np.clip(tone, 0, 1), 7, .6) ** 1.25 + .60 * blade + .22 * soft(blade, 14)
        out.append(grey(tone * wedge * smooth(0, 40, np.minimum(y, H - y)) * smooth(0, 90, W - x) * (1 - smooth(.6, 1, t)) ** .7))
    return out


def fuse_wave():
    """One wave from the pair to every side: a sharp bright front, folds behind it that catch the light, the middle empty."""
    z = np.load(os.path.join(SRC, "wave.npz")); R = 576; box = (-5.1, 5.1, -5.1, 5.1); out = []; n = 20
    x, y = grid(R); x = (x / R - .5) * 10.2; y = (.5 - y / R) * 10.2; r = np.hypot(x, y) + 1e-5; turn = np.arctan2(y, x)
    for i in range(n):
        p, v = z[f"p{i + 2}"], z[f"v{i + 2}"]; ones = np.ones(len(p)); fast = np.hypot(v[:, 0], v[:, 1]) * 30
        m = lay(p, ones, box, R, R); cover = soft(m, 1.4) + 1e-3
        high = soft(lay(p, np.clip(p[:, 2] - .16, 0, 1.0), box, R, R), 1.5) / (.35 * cover + .65 * np.median(cover))      # water standing over the floor
        run = soft(lay(p, np.clip(fast - .6, 0, 14), box, R, R), 2) / cover                 # how fast it goes there
        t = i / (n - 1); rr = np.hypot(p[:, 0], p[:, 1]); up = p[:, 2] > .3; front = np.percentile(rr[up], 88)
        # where the front is to each side: it is not a circle, some pieces are ahead
        N = 96; bins = ((np.arctan2(p[up, 1], p[up, 0]) + np.pi) / (2 * np.pi) * N).astype(int) % N
        lead = np.array([np.percentile(rr[up][bins == b], 90) if (bins == b).sum() > 20 else front for b in range(N)]); lead = np.clip(lead, front * .8, front * 1.15)
        lead = np.convolve(np.r_[lead[-4:], lead, lead[:4]], np.array([1, 2, 3, 2, 1]) / 9, "same")[4:-4]
        F = np.interp((turn + np.pi) / (2 * np.pi) * N, np.arange(-1, N + 1) + .5, np.r_[lead[-1], lead, lead[0]]); back = F - r
        near = np.exp(-(np.clip(back, 0, None) / 1.5) ** 1.5) * smooth(-.5, .0, back)
        gy, gx = np.gradient(soft(high + run * .05, 1.6)); lit = np.clip((gx * x - gy * y) / r * -1, 0, None); lit = .6 * np.hypot(gx, gy) + lit    # light from the pair: the far sides of the folds stay dark
        crest = 1 - np.exp(-high * 1.6); fold = 1 - np.exp(-lit * 20)
        line = np.exp(-(back / .10) ** 2) + .55 * np.exp(-(np.clip(back, 0, None) / .42) ** 1.2) * (back > 0)         # the front itself
        line *= .75 + .25 * np.sin(turn * 7 + 1.3 * np.sin(turn * 3))
        tone = steps(np.clip((.16 * crest + .80 * fold * (.2 + .8 * crest)) * near, 0, 1), 7, .5) ** 1.5
        rays = .16 * np.clip(soft(run, 3) / 4, 0, 1) * near
        out.append(grey((tone * 1.1 + .85 * line + rays + .35 * soft(line, 13)) * (1 - smooth(.74, 1.02, t))))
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
