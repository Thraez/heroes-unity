"""slash-arc: one cut. A crescent sweeps open along its edge, hangs for a blink, then the air tears it into wisps. Additive, grey.

The crescent is brushed: long streaks that follow the cut, a hard bright outer edge and a ragged inner one. The solver
carries it once the blade has passed, with eddies thrown off behind the blade."""
import numpy as np
from kit import *
N, R, FRAMES, FPS, SUB = 256, 512, 20, 30, 4
TONES = [(0, (0, 0, 0)), (.12, (24, 24, 26)), (.3, (74, 76, 80)), (.52, (146, 148, 153)), (.74, (214, 216, 220)), (.92, (250, 250, 252)), (1.1, (255, 255, 255))]
A0, A1 = np.deg2rad(-158), np.deg2rad(38)               # from the upper left round the top to the lower right
CX, CY, RAD = 236., 300., 204.


def frames():
    f = Flow(N); out = []; x, y = f.x * 2, f.y * 2; ax = np.arctan2(y - CY, x - CX)
    br = Noise(1024, 256, 1, 3, octaves=1); W = 1024; H = 256
    streak = sum(w * Noise(W, H, c, s, octaves=2, stretch=(6, 1))() for c, s, w in ((7, 1, .5), (16, 2, .5), (34, 4, .35)))     # long along the cut, thin across
    bite = Noise(R, R, 9, 6, octaves=3, stretch=(1, 1))()
    mx, my = grid(N); dt = 1 / FPS / SUB; big = (grid(R)[0] / 2, grid(R)[1] / 2); swing = lambda T: out_cubic(T / .26)
    edd = Noise(N, N, 9, 12, octaves=2)()
    for i in range(FRAMES):
        T = i / (FRAMES - 1)
        for s in range(SUB):
            U = (i + s / SUB) / (FRAMES - 1); head = A0 + (A1 - A0) * swing(U); d = np.exp(-((ax - head) / .28) ** 2) * np.exp(-((np.hypot(x - CX, y - CY) - RAD + 18) / 34) ** 2)
            if U < .3:      # the blade drags the air along and leaves eddies
                f.u += d * -np.sin(head) * 420 * dt * 6; f.v += d * np.cos(head) * 420 * dt * 6; f.swirl(edd * d * 34)
            f.curl_up(16, dt); f.project(); f.u *= 1 - .7 * dt; f.v *= 1 - .7 * dt
            out_ = 46 * smooth(.2, .5, U); rr = np.hypot(x - CX, y - CY) + 1e-3
            bx, by = f.back(dt, (x - CX) / rr * out_, (y - CY) / rr * out_); f.carry(bx, by)
            mx, my = sample(mx, bx, by), sample(my, bx, by)
        px, py = sample(mx, *big) * 2 - CX, sample(my, *big) * 2 - CY; a = np.arctan2(py, px); q = np.hypot(px, py)
        head = A0 + (A1 - A0) * swing((i + .6) / (FRAMES - 1)); u = (a - A0) / (A1 - A0)
        thick = 104 * np.clip(np.sin(np.pi * np.clip(u, 0, 1) ** .82), 0, 1) ** .8; thick = thick * np.clip((head - a) / .55, 0, 1) ** .6; off = RAD - q        # 0 on the outer edge, grows inward
        st = sample(streak, np.clip(u, 0, 1) * W, np.clip(off / 110, -.2, 1.3) * H * .7 + 40, True)
        v = np.clip(off / np.maximum(thick, 1), -1, 3)
        inside = smooth(-.03, .03, off / 90) * (u > 0) * (u < 1) * (thick > 1)
        L = inside * smooth(1.0, .30, v + .34 * st) * (1.10 - .86 * smooth(.04, .8, v) + .24 * st)
        lead = smooth(-.005, .05 + .30 * np.clip(v, 0, 1), head - a); trail = smooth(1.9, .0, (head - a)) if i < 6 else 1
        L = L * lead + .55 * inside * lead * np.exp(-((head - a) / .16) ** 2) * smooth(1.2, .2, v) * (i < 7)
        g = .86 * smooth(.12, 1.0, T) ** .85; n = .5 + .22 * (st * .75 + sample(bite, px + CX, py + CY, True) * .7) + .34 * (1 - np.clip(v, 0, 1)) * np.sin(np.pi * np.clip(u, 0, 1))
        hold = smooth(-.05, .10, n - 1.12 * g + .04)
        L = np.clip(L, 0, 1.1) * hold * (1 - .35 * smooth(.45, 1, T))
        L = L + .16 * blur(L, 14) * (1 - T)
        out.append(ramp(steps(np.clip(L, 0, 1.1), 9, .55), TONES) * edge_fade(R, R, 26)[..., None])
    return out


if __name__ == "__main__":
    pack("slash-arc", frames(), 5, FPS)
