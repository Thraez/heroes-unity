"""water-wave: a crest that keeps rolling over without moving on. Alpha, loops, cells twice as wide as tall.

The painted tide-wave, with its own water set flowing. The brush strokes say which way the water runs (the script reads
their direction out of the picture), and the paint is carried along them: up the back, over the top, down into the curl.
Two copies half a loop apart hide each other's jump. Spray leaves the lip and falls on a real throw."""
import numpy as np
from kit import *
W, H, FRAMES, FPS = 1024, 512, 24, 20


def frames():
    art = premul(paint("tide-wave")); lum = art[..., :3].mean(-1); x, y = grid(W, H)
    # direction of the strokes: along the edges, so at right angles to the steepest change
    gx = np.gradient(blur(lum, 1.5), axis=1); gy = np.gradient(blur(lum, 1.5), axis=0)
    xx, yy, xy = blur(gx * gx, 16), blur(gy * gy, 16), blur(gx * gy, 16); th = .5 * np.arctan2(2 * xy, xx - yy) + np.pi / 2
    ux, uy = np.cos(th), np.sin(th)
    cx, cy = W * .765, H * .60; rx, ry = x - cx, y - cy; rr = np.hypot(rx, ry) + 1     # round the curl, clockwise on the screen
    lead_x, lead_y = -ry / rr, rx / rr; far = smooth(150, 420, -rx); lead_x = lead_x * (1 - far) + .86 * far; lead_y = lead_y * (1 - far) - .5 * far
    ux, uy = ux * .75, uy * .75; sgn = np.sign(ux * lead_x + uy * lead_y); ux, uy = ux * sgn + lead_x * .5, uy * sgn + lead_y * .5
    ux, uy = blur(ux, 7), blur(uy, 7); n = np.hypot(ux, uy) + 1e-3; foot = smooth(H * .94, H * .72, y); ux, uy = ux / n * foot, uy / n * foot
    wob = Noise(W, H, 7, 3, turns=1, octaves=2); r = np.random.default_rng(8); tex = [premul(paint("tide-drop", c, 4)) for c in range(4)]
    spray = [(r.uniform(.52, .93), r.random(), r.uniform(40, 190), r.uniform(150, 330), r.uniform(8, 19), r.integers(4)) for _ in range(26)]
    solid = art[..., 3] > .5; crest = np.where(solid.any(0), solid.argmax(0), H); out = []; far_px = 92

    def carried(p):
        # walk back along the flow in small steps, so the paint bends with it
        px, py = x, y; st = 8
        for _ in range(st): px, py = px - sample(ux, px, py) * (p - .5) * far_px / st, py - sample(uy, px, py) * (p - .5) * far_px / st
        return sample(art, px, py)
    for i in range(FRAMES):
        t = i / FRAMES; a, b = carried(t % 1), carried((t + .5) % 1); w = np.abs(1 - 2 * (t % 1))      # copy a jumps at t = 0, when only b shows
        wa, wb = 1 - w, w
        # the copy with the more foam wins where they meet: no grey mush half way, and the strokes stay sharp
        la, lb = a[..., :3].mean(-1), b[..., :3].mean(-1); k = smooth(-.16, .16, (wa - wb) * .55 + (la - lb) * .5 * (1 - np.abs(wa - wb)))[..., None]
        f = a * k + b * (1 - k); al = f[..., 3:]; a2 = smooth(.3, .62, al); f = np.concatenate([f[..., :3] / np.maximum(al, 1e-3) * a2, a2], -1)
        for u, born, vx, vy, s, c in spray:
            q = (t - born) % 1; g = q * FRAMES / FPS * .62
            if q > .8: continue
            x0 = u * W; y0 = crest[int(x0)] + 14; X = x0 + vx * g * 1.3; Y = y0 - vy * g * .8 + 620 * g * g / 2; vv = -vy * .8 + 620 * g; k2 = smooth(0, .12, q) * (1 - smooth(.5, .8, q))
            if k2 < .05 or X > W - 60 or Y < 34: continue
            stamp(f, tex[c], X, Y, turn(np.degrees(np.arctan2(vv, vx * 1.3)) + 270, s * k2 * 1.5, s * k2 * 1.8))
        # the whole wave heaves a little
        hx = wob(t) * 3.0; hy = 5 * np.sin(2 * np.pi * t + x / W * 5) * smooth(H * .95, H * .3, y)
        out.append(sample(f, (x - W / 2) / .96 + W / 2 + hx * foot, (y - H) / .94 + H * 1.0 + 4 + hy))
    return out


if __name__ == "__main__":
    pack("water-wave", frames(), 6, FPS, cell=(256, 128), loop=True, additive=False)
