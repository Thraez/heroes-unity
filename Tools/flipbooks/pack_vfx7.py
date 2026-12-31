"""Game copies of the pictures of jobs 7 (heroes-art-raw/special and vfx-7, made by ChatGPT from docs/chatgpt-jobs-7.md).

The rings behind the chain counter play in every fight, so they are cut to the frames that show something and made smaller.
The three places and their badges are named after ChapterFight.place.

    python pack_vfx7.py [raw folder] [assets folder]
"""
import os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw")
ART = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources")
VFX, UI, SPECIAL = os.path.join(ART, "VFX"), os.path.join(ART, "UI"), os.path.join(RAW, "special")


def size(im, w, h):
    return im.convert("RGBA").convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")


def sheet(src, name, frames, cols, cell):
    im = Image.open(src).convert("RGBA"); out = Image.new("RGBA", (cols * cell, len(frames) // cols * cell))
    for n, f in enumerate(frames):
        x, y = f % 6 * 256, f // 6 * 256
        out.paste(size(im.crop((x, y, x + 256, y + 256)), cell, cell), (n % cols * cell, n // cols * cell))
    out.save(os.path.join(VFX, name + ".png"))


V7 = os.path.join(RAW, "vfx-7")
sheet(os.path.join(V7, "chain-small.png"), "flip-count-small", range(12), 4, 192)
sheet(os.path.join(V7, "chain-mid.png"), "flip-count-mid", range(20), 5, 192)
sheet(os.path.join(V7, "chain-big.png"), "flip-count-big", range(20), 5, 224)
sheet(os.path.join(V7, "chain-loop.png"), "flip-count-loop", range(0, 24, 2), 4, 160)
CAGE = os.path.join(SPECIAL, "cage")
sheet(os.path.join(CAGE, "cage-break.png"), "flip-cage-break", range(20), 5, 256)
sheet(os.path.join(CAGE, "cage-hit.png"), "flip-cage-hit", range(16), 4, 192)
for src, name in (("cage", "piece-cage"), ("cage-cracked", "piece-cage-cracked")):
    size(Image.open(os.path.join(CAGE, src + ".png")), 256, 256).save(os.path.join(UI, name + ".png"))
size(Image.open(os.path.join(CAGE, "chains.png")), 384, 512).save(os.path.join(UI, "ui-chains.png"))
for place in ("pass", "flood", "prison"):
    Image.open(os.path.join(SPECIAL, place + "-bg.png")).convert("RGB").save(os.path.join(UI, "ui-place-" + place + ".png"))
    size(Image.open(os.path.join(SPECIAL, "badge-" + place + ".png")), 256, 256).save(os.path.join(UI, "ui-badge-" + place + ".png"))
