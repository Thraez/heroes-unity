# UI art kit: names, sizes and use

Painted UI pieces for the fight screen (layout B) and the menus. The code draws every piece itself when the file is
missing, and uses the painted one when it exists at `Assets/Heroes/Resources/UI/<name>.png` (loaded with
`Resources.Load<Sprite>("UI/<name>")`). Stretchable pieces are 9-slice: the border in px is in this table and is
applied in code, so no import setting is needed. All PNG, transparent background, no text baked in, dark fantasy
style that fits the boss scenes: worn dark metal and stone, thin warm gold trim, no flat colour blocks.

| Name | Size px | 9-slice border | Use |
|---|---|---|---|
| `ui-ledge` | 1080 x 140 | none | Stone ledge along the top edge of the board; hero upper bodies rise from behind it |
| `ui-panel` | 256 x 256 | 48 | Dark panel with a gold rim: ability bar, trait box, menu panels |
| `ui-panel-ready` | 256 x 256 | 48 | Same panel with a green glowing rim: a hero is ready |
| `ui-bar-frame` | 256 x 64 | 24 | Frame for the boss hp bar and hero hp bars; the fill is drawn in code under it |
| `ui-pill` | 192 x 64 | 30 | Small rounded label: "Grove boss", "Boss 1 of 3" |
| `ui-button` | 256 x 96 | 36 | Main button, neutral grey-gold so code can tint it |
| `ui-bubble` | 256 x 112 | 40, tail at bottom centre | Speech bubble over a hero: "Strike in 2", "READY, TAP" |
| `ui-board-frame` | 256 x 256 | 56 | Frame round the gem board |
| `ui-cell` | 196 x 196 | none | One board cell background, subtle |
| `ui-segment` | 48 x 24 | none | One charge segment, white so code can tint it, with a soft bevel |
| `ui-ring-target` | 256 x 96 | none | Red warning ring on the ground under the hero the boss strikes next, seen in perspective |
| `ui-ring-ready` | 256 x 96 | none | Same ring in white-gold for a ready hero |
| `ui-star-daze` | 96 x 96 | none | One cartoon daze star, gold |
| `ui-spiral` | 96 x 96 | none | Daze meter icon: a gold spiral |
| `ui-rush-ring` | 256 x 256 | none | Gold countdown ring face for the Rush box; the sweep is drawn in code |
| `ui-plate-boss` | 1080 x 220 | none | Ornate top plate behind the boss name and hp bar, fading out downward |
| `ui-menu-bg` | 1080 x 2400 | none | Opaque background for the menus: a dim war-room or map table, dark enough for white text |
| `ui-card-frame` | 320 x 440 | 40 | Frame for a hero or boss card in the team and boss pick menus |
| `ui-star-result` | 128 x 128 | none | Result star, gold; an empty version is made in code by darkening |
| `icon-strike`, `icon-sweep`, `icon-frost`, `icon-slash`, `icon-silence`, `icon-drain`, `icon-mega` | 96 x 96 each | none | Boss attack icons for the next-attack line, white on transparent |
| `icon-spike`, `icon-eye`, `icon-lock`, `icon-shell`, `icon-ember` | 96 x 96 each | none | Boss board piece icons for the trait box, white on transparent |
