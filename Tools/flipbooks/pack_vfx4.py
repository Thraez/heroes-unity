"""Game copies of the Blender sheets of round 3 (heroes-art-raw/vfx-4, made by ChatGPT from docs/chatgpt-effects-3.md).

Most are made at the size the game uses and are copied as they are. The curtain's see-through middle is made darker,
because its bright red turned the yellow gems behind it brown; the edges, the hem and the folds that cover keep their colour. The rescue light fills only the middle of its
cell, so it is cut to 184 x 104 round the cell's middle line; its head then sits 0.277 of the width right of the middle.

    python pack_vfx4.py [raw folder] [out folder]
"""
import os, shutil, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-4")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources", "VFX")

for name in ("lure", "pool-splash", "fathom-rise", "fathom-crown", "tumble-cloth"):
    shutil.copyfile(os.path.join(RAW, name + ".png"), os.path.join(OUT, "flip-" + name + ".png"))

cloth = np.asarray(Image.open(os.path.join(RAW, "dark-curtain.png"))).astype(float)
q = np.clip((cloth[..., 3:] - 110) / 130, 0, 1); cloth[..., :3] *= 0.38 + 0.62 * q * q * (3 - 2 * q)
Image.fromarray(cloth.round().astype("uint8"), "RGBA").save(os.path.join(OUT, "flip-dark-curtain.png"))

src = Image.open(os.path.join(RAW, "rescue-light.png")).convert("RGB"); x0, y0, w, h = 28, 76, 184, 104
out = Image.new("RGB", (4 * w, 2 * h))
for i in range(8):
    x, y = i % 4 * 256 + x0, i // 4 * 256 + y0; out.paste(src.crop((x, y, x + w, y + h)), (i % 4 * w, i // 4 * h))
out.save(os.path.join(OUT, "flip-rescue-light.png"))
