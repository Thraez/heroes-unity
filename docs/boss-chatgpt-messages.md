# ChatGPT messages for boss art (splash style)

Every message to send to ChatGPT image generation for the four Heroes bosses, in full and in order. One chat per
boss, seven messages each. The look is premium anime-style mobile game boss art: painterly cel shading, rim light,
bloom, light rays, floating particles. Prompts describe style traits only and never name another game.

How to run it:
- One chat per boss. Send the messages in order and wait for each image.
- Message 1 makes the boss panel bust. Regenerate until you love one; that bust is the reference for everything after it.
- If an image drifts (shape, colours, a missing part, a black background instead of transparent), send the matching
  fix message at the end of the chats.
- ChatGPT usually gives two images per prompt. Keep both until you have picked (see "Pick variants").
- Save each approved image as PNG into `Assets/Heroes/Art/Bosses/<slug>/` with the name shown. Or let the copy
  script do it (see "Copy the picks").

Slots, the same seven per boss:

| Slot | File | Shape | Background |
|---|---|---|---|
| bust | `<slug>.png` | square 1:1 | transparent (RGBA) |
| splash | `<slug>-splash.png` | portrait 2:3 | opaque |
| cutin | `<slug>-cutin.png` | landscape 3:2 | opaque |
| figure | `<slug>-figure.png` | portrait 2:3 | transparent (RGBA) |
| fx | `<slug>-fx.png` | portrait 2:3 | transparent (RGBA) |
| bg | `<slug>-bg.png` | portrait 2:3 | opaque |
| break | `<slug>-break.png` | portrait 2:3 | transparent (RGBA) |

## Chat 1: The Hollow Colossus (Grove, `hollow-colossus`)

### Message 1: setup and boss panel bust (save as `hollow-colossus.png`)

```text
I'm making original boss art for my own mobile game. Every image in this chat is the same boss, so keep its design, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style mobile game boss splash art at top-tier key visual quality. High-end painterly anime rendering: clean thin dark lineart in the boss's outline colour, soft cel shading layered with painterly gradients, rich surface texture, finely rendered detail. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles, shallow depth of field with soft out-of-focus particles in the foreground. A sense of motion in the particles and loose pieces. Rich saturated colour in a clear palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

BOSS: The Hollow Colossus, a huge, ancient, wronged forest given a body. Its body is one enormous hollow trunk of dead grey-brown bark, split open down the front so you can see into the hollow, which glows with rot violet light (#c25bff). The top of the trunk ends in a splintered crown of broken wood, with no head and no face. It has one huge, oversized bark arm ending in a gnarled root hand with long splinter fingers, and the other arm is a short broken stump. Moss (#8fd45e) grows thickly over its shoulders, arm and cracks, and leaves fall from the hollow. Where a face would be there is a single glowing knot in the bark that works as one eye: a violet-white core (#c25bff) ringed in bark. Forest-green outline (#173a20). Colours: dead bark brown and grey, moss green #8fd45e, rot violet #c25bff (only inside the hollow and in the eye), forest green #173a20. Mood: slow, heavy, old, an old forest that remembers who hurt it. Shape language: hollow cylinders and splinters. Must stay consistent in every image: hollow trunk body, splintered crown, one huge bark arm, no head, one glowing knot eye, violet only inside the hollow and the eye.

IMAGE 1: Square image. Boss panel portrait, a bust: the trunk's splintered crown at the top and the single glowing knot eye in the upper third, the hollow glowing violet below it, the huge bark arm rising along one side, moss on the shoulder and falling leaves. Viewed from the front with a slight three-quarter turn. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only the boss.
```

### Message 2: splash art (save as `hollow-colossus-splash.png`)

```text
Same boss as the bust you just made, keep its design and colours exactly. Tall 2:3 portrait image. Full splash art, the big reveal image: a heroic low-angle shot of the colossus rising out of a night forest, its huge bark arm raised high and splintering, the knot eye blazing violet, violet light pouring out of the split hollow, moss glowing as it burns, leaves and splinters swirling upward. Behind it colossal dead trees and a mist-filled glade, shafts of moss-green light falling through a broken canopy. Strong diagonal composition, the boss sharp and lit by its own glow. Opaque, fills the frame edge to edge.
```

### Message 3: mega attack cut-in (save as `hollow-colossus-cutin.png`)

```text
Same boss, keep its design exactly. Wide 3:2 landscape image. Mega attack cut-in: an extreme close-up of the knot eye and the bark around it, the instant before the Hollow Crush. The eye swivels toward the viewer and blazes violet-white with cracked bark radiating from it, moss smouldering at the edges, splinters and leaves flying across the frame. Half the image lit violet from within, the other half in deep green shadow. Painted speed streaks in moss green and violet sweep across a dark blurred forest. High-energy, dramatic, anime cut-in style. Opaque, fills the frame edge to edge.
```

### Message 4: full figure, neutral idle (save as `hollow-colossus-figure.png`)

```text
Same boss, keep everything identical. Tall 2:3 portrait image. Full body figure for the game, standing in a neutral idle stance, feet of the trunk rooted wide, the huge arm hanging low with its knuckles near the ground, the stump arm at its side, the hollow glowing faintly violet, the knot eye open and watching, leaves drifting from the crown. Whole figure in frame with margin, the roots at its base visible. Transparent background, no floor, no cast shadow, only the boss.
```

### Message 5: signature attack effect (save as `hollow-colossus-fx.png`)

```text
Match this chat's colours, but do not draw the boss itself. Tall 2:3 portrait image. Effect layer only, no bodies and no characters: the Hollow Crush, its signature attack: a colossal bark fist and arm slamming down from the top of the image, a shockwave ring of splintered wood and moss rippling out from the impact, big bark splinters and torn roots thrown toward the viewer, burning moss, violet rot light cracking up through the ground, painted speed streaks in moss green and violet, bloom and light rays. The centre left fairly clear. Transparent background.
```

### Message 6: arena background (save as `hollow-colossus-bg.png`)

```text
Match this chat's colours, but do not draw the boss. Tall 2:3 portrait image. Background only, no characters and no creatures: a dead forest arena at dusk, a ring of enormous hollow dead trunks and tangled roots, a floor of moss and broken bark, drifting leaves and spores, shafts of moss-green light through a broken canopy, a faint violet glow deep in one hollow trunk far away. Mostly dark, lit by moss green and a little violet. Low detail in the centre where the boss will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the boss art. Opaque, fills the frame edge to edge.
```

### Message 7: staggered pose (save as `hollow-colossus-break.png`)

```text
Same boss, keep its design and colours exactly. Tall 2:3 portrait image. Staggered pose for when its mega attack is broken: staggered and broken: the huge bark arm has snapped and hangs by a few roots, the trunk is cracked wide open and leaking violet light, the crown is shattered, the body sagging forward onto its stump arm, the knot eye half closed and flickering, splinters and moss falling, a few leaves drifting. Whole figure in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

## Chat 2: The Rime Warden (Tide, `rime-warden`)

### Message 1: setup and boss panel bust (save as `rime-warden.png`)

```text
I'm making original boss art for my own mobile game. Every image in this chat is the same boss, so keep its design, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style mobile game boss splash art at top-tier key visual quality. High-end painterly anime rendering: clean thin dark lineart in the boss's outline colour, soft cel shading layered with painterly gradients, rich surface texture, finely rendered detail. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles, shallow depth of field with soft out-of-focus particles in the foreground. A sense of motion in the particles and loose pieces. Rich saturated colour in a clear palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

BOSS: The Rime Warden, a cold judge who keeps everything still. A tall, narrow figure in a frozen, bell-shaped cloak of deep navy ice that flares at the hem and is cracked into plates, with long vertical icicle spikes along its edge. A crown of long icicles rises from where its head would be, with a pale, hollow, mask-like face under a deep hood, two glacier-blue eyes (#5aa7d6) and no other features. In its right hand a long, thin ice blade, taller than the figure, with a frost-white edge (#bfe6ff). Breath fogs in the air, and small icicles grow and snap. Ink-navy outline (#10264a). Colours: deep navy #1f3040, glacier blue #5aa7d6, ice white #bfe6ff, ink navy #10264a. Mood: still, silent, patient, judging. Shape language: long vertical spikes and cracked plates. Must stay consistent in every image: tall narrow bell-shaped frozen cloak, crown of icicles, hooded pale mask face with two glacier-blue eyes, one long ice blade in the right hand.

IMAGE 1: Square image. Boss panel portrait, a bust: head and upper cloak: the crown of icicles at the top, the hooded pale mask face with its two glacier-blue eyes on the upper third line, frost-white fog of breath, the tip of the ice blade rising beside its shoulder. Viewed from the front with a slight three-quarter turn. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only the boss.
```

### Message 2: splash art (save as `rime-warden-splash.png`)

```text
Same boss as the bust you just made, keep its design and colours exactly. Tall 2:3 portrait image. Full splash art, the big reveal image: a heroic low-angle shot of the warden raising its long ice blade overhead, the cloak flaring wide in a bell of cracked ice plates, a crown of icicles blazing white, frost spreading across the ground in fern patterns, snow and ice shards swirling upward. Behind it a frozen cathedral of ice pillars under a pale polar sky, shafts of glacier light, heavy bloom. Strong diagonal composition, the boss sharp and lit by its own glow. Opaque, fills the frame edge to edge.
```

### Message 3: mega attack cut-in (save as `rime-warden-cutin.png`)

```text
Same boss, keep its design exactly. Wide 3:2 landscape image. Mega attack cut-in: an extreme close-up of the pale mask face from the brow to the chin, the instant before Whiteout. Its glacier-blue eyes blaze white, frost cracking across the mask, icicles of the crown framing the top of the frame, breath fog and ice shards flying across the image. Half the face lit icy white-blue, the other half in deep navy shadow. Painted speed streaks in glacier blue and white sweep across a dark blurred snowstorm. High-energy, dramatic, anime cut-in style. Opaque, fills the frame edge to edge.
```

### Message 4: full figure, neutral idle (save as `rime-warden-figure.png`)

```text
Same boss, keep everything identical. Tall 2:3 portrait image. Full body figure for the game, standing in a neutral idle stance, feet hidden under the cloak, the long ice blade held point-down in front of it with both hands on the hilt, the cloak hanging still, breath fogging, a couple of small icicles hanging from the crown. Whole figure in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

### Message 5: signature attack effect (save as `rime-warden-fx.png`)

```text
Match this chat's colours, but do not draw the boss itself. Tall 2:3 portrait image. Effect layer only, no bodies and no characters: Whiteout, its signature attack: a roaring wall of snowstorm and razor sleet sweeping across the whole image from one side, a spiral of ice shards and long lance-shaped icicles flying toward the viewer, a white core that blots out the centre, frost crystals forming along the edges, painted speed streaks in glacier blue and ice white, bloom and light rays. The centre left fairly clear. Transparent background.
```

### Message 6: arena background (save as `rime-warden-bg.png`)

```text
Match this chat's colours, but do not draw the boss. Tall 2:3 portrait image. Background only, no characters and no creatures: a frozen arena: a vast cracked frozen lake ringed by tall ice pillars and hanging icicles, a pale polar night sky with a faint aurora, falling snow and drifting ice dust, long shafts of cold light. Mostly dark, lit by deep navy and glacier blue. Low detail in the centre where the boss will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the boss art. Opaque, fills the frame edge to edge.
```

### Message 7: staggered pose (save as `rime-warden-break.png`)

```text
Same boss, keep its design and colours exactly. Tall 2:3 portrait image. Staggered pose for when its mega attack is broken: staggered and broken: the long ice blade shattered to half length, the cloak cracked open in big plates, the icicle crown snapped and falling, the figure on one knee and leaning on the broken blade, the mask face cracked across one eye, frost leaking out of the cracks, ice shards falling. Whole figure in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

## Chat 3: The Veil Tyrant (Sun, `veil-tyrant`)

### Message 1: setup and boss panel bust (save as `veil-tyrant.png`)

```text
I'm making original boss art for my own mobile game. Every image in this chat is the same boss, so keep its design, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style mobile game boss splash art at top-tier key visual quality. High-end painterly anime rendering: clean thin dark lineart in the boss's outline colour, soft cel shading layered with painterly gradients, rich surface texture, finely rendered detail. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles, shallow depth of field with soft out-of-focus particles in the foreground. A sense of motion in the particles and loose pieces. Rich saturated colour in a clear palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

BOSS: The Veil Tyrant, a fallen sun-court that rules by taking your voice. A tall robed figure in heavy dark plum-black robes with burnt-umber trim, hidden behind a hanging veil of long tarnished gold chains (#d9a93e) that fall from a tall crown to the floor, with small padlocks and hooks at the chain ends. Only a crowned gold mask is visible through the chains: a blank, calm, gilded face with narrow slit eyes, one eye closed under a lid. Behind its head a halo with a bite taken out of it, a rose-red eclipse corona (#d0577f) with a pale rose rim (#ff9ac0). Its hands are hidden in long sleeves. Burnt-umber outline (#4a3410). Colours: tarnished gold #d9a93e, rose corona #d0577f, pale rose #ff9ac0, dark plum-black robe #331d2a, burnt umber #4a3410. Mood: regal, silent, cruel, a court gone sour. Shape language: hanging vertical chains and a halo with a bite out of it. Must stay consistent in every image: tall robed figure, veil of gold chains, crowned gold mask with one lidded eye, eclipse halo with a bite out of it.

IMAGE 1: Square image. Boss panel portrait, a bust: the crowned gold mask in the centre seen through the hanging chains, the eclipse halo behind its head filling the top, rose light on the chains, padlocks glinting. Viewed from the front, perfectly symmetrical with a slight tilt. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only the boss.
```

### Message 2: splash art (save as `veil-tyrant-splash.png`)

```text
Same boss as the bust you just made, keep its design and colours exactly. Tall 2:3 portrait image. Full splash art, the big reveal image: a heroic low-angle shot of the tyrant on a towering throne dais, the veil of gold chains swaying and lashing outward like whips, the eclipse corona blazing rose behind the crown, the lidded eye just opening. Behind it a ruined sun-court hall with broken gilded pillars and torn banners, shafts of rose and gold light, drifting gold dust, heavy bloom. Strong diagonal composition, the boss sharp and lit by its own glow. Opaque, fills the frame edge to edge.
```

### Message 3: mega attack cut-in (save as `veil-tyrant-cutin.png`)

```text
Same boss, keep its design exactly. Wide 3:2 landscape image. Mega attack cut-in: an extreme close-up of the gold mask from the brow to the chin, the instant before Void Verdict. The closed eye opens to a blazing rose-white slit, chains hang across the face, the eclipse halo burns around the edge of the frame, gold dust and chain links flying across the image. Half the mask lit warm gold, the other half in deep plum shadow. Painted speed streaks in rose and gold sweep across a dark blurred hall. High-energy, dramatic, anime cut-in style. Opaque, fills the frame edge to edge.
```

### Message 4: full figure, neutral idle (save as `veil-tyrant-figure.png`)

```text
Same boss, keep everything identical. Tall 2:3 portrait image. Full body figure for the game, standing in a neutral idle stance, robes hanging straight, the veil of chains hanging still and gleaming, the halo behind its head glowing faintly rose, hands hidden in its sleeves, the lidded eye closed. Whole figure in frame with margin, the chain ends visible near the floor. Transparent background, no floor, no cast shadow, only the boss.
```

### Message 5: signature attack effect (save as `veil-tyrant-fx.png`)

```text
Match this chat's colours, but do not draw the boss itself. Tall 2:3 portrait image. Effect layer only, no bodies and no characters: Void Verdict, its signature attack: a great gold chain lashing across the image from the upper corner with a heavy hook at its tip, a golden padlock clamping shut in the centre, a ring of rose eclipse light and rays pulling inward, thin golden threads streaming upward into a dark corona, chain links and gold dust flying toward the viewer, painted speed streaks in rose and tarnished gold, bloom and light rays. The centre left fairly clear. Transparent background.
```

### Message 6: arena background (save as `veil-tyrant-bg.png`)

```text
Match this chat's colours, but do not draw the boss. Tall 2:3 portrait image. Background only, no characters and no creatures: a fallen sun-court throne hall: a tall hall of cracked gilded pillars and torn plum banners, a huge broken sun disc hanging high on the far wall with a bite out of it, hanging chains, drifting gold dust, shafts of rose and gold light. Mostly dark, lit by tarnished gold and rose. Low detail in the centre where the boss will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the boss art. Opaque, fills the frame edge to edge.
```

### Message 7: staggered pose (save as `veil-tyrant-break.png`)

```text
Same boss, keep its design and colours exactly. Tall 2:3 portrait image. Staggered pose for when its mega attack is broken: staggered and broken: the veil of chains torn open and half fallen to the floor, the gold mask cracked across the middle and tilted to one side, the halo split with a rose crack, the robed figure bowed forward and leaning on one knee, the eye wide open and flickering, chain links and gold dust falling. Whole figure in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

## Chat 4: The Cinder Swarm (Ember, `cinder-swarm`)

### Message 1: setup and boss panel bust (save as `cinder-swarm.png`)

```text
I'm making original boss art for my own mobile game. Every image in this chat is the same boss, so keep its design, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style mobile game boss splash art at top-tier key visual quality. High-end painterly anime rendering: clean thin dark lineart in the boss's outline colour, soft cel shading layered with painterly gradients, rich surface texture, finely rendered detail. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles, shallow depth of field with soft out-of-focus particles in the foreground. A sense of motion in the particles and loose pieces. Rich saturated colour in a clear palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

BOSS: The Cinder Swarm, a restless fire with no patience. It has no single body: it is a cloud of hundreds of coal moths, each a small charcoal-black moth with glowing ember-orange wing veins and tiny yellow eye-spots on the wings, flying around one small, intensely bright burning core (#ffc46b) at the centre. The swarm is a loose shape that can read as a ring, a fist or a wave, built from many small triangles of wing, trailing sparks and ash. Oxblood outline (#5a1a14). Colours: charcoal #3a2118, ember orange #e0703a, spark yellow #ffc46b, oxblood #5a1a14. Mood: fast, restless, hungry, a fire that cannot sit still. Shape language: many small triangles in a changing loose shape. Must stay consistent in every image: hundreds of coal moths with glowing orange wing veins and yellow eye-spots, one small burning core at the centre, no single body, no face.

IMAGE 1: Square image. Boss panel portrait, a bust: a dense cloud of coal moths packed into a rough fist shape, the burning core glowing in the middle, the closest moths large and detailed in the foreground, sparks and ash drifting. Viewed from the front. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only the boss.
```

### Message 2: splash art (save as `cinder-swarm-splash.png`)

```text
Same boss as the bust you just made, keep its design and colours exactly. Tall 2:3 portrait image. Full splash art, the big reveal image: a dramatic low-angle shot of the swarm gathering into a huge ring above a scorched plain, thousands of coal moths streaming in from the edges, the burning core blazing at the centre like a small sun, trails of sparks and ash behind every moth. Behind it a dark charred landscape with burning dead trees and a smoky orange sky, shafts of ember light, heavy bloom. Strong diagonal composition, the boss sharp and lit by its own glow. Opaque, fills the frame edge to edge.
```

### Message 3: mega attack cut-in (save as `cinder-swarm-cutin.png`)

```text
Same boss, keep its design exactly. Wide 3:2 landscape image. Mega attack cut-in: an extreme close-up of a single large coal moth with its wings spread, the burning core blazing behind it, the instant before Wildfire. Its glowing orange wing veins and yellow eye-spots in sharp detail, hundreds of blurred moths streaking past, sparks flying across the frame. Lit hot orange from behind with deep charcoal shadow in front. Painted speed streaks in ember and spark yellow sweep across a dark blurred background of fire. High-energy, dramatic, anime cut-in style. Opaque, fills the frame edge to edge.
```

### Message 4: full figure, neutral idle (save as `cinder-swarm-figure.png`)

```text
Same boss, keep everything identical. Tall 2:3 portrait image. Full body figure for the game, in a neutral idle formation, the swarm hanging in a loose ring around the burning core, moths flickering and drifting, a few sparks rising, not attacking. Whole swarm in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

### Message 5: signature attack effect (save as `cinder-swarm-fx.png`)

```text
Match this chat's colours, but do not draw the boss itself. Tall 2:3 portrait image. Effect layer only, no bodies and no characters: Wildfire, its signature attack: a huge wave of fire sweeping across the whole image from one side, made of thousands of glowing coal moths and sheets of flame, a white-yellow core at the front edge, trailing ember streaks and ash, sparks and burning moth wings flying toward the viewer, painted speed streaks in ember orange and spark yellow, bloom and light rays. The centre left fairly clear. Transparent background.
```

### Message 6: arena background (save as `cinder-swarm-bg.png`)

```text
Match this chat's colours, but do not draw the boss. Tall 2:3 portrait image. Background only, no characters and no creatures: a scorched ashen arena: a wide charred plain of black cracked ground with glowing ember veins, burnt tree trunks, drifting ash and rising sparks, a smoky sky glowing deep orange at the horizon, shafts of ember light. Mostly dark, lit by ember orange and a little gold. Low detail in the centre where the boss will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the boss art. Opaque, fills the frame edge to edge.
```

### Message 7: staggered pose (save as `cinder-swarm-break.png`)

```text
Same boss, keep its design and colours exactly. Tall 2:3 portrait image. Staggered pose for when its mega attack is broken: staggered and broken: the swarm scattered into a thin, ragged cloud, many moths falling and burning out, the burning core dimmed to a small flickering flame at the middle, ash and charred wings drifting down, gaps showing between the moths. Whole swarm in frame with margin. Transparent background, no floor, no cast shadow, only the boss.
```

## Fix messages (send only when needed)

Drift:
```text
The boss drifted from the bust. Redo this image and match the bust exactly: same body shape, same parts, same colours, every detail on the same side. Change only the pose and framing I asked for.
```

Too plain:
```text
Push it further: more surface detail, stronger rim light and bloom, more glowing particles and light rays, a more dynamic camera angle. Same boss, same composition.
```

Background not transparent:
```text
Same image, but with a fully transparent background: remove everything behind the boss, no grey, no checkerboard pattern, no shadow.
```

Background should be opaque:
```text
Same image, but with a full painted background filling the whole frame, no transparent areas.
```

Wrong shape:
```text
Same image, recomposed to the exact aspect ratio I asked for, with nothing important cut off at the edges.
```

Effect or background contains a character:
```text
Same image, but remove every body, creature and character. Keep only the effect (or only the empty arena) as described.
```

## Pick variants

ChatGPT often gives two images per prompt. For every slot, open both, pick the better one, and write down its file
title (the name ChatGPT gives the download, such as `ChatGPT Image Dec 13, 2026 ... .png`). Fill one JSON file
with the picks, one entry per boss and slot. Slot names are `bust`, `splash`, `cutin`, `figure`, `fx`, `bg`, `break`.
You can leave a slot out and add it later.

```json
{
  "hollow-colossus": {
    "bust": "C:/Users/<you>/Downloads/<title>.png",
    "splash": "C:/Users/<you>/Downloads/<title>.png",
    "cutin": "C:/Users/<you>/Downloads/<title>.png",
    "figure": "C:/Users/<you>/Downloads/<title>.png",
    "fx": "C:/Users/<you>/Downloads/<title>.png",
    "bg": "C:/Users/<you>/Downloads/<title>.png",
    "break": "C:/Users/<you>/Downloads/<title>.png"
  },
  "rime-warden": { "splash": "C:/Users/<you>/Downloads/<title>.png" }
}
```

## Copy the picks

`Tools/boss-art/copy_picks.py` (Python 3, stdlib plus Pillow) copies each pick to
`Assets/Heroes/Art/Bosses/<slug>/<slug>[-slot].png` and checks it. Per slot it checks that the aspect is within 3%
of the target, that the transparent slots (bust, figure, fx, break) have alpha 0 at all four corners, and that the
opaque slots (splash, cutin, bg) have no transparency. If a path is missing it retries with the curly apostrophes
in the file name (the typographic left and right single quotes) turned into plain `'`. It prints one line per file,
OK or the problem, and exits 1 if anything is wrong.

```text
python Tools/boss-art/copy_picks.py picks.json --dry-run   # check only, copy nothing
python Tools/boss-art/copy_picks.py picks.json             # check and copy
python Tools/boss-art/copy_picks.py --help
```

Files that fail a check are not copied. Fix the image (use a fix message above), update the path in the JSON, and run again.
