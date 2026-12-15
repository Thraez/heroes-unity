"""Contact strip of finished sheets on the game's dark backdrop: python look.py out.png name [name ...]"""
import sys
import numpy as np
from PIL import Image
from kit import VFX
from flips import FLIPS
BG = (20, 22, 32)


def cells(name):
    """Every frame of a sheet, laid on the backdrop the way the game blends it."""
    cols, n, w, h, fps, loop, add, old, oc = FLIPS[name]
    im = np.asarray(Image.open(f"{VFX}/flip-{name}.png").convert("RGBA")).astype(np.float32) / 255; bg = np.array(BG) / 255; out = []
    for i in range(n):
        c = im[i // cols * h:(i // cols + 1) * h, i % cols * w:(i % cols + 1) * w]
        f = bg + c[..., :3] * c[..., 3:] if add else bg * (1 - c[..., 3:]) + c[..., :3] * c[..., 3:]
        out.append(Image.fromarray((np.clip(f, 0, 1) * 255).astype(np.uint8)))
    return out


if __name__ == "__main__":
    rows = []
    for name in sys.argv[2:]:
        c = cells(name); w, h = c[0].size; per = 1536 // w if len(sys.argv) == 3 else 2048 // w * 2 // 2
        sheet = Image.new("RGB", (per * w, -(-len(c) // per) * h), BG)
        for i, f in enumerate(c): sheet.paste(f, (i % per * w, i // per * h))
        rows.append(sheet)
    all_ = Image.new("RGB", (max(r.width for r in rows), sum(r.height for r in rows)))
    y = 0
    for r in rows: all_.paste(r, (0, y)); y += r.height
    all_.save(sys.argv[1])
