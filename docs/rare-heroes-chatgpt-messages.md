# ChatGPT messages for the three missing Rare heroes (v2, splash style)

Every message to send to ChatGPT image generation for Mirel Tidecall (Tide), Sola Brightstep (Sun) and Wren
Gloamweaver (Dusk), in full and in order. Same format, style block, image set and fix messages as
`lane-game-vfx/docs/chatgpt-messages.md`, so they sit in one Rare row with Vessa Coalheart (Ember) and Thorne Mossback
(Grove). Prompts describe style traits only and never name a game, studio, artist or character.

How to run it:
- One chat per hero. Send the messages in order and wait for each image.
- Message 1 makes the card bust. Regenerate until you love one; that bust is the reference for everything after it.
- If an image drifts (face, veil, hair, costume piece on the wrong side, black background instead of transparent),
  send the matching fix message at the end of this file.
- Save each approved image as PNG into `C:\Users\pvpro\Documents\lane-game-vfx\art\` with the name shown.

## Design notes

How the five Rares read apart at card size: Vessa is tall with one huge square pauldron and a diagonal tongs line;
Thorne is a wide block with a domed shell and no neck. Mirel is a closed teardrop: a veiled head under a fan-shaped
scallop crest, arms together at the chest, robe flaring wide at the hem. Sola is the only open, airy shape: a bare
head with a high bun and flying hair tail, ribbon loops spilling outside her body, and in full figure a brass sun
hoop behind her waist. Wren is a tall
dark triangle wide at the top: a hood with two long feathered tips and moth-wing shawls that spread past his
shoulders, narrow at the feet.

**Mirel Tidecall** (Tide, Undertow: team heals 8% per Tide gem on the board, plus a hit)
- Silhouette: veiled, slim shoulders, a fan-shaped scallop-shell crest behind her head, conch held in both hands at
  her chest, robe that pools and curls at the hem like a breaking wave. Teardrop outline.
- Palette: sea blue `#4aa8ff`, ink navy shadow `#10264a`, foam white-cyan glow `#bff0ff`, pearl as the one
  secondary accent, gold trim. Moving part: veil and wave hem.
- Signature prop: a large pearl-white conch with gold bands and the Tide curl sigil carved on it; its lantern seam is a
  foam-cyan line spiralling along the whorl.
- Cutscene: the `-char` layer is her arched back with eyes closed, conch to her lips and tilted toward camera, the hem
  rising into a wave. The `-fx` layer is the undertow itself: droplets of foam light pulled up from the bottom edge (where
  the board sits) toward the top, so the 2 shots read as "she calls, the sea rises to the team". The heal reads as water
  going up, never as a strike.

**Sola Brightstep** (Sun, Quickstep: Rush, 6 seconds of free swaps the boss cannot punish)
- Silhouette: small dancer's frame, high bun with a loose tail, bare feet and ankles with brass bells, a hammered
  brass hoop with four short rays worn behind her waist, long ribbons trailing in S curves well outside her body. At
  card size the bun, hair tail and one ribbon loop carry the read; the hoop sits below the bust crop and shows in the
  splash, cutscene and figure.
- Palette: gold `#ffd24a`, burnt umber shadow `#4a3410`, white-gold glow `#fff6c8`, warm coral as the one secondary
  accent, sky white streaks. Moving part: the ribbons.
- Signature prop: the sun hoop (the Sun sigil: a ring with four short rays), with a white-gold seam running around
  it; ribbons tie to it.
- Cutscene: the `-char` layer is a full pirouette on one bare foot, ribbons whipping round her in a ring, face sharp,
  everything else blurred. The `-fx` layer is a golden ribbon ring with twelve light ticks like a clock face around the
  frame edge, plus streaks and afterglow. Shot 1 is speed, shot 2 is time stopping: light, fast, airy, never heavy.

**Wren Gloamweaver** (Dusk, Eclipse: one gem colour stops falling for 8 swaps)
- Silhouette: tall and thin, a deep hood with two long feathered tips like moth antennae, layered shawls cut like moth
  wings that open wide past the shoulders, a loom shuttle held like a knife. Wide at the top, narrow at the feet.
- Palette: violet `#b67bff`, plum black shadow `#241238`, lilac glow `#e6ccff`, dusty violet cloth, a single gold thread
  as the one secondary accent. Moving part: the wing shawls.
- Signature prop: a long dark-lacquer loom shuttle with the Dusk sigil (a crescent over a dot) inlaid; its lantern
  seam is a lilac line down its groove, and one gold thread runs off its bobbin (the only gold besides the trim).
- Cutscene: the `-char` layer is him ripping one thread down out of the air with the shuttle, wings flung open. The
  `-fx` layer is a dark woven shawl confined to the top quarter (where new gems drop in, and clear of his hood tips),
  its weave and fringe picked out in glowing lilac thread with the struck-through Dusk sigil, over a field of bright
  coloured star points in which one colour has gone out as empty lilac-rimmed rings. The read is a colour blotted out,
  not an explosion. The plate is alpha-blended in `Cutscene.cs`, so the dark cloth shows, but the lilac outlines keep
  it readable over a dark stage.

## Chat 1: Mirel Tidecall (Tide)

### Message 1: setup and card bust (save as `mirel-tidecall.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, veil, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands and sheer fabric. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Flowing veil and cloth, a sense of motion like water. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Mirel Tidecall, a slender, serene woman in her twenties, a shore priestess of the Tide element. Calm, gentle sea-blue eyes with glowing foam-white pupils, long lashes, a soft oval face, cool pale-olive skin with a faint pearly sheen and three tiny pearl beads set below her right eye like drops of water. Long straight deep-blue hair that fades to pale cyan at the tips, parted in the centre and falling under her veil. Over her head a sheer sea-blue veil edged with tiny pearls, held by a gold circlet; behind her head a tall fan-shaped crest of ribbed white scallop shell edged in gold, like a halo. She wears a long layered robe in deep blue and ink navy with scalloped hems, gold filigree trim shaped like curling waves, a pearl-studded high collar and wide flowing sleeves; the robe pools and curls at the hem like a breaking wave with white foam at its edge. A thin wet-slate sash at her waist with a pearl clasp carved with a curl closing on itself. Signature: a large pearl-white conch shell held in both hands, banded in gold, a curl sigil carved on its side, with a thin glowing foam-cyan crack line spiralling along its whorl. Tiny glowing droplets and bubbles float around her. Colours: deep sea blue, ink navy, pearl white, gold, foam white-cyan glow. Expression: serene, listening, a faint calm smile.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line. She holds the conch in both hands just below her chin, its spiral seam glowing and lighting her face from below with cool cyan; the scallop crest fans out behind her head, foam-cyan rim light on the right edge of her veil and face, a few glowing droplets drift past. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

### Message 2: splash art (save as `mirel-tidecall-splash.png`)

```text
Same character as the bust you just made, keep her face, veil, shell crest, costume and colours exactly. Tall 2:3 portrait image. Full character splash art, the big reveal image when she is unlocked: a graceful low-angle shot of her standing on a wet slate rock at the edge of the sea, eyes closed, the conch raised to her lips, her veil, sleeves and wave-shaped hem streaming upward as if gravity has turned. Below her, glowing round sea-blue gems in the water lift into the air and turn into big glowing droplets that rise past her in a spiral, each with a tiny curl of foam light inside. Behind her a night sea under a huge pale moon, a towering wave curling overhead and frozen mid-break, moonlight and cyan light rays cutting through spray, heavy bloom, foreground of out-of-focus bubbles and droplets. Strong diagonal composition from lower left to upper right, her face sharp and lit by the conch's glow. Fills the frame edge to edge.
```

### Message 3: ultimate cut-in (save as `mirel-tidecall-cutin.png`)

```text
Same character, keep her face, veil and pearl beads exactly. Wide 3:2 landscape image. Ultimate ability cut-in close-up: an extreme close-up of her face from the eyes to the chin, turned slightly toward the viewer, the instant she opens her eyes after the conch note. Her sea-blue eyes glow foam-white at the centre with rings of light rippling in them, a calm determined look, the gold-banded rim of the conch at the edge of the frame by her lips, strands of hair, veil edge and droplets flying across the frame. Half her face lit bright cyan from below, the other half in deep navy shadow. Painted speed streaks in sea blue and pearl white curl across the background like a breaking wave, over a dark blur of water. High-energy, dramatic, anime cut-in style.
```

### Message 4: cutscene pose layer (save as `mirel-tidecall-char.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Cutscene action pose, strong perspective and foreshortening, camera low and close: she arches back with her eyes closed and blows the conch, the conch tilted down toward the viewer and huge in the foreground with its spiral seam blazing cyan, her face calm and focused behind it, the scallop crest flaring, her veil and sleeves lifting upward, the robe hem curling up around her legs like a wave rising from below. Lit only by the conch's cyan glow, near-black navy shadows on the far side. The whole figure in frame. Transparent background, no detached water effects, no floor, no cast shadow, only her.
```

### Message 5: cutscene effect layer (save as `mirel-tidecall-fx.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Effect layer only, no people: the sea pulled upward. Along the bottom edge a dark blue wave curls back on itself like an undertow, and out of it dozens of glowing droplets rise toward the top of the image like rain falling upward, each droplet sea blue with a foam-white core and a tiny curl of light inside, leaving thin glowing trails. A ripple ring of cyan light spreads outward behind them, bubbles and spray scatter in the foreground, painted streaks in sea blue and pearl white sweep upward, bloom and light rays, the centre left fairly clear. Transparent background.
```

### Message 6: cutscene background (save as `mirel-tidecall-bg.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Background only, no people: a sea-cave shrine at night, wet slate steps descending into still dark water, arches crusted with shells and pearl inlay, gold-trimmed shell lamps glowing cyan, glowing tide pools, a pale moon seen through an opening in the cave roof with shafts of cool light falling through drifting spray. Mostly dark, lit by ink navy and soft cyan glow. Low detail in the centre where a character will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the character art.
```

### Message 7: full figure for the game body (save as `mirel-tidecall-figure.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Full body, head to hem, standing in a calm three-quarter pose, the conch held in both hands at her chest, the scallop crest rising behind her veiled head, the robe pooling around her feet and curling outward like a wave with foam on its edge, bare toes just visible under the hem, a few glowing droplets floating around her. Whole figure in frame with margin, hem and feet visible. Transparent background, no floor, no cast shadow, only her.
```

## Chat 2: Sola Brightstep (Sun)

### Message 1: setup and card bust (save as `sola-brightstep.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Ribbons, hair and cloth always in motion, a strong sense of speed. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Sola Brightstep, a small, lithe young woman, a street dancer of the Sun element. Bright, lively golden eyes with white-gold glowing pupils, a quick grin with one dimple, freckles across her nose, warm tan skin with a light sheen of gold dust on her cheekbones and shoulders. Honey-blonde hair with coral-red streaks, pulled into a high bun wrapped in a gold band, a long loose tail of hair flying from the bun. A slim dancer's build, long legs, bare shoulders. She wears a fitted cropped top and a short wrap skirt in hammered gold and warm coral, layered with sheer white-gold panels that flare when she spins, gold filigree trim shaped like sun rays, a brass collar necklace, coral cuffs on her wrists, bare ankles with rows of small brass bells, bare feet with thin coral wraps across the arches. Behind her waist she wears a hammered brass hoop the width of her shoulders with four short rays on it like a small sun, a thin glowing white-gold crack line running all the way around it. Signature: two very long ribbons, one gold and one coral, tied to the hoop and trailing far behind her in S curves with glowing white streaks along their edges. Small golden sparkles and light motes trail her movement. Colours: gold, warm coral, burnt umber, sky white, white-gold glow. Expression: playful, cocky, mid-laugh.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line, head tilted slightly as if caught mid-turn. Her high bun and flying hair tail break the top of the silhouette, one gold and one coral ribbon loop sweeping across the frame in front of her shoulder, her hair tail flying, white-gold rim light on the right side of her face, a few golden sparkles drift past. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

### Message 2: splash art (save as `sola-brightstep-splash.png`)

```text
Same character as the bust you just made, keep her face, hair, sun hoop, costume and colours exactly. Tall 2:3 portrait image. Full character splash art, the big reveal image when she is unlocked: a dynamic high-energy shot of her mid-spin on one bare foot, the other leg extended, arms flung out, her gold and coral ribbons blurring into a huge glowing clock face behind her with twelve points of light as its hours, the brass sun hoop at her waist blazing. Around her the world is frozen: drops of water, petals and lantern sparks hang motionless in the air, while she alone is sharp and moving. Behind her a sandstone city square at night lit by brass lanterns, white-gold light rays, heavy bloom, streaks of light trailing her bells, out-of-focus sparkles in the foreground. Strong diagonal composition from lower left to upper right, her face sharp and lit by her own glow. Fills the frame edge to edge.
```

### Message 3: ultimate cut-in (save as `sola-brightstep-cutin.png`)

```text
Same character, keep her face and freckles exactly. Wide 3:2 landscape image. Ultimate ability cut-in close-up: an extreme close-up of her face from the eyes to the chin, turned slightly toward the viewer, the instant she starts to move. Her golden eyes flash white-gold with a star-shaped glint, a cocky grin, one eye winking, her hair tail and a gold ribbon whipping across the frame, golden sparkles flying. Half her face lit bright white-gold from the side, the other half in warm umber shadow. Painted speed streaks in gold and coral rush across the background, which is a blur of warm light. High-energy, dramatic, anime cut-in style.
```

### Message 4: cutscene pose layer (save as `sola-brightstep-char.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Cutscene action pose, strong perspective and foreshortening: she spins toward the viewer in a fast pirouette on one bare foot, the other leg kicking out toward the camera and big in the foreground with its brass bells flying, arms swept wide, her face sharp and laughing over her shoulder, the brass sun hoop blazing white-gold at her waist, both ribbons whipping round her in a full circle attached to the hoop, her skirt panels flaring. Lit only by her own white-gold glow, deep umber shadows on the far side. The whole figure in frame. Transparent background, no detached light effects, no floor, no cast shadow, only her.
```

### Message 5: cutscene effect layer (save as `sola-brightstep-fx.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Effect layer only, no people: a ring of gold and coral ribbon light circling the edges of the image like a clock face, twelve bright white-gold tick marks spaced around it like the hours, the ring partly unwound at the top as if counting down. Long streaks of white-gold light whip around inside the ring in a fast spiral, with soft afterimage trails, small brass-coloured sparkles and chime-like star glints scattered toward the viewer, a soft flash at the centre, bloom and light rays, the centre left fairly clear. Transparent background.
```

### Message 6: cutscene background (save as `sola-brightstep-bg.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Background only, no people: a sandstone city square at night, a tall clock tower with a huge hammered brass sun-dial face, strings of brass lanterns crossing overhead, banners and petals hanging still in the air as if time stopped, warm stone arches, soft white-gold light rays through a faint haze. Mostly dark, lit by burnt umber and gold glow. Low detail in the centre where a character will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the character art.
```

### Message 7: full figure for the game body (save as `sola-brightstep-figure.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Full body, head to toes, a light dancer's pose with her weight on the ball of one bare foot and the other foot lifted behind her, one arm raised and one at her side, the brass sun hoop behind her waist, both ribbons curling around her in loose S curves, bells on her ankles mid-chime, a few golden sparkles trailing. Whole figure in frame with margin, feet visible. Transparent background, no floor, no cast shadow, only her.
```

## Chat 3: Wren Gloamweaver (Dusk)

### Message 1: setup and card bust (save as `wren-gloamweaver.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, hood, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands and woven fabric texture. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Shawls and threads drifting, a quiet sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Wren Gloamweaver, a tall, thin, quiet young man, a night weaver of the Dusk element. Narrow, sly half-lidded eyes in violet with glowing lilac pupils, a sharp jaw, a thin knowing smile, cool pale skin with a faint violet undertone and a small dark crescent mark under his left eye. Straight shoulder-length plum-black hair, tucked behind his ears. He wears a deep hood of dusty violet felt with two long feathered tips rising from its top like moth antennae. Over his shoulders and back hang several layered shawls cut like moth wings, dusty violet and plum with woven crosshatch patterns and soft eye-spot markings, their edges fading to lilac, which open and close like wings. Under them a fitted dark-lacquer coat in plum black with gold filigree trim shaped like woven threads, a smoked-glass brooch at the throat, and fingerless felt gloves. Signature: a long loom shuttle of dark lacquered wood held like a knife, a crescent over a dot inlaid on it, a thin glowing lilac crack line running down its groove, and a single gold thread running off its bobbin and trailing through the air. Small glowing lilac moths and motes drift around him. Colours: plum black, violet, dusty violet, lilac glow, one gold thread. Expression: quiet, sly, amused, as if he knows something you don't.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. The feathered hood tips rise above his head, the wing shawls half open behind his shoulders, the shuttle raised beside his face in one gloved hand with its lilac seam glowing, the gold thread drawn across the frame in front of his chest, lilac rim light on the right edge of his hood and face, a couple of small glowing moths drift past. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

### Message 2: splash art (save as `wren-gloamweaver-splash.png`)

```text
Same character as the bust you just made, keep his face, hood, wing shawls, costume and colours exactly. Tall 2:3 portrait image. Full character splash art, the big reveal image when he is unlocked: a dramatic upward shot of him standing on a high loom beam, wing shawls spread wide, one arm raised as he pulls a single glowing thread down out of the sky with the shuttle. The night sky behind him is woven like cloth, threads of starlight crossing in a huge pattern, with stars in many colours; along the thread he pulls, every star of one colour goes dark at once and becomes a hollow black ring with a faint lilac edge, a dark gap rippling across the woven sky. Lilac light rays, heavy bloom, glowing moths, out-of-focus threads and motes in the foreground. Strong diagonal composition from lower left to upper right, his face sharp and lit by the shuttle's glow. Fills the frame edge to edge.
```

### Message 3: ultimate cut-in (save as `wren-gloamweaver-cutin.png`)

```text
Same character, keep his face and crescent mark exactly. Wide 3:2 landscape image. Ultimate ability cut-in close-up: an extreme close-up of his face from the eyes to the chin, turned slightly toward the viewer, half hidden behind the edge of a wing shawl, the instant he cuts the thread. His violet eyes glow lilac at the centre, a thin sly smile, the gold thread pulled taut across his face catching the light, small moths and motes flying across the frame. Half his face lit cool lilac from the side, the other half in deep plum shadow. Painted speed streaks in violet and gold cross the background like loose threads, over a dark blur of night. High-energy, dramatic, anime cut-in style.
```

### Message 4: cutscene pose layer (save as `wren-gloamweaver-char.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Cutscene action pose, strong perspective and foreshortening: he leans toward the viewer and rips a single thread down out of the air, the shuttle in his raised hand big in the foreground pulling the glowing thread taut, his other hand sweeping down, the wing shawls flung open wide behind him so their eye-spot markings show, feathered hood tips swept back, his face calm and sly. Lit only by the shuttle's lilac glow, near-black plum shadows on the far side. The whole figure in frame. Transparent background, no detached effects, no floor, no cast shadow, only him.
```

### Message 5: cutscene effect layer (save as `wren-gloamweaver-fx.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Effect layer only, no people: a dark woven shawl of plum and dusty violet hangs across the top quarter of the image only, as if just dropped from the top edge, its weave picked out in thin glowing lilac threads and its lower edge a fringe of loose glowing lilac threads with a crescent-over-a-dot sigil struck through in the middle. Below it, a scatter of small bright star points in several colours fills the space, and every star of one colour has gone out, each turned into an empty ring outlined in thin glowing lilac with a wisp of smoke, so the missing colour is plain to see. A thin gold thread snaps across the frame, a few lilac moths and frayed thread ends drift toward the viewer, soft bloom and faint light rays, the centre left fairly clear. Transparent background.
```

### Message 6: cutscene background (save as `wren-gloamweaver-bg.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Background only, no people: a tall weaver's loft at night, giant wooden looms with dark lacquer frames, thousands of threads stretching up through an open roof into a starry sky, smoked-glass lamps glowing faintly, bolts of felt and woven cloth hanging, small moths around the lamps, soft lilac light falling through the threads. Mostly dark, lit by plum and soft lilac glow. Low detail in the centre where a character will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the character art.
```

### Message 7: full figure for the game body (save as `wren-gloamweaver-figure.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Full body, head to boots, standing tall in a relaxed three-quarter pose, weight on one leg, the shuttle held low in his right hand like a knife, the gold thread trailing from it, left hand resting at his chest, wing shawls half closed around him and the feathered hood tips rising above his head, a few small lilac moths drifting around him. Whole figure in frame with margin, feet visible. Transparent background, no floor, no cast shadow, only him.
```

## Fix messages (send only when needed)

Drift:
```text
The face or costume drifted from the bust. Redo this image and match the bust exactly: same face shape, eye colour, face marks (pearl beads, freckles or crescent mark), hair, veil or hood, every costume piece on the same side, same colours. Change only the pose and framing I asked for.
```

Too plain:
```text
Push it further: more ornate costume detail and gold trim, stronger rim light and bloom, more glowing particles and light rays, a more dynamic camera angle. Same character, same composition.
```

Background not transparent:
```text
Same image, but with a fully transparent background: remove everything behind the character, no grey, no checkerboard pattern, no shadow.
```

Wrong shape:
```text
Same image, recomposed to the exact aspect ratio I asked for, with nothing important cut off at the edges.
```
