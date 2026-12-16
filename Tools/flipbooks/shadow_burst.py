"""shadow-burst: dark violet air is sucked into one black point, holds its breath, then throws out curling tendrils. Alpha.

First half: long streaks that wind inward, read by angle and distance. Second half: the same
kind of streak winds outward, each with its own reach, and the solver curls it. They are almost black inside with a bright violet rim, so it reads on a dark stage and a light one."""
import numpy as np
from kit import *
N, R, FRAMES, FPS, IN = 256, 768, 30, 30, 10
DUSK = [(0, (14, 6, 30)), (.2, (34, 14, 66)), (.4, (66, 28, 124)), (.6, (116, 56, 200)), (.78, (170, 106, 246)), (.92, (218, 176, 255)), (1.1, (250, 238, 255))]


def frames():
    out = []; gx, gy = grid(R); c = R / 2; x, y = gx - c, gy - c; d = np.hypot(x, y) / c; a = np.arctan2(y, x); P = 512
    s1 = .8 * Noise(P, P, 7, 3, octaves=3, stretch=(1, 3.2))() + .4 * Noise(P, P, 20, 5, octaves=1, stretch=(1, 4))()
    for i in range(IN):      # drawn in
        T = (i + .5) / IN; ld = np.log(d + .03); wind = a / 6.2832 + .42 * ld; v = sample(s1, (wind % 1) * P, (ld * .42 + T * .95) * P, True)
        edge = 1.02 - .80 * T ** 1.7; hole = .10 + .05 * T; n = .46 + .40 * v - 1.9 * np.clip(d - edge + .22, 0, 1) - .35 * np.clip(.2 - d, 0, 1); n = n * smooth(0, .22, T + .08) + .55 * np.exp(-(d / (.10 + .12 * T)) ** 2)
        body = smooth(.30, .40, n); inner = smooth(.34, .80, blur(n, 3)); tone = .42 + .80 * smooth(.46, .30, n) + .25 * np.exp(-((d - hole) / .05) ** 2) - .30 * inner + .30 * T * smooth(.5, .1, d)
        core = smooth(hole, hole * .8, d); tone = tone * (1 - core) + core * .02; al = np.maximum(body * smooth(.97, .85, d), core)
        out.append(np.concatenate([ramp(steps(np.clip(tone, 0, 1.1), 8, .5), DUSK) * al[..., None], al[..., None]], -1))
    K = Carry(N, 9, 120, 6); n = FRAMES - IN; s2 = .85 * Noise(P, P, 4, 23, octaves=2, stretch=(1, 4.2))() + .42 * Noise(P, P, 11, 25, octaves=2, stretch=(1, 4))(); tear = Noise(R, R, 9, 12, octaves=3)()
    for i in range(n):       # thrown out: the same winding streaks, each with its own reach, curled by the solver
        T = (i + .7) / n
        for _ in range(4): K.step(1 / FPS / 4, 12, .6)
        wx, wy = K.where(R); X, Y = (wx - c) / c, (wy - c) / c; D = np.hypot(X, Y); ld = np.log(D + .06); wind = np.arctan2(Y, X) / 6.2832 - (.30 + .06 * T) * ld; go = 1 - (1 - T) ** 4
        v = sample(s2, (wind % 1) * P, (ld * .34 - .30 * go) % 1 * P, True); tr = sample(tear, wx, wy, True); reach = .15 + .86 * go * np.clip(.74 + .20 * v, .34, 1)
        bite = smooth(.22, 1.04, T); lev = .60 + .36 * v - 2.6 * np.clip(D - reach + .16, 0, 1) + .9 * np.exp(-(D / (.12 + .26 * go * (1 - T))) ** 2) * (1 - bite) - 1.30 * bite * (1 - .35 * D) + .10 * tr * bite - .12 * go
        body = smooth(.0, .05, lev - .18) * smooth(.97, .86, d); rim = body * smooth(.98, .42, blur(body, 4)); tone = .16 + .30 * smooth(.45, .0, lev - .18) + .64 * rim + .07 * v * body + .95 * (1 - smooth(0, .20, T)) * smooth(.1, .6, lev)
        halo = np.clip(blur(body, 14) * .30, 0, 1) * (1 - body) * (1 - T); p = np.concatenate([ramp(steps(np.clip(tone, 0, 1.1), 8, .5), DUSK) * body[..., None], body[..., None]], -1)
        out.append((p + np.concatenate([np.array([.36, .14, .66]) * halo[..., None], halo[..., None]], -1)) * (1 - .6 * smooth(.9, 1.0, T)))
    return [o * edge_fade(R, R, 26)[..., None] for o in out]


if __name__ == "__main__":
    pack("shadow-burst", frames(), 6, FPS, additive=False)
