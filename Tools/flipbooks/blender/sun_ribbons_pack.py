"""Turns the raw frames of sun_ribbons.py into flip-sun-step.png and flip-sun-orbit.png.

python Tools/flipbooks/blender/sun_ribbons_pack.py [folder for a look at the frames]

The parts of one tick are averaged (motion blur), each channel goes through its own colour ramp, a soft glow is laid
under it, and everything is bright on black for an additive material. All edges of a cell fade to black.
"""
import sys, os
import numpy as np
from PIL import Image, ImageFilter

RAW = "C:/Users/pvpro/Documents/heroes-art-raw/vfx-3"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../Assets/Heroes/Resources/VFX")
SHEETS = {"sun-step": (4, 4, 200, 200), "sun-orbit": (4, 4, 200, 100)}   # columns, rows, cell
GOLD = [(0, 0, 0), (120, 44, 4), (226, 122, 14), (255, 190, 48), (255, 228, 120), (255, 250, 214)]
CORAL = [(0, 0, 0), (110, 22, 14), (216, 66, 40), (255, 118, 82), (255, 178, 138), (255, 236, 214)]
SPARK = [(0, 0, 0), (170, 90, 10), (255, 190, 60), (255, 232, 140), (255, 250, 220), (255, 255, 245)]

def ramp(x, stops):
    x = np.clip(x, 0, 1); at = np.linspace(0, 1, len(stops)); s = np.array(stops, float)
    return np.stack([np.interp(x, at, s[:, i]) for i in range(3)], -1)

def blur(a, r):
    im = [Image.fromarray(np.clip(a[..., i] * 255, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)) for i in range(a.shape[-1])]
    return np.stack([np.asarray(i, float) / 255 for i in im], -1)

def frames(name):
    d = os.path.join(RAW, name); by = {}
    for f in sorted(os.listdir(d)):
        if f.startswith("raw-"): by.setdefault(f[4:6], []).append(np.asarray(Image.open(os.path.join(d, f)).convert("RGB"), float) / 255)
    return [np.mean(v, 0) for _, v in sorted(by.items())]

for name, (cols, rows, w, h) in SHEETS.items():
    fs = frames(name); n = len(fs); cells = []
    for i, a in enumerate(fs):
        a = a * 1.25; k = a.shape[1] / w
        near = blur(a, 2.2 * k); far = blur(a, 7 * k)
        a = a + 0.35 * near + 0.3 * far
        if name == "sun-step":
            # a small sun where it starts, and the light going out of the silk at the end
            y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]]; cx, cy = a.shape[1] * .5, a.shape[0] * .66
            r = np.hypot(x - cx, (y - cy) * 1.5) / a.shape[1]; s = [.8, 1, .7, .4, .2, .08, .03][i] if i < 7 else 0
            a[..., 2] += s * (np.exp(-(r / (.055 + .018 * i)) ** 2) + .22 * np.exp(-(r / (.15 + .03 * i)) ** 2))
            a *= 1 - max(0, (i - 9) / 6.6) ** 1.4
        rgb = ramp(a[..., 0], GOLD) + ramp(a[..., 1], CORAL) + ramp(a[..., 2], SPARK)
        y, x = np.mgrid[0:a.shape[0], 0:a.shape[1]]; H, W = a.shape[:2]
        e = np.minimum(np.minimum(x, W - 1 - x) / W, np.minimum(y, H - 1 - y) / H * (H / W)); rgb *= np.clip(e / .05, 0, 1)[..., None]
        cells.append(Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).resize((w, h), Image.LANCZOS))
    sheet = Image.new("RGB", (cols * w, rows * h))
    for i, c in enumerate(cells): sheet.paste(c, (i % cols * w, i // cols * h))
    sheet.save(os.path.join(OUT, "flip-%s.png" % name), optimize=True); print(name, sheet.size, "peak", int(np.argmax([np.asarray(c).sum() for c in cells])))
    if len(sys.argv) > 1: sheet.save(os.path.join(sys.argv[1], name + ".png"))
