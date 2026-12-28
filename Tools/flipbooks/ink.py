"""Quill's ink (Reread, Ditto): two sheets of ink let loose in still water, a real flow (incompressible, solved on a grid).

flip-ink-burst   a blot is struck: it is pushed out from its middle, curls into arms and mushrooms, thins and tears. 16 frames, 4 x 4 of 224.
flip-ink-rise    ink wells up from the ground in curling tongues and tears off. 12 frames, 4 x 3 of 128 x 160.

    python ink.py [burst] [rise]

Grey on purpose: black where the ink lies thick, bright where it is thin, so the game's tint colours the edges and the
threads and leaves the heart black. Straight alpha. Raw frames: Documents/heroes-art-raw/vfx-3/ink-*."""
import os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources", "VFX")
RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3"); WANT = sys.argv[1:] or ["burst", "rise"]
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def soft(a, size):
    """A blur, round the edges of the box and on at the other side."""
    fy, fx = np.fft.fftfreq(a.shape[0])[:, None], np.fft.fftfreq(a.shape[1])[None]; return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * size) ** 2 * (fx ** 2 + fy ** 2))).real


def at(a, y, x):
    """The picture between its pixels."""
    h, w = a.shape; y, x = np.clip(y, 0, h - 1.001), np.clip(x, 0, w - 1.001); j, i = y.astype(int), x.astype(int); v, u = y - j, x - i
    return (a[j, i] * (1 - u) + a[j, i + 1] * u) * (1 - v) + (a[j + 1, i] * (1 - u) + a[j + 1, i + 1] * u) * v


class Water:
    """A box of still water h x w, one unit a pixel of the big frame; y runs down."""
    def __init__(s, w, h, seed):
        s.w, s.h, s.u, s.v, s.d = w, h, np.zeros((h, w)), np.zeros((h, w)), np.zeros((h, w)); s.y, s.x = np.mgrid[0:h, 0:w].astype(float); s.r = np.random.default_rng(seed)
        kx, ky = np.fft.fftfreq(w)[None] * 2 * np.pi, np.fft.fftfreq(h)[:, None] * 2 * np.pi; k2 = kx ** 2 + ky ** 2; k2[0, 0] = 1; s.kx, s.ky, s.k2 = kx, ky, k2

    def noise(s, size):
        n = soft(s.r.normal(size=(s.h, s.w)), size); return n / n.std()

    def stir(s, size, power, where=1):
        n = s.noise(size); gy, gx = np.gradient(n); m = np.sqrt((gx ** 2 + gy ** 2).mean()); s.u += gy / m * power * where; s.v -= gx / m * power * where

    def take(s, a, dt):
        f = at(a, s.y - s.v * dt, s.x - s.u * dt); b = at(f, s.y + s.v * dt, s.x + s.u * dt)
        return np.clip(f + .35 * (a - b), a.min(), a.max())   # carried there and back, so little blurs away

    def step(s, dt, push=0, curl=0):
        if curl:                                             # gives back the small swirls the grid eats
            c = np.gradient(s.v, axis=1) - np.gradient(s.u, axis=0); gy, gx = np.gradient(np.abs(c)); m = np.hypot(gx, gy) + 1e-6; s.u += dt * curl * gy / m * c; s.v -= dt * curl * gx / m * c
        s.u, s.v = s.take(s.u, dt), s.take(s.v, dt)
        U, V = np.fft.fft2(s.u), np.fft.fft2(s.v); div = 1j * (s.kx * U + s.ky * V) - np.fft.fft2(push + np.zeros((s.h, s.w))); div[0, 0] = 0; p = div / s.k2
        s.u, s.v = np.fft.ifft2(U + 1j * s.kx * p).real, np.fft.ifft2(V + 1j * s.ky * p).real; s.d = np.maximum(0, s.take(s.d, dt))


def look(d, wear, grain):
    """Ink from its thickness: a crisp edge, bright and thin outside, black inside, with a wet light on its upper left slopes."""
    d = np.maximum(d, 0); e = d * (1 + .25 * grain) - wear; a = smooth(.05, .17, e); gy, gx = np.gradient(soft(d, 1.6)); wet = smooth(.012, .06, (gx * .6 + gy * .8)) * smooth(.12, .3, e)
    tone = .97 - .90 * smooth(.09, .34, e) + .16 * wet; return np.clip(tone, .07, 1), a


def sheet(name, cols, w, h, big, shots):
    raw = os.path.join(RAW, name); os.makedirs(raw, exist_ok=True); rows = -(-len(shots) // cols); out = np.zeros((rows * h, cols * w, 2))
    for f, (tone, a) in enumerate(shots):
        Image.fromarray((np.dstack([tone] * 3 + [a]) * 255).astype(np.uint8), "RGBA").save(os.path.join(raw, "%02d.png" % f)); y, x = divmod(f, cols)
        out[y * h:(y + 1) * h, x * w:(x + 1) * w] = np.dstack([tone * a, a]).reshape(h, big, w, big, 2).mean((1, 3))
    a = out[..., 1]; tone = np.where(a > .004, out[..., 0] / np.maximum(a, .004), 0); im = Image.fromarray((np.clip(np.dstack([tone] * 3 + [a]), 0, 1) * 255).round().astype(np.uint8), "RGBA")
    im.save(os.path.join(GAME, "flip-%s.png" % name), optimize=True); print("flip-" + name, im.size, "%.2f MB" % (im.width * im.height / 1048576))


def rim(w, h, m=10):
    """Fades the last pixels of a cell, so nothing is cut off straight."""
    x = np.minimum(np.arange(w), np.arange(w)[::-1]); y = np.minimum(np.arange(h), np.arange(h)[::-1]); return smooth(1, m, np.minimum(x[None], y[:, None]).astype(float))


def burst():
    n = 448; s = Water(n, n, 5); c = n / 2; dx, dy = s.x - c, s.y - c; r = np.hypot(dx, dy) + 1e-3; an = np.arctan2(dy, dx); g = s.noise(5); m = s.noise(13); shots = []
    s.d = 1.25 * smooth(58, 40, r + 7 * s.noise(9)); arms = sum(np.exp(-(((an - a + np.pi) % (2 * np.pi) - np.pi) / wd) ** 2) * p for a, wd, p in [(s.r.uniform(-.2, .2) + i * 2 * np.pi / 11, s.r.uniform(.07, .16), s.r.uniform(.45, 1.25)) for i in range(11)])
    blow = arms * smooth(8, 34, r) * smooth(74, 52, r); s.u += 46 * blow * dx / r; s.v += 46 * blow * dy / r; s.stir(16, 3.2, smooth(95, 40, r))
    for f in range(16):
        for k in range(6 if f < 4 else 3): s.step(1.0, .62 * np.exp(-(r / 30) ** 2) * max(0, 1 - f / 5), .02); s.d = soft(s.d, .45); s.v += .03 * s.d; s.u *= .985; s.v *= .985
        s.d *= .985; hole = 1.5 * smooth(1.25, .55, (r + 9 * m) / (1 + 13.0 * max(0, f - 2) ** .8)) if f > 2 else 0; tone, a = look(s.d - hole, .50 * max(0, (f - 4) / 11) ** 1.2, g); shots.append((tone, a * rim(n, n) * (1 - smooth(12.5, 16, f))))
    sheet("ink-burst", 4, 224, 224, 2, shots)


def rise():
    w, h = 256, 320; s = Water(w, h, 12); g = s.noise(4); foot = h - 34; shots = []; jets = [(w / 2 + (i - 2) * 33 + s.r.uniform(-6, 6), p, l) for i, (p, l) in enumerate([(.62, -.35), (1.0, -.1), (.80, .10), (1.12, .05), (.6, .35)])]
    for f in range(12):
        for k in range(4):
            on = max(0, 1 - f / 5.0)
            for x, p, l in jets:
                m = np.exp(-((s.x - x) / 8) ** 2 - ((s.y - foot) / 13) ** 2); s.d = np.maximum(s.d, 1.2 * m * (on > 0)); s.v += (-27 * p - s.v) * m * on * .8; s.u += (9 * l - s.u) * m * on * .5
            if f < 6: s.stir(15, .35, smooth(foot - 200, foot - 20, s.y))
            s.step(1.0, 0, .015); s.d = soft(s.d, .4); s.u *= .985; s.v *= .985
        tone, a = look(s.d, .50 * max(0, (f - 3) / 8) ** 1.2, g); shots.append((tone, a * rim(w, h) * (1 - smooth(9, 12, f))))
    sheet("ink-rise", 4, 128, 160, 2, shots)


if "burst" in WANT: burst()
if "rise" in WANT: rise()
