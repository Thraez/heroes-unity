"""Game copies of The Last Folio's pictures of jobs 6 (heroes-art-raw/vfx-6 and last-folio, made by ChatGPT from docs/chatgpt-jobs-6.md).

The sheets are the size the game uses. The tumbling scrap is only ever small, so it is halved; so are the frame and the ring of a page.
The two poses go on the canvas of the bird's other poses: the source at (256, 160) of 1536 x 1792, at half size.

    python pack_vfx6.py [raw folder] [assets folder]
"""
import os, shutil, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw")
ART = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources")
VFX, POSES, BIRD = os.path.join(ART, "VFX"), os.path.join(ART, "Poses", "last-folio"), os.path.join(RAW, "last-folio")


def half(im, k=2):
    return im.convert("RGBA").convert("RGBa").resize((im.width // k, im.height // k), Image.LANCZOS).convert("RGBA")


for name in ("claw", "gust", "gather", "burst"):
    shutil.copyfile(os.path.join(RAW, "vfx-6", "folio-" + name + ".png"), os.path.join(VFX, "flip-folio-" + name + ".png"))
half(Image.open(os.path.join(RAW, "vfx-6", "folio-scrap.png"))).save(os.path.join(VFX, "flip-folio-scrap.png"))
for name in ("fold", "tear"):
    shutil.copyfile(os.path.join(BIRD, "pages", "page-" + name + ".png"), os.path.join(VFX, "flip-page-" + name + ".png"))
for name in ("frame", "ring"):
    half(Image.open(os.path.join(BIRD, "pages", "page-" + name + ".png"))).save(os.path.join(VFX, "fx-page-" + name + ".png"))
for name in ("rage", "fallen"):
    c = Image.new("RGBA", (1536, 1792)); c.paste(Image.open(os.path.join(BIRD, "last-folio-" + name + ".png")).convert("RGBA"), (256, 160)); half(c).save(os.path.join(POSES, name + ".png"))
