"""Packs the frames of curtain_blender.py into Resources/VFX/flip-dark-curtain.png: 12 by 2 cells of 144 x 672.   python curtain_pack.py <frames folder>
The cloth stays thick along both sides and at the hem, and thins out over the middle, where the gems are."""
import os, sys
import numpy as np
from PIL import Image
W, H, THIN = 144, 672, 0.34
sheet = Image.new("RGBA", (W * 12, H * 2)); x = np.abs(np.linspace(-1, 1, W)); y = np.linspace(0, 1, H)
side = np.clip((x - 0.66) / 0.20, 0, 1); side = side * side * (3 - 2 * side); hem = np.clip((y - 0.93) / 0.02, 0, 1); top = np.clip((0.035 - y) / 0.02, 0, 1)
for i in range(24):
    f = Image.open(os.path.join(sys.argv[1], "f%02d.png" % i)).convert("RGBA").convert("RGBa").resize((W, H), Image.LANCZOS).convert("RGBA"); a = np.asarray(f).astype(float)
    # how thin it is: whole while it falls, thinning on the last frames, whole again as it tears
    see = (0, 0, 0, 0.15, 0.4, 0.7, 0.9, 1)[i] if i < 8 else 1 if i < 16 else (0.75, 0.4, 0.2, 0.1, 0, 0, 0, 0)[i - 16]
    thick = np.maximum(np.maximum(side[None, :], hem[:, None]), top[:, None]); a[..., :3] *= (1 - 0.55 * see * (1 - thick))[..., None]; a[..., 3] *= 1 - see * (1 - THIN) * (1 - thick)
    if i >= 16: a[..., 3] *= (1, 1, 1, 1, 1, 0.9, 0.6, 0.25)[i - 16]
    sheet.paste(Image.fromarray(a.clip(0, 255).astype("uint8"), "RGBA"), (i % 12 * W, i // 12 * H))
sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Heroes/Resources/VFX/flip-dark-curtain.png"), optimize=True)
