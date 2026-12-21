"""Packs the renders of bark_plate.py and bark_root.py into Thorne's three game sheets (1.0 MB together at a byte a pixel).

    python bark_pack.py [folder with plate/ and root/] [Resources/VFX]
"""
import os, sys
from PIL import Image, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "bark")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")


def small(path, w, h):
    """Scaled with the colour weighted by its alpha, so no dark rim comes in, and given back as straight alpha."""
    im = Image.open(path).convert("RGBA").convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")
    r, g, b, a = im.split(); rgb = Image.merge("RGB", (r, g, b)).filter(ImageFilter.UnsharpMask(1.0, 45, 2)); r, g, b = rgb.split()
    return Image.merge("RGBA", (r, g, b, a))


def sheet(name, files, cols, w, h):
    rows = -(-len(files) // cols); out = Image.new("RGBA", (cols * w, rows * h), (0, 0, 0, 0))
    for i, f in enumerate(files): out.paste(small(os.path.join(RAW, f), w, h), (i % cols * w, i // cols * h))
    assert out.size[0] % 4 == 0 and out.size[1] % 4 == 0
    out.save(os.path.join(OUT, name + ".png"), optimize=True); print(name, out.size, len(files), "frames, %.2f MB" % (out.size[0] * out.size[1] / 1048576))


sheet("flip-bark-plate", ["plate/flip-%02d.png" % i for i in range(24)], 6, 160, 160)
sheet("bark-plate", ["plate/still-%d.png" % i for i in range(3)], 3, 168, 196)
sheet("flip-bark-root", ["root/root-%02d.png" % i for i in range(16)], 8, 104, 200)
