"""finisher: the biggest blast. A white flash, a shock ring, a ball of fire that rolls up and over, then brown smoke that curls and tears. Alpha, 384 cells.

The painted ember-burst is the fire and the painted smoke puffs lie round and under it. One solver carries both: first the
push from the middle, then two big rollers that the rising heat makes, which fold the ball in on itself."""
import numpy as np
from kit import *
R, FRAMES, N = 768, 16, 256
FIRE = [(0, (48, 12, 10)), (.14, (96, 22, 8)), (.3, (176, 38, 4)), (.46, (232, 78, 4)), (.62, (255, 134, 10)), (.78, (255, 200, 50)), (.92, (255, 243, 150)), (1.05, (255, 255, 236))]
SMOKE = [(0, (32, 22, 28)), (.25, (70, 50, 52)), (.5, (116, 84, 76)), (.72, (168, 130, 110)), (1, (228, 196, 164))]


def fuel(r):
    """The still picture that is torn: fire heat, smoke light and smoke cover, at 1024."""
    M = 1024; x, y = grid(M); x -= M / 2; y -= M / 2; art = paint("ember-burst")[..., :3]; e = art.max(-1) * .35 + art.mean(-1) * .9
    fire = np.zeros((M, M), np.float32)
    for dx, dy, size, a in ((0, 0, 400, 0), (-150, 90, 230, 2.1), (170, 60, 240, 4.0), (30, -170, 250, 1.1), (-120, -120, 200, 5.2)):
        u = ((x - dx) * np.cos(a) + (y - dy) * np.sin(a)) / size; v = (-(x - dx) * np.sin(a) + (y - dy) * np.cos(a)) / size; fire = np.maximum(fire, sample(e, (u + 1) * 256, (v + 1) * 256) * ((np.abs(u) < 1) & (np.abs(v) < 1)))
    smoke = np.zeros((M, M, 4), np.float32); puff = [premul(paint("fx-smoke", i, 4)) for i in range(4)]
    for ring, n, size in ((330, 13, 150), (215, 9, 170), (80, 5, 190)):
        for k in range(n): a = k * 6.283 / n + r.uniform(-.2, .2) + ring; d = ring * r.uniform(.85, 1.1); stamp(smoke, puff[r.integers(4)], M / 2 + np.cos(a) * d, M / 2 + np.sin(a) * d, turn(r.uniform(0, 360), size * r.uniform(.8, 1.2)), tint=r.uniform(.72, 1.05))
    return fire, smoke[..., 0] / np.maximum(smoke[..., 3], .05), smoke[..., 3]


def frames(seed=12):
    r = np.random.default_rng(seed); fire, light, cover = fuel(r); M = 1024; K = Carry(N, 21, 170, 6); c = N / 2; S0 = .16; tear = Noise(R, R, 7, 8, octaves=4)(); gx, gy = grid(R); mid = R / 2
    K.mx = c + (K.mx - c) / S0; K.my = c + (K.my - c) / S0; x, y = K.f.x - c, K.f.y - c; size = S0; out = []; sub = 60; T = 0.0; dT = 1 / 400; real = 1.0
    sparks = [(a, v, s) for a, v, s in zip(r.uniform(0, 6.283, 40), r.uniform(.55, 1.35, 40), r.uniform(2.5, 6, 40))]
    times = [.012, .04, .075, .115, .16, .21, .27, .335, .405, .48, .56, .64, .72, .80, .88, .96]        # dense at the start, where all the speed is
    for i, want in enumerate(times):
        while T < want:
            T += dT; s = S0 + (.98 - S0) * (1 - np.exp(-9.5 * T)); g = (s / size - 1) / dT; size = s; heat = np.exp(-(x * x + (y + 10) ** 2) / (N * .17) ** 2)
            K.f.v -= 1120 * dT * heat * smooth(.04, .16, T) * (1 - smooth(.34, .62, T))          # the hot middle rises and the rim rolls under
            K.step(dT, 26, 1.3 + 3 * smooth(.4, .8, T), x * g, y * g - 14 * smooth(.2, .6, T))
        px, py = K.where(R); px, py = px * M / R, py * M / R; inside = (px > 1) & (px < M - 1) & (py > 1) & (py < M - 1)
        F, L, C = sample(fire, px, py) * inside, sample(light, px, py), sample(cover, px, py) * inside; tr = sample(tear, px * R / M, py * R / M, True); rr = np.hypot(px - M / 2, py - M / 2) / (M / 2)
        cool = smooth(.05, .80, T); heat = F * 1.28 - .06 - 1.62 * cool * (1.2 - .55 * F) + .45 * (1 - smooth(0, .10, T)) * (F > .05) + .05 * tr
        burn = smooth(.05, .17, heat) * (1 - smooth(.86, .97, T)); flame = ramp(steps(np.clip(heat, 0, 1.05), 9, .55), FIRE)
        up = np.clip(.5 - (gy - mid) / R * .9, 0, 1); sm = np.clip(L * (.62 + .34 * up) - .10 + .05 * tr - .12 * smooth(.3, 1, T), 0, 1); smoke = ramp(steps(sm, 7, .55), SMOKE) + np.array([.55, .17, .03]) * (np.clip(heat + .42, 0, .5) / .5)[..., None] ** 2 * .55
        hold = C * smooth(-.12, .14, .98 + .30 * tr + .25 * (L - .6) - .42 * rr - 1.70 * smooth(.52, 1.10, T)); a = np.maximum(hold, burn * smooth(0, .1, F))
        col = smoke * (1 - burn[..., None]) + flame * burn[..., None]; pic = np.concatenate([np.clip(col, 0, 1) * a[..., None], a[..., None]], -1).astype(np.float32)
        X, Y = gx - mid, gy - mid; an = np.arctan2(Y, X); d = np.hypot(X, Y); n = sum(w * np.cos(k * an + p) for k, p, w in ((3, 1, .5), (7, 2, .4), (19, 0, .25), (43, 3, .2), (71, 1, .15)))
        q = T / .30; rad = 356 * (1 - np.exp(-13 * (T + .010))) * (1 + .012 * n); wide = (46 * (1 - smooth(0, 1, q)) + 3) * (1 + .5 * n)      # the ring: thick on one side, broken on the other
        band = smooth(rad + 2.5, rad - 2.5, d) * np.clip(1 - (rad - d) / np.maximum(wide, 1), 0, 1) ** 1.3 * smooth(1.15, .55, q + .28 * n); tone = ramp(np.clip(.80 + .3 * band, 0, 1.05), FIRE); base = np.concatenate([tone * band[..., None], band[..., None]], -1).astype(np.float32); over(base, pic); pic = base
        for b, v, s in sparks:
            f = lambda u: np.array([mid + np.cos(b) * v * 300 * (1 - np.exp(-6.5 * u)), mid + np.sin(b) * v * 300 * (1 - np.exp(-6.5 * u)) + 150 * u * u]); p, o = f(T + .02), f(max(0, T - .028)); ln = max(np.hypot(*(p - o)) / 2, s); z = s * (1 - smooth(.3, .75, T))
            if z < .8 or T < .03: continue
            t = np.arctan2(*(p - o)[::-1]); mx, my = (p + o) / 2; x0, x1, y0, y1 = [int(np.clip(e, 0, R)) for e in (mx - ln - 8, mx + ln + 8, my - ln - 8, my + ln + 8)]
            if x0 >= x1 or y0 >= y1: continue
            A, B = gx[y0:y1, x0:x1] - mx, gy[y0:y1, x0:x1] - my; U, V = (A * np.cos(t) + B * np.sin(t)) / (ln + 2), (-A * np.sin(t) + B * np.cos(t)) / z; m = smooth(1, .65, np.sqrt(U * U + (V * (1.6 - .6 * U)) ** 2)); over(pic[y0:y1, x0:x1], np.concatenate([ramp(np.full_like(m, 1.0 - .5 * T), FIRE) * m[..., None], m[..., None]], -1))
        fl = 1 - smooth(.02, .13, T)
        if fl > 0:          # the flash: long sharp rays, all white, gone in three frames
            s = np.clip(np.cos(5 * an + .6) * .5 + np.cos(8 * an + 2) * .4 + np.cos(13 * an) * .3, 0, 1.2) ** 2; ln = (70 + 300 * s) * (.55 + .6 * smooth(0, .05, T)) * (fl * .7 + .3); m = smooth(1.0, .75, d / ln); over(pic, np.concatenate([ramp(np.clip(1.45 - .75 * d / ln, 0, 1.05), FIRE) * m[..., None], m[..., None]], -1).astype(np.float32) * min(1, fl * 1.6))
        out.append(pic * edge_fade(R, R, 24)[..., None])
    return out


if __name__ == "__main__":
    pack("finisher", frames(), 4, 18, cell=(384, 384), additive=False, most=1_200_000)
