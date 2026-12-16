"""water-burst: a blow of water. Curved sheets fly out with foam on their front, stretch thin, tear into strings and end as drops. Alpha.

The painted tide-crescent is unrolled into a straight strip, which is then thrown: every point along it has its own speed,
slows in the air and falls, so each sheet bulges, leans and stretches by itself. The back of a sheet lags behind its front.
Thin places open first, in fingers that point along the throw, and the solver bends what is left."""
import numpy as np
from kit import *
R, FRAMES, FPS, N = 768, 24, 30, 192
S = R / 512; O = np.array([246., 318.]) * S
#       from angle to angle, speed, how thick, lumpiness seed, part of the strip
SHEETS = [(128, 232, 1120, 1.25, 3, .14, .40), (-34, 66, 1000, 1.25, 5, .60, .86), (206, 372, 1500, 1.2, 1, .24, .80), (196, 330, 800, 1.5, 9, .36, .66)]


def strip():
    a = premul(paint("tide-crescent")); W, H = 1400, 420; t, r = np.meshgrid(np.linspace(-2.72, 2.72, W), (np.arange(H) + .5)); s = sample(a, 400 + np.cos(t) * r, 270 + np.sin(t) * r); al = s[..., 3]
    mid = (al * np.arange(H)[:, None]).sum(0) / np.maximum(al.sum(0), 1); k = np.ones(161) / 161; mid = np.convolve(np.pad(mid, 80, "edge"), k, "valid"); x, y = grid(W, 240)
    return sample(np.pad(s, ((200, 200), (0, 0), (0, 0))), x, (200 + mid[None] + 120 - y).astype(np.float32))     # foam now on top, which is outward


def frames(seed=7):
    r = np.random.default_rng(seed); art = strip(); foam = [premul(paint("tide-foam", i, 4)) for i in range(4)]; drop = [premul(paint("tide-drop", i, 4)) for i in range(4)]
    cut = [.8 * Noise(512, 256, 7, 40 + i, octaves=2, stretch=(.8, 4))() + .55 * Noise(512, 256, 5, 60 + i, octaves=2)() for i in range(4)]; C = Carry(N, 5, 22, 5); out = []; dt = 1 / FPS / 3
    fall, slow = 560 * S, 6.2
    way = lambda t: (1 - np.exp(-slow * t)) / slow
    drops = []
    for a0, a1, v, w, sd, _, _ in SHEETS:
        for _ in range(int((a1 - a0) / 17)):
            b = np.deg2rad(r.uniform(a0 + 8, a1 - 8)); drops.append((np.array([np.cos(b), np.sin(b)]) * v * S * r.uniform(.6, 1.15), r.choice([7, 10, 13, 18, 23]) * S, r.integers(4), r.uniform(0, .05), r.uniform(.66, 1.05)))
    for i in range(FRAMES):
        t = (i + .8) / FPS; T = i / (FRAMES - 1); pic = np.zeros((R, R, 4), np.float32); g = smooth(.10, 1.25, T)
        for _ in range(3): C.step(dt, 3, 1.0)
        for j, (a0, a1, v, w, sd, u0, u1) in enumerate(SHEETS):
            q = np.linspace(0, 1, 120); b = np.deg2rad(a0 + (a1 - a0) * q); e = np.sin(np.pi * q); lump = 1 + .13 * np.sin(5.2 * b + sd) + .08 * np.sin(9.1 * b + 2 * sd)
            sp = v * S * (.48 + .52 * e ** .8) * lump; front = 12 * S + sp * way(t); back = sp * way(max(0, t - .012)) * (.34 + .40 * smooth(0, .5, t)); half = (front - back) * .62 * w * (.35 + .75 * e) + 4 * S; mid = front - half * .72
            P = O + np.stack([np.cos(b), np.sin(b)], 1) * mid[:, None] + np.array([0, .5 * fall * t * t])
            def hole(u, V, j=j, u0=u0, u1=u1):
                z = (u - u0) / (u1 - u0); n = sample(cut[j], z * 512, (V + 1) * 128, True); return smooth(-.03, .06, .66 + .34 * n - .30 * smooth(-.5, .9, V) - 1.42 * g)
            ribbon(pic, art, P, half, u0, u1, hole, dense=2.5)
        wx, wy = C.where(R); pic = sample(pic, wx, wy)
        for v, sz, c, late, end in drops:
            if t < .05 + late: continue
            f = lambda t: v * way(t) + np.array([0, .5 * fall * t * t]); p = O + f(t); u = f(t + .02) - f(t); z = sz * (1 - smooth(end - .30, end + .08, T)) * smooth(.05 + late, .13 + late, t)
            if z > 1 and 20 < p[1] < R - 24 and 20 < p[0] < R - 20: stamp(pic, drop[c], p[0], p[1], turn(np.rad2deg(np.arctan2(u[1], u[0])) + 90, z * .75, z * (1 + .5 * (1 - T))))
        for j, f in enumerate(foam[:3]):
            b = np.deg2rad([-150, -60, 60][j]); p = O + np.array([np.cos(b), np.sin(b)]) * 34 * S * out_cubic(t / .3); stamp(pic, f, p[0], p[1], turn(j * 70, 34 * S * out_cubic((t + .02) / .12)), eat=smooth(.0, .15, t))
        flash = (1 - smooth(.01, .09, t)) * .8; pic[..., :3] = pic[..., :3] * (1 - flash) + pic[..., 3:] * flash
        out.append(pic * edge_fade(R, R, 24)[..., None])
    return out


if __name__ == "__main__":
    pack("water-burst", frames(), 6, FPS, additive=False)
