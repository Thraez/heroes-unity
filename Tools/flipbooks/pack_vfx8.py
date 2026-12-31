"""Game copies of the vault pictures of jobs 8 (heroes-art-raw/special/vault and vfx-8, made by ChatGPT from docs/chatgpt-jobs-8.md).

    python pack_vfx8.py [raw folder] [assets folder]
"""
import os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw")
ART = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources")
VFX, UI, VAULT, V8 = os.path.join(ART, "VFX"), os.path.join(ART, "UI"), os.path.join(RAW, "special", "vault"), os.path.join(RAW, "vfx-8")


def size(im, w, h):
    return im.convert("RGBA").convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")


def sheet(src, name, frames, cols, cell):
    im = Image.open(src).convert("RGBA"); out = Image.new("RGBA", (cols * cell, len(frames) // cols * cell)); light = []
    for n, f in enumerate(frames):
        x, y = f % 6 * 256, f // 6 * 256; c = im.crop((x, y, x + 256, y + 256)); light.append(sum(c.split()[3].histogram()[i] * i for i in range(256)))
        out.paste(size(c, cell, cell), (n % cols * cell, n // cols * cell))
    out.save(os.path.join(VFX, name + ".png")); print(name, "peak frame", light.index(max(light)))


sheet(os.path.join(V8, "lock-open.png"), "flip-vault-lock", range(16), 4, 192)
sheet(os.path.join(V8, "vault-burst.png"), "flip-vault-burst", range(20), 5, 256)
sheet(os.path.join(V8, "vault-glow.png"), "flip-vault-glow", range(0, 24, 2), 4, 192)
for src, name, w in (("vault-door", "vault-door", 768), ("vault-door-open", "vault-door-open", 768), ("lock-closed", "vault-lock", 160), ("lock-open", "vault-lock-open", 160), ("lock-cell", "vault-cell", 256), ("badge-vault", "ui-badge-vault", 256)):
    size(Image.open(os.path.join(VAULT, src + ".png")), w, w).save(os.path.join(UI, name + ".png"))
Image.open(os.path.join(VAULT, "vault-bg.png")).convert("RGB").save(os.path.join(UI, "ui-place-vault.png"))
