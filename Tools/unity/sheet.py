"""Contact sheet of a clip: python Tools/unity/sheet.py CLIP_DIR OUT.png [first] [last] [step] [across] [height]"""
import sys, glob, os
from PIL import Image, ImageDraw
d, out = sys.argv[1:3]; a = [int(x) for x in sys.argv[3:]]; first, last, step, across, high = (a + [0, 10**6, 3, 10, 420][len(a):])
fs = [f for f in sorted(glob.glob(os.path.join(d, "*.png"))) if first <= int(os.path.basename(f)[:-4]) <= last][::step]
ims = [Image.open(f).convert("RGB") for f in fs]; w = round(ims[0].width * high / ims[0].height)
s = Image.new("RGB", (w * across, high * -(-len(ims) // across)))
for i, (f, im) in enumerate(zip(fs, ims)):
    im = im.resize((w, high)); ImageDraw.Draw(im).text((6, 6), os.path.basename(f)[:-4], fill="white", stroke_width=2, stroke_fill="black"); s.paste(im, (i % across * w, i // across * high))
s.save(out); print(out, s.size, len(ims))
