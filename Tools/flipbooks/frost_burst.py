"""frost-burst: freezing air snaps open with a spray of needles, hangs, and drifts off as mist and glitter. Additive.

The mist is the painted rime-burst and rime-bloom, pushed open and curled by the solver like fire-burst. The needles are long
thin crystals, lit on one face, that shoot past the mist, slow hard and thin out to nothing."""
import numpy as np
from PIL import Image, ImageDraw
from kit import *
N, R, FRAMES, FPS, SUB = 256, 768, 25, 30, 4
ICE = [(0, (0, 0, 0)), (.1, (6, 20, 48)), (.25, (14, 54, 118)), (.42, (28, 104, 198)), (.6, (70, 166, 240)), (.78, (150, 218, 255)), (.92, (226, 247, 255)), (1.1, (255, 255, 255))]


def frames(seed=29):
    M = 1024; gx, gy = grid(M); u, v = (gx - M / 2) / (M / 2), (gy - M / 2) / (M / 2); lum = lambda a: a[..., :3].max(-1) * .5 + a[..., :3].mean(-1) * .6
    ring, fern = lum(premul(paint("rime-burst"))), lum(premul(paint("rime-bloom"))); at = lambda a, s: sample(a, (u / s + 1) * a.shape[1] / 2, (v / s + 1) * a.shape[0] / 2) * smooth(1.0, .86, np.hypot(u, v) / s)
    fuel = np.maximum(at(ring, .90), np.maximum(at(fern, .62) * .66, at(ring, .46) * .72)); fog = np.clip(blur(fuel, 22) * 1.1, 0, 1)
    K = Carry(N, seed, 105, 9); m = N / 2; S0 = .16; K.mx = m + (K.mx - m) / S0; K.my = m + (K.my - m) / S0; x, y = K.f.x - m, K.f.y - m; size = S0; dt = 1 / FPS / SUB; tear = Noise(R, R, 8, 3, octaves=4)(); out = []
    r = np.random.default_rng(5); ND = []
    for k in range(40):
        big = k < 15; a = k * 2.39996 + r.uniform(-.15, .15); ND.append((a, r.uniform(170, 235) if big else r.uniform(120, 345), r.uniform(90, 150) if big else r.uniform(16, 44), r.uniform(11, 17) if big else r.uniform(3, 6), r.uniform(-.5, .5), r.uniform(.55, .95)))
    glit = [(r.uniform(0, 6.283), r.uniform(90, 350), r.uniform(3, 8), r.uniform(0, 6.283), r.uniform(.7, 1.05)) for _ in range(46)]
    X, Y = grid(R); X -= R / 2; Y -= R / 2; D = np.hypot(X, Y) / (R / 2)
    for i in range(FRAMES):
        T = i / (FRAMES - 1)
        for s in range(SUB):
            U = (i + s / SUB) / (FRAMES - 1); want = S0 + (.94 - S0) * (1 - np.exp(-7.5 * U)); g = (want / size - 1) / dt; size = want; K.f.v += 26 * dt * np.exp(-(np.hypot(x, y) / (N * .35)) ** 2) * smooth(.4, 1, U); K.step(dt, 8, .9, x * g + 16 * smooth(.3, 1, U), y * g)
        px, py = K.where(R); px, py = px * M / R, py * M / R; L, F = sample(fuel, px, py), sample(fog, px, py); tr = sample(tear, px * R / M, py * R / M, True); pr = np.hypot(px - M / 2, py - M / 2) / (M / 2); ins = pr < 1.0
        cool = smooth(.04, .85, T); hold = smooth(-.10, .16, L * .9 + tr * .16 + .16 * pr + .17 - 1.30 * smooth(.04, .92, T)); heat = (L * .98 - .07 - .40 * cool * (1.2 - .5 * L)) * hold
        mist = F * (.34 - .20 * T) * smooth(-.25, .5, .55 + .34 * tr - 1.05 * smooth(.35, 1.05, T)); heat = np.maximum(heat, mist) * ins + .7 * (1 - smooth(0, .14, T)) * np.exp(-(D / .20) ** 2); heat = heat * (1 - smooth(.80, .98, D))
        im = Image.new("F", (R, R), 0); Q = ImageDraw.Draw(im); way = 1 - np.exp(-9 * (T + .02))
        for a, far, ln, w, spin, end in ND:
            k = smooth(0, .10, T) * (1 - smooth(end - .45, end, T)); aa = a + spin * .16 * T; dv = np.array([np.cos(aa), np.sin(aa)]); nv = np.array([-dv[1], dv[0]]); c = R / 2 + dv * (20 + far * way * 1.08) + np.array([22 * T * T, 44 * T * T]); l = ln * (.4 + .6 * way) * (.35 + .65 * k); ww = w * k
            if ww < .7: continue
            tip, back, mid = c + dv * l, c - dv * l * .8, c + dv * l * .15; lit = nv @ np.array([-.5, -.85]); hi, lo = (1.02, .50) if lit > 0 else (.50, 1.02)
            Q.polygon([tuple(tip), tuple(mid + nv * ww), tuple(back)], fill=hi); Q.polygon([tuple(tip), tuple(mid - nv * ww), tuple(back)], fill=lo); Q.line([tuple(back), tuple(tip)], fill=.86, width=1)
        for a, far, sz, ph, end in glit:        # glitter that turns and winks
            z = sz * np.abs(np.sin(ph + 9 * T)) * smooth(.12, .3, T) * (1 - smooth(end - .3, end, T)); c = R / 2 + np.array([np.cos(a), np.sin(a)]) * far * way + np.array([40 * T * T, 56 * T * T])
            if z > 1: Q.polygon([(c[0], c[1] - 1.7 * z), (c[0] + z * .5, c[1]), (c[0], c[1] + 1.7 * z), (c[0] - z * .5, c[1])], fill=.95)
        nd = np.asarray(im).astype(np.float32); heat = steps(np.clip(heat, 0, 1.1), 9, .55); heat = np.maximum(heat, nd) + .12 * blur(nd, 5)
        out.append(ramp(np.clip(heat, 0, 1.1), ICE) * (1 - .4 * smooth(.9, 1, T)) * edge_fade(R, R, 26)[..., None])
    return out


if __name__ == "__main__":
    pack("frost-burst", frames(), 5, FPS)
