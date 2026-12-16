"""Copies the painted poses and piece icons from heroes-art-raw into the project, at the size they are drawn.

  python Tools/pose-art/import_poses.py            everything
  python Tools/pose-art/import_poses.py rime icons only those (colossus, cinder, rime, veil, icons, mirel)

Run it again whenever a picture is replaced: it overwrites the copies and writes points.json from the art's own data.
Boss canvases are halved: a boss is drawn at about 0.5 play px for one canvas px, so half size is one file px for one
play px. Unity makes the .meta files on import (Editor/ArtPostprocessor.cs sets how).
"""
import json, os, sys
from PIL import Image

RAW = os.environ.get("HEROES_ART_RAW", "C:/Users/pvpro/Documents/heroes-art-raw")
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Heroes", "Resources"))
BOSSES = {"colossus": "hollow-colossus", "cinder": "cinder-swarm", "rime": "rime-warden", "veil": "veil-tyrant"}
POSES = ["base", "windup", "strike", "rage", "hurt", "fallen"]
SHEETS = {3: ["hearth", "hook", "graft", "temper", "stonefall"], 4: ["scythe", "ditto"]}   # the order in UiArt.pieceIcons
CELL, ICON = 128, 108


def fit(im, size):
    """Scale with the colour weighted by alpha, so no dark or light edge creeps in from the empty part."""
    return im.convert("RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def half(src, dst):
    im = Image.open(src)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    fit(im, (im.width // 2, im.height // 2)).save(dst, optimize=True)
    return im.size


def boss(key):
    src, dst = f"{RAW}/anim-{key}", f"{ROOT}/Poses/{BOSSES[key]}"
    data = json.load(open(f"{src}/anim-points.json", encoding="utf-8"))
    rows, size = [], None
    for p in POSES:
        pic = f"{src}/wide/pose-{p}.png"
        # the base pose is the figure the project already has, so only its points come along
        wh = Image.open(pic).size if p == "base" else half(pic, f"{dst}/{p}.png")
        if size and wh != size: sys.exit(f"{key} {p}: canvas {wh}, the others are {size}")
        size, at = wh, data["poses"][p]
        rows.append({"pose": p, **{k: {"x": at[k][0], "y": at[k][1]} for k in ("anchor", "eye", "tip")}})
    with open(f"{dst}/points.json", "w", encoding="utf-8", newline="\n") as f:
        json.dump({"canvas": {"x": size[0], "y": size[1]}, "poses": rows}, f, indent=1); f.write("\n")
    print(key, "->", dst)


def icons():
    for n, names in SHEETS.items():
        sheet = Image.new("RGBA", (CELL * len(names), CELL), (255, 255, 255, 0))
        for i, name in enumerate(names):
            im = Image.open(f"{RAW}/piece-icons/{name}.png").convert("RGBA")
            im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox())
            k = ICON / max(im.size); im = fit(im, (round(im.width * k), round(im.height * k)))
            sheet.paste(im, (i * CELL + (CELL - im.width) // 2, (CELL - im.height) // 2))
        sheet.save(f"{ROOT}/UI/piece-icons-{n}.png", optimize=True)
    print("icons ->", f"{ROOT}/UI")


def mirel():
    half(f"{RAW}/anim-app-test/mirel-down.png", f"{ROOT}/Poses/mirel-tidecall/down.png"); print("mirel down")


if __name__ == "__main__":
    todo = sys.argv[1:] or [*BOSSES, "icons", "mirel"]
    for t in todo:
        if t in BOSSES: boss(t)
        elif t == "icons": icons()
        elif t == "mirel": mirel()
        else: sys.exit("unknown: " + t)
