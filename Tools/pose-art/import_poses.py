"""Copies the painted poses and piece icons from heroes-art-raw into the project, at the size they are drawn.

  python Tools/pose-art/import_poses.py            everything that is complete
  python Tools/pose-art/import_poses.py pyra rime  only those: the names of the anim-<name> folders, and "icons"

A folder anim-<name> holds wide/pose-*.png and anim-points.json, which names its hero or its boss. Run it again whenever a
picture is replaced: it overwrites the copies and writes points.json. Nothing else is needed for a new hero: its place on
the old figure is measured here. Choices made by eye go into heroes.json beside this file (all of them optional):
  hip, scale    the place, when the measured one is off; smear: arc, straight or ground; wideStrike; idleB
  poses         per pose: scale, shift (play pixels), picture (another file), head, tip, loose (a canvas point on a prop that floats
                free of the hero: it is left out, because the effect draws its own from there)
Canvases are halved: a figure is drawn at about 0.5 play px or less for one canvas px, so half size is one file px for one
play px. Unity makes the .meta files on import (Editor/ArtPostprocessor.cs sets how).
"""
import glob, json, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

RAW = os.environ.get("HEROES_ART_RAW", "C:/Users/pvpro/Documents/heroes-art-raw")
HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, "..", "..", "Assets", "Heroes").replace("\\", "/")
ROOT = os.path.abspath(f"{ASSETS}/Resources").replace("\\", "/")
BOSS_POSES = ["base", "windup", "strike", "rage", "hurt", "fallen"]
HERO_POSES = ["base", "windup", "strike", "follow", "hurt", "down", "cheer"]   # needed; idle-b and strike2 are extras
HERO_ORDER = ["base", "idle-b", "windup", "strike", "strike2", "follow", "hurt", "down", "cheer"]
CANVAS, HIPS = (1536, 1792), [768, 1456]   # the same for every hero: HeroPoseTuning.canvas and hips
IDLE_JUMP = 45   # mean difference of idle-b from the base (0 to 255) above which the swap reads as a jump: the used ones are 32 to 38, the dropped ones 50 and up
SHEETS = {3: ["hearth", "hook", "graft", "temper", "stonefall"], 4: ["scythe", "ditto"]}   # the order in UiArt.pieceIcons
CELL, ICON = 128, 108


def fit(im, size):
    """Scale with the colour weighted by alpha, so no dark or light edge creeps in from the empty part."""
    return im.convert("RGBA").convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def without(im, at):
    """The picture without the piece that holds this point. The piece must not touch the hero."""
    solid = im.getchannel("A").point(lambda v: 255 if v > 8 else 0); all_of_it = np.asarray(solid).astype(bool).sum()
    if solid.getpixel(tuple(at)) == 0: sys.exit(f"loose: nothing is painted at {at}")
    ImageDraw.floodfill(solid, tuple(at), 128); piece = solid.point(lambda v: 255 if v == 128 else 0)
    if np.asarray(piece).astype(bool).sum() > 0.3 * all_of_it: sys.exit(f"loose: the piece at {at} touches the hero")
    out = np.array(im); out[np.asarray(piece.filter(ImageFilter.MaxFilter(7))) > 0] = 0
    return Image.fromarray(out)


def half(src, dst, loose=None):
    im = Image.open(src)
    if loose: im = without(im.convert("RGBA"), loose)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    fit(im, (im.width // 2, im.height // 2)).save(dst, optimize=True)
    return im.size


def write(dst, data):
    with open(f"{dst}/points.json", "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=1); f.write("\n")


def xy(v): return {"x": v[0], "y": v[1]}


def boss(src, data):
    dst = f"{ROOT}/Poses/{data['boss']}"
    rows, size = [], None
    for p in BOSS_POSES:
        pic = f"{src}/wide/pose-{p}.png"
        # the base pose is the figure the project already has, so only its points come along
        wh = Image.open(pic).size if p == "base" else half(pic, f"{dst}/{p}.png")
        if size and wh != size: sys.exit(f"{data['boss']} {p}: canvas {wh}, the others are {size}")
        size, at = wh, data["poses"][p]
        rows.append({"pose": p, **{k: xy(at[k]) for k in ("anchor", "eye", "tip")}})
    write(dst, {"canvas": xy(size), "poses": rows})
    print(data["boss"], "->", dst)


def measure(fig, base):
    """Where the library figure lies under the base pose: canvas pixels for one of its pixels, and the canvas's hips on it."""
    def small(im, f):
        return np.asarray(im.convert("RGBA").convert("RGBa").resize((max(1, round(im.width * f)), max(1, round(im.height * f))), Image.BOX)).astype(np.float32) / 255

    def run(f, scales):
        b = small(base, f); h0, w0 = b.shape[:2]; shape = (h0 * 2, w0 * 2); best = (9.0,)
        fb = [np.fft.rfft2(b[..., c], shape) for c in range(4)]; fb2 = np.fft.rfft2((b ** 2).sum(2), shape)
        for s in scales:
            t = small(fig, f * s); t = t[:round(len(t) * 0.8)]   # the legs may be painted anew
            if t.shape[0] > shape[0] or t.shape[1] > shape[1]: continue
            both = sum(np.fft.irfft2(fb[c] * np.conj(np.fft.rfft2(t[..., c], shape)), shape) for c in range(4)); own = (t ** 2).sum()
            under = np.fft.irfft2(fb2 * np.conj(np.fft.rfft2((t[..., 3] > 0).astype(np.float32), shape)), shape)
            d = (own + under - 2 * both) / own; y, x = np.unravel_index(d.argmin(), d.shape)
            best = min(best, (float(d[y, x]), float(s), (x if x < w0 else x - 2 * w0) / f, (y if y < h0 else y - 2 * h0) / f))
        return best
    a = run(1 / 16, np.arange(0.6, 1.3, 0.02)); a = run(1 / 4, np.arange(a[1] - 0.03, a[1] + 0.031, 0.004)); a = run(1 / 2, np.arange(a[1] - 0.004, a[1] + 0.0041, 0.001))
    return a[0], round(a[1], 3), [round(float((HIPS[k] - a[2 + k]) / a[1]), 1) for k in (0, 1)]


def idle_jump(a, b):
    a, b = (np.asarray(Image.open(p).convert("RGBA").convert("RGBa").resize((384, 448), Image.BOX)).astype(float) for p in (a, b))
    return abs(a - b).max(2)[(a[..., 3] > 128) | (b[..., 3] > 128)].mean()


def hero(src, data):
    slug = data["hero"]; own = json.load(open(f"{HERE}/heroes.json", encoding="utf-8")).get(slug, {}); fixes = own.get("poses", {})
    pics = {p: f"{RAW}/{fixes[p]['picture']}" if "picture" in fixes.get(p, {}) else f"{src}/wide/pose-{p}.png" for p in HERO_ORDER}
    lost = [p for p in HERO_ORDER if (p in HERO_POSES or os.path.exists(pics[p])) and (p not in data["poses"] or not os.path.exists(pics[p]))]
    if lost: sys.exit(f"{slug}: no picture or no point for {', '.join(lost)}")
    for p in HERO_ORDER:
        if not os.path.exists(pics[p]): continue
        if Image.open(pics[p]).size != CANVAS: sys.exit(f"{slug} {p}: the canvas is not {CANVAS}")
        if data["poses"][p]["hips"] != HIPS: sys.exit(f"{slug} {p}: the hips are not at {HIPS}")
    jump = idle_jump(pics["base"], pics["idle-b"]) if os.path.exists(pics["idle-b"]) else 999
    idle = own.get("idleB", bool(jump <= IDLE_JUMP))
    if "hip" in own and "scale" in own: off, scale, hip = 0, own["scale"], own["hip"]
    else:
        off, scale, hip = measure(Image.open(f"{ASSETS}/Art/Cutscenes/{slug}/{slug}-figure.png"), Image.open(pics["base"]))
        scale, hip = own.get("scale", scale), own.get("hip", hip)
    dst, rows = f"{ROOT}/Poses/{slug}", []
    for p in HERO_ORDER:
        if not os.path.exists(pics[p]) or (p == "idle-b" and not idle): continue
        at, f = data["poses"][p], fixes.get(p, {}); half(pics[p], f"{dst}/{p}.png", f.get("loose"))
        rows.append({"pose": p, "head": xy(f.get("head", at["head"])), "tip": xy(f.get("tip", at["tip"])), "scale": f.get("scale", 1), "shift": f.get("shift", 0)})
    write(dst, {"canvas": xy(CANVAS), "hip": xy(hip), "scale": scale, "idleB": idle, "wideStrike": own.get("wideStrike", False), "smear": own.get("smear", "arc"), "poses": rows})
    print(f"{slug} -> {dst}: hips at {hip} of the old figure, scale {scale}, {'idle-b used' if idle else 'no idle-b'} (jump {jump:.0f}), {'strike2' if os.path.exists(pics['strike2']) else 'no strike2'}")
    if off > 0.2: print(f"  look at it: the old figure fits the base pose badly ({off:.2f}); set hip and scale in heroes.json")


def folder(name):
    src = f"{RAW}/anim-{name}"; path = f"{src}/anim-points.json"
    if not os.path.exists(path): sys.exit(f"{name}: no {path}")
    data = json.load(open(path, encoding="utf-8"))
    if "boss" in data: boss(src, data)
    else: hero(src, data)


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


if __name__ == "__main__":
    done = sorted(os.path.basename(os.path.dirname(f))[5:] for f in glob.glob(f"{RAW}/anim-*/anim-points.json"))
    missed = 0
    for t in sys.argv[1:] or [*done, "icons"]:
        try: icons() if t == "icons" else folder(t)
        except SystemExit as e: missed += 1; print("skipped:", e)   # one that is still being drawn must not stop the rest
    sys.exit(1 if missed else 0)
