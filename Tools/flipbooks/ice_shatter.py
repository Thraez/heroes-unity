"""ice-shatter: a knot of ice bursts and its shards fly out tumbling. Alpha.

Every shard is a solid crystal with a spike at each end, thrown out, slowed by the air and pulled down. Its faces take one
flat tone each from the light, so they flash white as it turns, with a bright painted edge."""
import numpy as np
from PIL import Image, ImageDraw
from kit import *
R, SS, FRAMES, FPS = 512, 2, 24, 30
ICE = [(0, (16, 58, 138)), (.25, (30, 104, 196)), (.5, (70, 164, 236)), (.72, (150, 216, 252)), (.9, (226, 246, 255)), (1.2, (255, 255, 255))]


def crystal(r, size, long):
    n = r.integers(4, 7); a = np.sort(r.uniform(0, 6.28, n) * .25 + np.arange(n) * 6.28 / n); w = size * r.uniform(.2, .34)
    ring = np.stack([np.cos(a) * w * r.uniform(.75, 1.2, n), r.uniform(-.16, .16, n) * size, np.sin(a) * w * r.uniform(.6, 1.1, n)], 1)
    v = np.vstack([ring, [[w * r.uniform(-.3, .3), size * long, 0], [w * r.uniform(-.4, .4), -size * r.uniform(.35, .7), 0]]])
    f = [(i, (i + 1) % n, n) for i in range(n)] + [((i + 1) % n, i, n + 1) for i in range(n)]
    return v, f, r.uniform(-.14, .14, len(f))


def frames():
    r = np.random.default_rng(31); S = []
    for i in range(34):
        big = i < 12; a = i * 2.39996 + r.uniform(-.2, .2); el = r.uniform(-.5, .5); size = r.uniform(62, 104) if big else r.uniform(14, 34)
        d = np.array([np.cos(a) * np.cos(el), np.sin(a) * np.cos(el), np.sin(el)])
        S.append(dict(g=crystal(r, size, r.uniform(.9, 1.5)), d=d, v=r.uniform(330, 560) if big else r.uniform(520, 980), a=a - np.pi / 2, w=r.uniform(-5, 5, 3) * (1 if big else 2.2), tilt=r.uniform(-.5, .5, 2), slow=r.uniform(3.4, 4.6)))
    L = np.array([-.45, .65, .62]); out = []
    for i in range(FRAMES):
        t = i / FPS; T = i / (FRAMES - 1); im = Image.new("RGBA", (R * SS, R * SS), (90, 170, 235, 0)); D = ImageDraw.Draw(im); todo = []
        for s in S:
            way = (1 - np.exp(-s["slow"] * t)) / s["slow"]; p = s["d"] * (26 + s["v"] * way) + np.array([0, -150 * t * t * 1.4, 0])
            M = spin3(s["tilt"][0] + s["w"][0] * t, s["tilt"][1] + s["w"][1] * t, s["a"] + s["w"][2] * t * .6); v, f, tone = s["g"]
            k = (.55 + .45 * out_cubic(i / 2.5)) * (1 - smooth(.55, 1.0, T) ** 1.3 * .96)
            V = v @ M.T * k + p; V = V * (1 + V[:, 2:] / 1400)
            for q, tn in zip(f, tone):
                P = V[list(q)]; nrm = np.cross(P[1] - P[0], P[2] - P[0]); ln = np.linalg.norm(nrm)
                if ln < 1e-3: continue
                nrm /= ln
                if nrm @ (P.mean(0) - (V.mean(0))) < 0: nrm = -nrm
                if nrm[2] <= 0: continue
                todo.append((p[2], P, nrm, tn))
        for _, P, nrm, tn in sorted(todo, key=lambda e: e[0]):
            q = max(0, nrm @ L); lit = .16 + .62 * q + .9 * max(0, q - .86) * 4 + tn; pts = [((R / 2 + a * 1) * SS, (R / 2 - b) * SS) for a, b, _ in P]
            col = tuple(int(255 * c) for c in ramp(np.array(steps(np.clip(lit, 0, 1.15), 7, .3)), ICE)); D.polygon(pts, fill=col + (255,))
            # a lighter sliver along one side and a deep one at the foot: the two brush strokes the painted shards have
            a, b, c = [np.array(e) for e in pts]; hi = tuple(min(255, int(x * .55 + 255 * .45)) for x in col); lo = tuple(int(x * .72) for x in col)
            D.polygon([tuple(a * .55 + b * .45), tuple(a * .4 + b * .6), tuple(c)], fill=hi + (255,)); D.polygon([tuple(a), tuple(a * .78 + b * .22), tuple(a * .55 + c * .45)], fill=lo + (255,))
            for u, w in ((a, b), (b, c), (c, a)): D.line([tuple(u), tuple(w)], fill=(214, 242, 255, 255), width=3 if np.hypot(*(u - w)) > 60 else 2)
        f = premul(np.asarray(im.resize((R, R), Image.BOX)).astype(np.float32) / 255)
        fl = 1 - smooth(0, .13, T)                              # the crack itself: a white star for the first frames
        if fl > .05:
            x, y = grid(R); x -= R / 2; y -= R / 2; rr = np.hypot(x, y) / (R / 2); an = np.arctan2(y, x); spk = .2 + .34 * np.abs(np.cos(an * 4 + .4)) ** 14 + .18 * np.abs(np.cos(an * 5.5 + 2)) ** 18
            g = smooth(1, .7, rr / (spk * (1.0 + 2.2 * T) * fl + 1e-4)); over(f, np.stack([g * .9, g * .97, g, g], -1).astype(np.float32))
        out.append(f * (1 - smooth(.9, 1.0, T) * .7))
    return out


if __name__ == "__main__":
    pack("ice-shatter", frames(), 6, FPS, additive=False)
