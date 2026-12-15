"""The two endless plumes: fire-stream (a tongue of flame) and shadow-wisp (smoke that curls). Both additive, both loop.

A steady source feeds a column of rising air. The gusts that bend it repeat exactly once a loop, so after a few warm-up
loops the sim does too; the last part of the loop is mixed into the one before it while it is still heat, not colour, so
the join keeps its sharp edges."""
import sys
import numpy as np
from kit import *

FIRE = [(0, (0, 0, 0)), (.1, (44, 8, 6)), (.22, (112, 18, 4)), (.4, (214, 50, 2)), (.6, (255, 116, 8)), (.78, (255, 190, 44)), (.95, (255, 240, 140)), (1.1, (255, 252, 225))]
DUSK = [(0, (0, 0, 0)), (.1, (20, 8, 38)), (.25, (52, 20, 98)), (.45, (98, 42, 176)), (.65, (146, 78, 226)), (.82, (190, 130, 250)), (1.0, (232, 200, 255)), (1.1, (246, 230, 255))]
N, R = 192, 512


def plume(frames, fps, colours, rise, gust, gust_size, cool, hot, width, seed, curl, tones, grains, rough, warm=2, gain=1.0):
    f = Flow(N); sub = 4; dt = 1 / fps / sub; c = N / 2; x, y = f.x, f.y
    X, Y = grid(R); X *= N / R; Y *= N / R; k = R / N
    base = N * .84; heat = np.zeros((R, R), np.float32)
    puff = Noise(N, N, gust_size, seed, turns=2, octaves=2); grain = Noise(R, R, grains, seed + 1, turns=3, octaves=2, stretch=(.6, 1.6))
    up = np.clip((base + 8 - y) / N, 0, 1); side = np.exp(-((x - c) / (N * .2)) ** 2)
    shot = {}
    for i in range(frames * (warm + 1)):
        for s in range(sub):
            t = ((i + s / sub) / frames) % 1
            g = puff(t); g = np.roll(g, -int(round(t * N)), 0)                     # gusts ride up with the air, once round a loop
            gu, gv = (np.roll(g, -1, 0) - np.roll(g, 1, 0)), -(np.roll(g, -1, 1) - np.roll(g, 1, 1))
            pull = 5 * dt
            f.u += pull * (gust * gu * smooth(0, .5, up) - f.u); f.v += pull * (-rise * side * (.45 + .55 * smooth(0, .5, up)) + gust * gv * smooth(0, .5, up) - f.v)
            f.u -= dt * 1.1 * rise * (x - c) / N * 2.2 * smooth(.2, .9, up) * 3      # the air round a flame is drawn in and pulls it to a tip
            f.curl_up(curl, dt); f.project()
            bx, by = f.back(dt); f.carry(bx, by)
            hx, hy = sample(bx, X, Y, False) * k, sample(by, X, Y, False) * k
            a = sample(heat, hx, hy); lo = a
            heat = np.clip(a - cool * dt * (.5 + .5 * smooth(0, .5, (base - Y) / N) + 5 * smooth(.6, .84, (base - Y) / N)), 0, 1.4)
            gr = np.roll(grain(t), -int(t * R), 0)
            d = np.sqrt(((X - c) / width) ** 2 + ((Y - base) / (width * np.where(Y < base, .95, .72))) ** 2)
            m = smooth(1.0, .55, d)
            heat = heat * (1 - m) + m * np.clip(hot * (1 - .62 * d * d) + rough * gr, .12, 1.2)
        shot[i] = heat.copy()
    last = frames * warm; out = []
    for i in range(frames):
        w = smooth(.55, 1.0, i / frames)
        h = shot[last + i] * (1 - w) + shot[last + i - frames] * w
        out.append(ramp(steps(np.clip(h * gain, 0, 1.1), tones, .4), colours))
    return out


if __name__ == "__main__":
    want = sys.argv[1:] or ["fire-stream", "shadow-wisp"]
    if "fire-stream" in want: pack("fire-stream", plume(24, 24, FIRE, 310, 520, 3, 1.45, 1.02, 33, 4, 9, 8, 7, .17), 6, 24, loop=True)
    if "shadow-wisp" in want: pack("shadow-wisp", plume(30, 18, DUSK, 140, 400, 2.4, .36, .82, 17, 21, 6, 8, 4, .12), 6, 18, loop=True)
