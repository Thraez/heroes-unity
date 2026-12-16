"""fire-burst: an explosion that opens and curls into dim warm smoke. Additive.

The painted ember-burst is the fuel: the air pushes it open from a small ball, and the solver's eddies fold it as it cools."""
import numpy as np
from kit import *

FIRE = [(0, (0, 0, 0)), (.1, (44, 12, 12)), (.24, (104, 22, 8)), (.42, (205, 48, 4)), (.6, (255, 112, 8)), (.78, (255, 188, 40)), (.92, (255, 238, 130)), (1.1, (255, 252, 225))]
SMOKE = [(0, (0, 0, 0)), (.1, (20, 10, 10)), (.3, (48, 22, 18)), (.5, (82, 36, 24)), (.8, (116, 56, 34)), (1.1, (140, 76, 46))]
N, R, FRAMES, SUB = 256, 512, 25, 4


def frames(seed=11):
    art = paint("ember-burst")[..., :3]; fuel = art.max(-1) * .35 + art.mean(-1) * .9
    f = Flow(N); c = N / 2
    f.swirl(Noise(N, N, 7, seed, octaves=2)() * 140)
    f.project()
    mx, my = grid(N)                                    # for each place, the point of the painting that is there now
    S0 = .24; mx = c + (mx - c) / S0; my = c + (my - c) / S0
    tear = Noise(R, R, 7, 8, octaves=4)()
    x, y = grid(N); rx, ry = x - c, y - c; out = []
    dt = 1 / 30 / SUB; size = S0
    big = (grid(R)[0] / 2, grid(R)[1] / 2)
    for i in range(FRAMES):
        t = i / (FRAMES - 1)
        for _ in range(SUB):
            T = (i + _ / SUB) / (FRAMES - 1); want = S0 + (1.04 - S0) * (1 - (1 - min(1, T * 1.02)) ** 5)
            g = (want / size - 1) / dt; size = want     # how fast the ball opens now
            r = np.sqrt(rx * rx + ry * ry)
            hot = np.exp(-(r / (N * .3)) ** 2)
            f.v -= 330 * dt * hot * smooth(.1, .5, T)   # heat rises once the push is spent
            f.curl_up(9, dt)
            f.project()
            f.u *= 1 - .9 * dt; f.v *= 1 - .9 * dt
            k = .25 + .75 * smooth(0, .25, T)
            bx, by = f.back(dt, rx * g, ry * g)
            f.carry(bx, by); mx, my = sample(mx, bx, by), sample(my, bx, by)
        px, py = sample(mx, *big), sample(my, *big)
        L = sample(fuel, px * 2, py * 2); tr = sample(tear, px * 2, py * 2, True)
        rr = np.sqrt((px - c) ** 2 + (py - c) ** 2) / c
        cool = smooth(.08, .8, t)
        heat = (L * 1.22 - .12 - .42 * cool * (1.25 - .5 * L)) + .25 * (1 - smooth(0, .12, t)) * (L > .05)
        # the middle burns out first and leaves curling rims, then noise eats the rest
        bite = smooth(.15, 1.0, t) * 1.15
        hold = smooth(-.12, .22, L * 1.15 + tr * .16 + rr * .25 - bite)
        # cold air outside a ragged circle, so the fire never fills the corners of its square cell
        far = np.sqrt((big[0] - c) ** 2 + (big[1] - c) ** 2) / c + tear * .05
        hold = hold * (1 - smooth(.72, .98, far)); heat = heat - .5 * smooth(.6, .95, far)
        heat = np.maximum(heat, .06 * (L > .08)) * hold
        heat = steps(np.clip(heat, 0, 1.1), 9, .6)
        fire, smoke = ramp(heat, FIRE), ramp(heat, SMOKE); m = smooth(.5, .85, t)
        out.append((fire * (1 - m) + smoke * m) * (1 - .85 * smooth(.85, 1.0, t)))
    return out


if __name__ == "__main__":
    pack("fire-burst", frames(), 5, 30)
