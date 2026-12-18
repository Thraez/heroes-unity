"""Game copies of the Blender effect sheets (heroes-art-raw/vfx-2, made from docs/chatgpt-effects-1.md).

The raw sheets are 5 x 5 cells of 384 px, 3.5 MB each on a phone, and a fight has 28 MB for all its sheets
(FlipLoaderTests). So each game copy keeps only what shows where it is drawn: the cell is cut round the picture (always
round the cell's middle, so the point the game puts on a target stays put), the empty tail is dropped, a sheet drawn small
is scaled down, and a board sheet that plays in 0.3 s keeps every second frame (the game blends between frames).
The raw files are never changed.

    python pack_vfx2.py [raw folder] [out folder] [names: only these]
"""
import os, sys
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.expanduser("~"), "Documents", "heroes-art-raw", "vfx-2")
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(HERE, "..", "..", "Assets", "Heroes", "Resources", "VFX")
RAW_COLS, RAW_CELL = 5, 384

# name: cut width, cut height (round the middle of the 384 cell), cell width and height in the game copy, first frame,
# step, columns, rows, and where the cut starts from the top when it is not round the middle. Frames taken: first, first + step, ... columns * rows of them. FxArt.flips holds the same grid.
PACK = {
    # board: drawn 260 to 400 wide for 0.3 s
    "chain-1": (176, 176, 176, 176, 0, 1, 4, 2),     # visible to frame 7
    "chain-2": (256, 256, 200, 200, 0, 2, 4, 2),     # visible to frame 12
    "chain-3": (324, 324, 224, 224, 0, 2, 5, 2),     # visible to frame 16
    # a flat shock ring round a slam, drawn up to about 700 wide
    "ring": (336, 136, 336, 136, 0, 1, 4, 4),         # visible to frame 14
    # round smoke, drawn 300 to 400
    "smoke": (384, 384, 192, 192, 0, 1, 5, 4),        # visible to frame 19
    # a hero's cast on the boss, drawn 420 to 600
    "cast-fire": (384, 384, 288, 288, 0, 1, 5, 4),    # visible to frame 19
    "cast-shadow": (384, 384, 288, 288, 0, 1, 5, 4),  # visible to frame 21: the game fades the last frames
    "cast-leaf": (384, 384, 288, 288, 0, 1, 5, 4),    # visible to frame 20: the same
    "cast-light": (384, 384, 288, 288, 0, 1, 5, 4),   # visible to frame 18
    # water fills only a band: cut from y 37, so the cell's old middle sits 0.375 up the new cell (Mirel's foot)
    "cast-water": (384, 248, 288, 186, 0, 1, 5, 4, 37),   # visible to frame 17
    # the charge that snaps in on a boss's big attack, drawn up to about 600 wide behind the boss
    "gather": (344, 344, 256, 256, 0, 1, 6, 4),       # visible to frame 23
    # round 2 (docs/chatgpt-effects-2.md), raw cells of 256 (RAW_GRID)
    # glass breaking over a hero card, drawn about 300 wide: every second frame, as the board sheets
    "shield-break": (232, 232, 160, 160, 0, 2, 4, 3),  # visible to frame 22
    # the stars circling a dazed boss's head: only the band the tilted ring fills
    "daze": (224, 138, 208, 128, 0, 1, 4, 4),          # a loop of all 16 frames
    # round 3: the mega break over the boss, drawn about 700 wide. The shell cracks on raw frames 0 to 5 (4 and 5 hold), bursts
    # on 6 and 7, the shards are gone by 13 and a glow fades out to 22. From frame 2, so the burst follows the hit sooner
    "counter-break": (344, 344, 256, 256, 2, 1, 5, 4),  # frames 2 to 21
    # ribbons rising in the outer thirds over a healed hero's card; cut from y 12 to keep their full climb
    "heal-rise": (224, 232, 168, 174, 0, 2, 3, 4, 12),  # every second frame, visible to frame 21
    # a ball of energy with two tilted rings: only the band they fill
    "orb": (224, 160, 180, 128, 0, 1, 4, 4),           # a loop of all 16 frames
}
# raw grid (columns, cell) of the sheets not made as 5 x 5 of 384
RAW_GRID = {"shield-break": (5, 256), "daze": (4, 256), "heal-rise": (5, 256), "orb": (4, 256)}
# small loops of 4 x 4 cells of 128 for particles: copied as they are
AS_IS = ["tumble-shard", "tumble-rock", "tumble-leaf"]


def pack(name):
    cw, ch, ow, oh, first, step, cols, rows = PACK[name][:8]
    raw_cols, raw_cell = RAW_GRID.get(name, (RAW_COLS, RAW_CELL))
    src = Image.open(os.path.join(RAW, name + ".png"))
    mode = src.mode
    out = Image.new(mode, (cols * ow, rows * oh), (0, 0, 0) if mode == "RGB" else (0, 0, 0, 0))
    x0, y0 = (raw_cell - cw) // 2, PACK[name][8] if len(PACK[name]) > 8 else (raw_cell - ch) // 2
    for i in range(cols * rows):
        f = first + i * step
        r, q = divmod(f, raw_cols)
        cell = src.crop((q * raw_cell + x0, r * raw_cell + y0, q * raw_cell + x0 + cw, r * raw_cell + y0 + ch))
        if (ow, oh) != (cw, ch): cell = cell.resize((ow, oh), Image.LANCZOS)
        out.paste(cell, ((i % cols) * ow, (i // cols) * oh))
    assert max(out.size) <= 1536 and out.size[0] % 4 == 0 and out.size[1] % 4 == 0, name
    out.save(os.path.join(OUT, "flip-" + name + ".png"), optimize=True)
    print("flip-%s %dx%d, %d frames, %.2f MB" % (name, out.size[0], out.size[1], cols * rows, out.size[0] * out.size[1] / 1048576))


if __name__ == "__main__":
    only = sys.argv[3:]
    for n in PACK:
        if not only or n in only: pack(n)
    for n in (AS_IS if not only else []):
        Image.open(os.path.join(RAW, n + ".png")).save(os.path.join(OUT, "flip-" + n + ".png"), optimize=True)
        print("flip-%s as it is" % n)
