#!/usr/bin/env python3
"""Check picked hero art and copy it into the Unity art inbox.

Picks file (JSON): {"pyra-flint": {"bust": "C:/Users/me/Downloads/<title>.png", "splash": "..."}, ...}
Slots: bust, splash, cutin, char, fx, bg, figure.
Passing files land in Assets/Heroes/Art/Inbox/ as slug.png (bust) or slug-slot.png; Editor/ArtInbox.cs routes them
to Art/Portraits/ or Art/Cutscenes/<slug>/ when Unity next imports. Use --out to copy somewhere else (for a test).
"""
import argparse
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
INBOX = REPO / "Assets" / "Heroes" / "Art" / "Inbox"
HERO_DATA = REPO / "Assets" / "Heroes" / "Data" / "Heroes"
TOL = 0.03

# slot -> (file suffix, aspect w/h, needs alpha). Matches the sizes asked for in docs/rare-heroes-chatgpt-messages.md
# and the slot names in Editor/ArtInbox.cs.
SLOTS = {
    "bust": ("", 1.0, True),
    "splash": ("-splash", 2 / 3, False),
    "cutin": ("-cutin", 3 / 2, False),
    "char": ("-char", 2 / 3, True),
    "fx": ("-fx", 2 / 3, True),
    "bg": ("-bg", 2 / 3, False),
    "figure": ("-figure", 2 / 3, True),
}

# Used only if the hero data folder cannot be read.
FALLBACK_SLUGS = (
    "pyra-flint", "vessa-coalheart", "brann-ashward",
    "pell-shoreling", "mirel-tidecall", "oska-deepfang",
    "moss-tender", "thorne-mossback", "lio-briarshot",
    "dawn-kestrel", "sola-brightstep", "garro-sunhammer", "orrin-stonevow",
    "vey-duskling", "wren-gloamweaver", "ione-duskward", "quill-marrow",
)


def hero_slugs():
    """The hero slugs, one per asset in Assets/Heroes/Data/Heroes (17 today)."""
    if HERO_DATA.is_dir():
        found = sorted(p.stem for p in HERO_DATA.glob("*.asset"))
        if found:
            return tuple(found)
    return FALLBACK_SLUGS


def plain(s):
    return s.replace("\u2019", "'").replace("\u2018", "'")


def resolve(path_str):
    """Find the source file, allowing curly apostrophes on either side (ChatGPT download titles use them)."""
    p = Path(path_str)
    if p.exists():
        return p
    norm = plain(path_str)
    if norm != path_str and Path(norm).exists():
        return Path(norm)
    parent = p.parent
    if parent.is_dir():
        want = plain(p.name)
        for f in parent.iterdir():
            if plain(f.name) == want:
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
    if im.format != "PNG":
        problems.append(f"is {im.format}, not PNG")
    w, h = im.size
    if abs(w / h - target) / target > TOL:
        problems.append(f"aspect {w}x{h} ({w / h:.3f}) is not within 3% of {target:.3f}")
    a = im.convert("RGBA").getchannel("A")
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
    ap.add_argument("--out", help=f"copy into this folder instead of {INBOX.relative_to(REPO)}")
    args = ap.parse_args()

    out = Path(args.out) if args.out else INBOX
    slugs = hero_slugs()
    with open(args.picks, encoding="utf-8") as f:
        picks = json.load(f)

    bad = 0
    copied = 0
    for slug, slots in picks.items():
        if slug not in slugs:
            print(f"{slug}: PROBLEM unknown hero slug (expected one of {', '.join(slugs)})")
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
                print(f"{name}: PROBLEM source not found: {path_str}")
                bad += 1
                continue
            problems = check(src, slot)
            if problems:
                print(f"{name}: PROBLEM " + "; ".join(problems))
                bad += 1
                continue
            if args.dry_run:
                print(f"{name}: OK (dry run)")
                continue
            out.mkdir(parents=True, exist_ok=True)
            dest = out / name
            shutil.copyfile(src, dest)
            copied += 1
            try:
                shown = dest.relative_to(REPO)
            except ValueError:
                shown = dest
            print(f"{name}: OK copied to {shown}")
    print(f"{copied} copied, {bad} problem(s)")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
