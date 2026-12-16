"""lightning-strike: a bolt that forks down to one point, strikes again along new ways, and leaves a short broken glow. Additive, grey.

Every way is a line broken in half again and again with a sideways kick each time. Three strikes share one end point but
not one path. Each is painted as three flat tones: a white core, a pale body and a dim edge."""
import numpy as np
from PIL import Image, ImageDraw
from kit import *
R, SS, FRAMES, FPS = 512, 2, 20, 30
TONES = [(0, (0, 0, 0)), (.12, (26, 26, 28)), (.35, (92, 94, 98)), (.6, (176, 178, 182)), (.85, (240, 241, 243)), (1.05, (255, 255, 255))]
HIT = np.array([262., 430.])


def jag(r, a, b, kick, n=6):
    p = [np.asarray(a, float), np.asarray(b, float)]
    for _ in range(n):
        q = [p[0]]
        for u, v in zip(p, p[1:]):
            d = v - u; q += [u + d * r.uniform(.36, .64) + np.array([-d[1], d[0]]) * r.normal(0, kick), v]
        p = q; kick *= .93
    return np.array(p)


def bolt(seed, top):
    """Lines as (points, width at the start, width at the end, how far down the strike it starts and ends)."""
    r = np.random.default_rng(seed); main = jag(r, top, HIT, .17); L = [(main, 6.6, 4.6, 0, 1)]; n = len(main)
    for k in range(8):
        i = int(n * r.uniform(.1, .86)); s = r.choice([-1, 1]) if k > 1 else (-1) ** k; w = 5.5 * r.uniform(.6, 1); go = i / n
        ang = np.pi / 2 - s * r.uniform(.45, 1.05); ln = r.uniform(70, 175) * (1.1 - .4 * go); e = main[i] + ln * np.array([np.cos(ang), np.sin(ang)])
        e = np.clip(e, 34, R - 40); br = jag(r, main[i], e, .2, 5); L.append((br, w, .8, go, min(1, go + .35)))
        for _ in range(r.integers(1, 3)):
            j = int(len(br) * r.uniform(.25, .7)); a2 = ang + r.choice([-1, 1]) * r.uniform(.5, .9); e2 = np.clip(br[j] + ln * r.uniform(.25, .5) * np.array([np.cos(a2), np.sin(a2)]), 30, R - 36)
            L.append((jag(r, br[j], e2, .2, 4), w * .5, .6, go + .15, min(1, go + .5)))
    return L


def draw(L, reach, fat, seed=0, broken=0.0):
    im = Image.new("L", (R * SS, R * SS), 0); D = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    for pts, w0, w1, g0, g1 in L:
        n = len(pts); u = np.linspace(0, 1, n); go = g0 + (g1 - g0) * u; m = int((go <= reach).sum())
        if m < 2: continue
        w = (w0 + (w1 - w0) * u) * fat * .72 * (.75 + .5 * r.random(n)); hole = np.interp(u * 9 + r.uniform(0, 9), np.arange(20), r.random(20))
        if reach < 1: w = w * np.clip((m - np.arange(n)) / 6, .15, 1)
        w = w * np.clip(hole * 1.6 + .8 - broken * 2.2, 0, 1) * np.clip(pts[:, 1] / 90, .25, 1)
        for i in range(m - 1):
            a, b = pts[i] * SS, pts[i + 1] * SS; wa, wb = w[i] * SS / 2, w[i + 1] * SS / 2
            if wa + wb < .5: continue
            d = b - a; d = np.array([-d[1], d[0]]) / (np.hypot(*d) + 1e-6)
            D.polygon([tuple(a + d * wa), tuple(b + d * wb), tuple(b - d * wb), tuple(a - d * wa)], fill=255); D.ellipse([b[0] - wb, b[1] - wb, b[0] + wb, b[1] + wb], fill=255)
    return np.asarray(im.resize((R, R), Image.BOX)).astype(np.float32) / 255


def star(t, size, seed):
    """The splash of light where it lands: flat spikes, longest along the ground."""
    x, y = grid(R); x -= HIT[0]; y -= HIT[1]; a = np.arctan2(y, x); d = np.sqrt(x * x + (y * 1.25) ** 2) + 1e-3; r = np.random.default_rng(seed); s = 0
    for k in (5, 9, 14): s = s + np.cos(k * a + r.uniform(0, 6.3))
    L = size * (.28 + .72 * np.clip(s / 3 * .6 + .5, 0, 1) ** 2.2) * (.75 + .35 * np.abs(np.cos(a)))
    return np.clip(1.15 - d / L, 0, 1.1) * (size > 1) if size > 1 else np.zeros_like(d)


def frames():
    A, B, C = bolt(4, (214, 26)), bolt(17, (322, 30)), bolt(29, (250, 24)); out = []; top = edge_fade(R, R, 40)
    #        strike, reach, width, light, broken
    plan = {0: [(A, .42, 1, 1, 0)], 1: [(A, .8, 1.15, 1, 0)], 2: [(A, 1, 1.9, 1.1, 0)], 3: [(A, 1, 1.6, 1.05, 0)], 4: [(A, 1, .8, .62, .12)], 5: [(B, 1, 1.7, 1.1, 0), (A, 1, .6, .4, .3)],
            6: [(B, 1, 1.35, 1, 0), (A, 1, .5, .3, .42)], 7: [(B, 1, .7, .6, .15)], 8: [(C, 1, 1.25, 1, 0), (B, 1, .6, .42, .3)], 9: [(C, 1, 1.5, 1.05, 0), (B, 1, .5, .3, .4)], 10: [(C, 1, .9, .75, .1)], 11: [(C, 1, .75, .62, .2)]}
    for i in range(12, FRAMES): q = (i - 11) / (FRAMES - 11); plan[i] = [(C, 1, .78 - .3 * q, .6 * (1 - q) ** .8, .2 + .5 * q)]
    size = [0, 0, 120, 165, 120, 150, 130, 95, 120, 130, 100, 84, 70, 58, 46, 36, 26, 18, 12, 6]; r = np.random.default_rng(8)
    sp = [(a, v, s) for a, v, s in zip(-np.pi / 2 + r.uniform(-1.35, 1.35, 26), r.uniform(240, 620, 26), r.uniform(1.6, 3.4, 26))]
    for i in range(FRAMES):
        h = np.zeros((R, R), np.float32)
        for L, reach, fat, lum, br in plan[i]:
            core = draw(L, reach, fat, 3, br); body = draw(L, reach, fat * 2.5, 3, br); h = np.maximum(h, lum * np.maximum(core * 1.05, body * .42)) + lum * (.12 * blur(body, 9) + .26 * blur(body, 30))
        h = h + star(i, size[i], 2 + i // 3) * min(1.1, .5 + size[i] / 150)
        if i >= 2:          # sparks thrown up from the ground
            im = Image.new("L", (R, R), 0); D = ImageDraw.Draw(im); t = (i - 2) / FPS
            for a, v, s in sp:
                f = lambda u: HIT + np.array([np.cos(a) * v * (1 - np.exp(-3 * u)) / 3, np.sin(a) * v * (1 - np.exp(-3 * u)) / 3 + 420 * u * u])
                p, q = f(t), f(max(0, t - .035)); k = s * (1 - smooth(.25, .55, t))
                if k > .4: D.line([tuple(p), tuple(q)], fill=235, width=max(1, int(round(k * 1.5))))
            h = np.maximum(h, np.asarray(im).astype(np.float32) / 255 * (1 - smooth(.3, .6, t)))
        out.append(ramp(steps(np.clip(h * top, 0, 1.05), 9, .6), TONES))
    return out


if __name__ == "__main__":
    pack("lightning-strike", frames(), 5, FPS)
