"""leaf-swirl: leaves caught in a whirl, turning over as they climb and fly off. Alpha.

Each leaf is a light flat body: the whirl's wind drags it, it tumbles in space, and its painting (grove-leaf) is seen at that angle, lit side or shaded back."""
import numpy as np
from kit import *
R, FRAMES, FPS = 512, 30, 30


def frames():
    tex = [premul(paint("grove-leaf", c, 4)) for c in range(4)]; r = np.random.default_rng(12); n = 22; dt = 1 / FPS / 4
    a = np.arange(n) * 2.4 + r.uniform(-.3, .3, n); rad = r.uniform(.1, .3, n); pos = np.stack([np.cos(a) * rad, r.uniform(-.8, -.45, n), np.sin(a) * rad], 1)   # x right, y up, z to the eye
    vel = np.zeros((n, 3)); size = r.uniform(.17, .27, n); r2 = r.random(n); born = r.uniform(0, .22, n); ang = r.uniform(0, 6.28, (n, 3)); rate = r.uniform(2.5, 8, (n, 3)) * r.choice([-1, 1], (n, 3)); kind = r.integers(0, 4, n)
    out = []; trails = [(.34, -.3, 0.0), (.52, 0.02, 2.2), (.62, .34, 4.0)]
    for i in range(FRAMES):
        t = i / FPS; T = i / (FRAMES - 1)
        for _ in range(4):
            d = np.maximum(.05, np.hypot(pos[:, 0], pos[:, 2])); ox, oz = pos[:, 0] / d, pos[:, 2] / d
            whirl = 4.2 * np.exp(-.9 * t) * np.minimum(1, d / .15); lift = (1.2 + 1.5 * r2) * np.exp(-1.6 * t); outw = 1.5 * np.exp(-1.9 * t)
            wind = np.stack([-oz * whirl + ox * outw, lift - .3, ox * whirl + oz * outw], 1)
            pull = whirl ** 2 * d * .9
            vel += dt * (6 * (wind - vel) + np.stack([-ox * pull, 0 * d, -oz * pull], 1)) * (t > born * .4)[:, None]; pos += vel * dt; ang += rate * dt * (.35 + np.exp(-1.2 * t))
        f = np.zeros((R, R, 4), np.float32); grow = smooth(0, .1, t - born * .4 + .03); go = smooth(.72, 1.0, T + .1 * (born / .22 - .5))

        def wind_lines(front):
            # thin painted strokes that show the whirl itself
            for k, (rr, h, ph) in enumerate(trails):
                on = smooth(.0, .12, T - .05 * k) * (1 - smooth(.35, .62, T - .06 * k))
                if on <= 0: continue
                head = ph + 9.5 * out_cubic(T * 1.2) ; s = np.linspace(0, 1, 170); th = head - s * 2.5
                X = np.cos(th) * rr * (.5 + .6 * T); Z = np.sin(th) * rr * (.5 + .6 * T); Y = h + .35 * T - s * .1; w = np.sin(np.pi * np.clip(s * 1.02, 0, 1)) ** .7 * 5.5 * on
                for xx, yy, zz, ww in zip(X, Y, Z, w):
                    if (zz > 0) != front or ww < .5: continue
                    stamp(f, DOT, R / 2 + xx * R * .48, R / 2 - (yy - .22 * zz) * R * .48, [[ww, 0], [0, ww]], tint=1 if front else .7, alpha=1)
        order = np.argsort(pos[:, 2]); done = False; wind_lines(False)
        for j in order:
            if pos[j, 2] > 0 and not done: wind_lines(True); done = True
            M = spin3(*ang[j]); s = size[j] * R * .5 * grow[j] * (1 - .75 * go[j]) * (1 + .22 * pos[j, 2])
            m = M[:2, :2] * s; light = M[:, 2] @ np.array([-.4, -.6, .7]) * np.sign(M[2, 2])
            stamp(f, tex[kind[j]], R / 2 + pos[j, 0] * R * .38, R / 2 - (pos[j, 1] - .22 * pos[j, 2]) * R * .42, m, tint=np.array([1.06, 1.06, 1.0]) * (.78 + .38 * light) * (1 if M[2, 2] > 0 else .8), alpha=1)
        a_ = f[..., 3:]; f[..., :3] = np.minimum(f[..., :3], a_); out.append(f)
    return out


_x, _y = grid(32); _d = smooth(1.0, .6, np.hypot(_x - 16, _y - 16) / 16)
DOT = np.stack([_d * .80, _d * .96, _d * .52, _d], -1).astype(np.float32)

if __name__ == "__main__":
    pack("leaf-swirl", frames(), 6, FPS, additive=False)
