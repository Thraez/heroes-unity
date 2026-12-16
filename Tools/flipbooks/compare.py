"""Proof pictures: python compare.py out-folder. Writes contact-sheet.png and compare.mp4 (needs ffmpeg).

Left is the still painting, moved the way effects move one today (it swells, turns a little and fades); right is the flipbook."""
import os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from kit import paint, sample, grid, turn, stamp, premul, VFX
from flips import FLIPS
from look import cells, BG
FPS, S = 30, 520
font = ImageFont.load_default(26); small = ImageFont.load_default(16)


OLD_ADD = {"ember-burst", "ember-tongue", "dusk-wisp", "sun-flare", "rime-burst"}   # as FxArt.Additive has them


def still(name, parts, add, age, life, loop, tall):
    f = np.ones((S, S, 4), np.float32) * np.array([*(c / 255 for c in BG), 1], np.float32)
    add = name in OLD_ADD
    art = paint(name, 0 if parts > 1 else None, parts); h, w = art.shape[:2]; p = age / life % 1 if loop else min(1, age / life)
    k = (.92 + .08 * np.sin(p * 6.283)) if loop else .6 + .4 * (1 - (1 - p) ** 3); a = 1 if loop else 1 - p * p
    size = S / 2 * k * .95; sx, sy = (size, size * h / w) if w >= h else (size * w / h, size)
    if add: art = art.copy(); art[..., 3] = 0; art[..., :3] *= paint(name, 0 if parts > 1 else None, parts)[..., 3:]
    else: art = premul(art)
    stamp(f, art.astype(np.float32), S / 2, S / 2, turn((4 * np.sin(p * 6.283)) if loop else 12 * p, sx, sy), alpha=a)
    return Image.fromarray((np.clip(f[..., :3], 0, 1) * 255).astype(np.uint8))


def main(out):
    os.makedirs(out, exist_ok=True)
    cmd = ["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{S * 2 + 40}x{S + 60}", "-r", str(FPS), "-i", "-", "-pix_fmt", "yuv420p", "-crf", "16", os.path.join(out, "compare.mp4")]
    ff = subprocess.Popen(cmd, stdin=subprocess.PIPE); rows = []
    for name, (cols, n, w, h, fps, loop, add, old, parts) in FLIPS.items():
        if old is None: continue      # nothing to stand next to: proof.py shows those
        fr = cells(name); life = n / fps; plays = max(3, round(2.6 / life)); rest = 0 if loop else .25
        for i in range(int(plays * (life + rest) * FPS)):
            t = i / FPS; age = t if loop else t % (life + rest); page = Image.new("RGB", (S * 2 + 40, S + 60), BG); d = ImageDraw.Draw(page)
            if loop or age < life:
                page.paste(still(old, parts, add, age, life, loop, h == w), (0, 60))
                # neighbours cross over as they do in the game
                q = age * fps; a = int(q) % n if loop else min(n - 1, int(q)); b = (a + 1) % n if loop else min(n - 1, a + 1); m = q - int(q)
                A, B = np.asarray(fr[a]).astype(np.float32), np.asarray(fr[b]).astype(np.float32); pic = Image.fromarray((A * (1 - m) + B * m).astype(np.uint8)).resize((S, S * h // w), Image.BICUBIC)
                page.paste(pic, (S + 40, 60 + (S - pic.height) // 2))
            d.text((12, 14), "still: " + old, fill=(170, 176, 196), font=font); d.text((S + 52, 14), "flipbook: " + name, fill=(255, 226, 150), font=font)
            ff.stdin.write(page.tobytes())
        pick = [fr[round(k * (n - 1) / 9)] for k in range(10)]; th = 180 * h // w; row = Image.new("RGB", (190 + 11 * 184, max(th, 100) + 24), BG); d = ImageDraw.Draw(row)
        sz = os.path.getsize(f"{VFX}/flip-{name}.png") // 1024; d.text((8, 4), f"{name}   {n} frames of {w} x {h}, {fps} a second{', loops' if loop else ''}, {sz} KB", fill=(255, 226, 150), font=small)
        s = still(old, parts, add, 0 if loop else life * .45, life, loop, True).resize((180, 180)); row.paste(s.crop((0, (180 - row.height + 24) // 2, 180, (180 + row.height - 24) // 2)), (0, 24))
        for k, f in enumerate(pick): row.paste(f.resize((180, th), Image.LANCZOS), (196 + k * 184, 24))
        rows.append(row)
    ff.stdin.close(); ff.wait()
    sheet = Image.new("RGB", (rows[0].width, sum(r.height for r in rows)), BG); y = 0
    for r in rows: sheet.paste(r, (0, y)); y += r.height
    sheet.save(os.path.join(out, "contact-sheet.png"))


if __name__ == "__main__":
    main(sys.argv[1])
