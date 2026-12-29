"""Packs the renders of gate_split.py into flip-gate-split: 12 frames of 208 px, 4 x 3.

    python gate_split_pack.py [work folder] [Resources/VFX]
"""
import os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "gate")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")
W = 208
sheet = Image.new("RGBA", (4 * W, 3 * W), (0, 0, 0, 0))
for i in range(12):   # scaled with the colour weighted by its alpha, so no dark rim comes in
    im = Image.open(os.path.join(RAW, "split-%02d.png" % i)).convert("RGBA").convert("RGBa").resize((W, W), Image.LANCZOS).convert("RGBA")
    sheet.paste(im, (i % 4 * W, i // 4 * W))
sheet.save(os.path.join(OUT, "flip-gate-split.png"), optimize=True); print("flip-gate-split", sheet.size)
