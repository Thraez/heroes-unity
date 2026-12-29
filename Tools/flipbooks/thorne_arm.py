"""Cuts Thorne's painted forearm out of his strike pose for Gate Slam: thorne-arm.png, 336 px wide.

    python thorne_arm.py [pose-strike.png] [Resources/VFX]
"""
import os, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "anim-thorne", "wide", "pose-strike.png")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources", "VFX")
# the outline of the arm on the left of the picture, from the moss band at the elbow down round the fist
LINE = [(84, 200), (92, 160), (118, 124), (160, 104), (215, 98), (262, 112), (300, 142), (336, 176), (358, 214), (368, 262), (370, 312), (390, 340), (392, 388),
        (388, 402), (402, 430), (424, 474), (446, 496), (470, 530), (487, 572), (491, 640), (487, 700), (479, 744), (456, 765), (424, 764), (402, 750), (380, 766),
        (346, 768), (318, 752), (292, 761), (258, 747), (232, 744), (206, 702), (200, 650), (204, 604), (212, 562), (204, 502), (184, 474), (180, 424), (166, 360),
        (140, 314), (108, 290), (98, 250)]
im = Image.open(SRC).convert("RGBA").crop((300, 1000, 1300, 1792)); k = 4
m = Image.new("L", (im.width * k, im.height * k), 0); ImageDraw.Draw(m).polygon([(x * k, y * k) for x, y in LINE], fill=255)
m = m.resize(im.size, Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.2))
im.putalpha(ImageChops.multiply(im.getchannel("A"), m)); im = im.crop((76, 90, 500, 776))
im = im.convert("RGBa").resize((336, round(336 * im.height / im.width)), Image.LANCZOS).convert("RGBA")
im.save(os.path.join(OUT, "thorne-arm.png"), optimize=True); print("thorne-arm", im.size)
