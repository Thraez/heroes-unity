"""Packs the frames of lure_blender.py into Resources/VFX/flip-lure.png: 6 by 6 cells of 208 px.   python lure_pack.py <frames folder>"""
import os, sys
from PIL import Image
S, C = 208, 6
sheet = Image.new("RGBA", (S * C, S * C))
for i in range(36):
    f = Image.open(os.path.join(sys.argv[1], "f%02d.png" % i)).convert("RGBA").convert("RGBa").resize((S, S), Image.LANCZOS).convert("RGBA")
    sheet.paste(f, (i % C * S, i // C * S))
sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Heroes/Resources/VFX/flip-lure.png"), optimize=True)
