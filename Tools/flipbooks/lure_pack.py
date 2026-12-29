"""Packs the frames of lure_blender.py into Resources/VFX/flip-lure.png: 8 by 6 cells of 192 px, since no sheet may be wider than 1536.   python lure_pack.py <frames folder>"""
import os, sys
import numpy as np
from PIL import Image
S, COLS, ROWS = 192, 8, 6
y, x = np.mgrid[0:S, 0:S]; rim = np.clip(np.minimum(np.minimum(x, S - 1 - x), np.minimum(y, S - 1 - y)) / 6, 0, 1)   # nothing may touch the cell's border, or it bleeds into the next cell
sheet = Image.new("RGBA", (S * COLS, S * ROWS))
for i in range(COLS * ROWS):
    f = Image.open(os.path.join(sys.argv[1], "f%02d.png" % i)).convert("RGBA").convert("RGBa").resize((S, S), Image.LANCZOS).convert("RGBA")
    a = np.asarray(f).copy(); a[..., 3] = (a[..., 3] * rim + 0.5).astype(np.uint8); sheet.paste(Image.fromarray(a), (i % COLS * S, i // COLS * S))
sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Heroes/Resources/VFX/flip-lure.png"), optimize=True)
