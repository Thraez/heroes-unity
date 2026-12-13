#!/usr/bin/env python3
"""Copy picked boss art into Assets/Heroes/Art/Bosses/<slug>/ and check each file.

Picks file (JSON): {"hollow-colossus": {"splash": "C:/Users/me/Downloads/<title>.png", ...}}
Slots: bust, splash, cutin, figure, fx, bg, break.
"""
import argparse
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
OUT = REPO / "Assets" / "Heroes" / "Art" / "Bosses"
TOL = 0.03

# slot -> (file suffix, aspect w/h, needs alpha)
SLOTS = {
    "bust": ("", 1.0, True),
    "splash": ("-splash", 2 / 3, False),
    "cutin": ("-cutin", 3 / 2, False),
    "figure": ("-figure", 2 / 3, True),
    "fx": ("-fx", 2 / 3, True),
    "bg": ("-bg", 2 / 3, False),
    "break": ("-break", 2 / 3, True),
}
SLUGS = ("hollow-colossus", "rime-warden", "veil-tyrant", "cinder-swarm")


def resolve(path_str):
    p = Path(path_str)
    if p.exists():
        return p
    norm = path_str.replace("\u2019", "'").replace("\u2018", "'")
    if norm != path_str and Path(norm).exists():
        return Path(norm)
    # the file on disk may have the curly form while the JSON has the plain one
    parent = p.parent
    if parent.is_dir():
        want = p.name.replace("\u2019", "'").replace("\u2018", "'")
        for f in parent.iterdir():
            if f.name.replace("\u2019", "'").replace("\u2018", "'") == want:
                return f
    return None


def check(src, slot):
    """Return a list of problems (empty if OK)."""
    _, target, needs_alpha = SLOTS[slot]
    problems = []
    try:
        im = Image.open(src)
        im.load()
    except Exception as e:  # noqa: BLE001
        return [f"cannot open image ({e})"]
    w, h = im.size
    if abs(w / h - target) / target > TOL:
        problems.append(f"aspect {w}x{h} ({w / h:.3f}) is not within 3% of {target:.3f}")
    rgba = im.convert("RGBA")
    a = rgba.getchannel("A")
    if needs_alpha:
        corners = [a.getpixel(c) for c in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1))]
        if any(v != 0 for v in corners):
            problems.append(f"corners are not fully transparent (alpha {corners})")
    else:
        lo = a.getextrema()[0]
        if lo != 255:
            problems.append(f"has transparency (min alpha {lo}) but this slot must be opaque")
    return problems


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("picks", help="JSON file mapping slug -> slot -> source PNG path")
    ap.add_argument("--dry-run", action="store_true", help="check only, copy nothing")
    args = ap.parse_args()

    with open(args.picks, encoding="utf-8") as f:
        picks = json.load(f)

    bad = 0
    for slug, slots in picks.items():
        if slug not in SLUGS:
            print(f"{slug}: PROBLEM unknown boss slug (expected one of {', '.join(SLUGS)})")
            bad += 1
            continue
        for slot, path_str in slots.items():
            if slot not in SLOTS:
                print(f"{slug} [{slot}]: PROBLEM unknown slot (expected one of {', '.join(SLOTS)})")
                bad += 1
                continue
            name = f"{slug}{SLOTS[slot][0]}.png"
            src = resolve(path_str)
            if src is None:
                print(f"{slug}/{name}: PROBLEM source not found: {path_str}")
                bad += 1
                continue
            problems = check(src, slot)
            if problems:
                print(f"{slug}/{name}: PROBLEM " + "; ".join(problems))
                bad += 1
                continue
            if args.dry_run:
                print(f"{slug}/{name}: OK (dry run)")
            else:
                dest = OUT / slug / name
                dest.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(src, dest)
                print(f"{slug}/{name}: OK copied to {dest.relative_to(REPO)}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
