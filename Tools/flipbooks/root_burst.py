"""root-burst: thorny roots break out of one place, shoot up, curl at the tips, then crack and crumble. Alpha.

Each root is a line whose bend grows toward its tip. It grows along that line, and the tip stays rolled up until the root has
finished. The painted grove-vine lies along it, bark brown at the foot and green at the tip. At the end the picture is broken
into pieces that drop one after another, the tips first."""
import numpy as np
from kit import *
R, FRAMES, FPS = 768, 30, 30
S = R / 512; FOOT = np.array([256., 452.]) * S
BARK = [(0, (26, 14, 10)), (.2, (66, 38, 20)), (.4, (116, 70, 34)), (.6, (164, 106, 54)), (.8, (214, 156, 88)), (1, (248, 212, 146))]
#        foot x, way it leans, length, half width, curl at the tip, start, texture from
ROOTS = [(-74, -142, 230, 40, -250, .05, .05), (70, -36, 235, 40, 260, .06, .40), (-34, -118, 345, 54, -300, .02, .18), (40, -64, 330, 52, 290, .03, .55), (6, -94, 400, 62, 235, 0, .0), (-98, -160, 130, 30, 220, .10, .3), (98, -22, 130, 30, -220, .11, .6)]


def line(root, grow):
    x0, lean, long, w, curl, start, tx = root; n = 90; q = np.linspace(0, 1, n) * grow; roll = 1 + 1.5 * (1 - grow)
    b = np.deg2rad(lean + 10 * np.sin(q * 7 + x0) + curl * roll * np.clip((q - .42) / .58, 0, 1) ** 1.9 * (grow > 0) + curl * .55 * (1 - grow) * np.clip(q / max(grow, .01) - .6, 0, 1) ** 1.5 * 3)
    st = long * S * grow / n; return FOOT + np.array([x0 * S, 0]) + np.stack([np.cumsum(np.cos(b)), np.cumsum(np.sin(b))], 1) * st


def frames(seed=3):
    r = np.random.default_rng(seed); vine = premul(paint("grove-vine")); vine = np.concatenate([vine, vine, vine, vine], 1); chip = [premul(paint("colossus-debris", i, 4)) for i in range(4)]; dust = [premul(paint("fx-dust", i, 4)) for i in range(4)]
    pts = r.uniform(0, R, (190, 2)); gx, gy = grid(R); wob = Noise(R, R, 16, 4)() * 9 * S; cell = np.zeros((R, R), np.int32); best = np.full((R, R), 1e9, np.float32)
    for c, (px, py) in enumerate(pts):
        d = (gx + wob - px) ** 2 + (gy + np.roll(wob, 99, 1) - py) ** 2; m = d < best; best[m] = d[m]; cell[m] = c
    fall = [(r.uniform(-70, 70) * S, r.uniform(-150, 10) * S, r.uniform(-260, 260), .42 + .30 * py / R + r.uniform(0, .12)) for px, py in pts]
    bits = [(r.uniform(-2.75, -.4), r.uniform(220, 620) * S, r.uniform(7, 17) * S, r.integers(4), r.uniform(-400, 400)) for _ in range(20)]
    def scene(t, squeeze=0.0):
        pic = np.zeros((R, R, 4), np.float32)
        for j, root in enumerate(ROOTS):
            go = (t - root[5]) / .30
            if go <= 0: continue
            over_ = 1 - (1 - min(1, go)) ** 3; P = line((*root[:4], root[4] * (1 + .34 * squeeze), *root[5:]), over_); q = np.linspace(0, 1, len(P))
            half = root[3] * S * (1 - .86 * q ** 1.25) * (.55 + .45 * over_) * smooth(1.0, .95, q) ** .5 + .5
            def tint(u, V, c, u0=root[6], span=root[2] / 330 * .8):
                a = np.clip((u * 2 - u0) / span, 0, 1); lum = c[..., :3].max(-1) / np.maximum(c[..., 3], .02); wood = ramp(np.clip(lum * 1.12 - .12 + .08 * np.sin(V * 22 + u * 60), 0, 1), BARK) * c[..., 3:]
                m = smooth(.95, .45, a)[..., None]; s = (1 - .35 * np.clip(V, 0, 1))[..., None]; c = c.copy(); c[..., :3] = (c[..., :3] * (1 - m) + wood * m) * s; return c
            ribbon(pic, vine, P, half, root[6] / 2, (root[6] + root[2] / 330 * .8 * max(over_, .05)) / 2, tint=tint)
        return pic
    full = None; out = []
    for i in range(FRAMES):
        t = (i + .6) / FPS; T = i / (FRAMES - 1)
        if T < .40: pic = scene(t * 1.15, smooth(.12, .46, T))
        else:
            if full is None: full = scene(9, smooth(.12, .46, T))
            pic = np.zeros((R, R, 4), np.float32); w = (T - .44)
            for c, (px, py) in enumerate(pts):
                vx, vy, spin, start = fall[c]; go = max(0, (T - start)) * FRAMES / FPS; die = smooth(.12, .42, go)
                if die >= 1: continue
                m = cell == c; ys, xs = np.where(m & (full[..., 3] > .02))
                if len(ys) < 20: continue
                y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; piece = full[y0:y1, x0:x1] * m[y0:y1, x0:x1, None]; crack = 1 - .04 * smooth(.36, .44, T)
                if go <= 0 and crack >= 1: over(pic[y0:y1, x0:x1], piece); continue
                stamp(pic, piece, (x0 + x1) / 2 + vx * go, (y0 + y1) / 2 + vy * go + 900 * S * go * go, turn(spin * go, (x1 - x0) / 2 * crack * (1 - .85 * die), (y1 - y0) / 2 * crack * (1 - .85 * die)))
        for a, v, sz, c, sp in bits:    # earth thrown up as they break out
            way = v * (1 - np.exp(-3 * t)) / 3; p = FOOT + np.array([np.cos(a), np.sin(a)]) * way + [0, 520 * S * t * t]; z = sz * (1 - smooth(.35, .62, t)) * min(1, t / .04)
            if z > 1 and p[1] < FOOT[1] + 14 * S: stamp(pic, chip[c], p[0], p[1], turn(sp * t, z))
        for j in range(4):
            g = out_cubic(t / .4); side = [-1, 1, -.4, .5][j]; stamp(pic, dust[j], FOOT[0] + side * 115 * S * g, FOOT[1] - (6 + 12 * g) * S, np.array(turn(0, 84 * S * g * (1 if side > 0 else -1), 42 * S * g)), tint=np.array([.62, .48, .34]), eat=smooth(.0, .36, t))
        out.append(pic * edge_fade(R, R, 22)[..., None])
    return out


if __name__ == "__main__":
    pack("root-burst", frames(), 6, FPS, additive=False)
