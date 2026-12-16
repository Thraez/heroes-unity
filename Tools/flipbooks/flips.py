"""The sheets and what they stand next to: name -> columns, frames, cell width, cell height, frames a second, loops, additive, the still painting it would replace, that painting's cells.
FxArt.cs holds the same numbers for the game (FlipbookTests checks the pictures against them)."""
FLIPS = {
    "fire-burst": (5, 25, 256, 256, 30, False, True, "ember-burst", 1),
    "fire-stream": (6, 24, 256, 256, 24, True, True, "ember-tongue", 4),
    "shadow-wisp": (6, 30, 256, 256, 18, True, True, "dusk-wisp", 4),
    "dust-puff": (6, 24, 256, 256, 30, False, False, "fx-dust", 4),
    "light-flash": (5, 20, 256, 256, 30, False, True, "sun-flare", 1),
    "leaf-swirl": (6, 30, 256, 256, 30, False, False, "grove-leaf", 4),
    "ice-shatter": (6, 24, 256, 256, 30, False, False, "rime-burst", 1),
    "water-wave": (6, 24, 256, 128, 20, True, False, "tide-wave", 1),
    # second batch: nothing stands behind these, so no still painting
    "water-burst": (6, 24, 256, 256, 40, False, False, None, 1),
    "lightning-strike": (5, 20, 256, 256, 30, False, True, None, 1),
    "slash-arc": (5, 20, 256, 256, 30, False, True, None, 1),
    "heal-bloom": (6, 30, 256, 256, 20, True, True, None, 1),
    "finisher": (4, 16, 384, 384, 18, False, False, None, 1),
    "shadow-burst": (6, 30, 256, 256, 30, False, False, None, 1),
    "root-burst": (6, 30, 256, 256, 30, False, False, None, 1),
    "portal-swirl": (4, 16, 384, 384, 14, True, True, None, 1),
    "frost-burst": (5, 25, 256, 256, 30, False, True, None, 1),
}
# a one-shot whose last frames are weak: the game fades it from the first frame named to the second
FADES = {"water-burst": (10, 17), "frost-burst": (7, 13)}
