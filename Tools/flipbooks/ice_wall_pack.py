"""Packs the frames of ice_wall_blender.py into flip-ice-wall.png: 5 x 6 cells of 208 x 128, 0.76 MB on a phone.

Each frame gets a thin dark edge, as the painted gems have, so pale ice stands out from a pale gem beside it.

    python ice_wall_pack.py <frames folder>
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter
from kit import VFX

SRC = sys.argv[1]; COLS, ROWS, W, H = 5, 6, 208, 128
out = Image.new("RGBA", (COLS * W, ROWS * H), (0, 0, 0, 0))
for i in range(COLS * ROWS):
    im = Image.open(os.path.join(SRC, "%02d.png" % i)).convert("RGBA"); a = np.asarray(im).astype(np.float32) / 255
    alpha = im.getchannel("A")
    wide = np.asarray(alpha.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(2.2))).astype(np.float32) / 255
    A = a[..., 3]; edge = np.clip(wide * 0.85, 0, 1) * (1 - A); whole = A + edge
    dark = np.array([0.02, 0.07, 0.2]); rgb = (a[..., :3] * A[..., None] + dark * edge[..., None]) / np.maximum(whole, 1e-4)[..., None]
    p = np.concatenate([rgb * whole[..., None], whole[..., None]], -1)          # shrunk with the colour weighed by alpha
    small = np.stack([np.asarray(Image.fromarray(p[..., c].astype(np.float32), "F").resize((W, H), Image.LANCZOS)) for c in range(4)], -1)
    al = np.clip(small[..., 3], 0, 1); rgb = np.clip(small[..., :3] / np.maximum(al, 1e-3)[..., None], 0, 1)
    # nothing may touch the cell's border, or it bleeds into the next cell
    y, x = np.mgrid[0:H, 0:W]; rim = np.clip(np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) / 5, 0, 1); al = al * rim
    cell = Image.fromarray((np.concatenate([rgb, al[..., None]], -1) * 255 + 0.5).astype(np.uint8), "RGBA")
    out.paste(cell, ((i % COLS) * W, (i // COLS) * H))
path = os.path.join(sys.argv[2] if len(sys.argv) > 2 else VFX, "flip-ice-wall.png"); out.save(path, optimize=True)
print(path, out.size, "%.2f MB" % (out.size[0] * out.size[1] / 1048576))
