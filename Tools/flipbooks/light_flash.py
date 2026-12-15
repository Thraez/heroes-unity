"""light-flash: sun rays that snap open, flicker and draw in. Additive.

The painted sun-flare read by angle and distance. Each ray gets its own length from noise that runs round the circle and
through time, so rays shoot past one another instead of the whole star growing."""
import numpy as np
from kit import *
R, FRAMES = 512, 20
SUN = [(0, (0, 0, 0)), (.12, (54, 22, 0)), (.3, (150, 74, 0)), (.5, (240, 146, 8)), (.7, (255, 206, 52)), (.88, (255, 240, 150)), (1.05, (255, 253, 230))]


def ray(ang, t, seed, n):
    """0..1 length of each ray, sharp peaks."""
    r = np.random.default_rng(seed); v = 0
    for k, w in ((n, 1.0), (n + 5, .8), (2 * n + 3, .5)):
        v = v + w * np.cos(k * ang + r.uniform(0, 6.28) + t * r.uniform(5, 13) * r.choice([-1, 1]))
    return np.clip(v / 2.3 * .5 + .5, 0, 1) ** 1.5


def frames():
    art = paint("sun-flare")[..., :3]; art = art.mean(-1) * .75 + art.max(-1) * .35; A = art.shape[0] / 2
    x, y = grid(R); x -= R / 2; y -= R / 2; r = np.sqrt(x * x + y * y) / (R / 2); ang = np.arctan2(y, x); out = []
    for i in range(FRAMES):
        t = i / 30; T = i / (FRAMES - 1); opening = out_cubic((T + .04) / .24) * (1 - .35 * smooth(.45, 1, T)); heat = np.zeros((R, R), np.float32)
        for lay, (scale, seed, n, dim, rot) in enumerate(((1.0, 3, 5, 1.0, .12), (.8, 9, 8, .6, -.3))):
            a = ang + rot * T * 2 + lay * .7
            L = (.5 + .78 * ray(a, t * 1.6, seed, n)) * opening * scale + .05
            q = (r / L) ** .72 * .92; L2 = sample(art, A + np.cos(a) * q * A, A + np.sin(a) * q * A) * (q < 1)
            heat = np.maximum(heat, L2 * dim) + .25 * np.minimum(heat, L2 * dim)
        close = smooth(.3, 1, T); core = np.exp(-(r / (.26 * opening * (1 - .75 * close) + .02)) ** 2)
        heat = np.clip(heat * 1.04 - .75 * close ** 1.4 * (1 - .4 * core), 0, 1) + core * (1 - close) * .22
        heat *= smooth(1.0, .86, r)
        out.append(ramp(steps(np.clip(heat, 0, 1.05), 8, .55), SUN))
    return out


if __name__ == "__main__":
    pack("light-flash", frames(), 5, 30)
