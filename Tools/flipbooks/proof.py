"""Proof of the sheets that replace no still painting: python proof.py out-folder. Writes batch2.mp4 and batch2-sheet.png (needs ffmpeg).

Each sheet plays three times on the dark backdrop, about as wide as the fight would draw it (the canvas is 1080 px wide), read
from the finished PNG and crossed over between frames as the game does. Grey sheets are shown in a tint."""
import os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from kit import VFX
from flips import FLIPS
from look import BG
FPS, S = 30, 1000
TINT = {"lightning-strike": (.62, .82, 1), "slash-arc": (1, .84, .5), "heal-bloom": (.5, 1, .56), "portal-swirl": (.95, .42, .72)}
WIDE = {"finisher": 820, "portal-swirl": 760}   # the rest 480
big, small = ImageFont.load_default(34), ImageFont.load_default(16); bg = np.array(BG, np.float32) / 255


def layers(name):
    cols, n, w, h, fps, loop, add, old, oc = FLIPS[name]; im = np.asarray(Image.open(f"{VFX}/flip-{name}.png").convert("RGBA")).astype(np.float32) / 255; out = []
    for i in range(n):
        c = im[i // cols * h:(i // cols + 1) * h, i % cols * w:(i % cols + 1) * w]; rgb = c[..., :3] * c[..., 3:] * np.array(TINT.get(name, (1, 1, 1)), np.float32)
        out.append(np.concatenate([rgb, np.zeros_like(c[..., 3:]) if add else c[..., 3:]], -1))
    return out


def lay(p, to):
    if p.shape[0] != to: p = np.stack([np.asarray(Image.fromarray(p[..., k]).resize((to, to), Image.BILINEAR)) for k in range(4)], -1)
    return (np.clip(bg * (1 - p[..., 3:]) + p[..., :3], 0, 1) * 255).astype(np.uint8)


def main(out):
    os.makedirs(out, exist_ok=True); rows = []
    ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{S}x{S}", "-r", str(FPS), "-i", "-", "-pix_fmt", "yuv420p", "-crf", "17", os.path.join(out, "batch2.mp4")], stdin=subprocess.PIPE)
    for name in [k for k, v in FLIPS.items() if v[7] is None]:
        cols, n, w, h, fps, loop, add, _, _ = FLIPS[name]; fr = layers(name); life = n / fps; rest = 0 if loop else .3; wide = WIDE.get(name, 480)
        for i in range(round((3 * (life + rest) + (.3 if loop else 0)) * FPS)):
            t = i / FPS; age = t % (life + rest); page = Image.new("RGB", (S, S), BG)
            if age < life and t < 3 * (life + rest):
                q = age * fps; a = min(n - 1, int(q)); b = (a + 1) % n if loop else min(n - 1, a + 1); m = q - int(q); page.paste(Image.fromarray(lay(fr[a] * (1 - m) + fr[b] * m, wide)), ((S - wide) // 2, 60 + (S - 60 - wide) // 2))
            ImageDraw.Draw(page).text((24, 18), name + ("  (grey, tinted here)" if name in TINT else ""), fill=(255, 226, 150), font=big); ff.stdin.write(page.tobytes())
        row = Image.new("RGB", (8 * 224, 224 + 26), BG); d = ImageDraw.Draw(row); kb = os.path.getsize(f"{VFX}/flip-{name}.png") // 1024
        d.text((8, 5), f"{name}   {n} frames of {w} x {h}, {fps} a second{', loops' if loop else ''}, {kb} KB{', grey, tinted here' if name in TINT else ''}", fill=(255, 226, 150), font=small)
        for k in range(8): row.paste(Image.fromarray(lay(fr[round(k * (n - 1) / (8 if not loop else 7))], w)).resize((224, 224), Image.LANCZOS), (k * 224, 26))
        rows.append(row)
    ff.stdin.close()
    if ff.wait(): sys.exit("ffmpeg failed")
    sheet = Image.new("RGB", (rows[0].width, sum(r.height for r in rows)), BG); y = 0
    for r in rows: sheet.paste(r, (0, y)); y += r.height
    sheet.save(os.path.join(out, "batch2-sheet.png"))


if __name__ == "__main__":
    main(sys.argv[1])
