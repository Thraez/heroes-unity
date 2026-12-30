# Art inventory: approved Heroes art and how it lands in Unity

Source: `lane-game-vfx/art` (read only). Checked 2026-12-13 with PIL and MD5. "In Unity" means a byte-identical PNG exists under `heroes-unity/Assets`. Corners = alpha of the four corners.

Only two heroes have painted art: Vessa Coalheart (Ember) and Thorne Mossback (Grove). Slots follow `docs/chatgpt-messages.md`: bust = card portrait, splash, cutin = ultimate banner, char = cutscene pose layer, fx = cutscene effect layer, bg = cutscene background, figure = full body for the game.

## Named files (the approved picks), 14 files

| File | Size | Transparent corners | Slot | In Unity |
|---|---|---|---|---|
| vessa-coalheart.png | 1254x1254 | yes | Vessa bust | Art/Portraits/ |
| vessa-coalheart-splash.png | 1024x1536 | no | splash | Art/Cutscenes/vessa-coalheart/ |
| vessa-coalheart-cutin.png | 1536x1024 | no | cutin | same |
| vessa-coalheart-char.png | 1024x1536 | yes | char | same |
| vessa-coalheart-fx.png | 1024x1536 | yes (one corner has alpha 167, a soft edge) | fx | same |
| vessa-coalheart-bg.png | 1024x1536 | no | bg | same |
| vessa-coalheart-figure.png | 1024x1536 | yes | figure | same |
| thorne-mossback.png | 1254x1254 | yes | Thorne bust | Art/Portraits/ |
| thorne-mossback-splash.png | 1024x1536 | no | splash | Art/Cutscenes/thorne-mossback/ |
| thorne-mossback-cutin.png | 1536x1024 | no | cutin | same |
| thorne-mossback-char.png | 1024x1536 | yes | char | same |
| thorne-mossback-fx.png | 1024x1536 | mostly opaque corners (alpha 0/242/250/246): a ring that fills the frame | fx | same |
| thorne-mossback-bg.png | 1024x1536 | no | bg | same |
| thorne-mossback-figure.png | 1024x1536 | yes | figure | same |

All 14 are already in Unity as exact copies (hashes match), put there by the ArtImport step.

## Raw ChatGPT downloads (long titles), 25 files

PICKED means byte-identical to a named file. The rest are unpicked variants and are not in Unity. Slot guesses for unpicked files are mine, from size and title, not from a record.

| Raw file | Size | Corners | Verdict |
|---|---|---|---|
| Vessa Coalheart, Ember Furnace Keeper.png | 1254x1254 | transparent | PICKED = vessa-coalheart.png |
| Vessa Coalheart's blazing forge swing.png | 1024x1536 | opaque | PICKED = vessa splash |
| Coalheart's White-Hot Gaze.png | 1536x1024 | opaque | PICKED = vessa cutin |
| Lunging Vessa with open tongs.png | 1024x1536 | transparent | PICKED = vessa char |
| Colossal diagonal fireburst overlay.png | 1024x1536 | transparent | PICKED = vessa fx |
| Emberlit Ancient Kiln Hall.png | 1024x1536 | opaque | PICKED = vessa bg |
| Vessa by the White-Hot Kiln.png | 1024x1536 | transparent | PICKED = vessa figure |
| Vessa Coalheart, Keeper of the Kiln.png | 1024x1536 | transparent | unpicked figure variant |
| Vessa with Tongs and Embers.png | 1024x1536 | transparent | unpicked figure variant |
| Vessa's White-Hot Forge Lunge.png | 1024x1536 | transparent | unpicked char variant |
| Lunging Vessa with giant tongs.png | 1024x1536 | transparent | unpicked char variant |
| Isolated diagonal flame blast.png | 1024x1536 | transparent | unpicked fx variant |
| Thorne Mossback, mossbound forest guardian.png | 1254x1254 | transparent | PICKED = thorne bust |
| Thorne Mossback's Glowing Bark Shield.png | 1024x1536 | opaque | PICKED = thorne splash |
| Thorne Mossback's Blazing Lime Gaze.png | 1536x1024 | opaque | PICKED = thorne cutin |
| Thorne Mossback's gate-splitting forearm slam.png | 1024x1536 | transparent | PICKED = thorne char |
| Luminous moss-bark shield ring.png | 1024x1536 | near opaque | PICKED = thorne fx |
| Mosslit Night Forest Clearing.png | 1024x1536 | opaque | PICKED = thorne bg |
| Thorne Mossback, Mossbound Gate Guardian.png | 1024x1536 | transparent | PICKED = thorne figure |
| Thorne Mossback, Gentle Grove Colossus.png | 1254x1254 | transparent | unpicked bust variant (same bytes as grade/chatgpt/thorne-mossback-bust-b.png) |
| Thorne Mossback, Guardian of the Closed Gate.png | 1024x1536 | transparent | unpicked figure variant |
| Thorne Mossback, Mossbound Guardian.png | 1024x1536 | transparent | unpicked figure variant |
| Thorne Mossback's Glowing Gatebreaker Pose.png | 1024x1536 | transparent | unpicked char variant |
| Crouching Thorn with Glowing Green Fissures.png | 1024x1536 | transparent | unpicked char variant |
| Luminous Mosswood Shield Ring.png | 1024x1536 | transparent | unpicked fx variant |

## art/web: 10 PNG (plus 6 JPG), downscaled copies for the HTML game

Palette PNGs, not for Unity; use the full-size files.
- 600x900, transparent corners: thorne-mossback-char, -figure, -fx; vessa-coalheart-char, -figure, -fx (thorne fx is near opaque, vessa fx soft).
- 900x900, transparent: thorne-mossback.png, vessa-coalheart.png (busts).
- JPG for bg, cutin and splash of each hero (not PNG, not listed individually).

## art/grade: 7 PNG (plus about 25 JPG and manifests), model comparison tests

Not approved art. Do not import.
- grade/chatgpt/thorne-mossback-bust-b.png, 1254x1254, transparent: same bytes as the unpicked "Gentle Grove Colossus" bust.
- grade/qwen/thorne-mossback-char-1001.png and vessa-coalheart-char-1001.png, 701x1024, transparent.
- grade/zimage/thorne-mossback-char-1001.png and vessa-coalheart-char-1001.png, 701x1024, transparent.
- grade/zimage/thorne-mossback-fx-1001.png and vessa-coalheart-fx-1001.png, 1024x1024, transparent.
- grade/3d-examples and the other JPGs: renders and test outputs, not game slots.

Totals: 14 named + 25 raw + 10 web + 7 grade = 56 PNG, all listed.

## Gem shape art

Gems are code-drawn in `heroes.html`, no image files. `shape(k, x, y, r)` fills a path on a rounded tile tinted by the element colour (`COLS`). `GEM_SHAPES_V2 = true` swaps three of the five for new outlines.

| Colour | Hex | Shape now |
|---|---|---|
| Ember (0) | #ff6a4a | upright triangle |
| Tide (1) | #4aa8ff | V2: a drop, point up, round belly (old: circle) |
| Grove (2) | #5ad36c | V2: a square leaning 10 degrees (old: diamond) |
| Sun (3) | #ffd24a | 8-point star, four long points and four short |
| Dusk (4) | #b67bff | V2: hexagon with its right side bitten into a crescent (old: plain hexagon) |

Specials: a blast gem (line of 4) gets a white cross through the gem and a thick white tile border. A prism (line of 5) gets a pulsing white glow, a white border and a small white copy of its own shape at the core. Ice is a pale blue translucent cover with a crack and the thaw count in the corner. Pieces drawn over a gem: spike (red zigzag frame and fuse badge), shell (sand frame, rivets, x1/x2), eye (purple almond), lock (gold padlock).

`art-direction.md` section 4 plans painted gems (faceted stones, inner marks: flame, curl, two-leaf seed, ring, crescent over a dot; lantern seam; clear-crystal prism with five sigils). None of it exists as art. For Unity, draw one neutral sprite per colour plus overlay sprites for blast cross, prism core, ice and the four pieces, and tint in code from the `COLS` hexes.

## Recommended import layout

One drop folder: `Assets/Heroes/Art/Inbox/`. Drop PNGs flat, named `slug-slot.png`.
- slug = lowercase hyphenated name (`vessa-coalheart`). Hero slots: bust, splash, cutin, char, fx, bg, figure. Boss slots: bg, figure, broken, cutin, fx.
- Today the bust is the bare `slug.png`. I suggest `slug-bust.png` and having the importer map it, so the rule has no exception.
- The importer moves each file to `Cutscenes/<slug>/`, `Portraits/` or `Bosses/<slug>/`, sets import settings, and rejects names that do not match.
- Keep raw variants outside Assets (they are 2 to 3 MB each).
- Gems: `Art/Gems/gem-<ember|tide|grove|sun|dusk>.png` and `gem-overlay-<blast|prism|ice|spike|shell|eye|lock>.png`, neutral colour so code tints them.

Import settings (ArtImport.Setup today uses Sprite, Single, no mips, max 2048, CompressedHQ for all). For phone:

| Slot | Type | Alpha | Max size |
|---|---|---|---|
| bust | Sprite, Single, no mips | alpha is transparency | 1024 (card thumb) |
| char, figure, fx | Sprite, Single, no mips | alpha is transparency, no premultiply on fx | 1024 |
| bg, splash | Sprite, Single, no mips | off, source None | 1536 (native 1024x1536) |
| cutin | Sprite, Single, no mips | off | 1536 |
| gems, overlays | Sprite, Single, no mips | alpha is transparency | 256 |

Compression: CompressedHQ is fine in the editor. Android has its own packing and sizes by kind, set in `ArtPostprocessor.Android`; see `docs/app-size.md`. The 2048 cap in code never bites, since nothing here is above 1536.

Open point: thorne-mossback-fx has near-opaque corners, so check how it layers before relying on its alpha.
