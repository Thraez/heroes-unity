"""dust-puff: a low cloud kicked up off the ground that rolls outward, curls and thins. Alpha, grey, takes any tint.

Painted smoke balls are thrown out low and slowed by the air; the solver folds the whole cloud while it spreads."""
import numpy as np
from kit import *
N, R, FRAMES, SUB = 256, 512, 24, 3


def frames():
    balls = [premul(paint("fx-smoke", c, 4)) for c in range(4)]; r = np.random.default_rng(5); c = R / 2; floor = R * .74
    P = []
    for i in range(15):
        a = np.deg2rad(r.uniform(-8, 28) if i % 5 else r.uniform(50, 80)); side = -1 if i % 2 else 1; v = r.uniform(.45, 1.0) * (1 if i % 5 else .62)
        P.append(dict(v=np.array([np.cos(a) * side, -np.sin(a)]) * v * 330, born=r.uniform(0, .05), size=r.uniform(46, 72) * (1.15 - .4 * v), cell=r.integers(4), rot=r.uniform(-35, 35), spin=side * r.uniform(20, 70), z=r.random(), slow=r.uniform(2.9, 3.8)))
    P.sort(key=lambda p: p["z"])
    f = Flow(N); f.swirl(Noise(N, N, 5, 11, octaves=1)() * 52); f.project(); mx, my = grid(N); big = (grid(R)[0] / 2, grid(R)[1] / 2); dt = 1 / 30 / SUB; out = []
    for i in range(FRAMES):
        t = i / 30; T = i / (FRAMES - 1); d = np.zeros((R, R, 4), np.float32)
        for p in P:
            a = t - p["born"] + .03
            if a <= 0: continue
            way = (1 - np.exp(-p["slow"] * a)) / p["slow"] * 2.0
            x = c + p["v"][0] * way; y = floor - p["size"] * .5 + p["v"][1] * way - 26 * a * T
            s = p["size"] * (.45 + 1.0 * out_cubic(a / .55)) * (1 - .55 * smooth(.45, 1.0, T + .2 * (p["z"] - .5))); eat = smooth(.28, 1.0, T + .12 * (p["z"] - .5))
            stamp(d, balls[p["cell"]], x, min(y, floor - s * .42), turn(p["rot"] + p["spin"] * a, s, s * .86), tint=.5 + .56 * p["z"], eat=eat * .8)
        for _ in range(SUB):
            f.curl_up(1, dt); f.project(); bx, by = f.back(dt); f.carry(bx, by); mx, my = sample(mx, bx, by), sample(my, bx, by)
        k = smooth(0, .3, T); x, y = big
        d = sample(d, (sample(mx, *big) * k + x * (1 - k)) * 2, (sample(my, *big) * k + y * (1 - k)) * 2)
        a = d[..., 3:]; g = np.clip(d[..., :3].mean(-1, keepdims=True) / np.maximum(a, 1e-3), 0, 1); g = np.clip(.1 + .98 * g, 0, 1)   # clear grey, a little lifted so a tint keeps its colour
        a2 = smooth(.12, .5, a) * (1 - smooth(.8, 1.0, T) * .8)
        out.append(np.concatenate([np.repeat(steps(g, 9, .7) * a2, 3, -1), a2], -1))
    return out


if __name__ == "__main__":
    pack("dust-puff", frames(), 6, 30, additive=False)
