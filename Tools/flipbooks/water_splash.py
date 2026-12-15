"""water-splash: a crown thrown up by something heavy, with fingers that pinch off into drops. Alpha.

The crown is the real thing, worked out piece by piece: water leaves the edge of a growing hole in the surface, the first
of it fastest, and every bit then flies free under gravity. The wall is where all of those bits are now. Its streaks are
one noise picture stretched along the way the water flew, in a few flat blues with a white lip."""
import numpy as np
from PIL import Image, ImageDraw
from kit import *
R, SS, FRAMES, FPS = 512, 2, 24, 30
SEA = [(0, (8, 46, 132)), (.22, (14, 84, 190)), (.45, (30, 138, 232)), (.64, (92, 194, 250)), (.8, (186, 232, 255)), (.92, (250, 254, 255)), (1.1, (255, 255, 255))]
FLAT, FLOOR, G = .34, .76, 4.3                 # how far the ring is squashed by the view, where the water lies, gravity (cells a second squared)


def frames():
    r = np.random.default_rng(4); nt, ns = 480, 90; th = np.linspace(0, 2 * np.pi, nt, endpoint=False); tau = np.linspace(0, 1, ns) ** 1.4 * .34
    fing = sum(w * np.cos(k * th + p) for k, w, p in ((11, .55, 1.0), (7, .4, 2.2), (17, .25, .3), (3, .25, 4.0))); fing = np.clip(fing * .5 + .5, 0, 1.15) ** 1.6
    n2 = Noise(nt, 256, 13, 6, octaves=3, stretch=(1, 2.6))()                # rows: time of leaving, columns: round the ring
    soft = blur(np.tile(n2[60], (4, 1)), 5)[0]; soft = soft / soft.std()
    tex = [premul(paint("tide-drop", c, 4)) for c in range(4)]; drops = []
    for k in range(46):
        a = th[int(r.choice(nt, p=fing ** 3 / (fing ** 3).sum()))] + r.normal(0, .04); drops.append((a, r.uniform(.0, .12), r.uniform(1.1, 1.36), r.uniform(.35, .85), r.uniform(9, 22) * r.uniform(.7, 1.15), r.integers(4)))
    out = []

    def place(a, rad, z): return R / 2 + np.cos(a) * rad * R, R * FLOOR + np.sin(a) * rad * R * FLAT - z * R
    for i in range(FRAMES):
        t = (i + .8) / FPS; T = i / (FRAMES - 1); im = Image.new("RGBA", (R * SS, R * SS), (90, 180, 245, 0)); D = ImageDraw.Draw(im)
        alive = tau < t; age = np.maximum(0, t - tau)[:, None]
        r0 = .06 + .2 * np.sqrt(tau / .34)[:, None]; slow = np.exp(-tau / .15)[:, None]
        vz = 1.6 * slow * (1 + .42 * (fing - .35)[None] * np.exp(-tau / .05)[:, None]); vr = .34 * (.35 + .65 * slow) * (1 + .1 * fing[None])
        rad = r0 + vr * age; z = vz * age - G / 2 * age ** 2
        X, Y = place(th[None], rad, z)
        # ---- the ring of broken water on the surface
        ring = .1 + .31 * out_cubic(t / .6); thick = .042 * (1 - smooth(.3, 1, T)) + .004; foam = soft
        for lo, hi, col in ((-1.1, 1.2, (20, 96, 200)), (-.5, .9, (70, 178, 246)), (.2, .8, (236, 250, 255))):
            w = thick * (1 + .38 * foam); a0 = place(th, ring + w * lo, 0); a1 = place(th, ring + w * hi, 0)
            fade = int(255 * (1 - smooth(.7, 1, T)))
            for j in range(nt):
                m = (j + 1) % nt
                if w[j] * (hi - lo) < .004 or foam[j] < -1.5 + 2.2 * T + (.6 if lo > 0 else 0): continue
                D.polygon([(a0[0][j] * SS, a0[1][j] * SS), (a0[0][m] * SS, a0[1][m] * SS), (a1[0][m] * SS, a1[1][m] * SS), (a1[0][j] * SS, a1[1][j] * SS)], fill=col + (fade,))
        # ---- the wall, far side first
        late = smooth(.45, .75, T); tear = smooth(.3, .95, T) * 5.4 - 2.2; u = np.linspace(0, 1, ns)[:, None]
        v = np.stack([np.interp(u[:, 0] * 150 + 8, np.arange(256), n2[:, j]) for j in range(nt)], 1); lip = np.exp(-(u * ns / 6.5) ** 2); thin = v - tear + .5 * lip * (1 - T) - .5 * u
        side = np.cos(th[None] - 3.9); far = (np.sin(th) < 0)[None]
        tone = np.where(far, .26, .42) + .17 * v + .14 * side + (.6 * lip * (.6 + .5 * fing[None]) + .2 * (thin < .18) + .3 * smooth(.05, 0, z)) * (1 - .8 * late)
        col = (ramp(steps(np.clip(tone, 0, 1), 7, .25), SEA) * 255).astype(int); xs, ys = X * SS, np.minimum(Y, R * FLOOR + np.sin(th)[None] * rad * R * FLAT) * SS
        for j in sorted(range(nt), key=lambda j: np.sin(th[j])):
            m = (j + 1) % nt
            for s in range(ns - 1):
                if not alive[s + 1]: break
                if (z[s, j] < 0 and z[s + 1, j] < 0) or thin[s, j] < 0: continue
                D.polygon([(xs[s, j], ys[s, j]), (xs[s, m] + 1, ys[s, m]), (xs[s + 1, m] + 1, ys[s + 1, m] + 1), (xs[s + 1, j], ys[s + 1, j] + 1)], fill=tuple(col[s, j]) + (255,))
        f = premul(np.asarray(im.resize((R, R), Image.BOX)).astype(np.float32) / 255)
        # ---- drops that got away from the fingers
        for a, b, k, o, size, c in drops:
            g = t - b
            if g <= 0: continue
            rz = 1.6 * k * g - G / 2 * g * g; rr = .08 + .34 * (1 + o * .7) * g
            if rz < 0 or g < .07: continue
            x, y = place(a, rr, rz); vx = np.cos(a) * .34 * (1 + o * .7); vy = np.sin(a) * .34 * FLAT - (1.6 * k - G * g); sp = np.hypot(vx, vy); s = size * (1 - .45 * smooth(.6, 1, T))
            stamp(f, tex[c], x, y, turn(np.degrees(np.arctan2(vy, vx)) + 90 + 180, s * .95, s * (1 + .3 * min(1.2, sp))))
        out.append(np.clip(f, 0, 1))
    return out


if __name__ == "__main__":
    pack("water-splash", frames(), 6, FPS, additive=False)
