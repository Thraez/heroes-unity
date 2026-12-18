"""portal-swirl: a vortex that turns and drinks light into a black middle. Additive, grey, loops, 320 cells (384 until 18 Dec: memory).

Brushed streaks on a winding spiral, read by angle and by the log of the distance, so they stretch and speed up as they fall
in. Two layers repeat round the circle a different number of times and each slides by one repeat a loop, so the loop closes
while the two never line up the same way. A slow wobble, which also repeats once a loop, keeps the streaks alive."""
import numpy as np
from kit import *
R, FRAMES, FPS, P = 768, 16, 14, 512
GREY = [(0, (0, 0, 0)), (.1, (14, 14, 16)), (.25, (46, 47, 51)), (.42, (98, 100, 105)), (.6, (164, 166, 171)), (.78, (222, 224, 228)), (.94, (250, 250, 252)), (1.1, (255, 255, 255))]


def frames():
    gx, gy = grid(R); x, y = (gx - R / 2) / (R / 2), (gy - R / 2) / (R / 2); out = []
    wx, wy = Noise(R, R, 5, 4, turns=1, octaves=2), Noise(R, R, 5, 5, turns=1, octaves=2); rag = Noise(R, R, 8, 6, turns=1, octaves=2)
    A = .75 * Noise(P, P, 3, 3, octaves=3, stretch=(1, 2.2))() + .5 * Noise(P, P, 9, 5, octaves=2, stretch=(1, 4.0))(); B = .8 * Noise(P, P, 3, 13, octaves=3, stretch=(1, 2.6))() + .4 * Noise(P, P, 10, 15, octaves=1, stretch=(1, 4))()
    for i in range(FRAMES):
        t = i / FRAMES; d0 = np.hypot(x, y); bend = .020 * smooth(.15, .6, d0); X, Y = x + bend * wx(t), y + bend * wy(t); d = np.hypot(X, Y); a = np.arctan2(Y, X) / 6.28319; ld = np.log(d + .05)
        lay = []
        for tex, n, wind, deep, slide in ((A, 3, .34, .62, 1), (B, 4, .27, .50, 1)):
            lay.append(sample(tex, ((a + wind * ld) * n + slide * t) % 1 * P, (ld * deep + slide * t) % 1 * P, True))
        m, b = lay; n = .36 + .34 * m; n2 = .28 + .34 * b; v = np.maximum(n, n2 * .92) + .22 * np.minimum(n, n2) - .16
        fall = smooth(.99, .70, d0 + .045 * rag(t)); deep = smooth(.60, .20, d)               # frays at the rim, whitens toward the mouth
        v = (v - .78 * (1 - fall) + .26 * deep) * 1.06 - .12; edge = smooth(.0, .06, v)
        mouth = smooth(.165, .20, d + .012 * m); ring = np.exp(-((d - .205 - .012 * m) / .022) ** 2); h = np.clip(v, 0, 1.1) * edge * mouth + .85 * ring * (.75 + .25 * b)
        h = np.maximum(h, 0); h = h + .10 * blur(h, 14) * mouth; out.append(ramp(steps(np.clip(h, 0, 1.1), 9, .55), GREY) * smooth(.985, .90, d0)[..., None])
    return out


if __name__ == "__main__":
    pack("portal-swirl", frames(), 4, FPS, cell=(320, 320), loop=True, most=1_200_000)
