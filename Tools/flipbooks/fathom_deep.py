"""flip-fathom-deep: the black water under the board (Halda, Presentation/Abilities/FathomDrop.cs), a closed loop of a slow
maelstrom seen from above, and fathom-lip: the broken edge of the floor that is still standing over it.

    python Tools/flipbooks/fathom_deep.py
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

VFX = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Heroes", "Resources", "VFX")
RAW = os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "fathom-deep")
W, H, N, COLS, TURNS = 240, 100, 8, 4, 3
rng = np.random.default_rng(8)


def blur(a, sy, sx):
    """A soft filter that wraps round the edges."""
    fy, fx = np.fft.fftfreq(a.shape[0])[:, None], np.fft.fftfreq(a.shape[1])[None]; return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * math.pi ** 2 * ((fy * sy) ** 2 + (fx * sx) ** 2))).real


def pick(tex, y, x):
    """The texture between its pixels; both ways wrap."""
    y, x = y % 256, x % 256; j, i = y.astype(int), x.astype(int); v, u = y - j, x - i; j, i = j % 256, i % 256; b, r = (j + 1) % 256, (i + 1) % 256
    return (tex[j, i] * (1 - u) + tex[j, r] * u) * (1 - v) + (tex[b, i] * (1 - u) + tex[b, r] * u) * v


def noise(sizes):
    """Tileable noise, angle along x and depth along y; both wrap, so turning and sinking by one tile closes the loop."""
    a = np.zeros((256, 256))
    for sx, sy, k in sizes: n = blur(rng.standard_normal((256, 256)), sy, sx); a += k * n / n.std()
    return (a - a.min()) / (a.max() - a.min())


def deep():
    big, fine = noise(((22, 6, 1), (10, 3, .5))), noise(((14, 2.2, 1), (6, 1.3, .6)))
    S = 3; w, h = W * S, H * S; y, x = np.mgrid[0:h, 0:w]; px, py = (x / w - .5) * 2, (y / h - .56) * 2
    r = np.sqrt((px * .92) ** 2 + (py * .86) ** 2) + 1e-3; th = np.arctan2(py * 1.0, px); depth = np.log(r)
    cells = []
    for f in range(N):
        t = f / N
        def at(tex, wind, sink): return pick(tex, depth * 150 + sink * 256 * t, (th / (2 * math.pi) * TURNS + wind * depth + t) * 256)
        a, b = at(big, .55, 1), at(fine, .62, 1)
        arm = np.clip((a - .52) / .22, 0, 1); fil = np.clip((b - .60) / .12, 0, 1) * np.clip((a - .40) / .3, 0, 1)
        far = np.clip((r - .10) / .85, 0, 1) ** 1.25        # black in the middle: that is how deep it is
        c = np.array([.006, .016, .034])[None, None] + far[..., None] * (arm[..., None] * np.array([.012, .105, .155]) + np.array([.008, .035, .062])) + (far ** 1.1 * fil)[..., None] * np.array([.10, .40, .44])
        c += np.exp(-((r - .16) / .10) ** 2)[..., None] * fil[..., None] * np.array([.42, .20, .05])      # the last of the lamp light, far down
        c = c.reshape(H, S, W, S, 3).mean((1, 3)); cells.append((np.clip(c, 0, 1) * 255 + .5).astype("u1"))
    sheet = Image.new("RGB", (W * COLS, H * (N // COLS)))
    for i, c in enumerate(cells): sheet.paste(Image.fromarray(c), ((i % COLS) * W, (i // COLS) * H))
    sheet.save(os.path.join(VFX, "flip-fathom-deep.png"), optimize=True); print(sheet.size, sheet.size[0] * sheet.size[1] / 1048576); return sheet


def lip():
    w, h, S = 1024, 72, 4; img = Image.new("RGBA", (w * S, h * S)); d = ImageDraw.Draw(img); r = np.random.default_rng(21)
    xs = [0]
    while xs[-1] < w: xs.append(min(w, xs[-1] + r.uniform(14, 46)))
    ys = [r.uniform(6, 26) for _ in xs]; th = [r.uniform(13, 26) for _ in xs]
    # the shadow it throws into the hole
    sh = Image.new("RGBA", img.size); ImageDraw.Draw(sh).polygon([(x * S, (y + 4) * S) for x, y in zip(xs, ys)] + [(x * S, (y + q + 22) * S) for x, y, q in list(zip(xs, ys, th))[::-1]], fill=(2, 5, 12, 235)); img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(7 * S)))
    # everything over the break is the floor itself, in the board's own slate
    d.polygon([(0, 0), (w * S, 0)] + [(x * S, y * S) for x, y in list(zip(xs, ys))[::-1]], fill=(30, 36, 50, 255))
    for i in range(len(xs) - 1):
        a, b = (xs[i], ys[i]), (xs[i + 1], ys[i + 1]); up = b[1] < a[1]; k = r.uniform(.8, 1.15); col = tuple(int(v * k) for v in ((58, 74, 92) if up else (34, 44, 60)))
        d.polygon([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S), (b[0] * S, (b[1] + th[i + 1]) * S), (a[0] * S, (a[1] + th[i]) * S)], fill=(*col, 255))
        lit = (196, 146, 82, 255) if i % 3 == 1 else (122, 158, 172, 255); d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=lit, width=int(1.8 * S))
        d.line([(a[0] * S, (a[1] + th[i]) * S), (b[0] * S, (b[1] + th[i + 1]) * S)], fill=(8, 12, 22, 255), width=int(1.6 * S))
        if r.random() < .5: d.line([(a[0] * S, a[1] * S), ((a[0] + r.uniform(-8, 8)) * S, (a[1] + th[i]) * S)], fill=(12, 18, 30, 255), width=S)
    img = img.resize((w, h), Image.LANCZOS); img.save(os.path.join(VFX, "fathom-lip.png"), optimize=True); return img


os.makedirs(RAW, exist_ok=True); s = deep(); l = lip()
look = Image.new("RGB", (1024, 620), (30, 36, 50)); look.paste(s.resize((1024, 213)), (0, 0)); one = s.crop((0, 0, W, H)).resize((1024, 400), Image.BICUBIC); look.paste(one, (0, 220)); look.paste(l, (0, 208), l); look.save(os.path.join(RAW, "check.png"))
