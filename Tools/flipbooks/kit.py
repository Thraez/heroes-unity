"""Shared parts of the flipbook scripts: a small 2D fluid solver, looping noise, colour ramps and the sheet packer.

Only numpy and Pillow. Pictures are float arrays, y down, colours 0..1. One frame is made at twice the cell size and
shrunk at the end, so edges stay clean. Sheets are row by row from the top left, the order FxArt.Flip reads them in.
"""
import io, os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
VFX = os.path.normpath(os.path.join(HERE, "../../Assets/Heroes/Resources/VFX"))
MAX_BYTES = 1_000_000


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def out_cubic(t):
    t = np.clip(t, 0, 1); return 1 - (1 - t) ** 3


def grid(w, h=None):
    """x and y of every pixel centre, 0..w and 0..h."""
    h = h or w
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return x + 0.5, y + 0.5


def sample(img, x, y, wrap=False):
    """Bilinear read of img at pixel places x, y (centres at .5). Outside is the edge, or wraps."""
    h, w = img.shape[:2]
    x = x - 0.5; y = y - 0.5
    x0 = np.floor(x).astype(np.int32); y0 = np.floor(y).astype(np.int32)
    fx = (x - x0).astype(np.float32); fy = (y - y0).astype(np.float32)
    if wrap: x1, y1 = (x0 + 1) % w, (y0 + 1) % h; x0, y0 = x0 % w, y0 % h
    else:
        x1, y1 = np.clip(x0 + 1, 0, w - 1), np.clip(y0 + 1, 0, h - 1); x0, y0 = np.clip(x0, 0, w - 1), np.clip(y0, 0, h - 1)
    if img.ndim == 3: fx = fx[..., None]; fy = fy[..., None]
    return (img[y0, x0] * (1 - fx) + img[y0, x1] * fx) * (1 - fy) + (img[y1, x0] * (1 - fx) + img[y1, x1] * fx) * fy


def blur(a, px):
    """Gaussian blur of px pixels (wraps at the edge)."""
    if px <= 0: return a
    h, w = a.shape[:2]
    fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None]
    g = np.exp(-2 * (np.pi * px) ** 2 * (fx * fx + fy * fy))
    if a.ndim == 3: g = g[..., None]
    return np.fft.irfft2(np.fft.rfft2(a, axes=(0, 1)) * g, s=(h, w), axes=(0, 1)).astype(np.float32)


class Noise:
    """Tiling noise of about `cells` blobs across, spread 1 round 0, that changes with time and comes back after t = 1."""
    def __init__(self, w, h, cells, seed, turns=1, octaves=3, stretch=(1, 1)):
        r = np.random.default_rng(seed)
        fy = np.fft.fftfreq(h, 1 / h)[:, None] * stretch[1]; fx = np.fft.rfftfreq(w, 1 / w)[None] * stretch[0]
        f = np.sqrt(fx * fx + fy * fy)
        amp = sum(0.55 ** o * np.exp(-((f - cells * 2 ** o) / (cells * 2 ** o * 0.45)) ** 2) / (cells * 2 ** o) for o in range(octaves))
        self.spec = amp * np.exp(2j * np.pi * r.random(f.shape)) * (f > 0)
        self.k = r.integers(-turns, turns + 1, f.shape)
        self.s = (h, w); self.gain = 1.0; self.gain = 1 / max(1e-9, float(self(0).std()))

    def __call__(self, t=0.0):
        return (np.fft.irfft2(self.spec * np.exp(2j * np.pi * self.k * t), s=self.s) * self.gain).astype(np.float32)


class Flow:
    """Moving air on an n x n grid that wraps. Speeds are grid cells a second. Nothing is created or lost in it: every step
    is made free of sources (one solve in frequency space), which is what makes smoke and fire curl."""
    def __init__(self, n):
        self.n = n; self.u = np.zeros((n, n), np.float32); self.v = np.zeros((n, n), np.float32); self.x, self.y = grid(n)
        self.ky = np.fft.fftfreq(n)[:, None]; self.kx = np.fft.rfftfreq(n)[None]
        self.k2 = self.kx ** 2 + self.ky ** 2; self.k2[0, 0] = 1

    def project(self):
        U, V = np.fft.rfft2(self.u), np.fft.rfft2(self.v)
        d = (self.kx * U + self.ky * V) / self.k2
        self.u = np.fft.irfft2(U - self.kx * d, s=(self.n, self.n)).astype(np.float32)
        self.v = np.fft.irfft2(V - self.ky * d, s=(self.n, self.n)).astype(np.float32)

    def swirl(self, psi):
        """Adds the flow round the hills and dips of psi."""
        self.u += (np.roll(psi, -1, 0) - np.roll(psi, 1, 0)) / 2; self.v -= (np.roll(psi, -1, 1) - np.roll(psi, 1, 1)) / 2

    def curl_up(self, eps, dt):
        """Gives small eddies back the speed the grid takes from them."""
        w = (np.roll(self.v, -1, 1) - np.roll(self.v, 1, 1) - np.roll(self.u, -1, 0) + np.roll(self.u, 1, 0)) / 2
        a = np.abs(w); gx = (np.roll(a, -1, 1) - np.roll(a, 1, 1)) / 2; gy = (np.roll(a, -1, 0) - np.roll(a, 1, 0)) / 2
        l = np.sqrt(gx * gx + gy * gy) + 1e-5
        self.u += dt * eps * gy / l * w; self.v -= dt * eps * gx / l * w

    def back(self, dt, eu=0, ev=0):
        """Where the air now at each grid point was dt ago. eu, ev: extra speed that is not part of the sim."""
        u, v = self.u + eu, self.v + ev
        mx, my = self.x - u * dt / 2, self.y - v * dt / 2
        return self.x - sample(u, mx, my, True) * dt, self.y - sample(v, mx, my, True) * dt

    def carry(self, bx, by):
        self.u, self.v = sample(self.u, bx, by, True), sample(self.v, bx, by, True)


def ramp(v, stops):
    """Colour for value v from [(value, (r, g, b)), ...], colours 0..255."""
    xs = [s[0] for s in stops]
    return np.stack([np.interp(v, xs, [s[1][c] / 255 for s in stops]) for c in range(3)], -1).astype(np.float32)


def steps(v, n, soft=0.35):
    """Pulls a smooth value into n flat tones with a narrow blend between them: the brush-stroke look."""
    s = v * n; f = np.floor(s); return (f + smooth(0.5 - soft / 2, 0.5 + soft / 2, s - f)) / n


def paint(name, cell=None, cells=1):
    """A painting from Resources/VFX as floats, or one cell of its row."""
    im = np.asarray(Image.open(os.path.join(VFX, name + ".png")).convert("RGBA")).astype(np.float32) / 255
    if cell is not None: w = im.shape[1] // cells; im = im[:, cell * w:(cell + 1) * w]
    return im


def over(dst, src):
    """Lays premultiplied src over premultiplied dst, in place."""
    dst *= 1 - src[..., 3:]; dst += src


def premul(a):
    a = a.copy(); a[..., :3] *= a[..., 3:]; return a


def stamp(dst, tex, cx, cy, m, tint=1.0, alpha=1.0, eat=0.0):
    """Lays a premultiplied painting on dst with its middle at cx, cy. m is the 2 x 2 matrix from painting (-1..1) to pixels.
    eat 0..1 burns it away from its dark and thin parts first."""
    m = np.asarray(m, np.float32); det = m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0]
    if abs(det) < 1e-3 or alpha <= 0: return
    ex, ey = np.abs(m).sum(1); h, w = dst.shape[:2]
    x0, x1 = max(0, int(cx - ex)), min(w, int(cx + ex) + 2); y0, y1 = max(0, int(cy - ey)), min(h, int(cy + ey) + 2)
    if x0 >= x1 or y0 >= y1: return
    y, x = np.mgrid[y0:y1, x0:x1].astype(np.float32); x += .5 - cx; y += .5 - cy
    u = (m[1, 1] * x - m[0, 1] * y) / det; v = (m[0, 0] * y - m[1, 0] * x) / det
    th, tw = tex.shape[:2]
    s = sample(tex, (u + 1) / 2 * tw, (v + 1) / 2 * th) * ((np.abs(u) < 1) & (np.abs(v) < 1))[..., None]
    if eat > 0: s = s * smooth(eat * 1.1 - .1, eat * 1.1 + .06, s[..., :3].mean(-1) * .8 + s[..., 3] * .2)[..., None]
    s = s * alpha; s[..., :3] *= tint
    over(dst[y0:y1, x0:x1], s)


def turn(deg, sx, sy=None):
    """Matrix for stamp: turned by deg, half sizes sx and sy."""
    a = np.deg2rad(deg); sy = sx if sy is None else sy
    return [[np.cos(a) * sx, -np.sin(a) * sy], [np.sin(a) * sx, np.cos(a) * sy]]


def spin3(ax, ay, az):
    """Turn in space (radians), as a 3 x 3 matrix."""
    c, s = np.cos, np.sin
    X = np.array([[1, 0, 0], [0, c(ax), -s(ax)], [0, s(ax), c(ax)]]); Y = np.array([[c(ay), 0, s(ay)], [0, 1, 0], [-s(ay), 0, c(ay)]]); Z = np.array([[c(az), -s(az), 0], [s(az), c(az), 0], [0, 0, 1]])
    return Z @ Y @ X


def straight(p):
    """Premultiplied to straight alpha; clear pixels keep the nearby colour so edges have no dark line when filtered."""
    a = p[..., 3:]
    wide = p.copy()
    for px in (2, 6): wide = wide + 1e-3 * np.clip(blur(p, px), 0, None)
    rgb = wide[..., :3] / np.maximum(wide[..., 3:], 1e-6)
    rgb = np.where(a > 0.004, p[..., :3] / np.maximum(a, 1e-4), rgb * (blur(a, 2) > 0.002))   # black far from any edge, which packs small
    return np.concatenate([np.clip(rgb, 0, 1), np.clip(a, 0, 1)], -1)


def edge_fade(w, h, px):
    """1 inside, 0 at the border: nothing may touch the side of its cell, or the next cell bleeds in."""
    x, y = grid(w, h); return smooth(1.5, px, np.minimum(np.minimum(x, w - x), np.minimum(y, h - y)))


def shrink(f, w, h):
    """Frame to cell size (premultiplied when it has alpha)."""
    return np.stack([np.asarray(Image.fromarray(f[..., c].astype(np.float32)).resize((w, h), Image.BOX)) for c in range(f.shape[2])], -1)


def pack(name, frames, cols, fps, cell=(256, 256), loop=False, additive=True, most=MAX_BYTES):
    """Writes Resources/VFX/flip-<name>.png and checks it. Frames: RGB for additive, premultiplied RGBA for alpha."""
    w, h = cell; n = len(frames); rows = -(-n // cols)
    assert w % 4 == 0 and h % 4 == 0 and cols * w <= 1536 and rows * h <= 1536 and 16 <= n <= 36 and cols * rows == n, "sheet size, or a row left part empty"
    sheet = np.zeros((rows * h, cols * w, 4), np.float32); small = []
    if additive: sheet[..., 3] = 1
    for i, f in enumerate(frames):
        s = np.clip(shrink(f, w, h), 0, 1); s *= edge_fade(w, h, 7)[..., None]; small.append(s)
        ring = np.concatenate([s[0], s[-1], s[:, 0], s[:, -1]]); assert ring.max() < 0.02, f"{name} frame {i} touches its border"
        y, x = i // cols * h, i % cols * w
        if additive: sheet[y:y + h, x:x + w, :3] = s
        else: sheet[y:y + h, x:x + w] = straight(s)
    power = [float(s.mean()) for s in small]; peak = int(np.argmax(power))
    d = [float(np.abs(small[i] - small[i - 1]).mean()) for i in range(n)]
    im = Image.fromarray((sheet * 255 + 0.5).astype(np.uint8)); im = im.convert("RGB") if additive else im
    path = os.path.join(VFX, "flip-" + name + ".png")
    buf = io.BytesIO(); im.save(buf, "PNG", optimize=True); kind = "full colour"
    raw = np.asarray(im).astype(np.float32)
    for q in (3, 4, 6, 8, 11, 15):   # too big: fewer shades, evenly spaced, which the flat painted tones hide. No palette: Unity's reader of see-through palettes is untested here
        if buf.tell() <= most: break
        im = Image.fromarray(np.clip(np.round(raw / q) * q, 0, 255).astype(np.uint8)); buf = io.BytesIO(); im.save(buf, "PNG", optimize=True); kind = f"shades {q} apart"
    open(path, "wb").write(buf.getvalue())
    seam = f", seam {d[0] / np.mean(d[1:]):.2f} of a normal step" if loop else ""
    if loop: assert d[0] < 1.5 * np.max(d[1:]), name + " jumps at the loop"
    print(f"{name}: {n} frames, {cols} x {rows} cells of {w} x {h}, {fps} fps, peak frame {peak}{seam}, {buf.tell() // 1024} KB, {kind}")


def ribbon(dst, tex, pts, half, u0=0.0, u1=1.0, hole=None, tint=None, dense=1.0):
    """Lays a premultiplied strip painting along a line of points, u0 to u1 of it from the first point to the last. half: the
    strip's half height in pixels at each point. hole(u, v) 0..1 keeps or cuts; tint(u, v, rgba) recolours. Later parts cover earlier. dense: more for a line that bends
    hard, where the outer side would show gaps."""
    pts = np.asarray(pts, np.float32); half = np.broadcast_to(np.asarray(half, np.float32), len(pts))
    seg = np.hypot(*np.diff(pts, axis=0).T); at = np.concatenate([[0], np.cumsum(seg)]); long = at[-1]; wide = float(half.max()) * 2
    if long < 2 or wide < 1: return
    n, m = int(long * 2.2 * dense) + 2, int(wide * 1.7) + 2; s = np.linspace(0, long, n); P = np.stack([np.interp(s, at, pts[:, c]) for c in (0, 1)], 1); W = np.interp(s, at, half)
    d = np.gradient(P, axis=0); k = max(3, int(wide * .5 * dense)) | 1; pad = np.pad(d, ((k // 2, k // 2), (0, 0)), "edge"); d = np.stack([np.convolve(pad[:, c], np.ones(k) / k, "valid") for c in (0, 1)], 1)
    d /= np.hypot(*d.T)[:, None] + 1e-6; v = np.linspace(-1, 1, m, dtype=np.float32)
    X = P[:, :1] - d[:, 1:] * v * W[:, None]; Y = P[:, 1:] + d[:, :1] * v * W[:, None]; u = np.broadcast_to((u0 + (u1 - u0) * s / long)[:, None], X.shape).astype(np.float32); V = np.broadcast_to(v, X.shape)
    th, tw = tex.shape[:2]; c = sample(tex, u * tw, (V + 1) / 2 * th)
    if tint is not None: c = tint(u, V, c)
    if hole is not None: c = c * hole(u, V)[..., None]
    h, w = dst.shape[:2]; i = np.floor(X).astype(int); j = np.floor(Y).astype(int); ok = (i >= 0) & (i < w) & (j >= 0) & (j < h) & (c[..., 3] > .02)
    lay = np.zeros((h * w, 4), np.float32); lay[(j * w + i)[ok]] = c[ok]; over(dst, lay.reshape(h, w, 4))


class Carry:
    """Remembers where every bit of a picture came from while a Flow moves it, so a painting can be torn and curled without going soft."""
    def __init__(self, n, seed, kick, cells=7):
        self.n = n; self.f = Flow(n); self.f.swirl(Noise(n, n, cells, seed, octaves=2)() * kick); self.f.project(); self.mx, self.my = grid(n)

    def step(self, dt, eps=9, drag=.9, eu=0, ev=0):
        f = self.f; f.curl_up(eps, dt); f.project(); f.u *= 1 - drag * dt; f.v *= 1 - drag * dt
        bx, by = f.back(dt, eu, ev); f.carry(bx, by); self.mx, self.my = sample(self.mx, bx, by), sample(self.my, bx, by)

    def where(self, r):
        """For each pixel of an r x r picture, the place in that picture it came from."""
        x, y = grid(r); k = r / self.n; return sample(self.mx, x / k, y / k) * k, sample(self.my, x / k, y / k) * k
