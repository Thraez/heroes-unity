"""Packs the renders of spring_petals.py into Linnea's five game sheets (0.99 MB together at a byte a pixel), and a look at them.

    python spring_petals_pack.py [work folder] [Resources/VFX]
"""
import os, sys
from PIL import Image, ImageChops, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-3", "spring")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "..", "Assets", "Heroes", "Resources", "VFX")


def small(path, w, h, soft=0):
    """Scaled with the colour weighted by its alpha, so no dark rim comes in, and given back as straight alpha. soft: pixels over which it fades out at the edge of its cell."""
    im = Image.open(path).convert("RGBA").convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")
    r, g, b, a = im.split(); rgb = Image.merge("RGB", (r, g, b)).filter(ImageFilter.UnsharpMask(1.0, 40, 2)); r, g, b = rgb.split()
    if soft:
        edge = Image.new("L", (w, h)); edge.putdata([min(255, 255 * min(x, y, w - 1 - x, h - 1 - y) // soft) for y in range(h) for x in range(w)]); a = ImageChops.multiply(a, edge)
    return Image.merge("RGBA", (r, g, b, a))


total = 0
for name, folder, n, cols, w, h in (("flip-spring-bloom", "bloom", 20, 5, 136, 136), ("flip-spring-burst", "burst", 12, 4, 184, 184), ("flip-spring-twig", "twig", 8, 2, 200, 56),
                                    ("flip-seedpod", "seed", 8, 4, 144, 96), ("flip-tumble-petal", "petal", 16, 4, 64, 64)):
    files = [os.path.join(RAW, folder, "%02d.png" % i) for i in range(n)]
    if not all(os.path.exists(f) for f in files): print(name, "not rendered yet"); continue
    out = Image.new("RGBA", (cols * w, -(-n // cols) * h), (0, 0, 0, 0))
    for i, f in enumerate(files): out.paste(small(f, w, h, 16 if folder == "burst" else 0), (i % cols * w, i // cols * h))
    assert out.size[0] % 4 == 0 and out.size[1] % 4 == 0
    out.save(os.path.join(OUT, name + ".png"), optimize=True); mb = out.size[0] * out.size[1] / 1048576; total += mb; print(name, out.size, n, "frames, %.3f MB" % mb)
    look = Image.new("RGBA", out.size, (44, 50, 66, 255)); look.alpha_composite(out); look.resize((out.size[0] * 2, out.size[1] * 2) if w < 150 else out.size, Image.LANCZOS).convert("RGB").save(os.path.join(RAW, folder + ".png"))
print("together %.3f MB" % total)
