# ChatGPT messages for the twelve heroes with no art (card busts)

Every message to send to ChatGPT image generation for the twelve heroes that still use code-drawn busts: Pyra Flint,
Brann Ashward (Ember); Pell Shoreling, Oska Deepfang (Tide); Moss Tender, Lio Briarshot (Grove); Dawn Kestrel, Orrin
Stonevow, Garro Sunhammer (Sun); Vey Duskling, Quill Marrow, Ione Duskward (Dusk). Same format, style block and fix
messages as `lane-game-vfx/docs/chatgpt-messages.md` and `docs/rare-heroes-chatgpt-messages.md`, so they sit beside the
five Rares that already have art. This round is card busts only (decision D2): message 1 for each hero, no splash,
cut-in, cutscene layers or figure. The exception is Orrin Stonevow, the one Rare without art: Chat 8 has his full
seven-image set. Prompts describe style traits only and never name a game, studio, artist or
character.

How to run it:
- One chat per hero. Send message 1 and wait for the image.
- Ask for three to four variants of message 1 (see "Art session steps"). The pick becomes the card bust.
- If an image goes wrong (prop on the wrong side, missing face mark, black background instead of transparent, wrong
  shape), send the matching fix message at the end of this file.
- Save each image as PNG into `C:\Users\pvpro\Documents\heroes-art-raw\<slug>\`. The final in-game name is the one
  shown in each heading (`slug.png`); `Tools/hero-art/copy_picks.py` writes that name for you.

## Art session steps

1. Open a new ChatGPT chat per hero. Paste message 1 and wait for the image.
2. Get three to four variants: regenerate, or reply "Make another version of this image with the same prompt." Save
   each into `C:\Users\pvpro\Documents\heroes-art-raw\<slug>\` as `<slug>-v1.png`, `<slug>-v2.png` and so on (the
   ChatGPT download title is fine too; the copy script handles its curly apostrophes).
3. Make a contact sheet per hero and look at it:
   ```
   python C:/Users/pvpro/Documents/heroes-art-raw/_tools/sheet.py C:/Users/pvpro/Documents/heroes-art-raw/pyra-flint-contact-sheet.png C:/Users/pvpro/Documents/heroes-art-raw/pyra-flint/pyra-flint-v1.png C:/Users/pvpro/Documents/heroes-art-raw/pyra-flint/pyra-flint-v2.png C:/Users/pvpro/Documents/heroes-art-raw/pyra-flint/pyra-flint-v3.png
   ```
   Judge at card size too: shrink the sheet until each bust is about 60 px tall and check the hero still reads apart
   from the others of its colour (design notes below).
4. The user picks one bust per hero. Write the picks into a JSON file, slug to slot to source path:
   ```json
   {
     "pyra-flint": {"bust": "C:/Users/pvpro/Documents/heroes-art-raw/pyra-flint/pyra-flint-v2.png"},
     "oska-deepfang": {"bust": "C:/Users/pvpro/Documents/heroes-art-raw/oska-deepfang/oska-deepfang-v1.png"}
   }
   ```
5. Run the copy script from the repo, first as a dry run, then for real:
   ```
   python Tools/hero-art/copy_picks.py C:/Users/pvpro/Documents/heroes-art-raw/hero-picks.json --dry-run
   python Tools/hero-art/copy_picks.py C:/Users/pvpro/Documents/heroes-art-raw/hero-picks.json
   ```
   It checks each file (a bust must be square with transparent corners) and copies the passing ones into
   `Assets/Heroes/Art/Inbox/` as `slug.png`. When Unity next imports, `Editor/ArtInbox.cs` moves each one to
   `Art/Portraits/` and rebuilds the art library. A file that fails is listed with the reason and not copied; fix it
   with a fix message and run again.

## Design notes

Rarity rules from the art direction, applied here: a Common has one element colour plus neutrals and plain brass
trim, and its lantern seam (a glowing crack line) sits only in its tool. A Rare adds one secondary accent and one
moving cloth or hair part. An Epic adds a floating element. A Legendary shows lantern seams on skin or armour and a
personal particle trail. Every hero carries its element sigil on its prop. All twelve are adults; the "kid" and
"apprentice" notes became young adults.

How each hero reads apart at card size from the others of its colour:

**Ember.** Vessa is tall with one huge square pauldron and a diagonal tongs line. Pyra is short and wide: bare head
with spiky flame-point hair, and an oversized iron gauntlet raised as a fist that fills one side of the frame. Brann is
a hood dome with a long beard, the most muted of the three (ash grey), with a tall vertical staff and a square lantern
cage glowing beside his head.

**Tide.** Mirel is a closed teardrop under a fan-shaped scallop crest. Pell is open and lanky: bare messy sandy head,
long thin neck, the reed pipe cutting one long diagonal across the whole frame. Oska is hunched and dark: head low,
long wet black hair, a fishhook glaive blade curling over her head, a ring of small glowing tooth shards around her.

**Grove.** Thorne is a wide block with a domed shell and no neck. Moss is a huge flat disc on top: a straw hat much
wider than her shoulders, sprouts on the crown, a round face under it and a watering can hugged to her chest. Lio is a
lean vertical: the tall living bow rising past his head, swept pale hair, one sleeve of vines, three lime thorn shards
floating.

**Sun.** Sola is open and airy: high bun, flying hair tail, ribbon loops. Dawn is sharp and pointed: a beaked
falconer's hood and chevron feather cloak, with a round mirror flashing a starburst. Orrin is a square block: a stepped
sandstone helm with a cracked visor, stepped pauldrons and a tall tower shield edge rising beside him, one teal cloth
as his only cool colour. Garro is the biggest mass: bald head, huge braided beard, bare arms laced with glowing seams,
and a round sun-disc hammer head beside his head.

**Dusk.** Wren is a tall dark triangle with two feathered hood tips and moth-wing shawls. Vey is a small soft oval: a
round hood and a scarf pulled up to the nose, only laughing eyes showing, a glowing crescent doodle in the air. Quill
is hunched and curious: a giant violet quill feather rising over his shoulder, a gold monocle held to a small glowing
gem. Ione is the only one seen from behind: a thin vertical shape in a high stiff collar, her face turned back over
her shoulder, a silver crescent blade making one long curve, and a lot of empty dark space.

**Pyra Flint** (Ember, Common, Kindle: a hit, then the boss burns for 4 moves)
- Silhouette: small, wiry, spiky hair in flame points, oversized flint-striker gauntlet on her right arm, short cape
  cut in tongues.
- Palette: coral `#ff6a4a`, soot grey, oxblood shadow `#5a1a14`, amber glow `#ffb36b`, plain brass.
- Signature prop: the gauntlet, with a flint-striker plate across the knuckles, the three-tongue flame sigil and an
  amber seam.

**Brann Ashward** (Ember, Legendary, Rekindle: raises fallen heroes, heals the rest)
- Silhouette: broad, hooded, long grey beard, a lantern-staff taller than himself.
- Palette: ash grey, warm grey, ember orange, oxblood shadow, amber glow, gold trim. Seams glow on his forearms.
  Particle trail: ash and embers drifting upward, never down.
- Signature prop: the lantern staff, a square iron cage around a round glass globe with one live coal, the flame sigil
  on the cage.

**Pell Shoreling** (Tide, Common, Siphon: a hit, the team heals a tenth of the damage)
- Silhouette: lanky, bare messy sandy head, a fishing net slung like a shawl, a long reed pipe held like a spear.
- Palette: sea blue `#4aa8ff`, sand, ink navy shadow `#10264a`, foam white-cyan glow `#bff0ff`.
- Signature prop: the reed pipe with a shell spear tip, the curl sigil and a foam-cyan seam.

**Oska Deepfang** (Tide, Epic, Riptide: hits per Tide gem, team heals per gem)
- Silhouette: hunched, long arms, long wet ink-black hair, shark-tooth necklace, a hooked glaive.
- Palette: ink navy, bone white as the secondary accent, cyan glow, a little gold. Floating element: small tooth-shaped
  shards of glowing water circling her.
- Signature prop: the glaive, a dark pole with a bone-white blade curved like a fishhook, the curl sigil, a cyan seam
  along the edge.

**Moss Tender** (Grove, Common, Rally: fills the other heroes' bars 30%)
- Silhouette: short and round, a huge straw hat with sprouts, a watering can.
- Palette: moss green `#5ad36c`, straw yellow, soil brown, forest shadow `#173a20`, lime glow `#c8ff9a`.
- Signature prop: the watering can, with the seed-with-two-leaves sigil and a lime seam.

**Lio Briarshot** (Grove, Epic, Overgrowth: turns the most common other colour into Grove)
- Silhouette: lean archer, a bow grown from a living branch, one sleeve of vines, swept pale-wood hair.
- Palette: leaf green, pale wood, thorn-red berries as the secondary accent, gold trim, lime glow. Floating element:
  three thorn-shaped shards of lime light.
- Signature prop: the living bow with a bud near the grip, the seed sigil and a lime seam.

**Dawn Kestrel** (Sun, Common, Glare: the boss's next attack waits 2 more moves)
- Silhouette: slim, a pointed falconer's hood, a cloak cut in chevron feathers, a round brass mirror shield.
- Palette: gold `#ffd24a`, sky white, light sand, burnt umber shadow `#4a3410`, white-gold glow `#fff6c8`.
- Signature prop: the mirror shield with the Sun sigil (a ring with four short rays) at its centre and a white-gold
  seam round its rim.

**Orrin Stonevow** (Sun, Rare, Bulwark: shields himself, guards his neighbours)
- Silhouette: blocky, stepped sandstone armour, a square helm with a cracked visor, a tower shield as tall as he is.
- Palette: sandstone, brass trim, burnt umber, gold glow in the cracks, weathered verdigris teal as the one secondary
  accent. Moving part: a long teal cloth tabard. (Teal, not red, because a red glow in his visor crack is his
  low-health tell.)
- Signature prop: the tower shield, a sandstone slab with a brass rim, the Sun sigil in relief and glowing cracks.

**Garro Sunhammer** (Sun, Legendary, Sunforge: Rush, matches hit 50% harder)
- Silhouette: massive, bald, a huge braided beard, a smith's apron, bare arms, a sun-disc hammer.
- Palette: brass, burnt umber, white-gold glow, deep gold. Seams glow along his bare arms, shoulders and neck. Particle
  trail: forge sparks.
- Signature prop: the hammer, its head a thick brass disc embossed with the Sun sigil, a white-gold seam round its rim.

**Vey Duskling** (Dusk, Common, Shade Mark: the boss takes 50% more for 4 moves)
- Silhouette: small, an oversized hooded scarf up to the nose, a stub of charcoal.
- Palette: violet `#b67bff`, smoke grey, charcoal, plum black shadow `#241238`, lilac glow `#e6ccff`.
- Signature prop: the charcoal stub in a small brass holder with the crescent-over-a-dot sigil and a lilac seam.

**Quill Marrow** (Dusk, Epic, Stash: files a Dusk gem away for later)
- Silhouette: hunched archivist, an oversized quill, a satchel of tiny drawers, a monocle.
- Palette: violet, ink black, parchment as the secondary accent, gold trim, lilac glow. Floating element: small glowing
  paper slips and ink drops circling him.
- Signature prop: the quill, a violet feather with a dark silver nib, the Dusk sigil on the nib and a lilac seam along
  the shaft.

**Ione Duskward** (Dusk, Legendary, Night Cut: hits harder the more the team is hurt)
- Silhouette: very thin, a long coat with a high stiff collar and ragged hem, ragged hair, a single curved blade.
- Palette: plum black, cold silver, lilac edge light. Seam down the side of her neck and along the blade. Particle
  trail: slow lilac motes.
- Signature prop: the crescent blade in cold silver with the Dusk sigil by the guard and a lilac seam along its edge.
- Pose: the art direction and the code bust show her from behind. The card bust keeps that, but turns her head back
  over her shoulder so one eye shows, since the full-bar glow lights the portrait's eyes.

## Chat 1: Pyra Flint (Ember)

### Message 1: setup and card bust (save as `pyra-flint.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Pyra Flint, a small, wiry young woman in her early twenties, a spark-happy blacksmith's apprentice of the Ember element. Bright, eager amber eyes with glowing orange pupils, a wide reckless grin, a smudge of soot across the bridge of her nose, warm light-brown skin with a scatter of tiny pale spark-burn freckles on her cheeks. Short spiky coral-red hair that sticks up in sharp points like flame tongues, singed darker at the tips. A simple working outfit with few pieces: a soot-grey work jacket with the sleeves torn off, a coral-red scarf knotted at her throat, a thick leather belt with plain brass rivets, and a short coral cape cut into ragged flame-tongue points at the hem. Signature: an oversized iron gauntlet on her right arm, far too big for her, reaching from her fingers to past her elbow, with a chunky flint-striker plate across the knuckles, a three-tongued flame sign stamped on the back of the hand, and a thin glowing amber crack line running along its seams. Amber sparks spit from the striker. Colours: coral red, soot grey, dark iron, a little plain brass, amber glow. Expression: cocky and eager, about to hit something.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line. She raises the huge gauntlet as a fist beside her face so it fills one side of the frame from her shoulder up, sparks fanning off the striker toward the viewer and lighting her grin; her spiky hair breaks the top of the silhouette; amber rim light on the right edge of her hair and face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

## Chat 2: Brann Ashward (Ember)

### Message 1: setup and card bust (save as `brann-ashward.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, hood, beard, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Brann Ashward, a broad, sturdy old man in his sixties, a fire warden of the Ember element who keeps one coal alive for everyone. Kind, tired, deep-set eyes that glow soft ember orange, deep laugh lines, a strong nose, weathered pale skin with smudges of ash on his cheekbones. A thick grey-white beard falling to his chest, a few tiny ember sparks caught in it. A deep hood of ash-grey wool pulled over his head, part of a heavy layered ash-grey mantle over warm grey robes, the mantle lined in ember orange, with gold filigree trim shaped like small square lantern cages each holding a circle. His forearms are bare where the sleeves are pushed back, and thin glowing ember-orange crack lines run across the skin of both forearms like cracks in a cooling coal. Signature: a lantern staff taller than himself, a dark iron staff topped by a square iron lantern cage with a round glass globe inside holding one glowing coal, a three-tongued flame sign worked into the cage, and a thin glowing amber crack line running down the staff. Ash flakes and small ember motes drift upward around him, rising, never falling. Colours: ash grey, warm grey, ember orange, gold, amber glow. Expression: gentle, steadfast, quietly warm.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. He holds the staff upright beside him in one hand, the glowing seams on that forearm visible, the lantern cage just beside and a little above his hooded head, its warm light falling across his face and beard from the side; ash and embers rise past him; amber rim light on the right edge of his hood. The whole lantern stays inside the frame. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 3: Pell Shoreling (Tide)

### Message 1: setup and card bust (save as `pell-shoreling.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Pell Shoreling, a lanky, cheerful young man of about twenty, a tide-pool forager of the Tide element who shares everything he catches. Friendly sea-blue eyes with glowing foam-white pupils, a big open grin, a sunburnt nose with sandy freckles, tanned skin with a faint salt sheen. Messy wind-tangled sand-blond hair with one thin braid behind his left ear threaded with a small white shell bead. A long thin neck and long thin arms. A simple outfit with few pieces: a loose sleeveless sea-blue tunic, a sand-coloured wrap belt, a fishing net slung over one shoulder like a shawl with small cork floats, a cord necklace with a single white shell, plain brass rings on the net cord. Signature: a long reed pipe taller than he is, held like a spear, wrapped in sea-blue cord, with a pointed white shell as its spear tip, a curl closing on itself carved near the mouthpiece, and a thin glowing foam-cyan crack line running along the reed. Tiny glowing water droplets and bubbles float around him. Colours: sea blue, sand, foam white, ink navy shadows, foam-cyan glow. Expression: open, generous, laughing.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. The reed pipe crosses his chest in one long diagonal from the lower left corner to the upper right, its shell tip past his shoulder and inside the frame, a single bubble drifting from the mouthpiece; his messy bare head breaks the top of the silhouette; foam-cyan rim light on the right edge of his hair and face, a few droplets drift past. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 4: Oska Deepfang (Tide)

### Message 1: setup and card bust (save as `oska-deepfang.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Oska Deepfang, a tall, long-limbed woman in her late twenties, a deep-water hunter of the Tide element who waits for the tide to turn and then takes everything. Narrow, predatory eyes with glowing cyan irises, a slow sharp smile showing slightly pointed canines, cool blue-grey skin with faint darker stripes across her cheekbones and shoulders, and three thin pale scar lines on the left side of her neck like gills. Very long, heavy, wet ink-black hair with a navy sheen, falling past her waist, a few bone beads woven in. She stands hunched, shoulders rolled forward, long arms. She wears a fitted ink-navy bodysuit with a rough sharkskin texture, bone-white armour plates at the shoulders cut in hooked crescents, gold filigree trim shaped like curling wave crests, a wrap of torn navy cloth at her waist, and a necklace of large bone-white shark teeth. Signature: a hooked glaive with a long dark pole and a bone-white blade curved like a fishhook, a curl closing on itself engraved on the blade, and a thin glowing cyan crack line along its cutting edge. Floating around her in a slow ring: small tooth-shaped shards of glowing cyan water. Colours: ink navy, bone white, cyan glow, a touch of gold. Expression: patient, predatory, a slow knowing smile.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line. She is hunched forward toward the viewer, head low, eyes looking up from under her wet hair; the glaive rests across her shoulders behind her neck, its hooked bone-white blade curling up over her head so the hook breaks the top of the silhouette, inside the frame; the shark-tooth necklace shows at her collar; the cyan tooth shards circle her; cyan rim light on the right edge of her hair and face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

## Chat 5: Moss Tender (Grove)

### Message 1: setup and card bust (save as `moss-tender.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hat, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Moss Tender, a short, round, cheerful young woman in her twenties, a village gardener of the Grove element who cheers everyone else on. A round face with rosy brown cheeks, warm leaf-green eyes with glowing lime pupils, a beaming gap-toothed smile, and a smudge of soil on her left cheek. Curly chestnut-brown hair in two short puffy bunches poking out under her hat. A huge round straw hat, much wider than her shoulders, with a moss-green band, small green sprouts growing along the brim and one curly seedling growing out of the crown. A simple outfit with few pieces: a moss-green smock with straw-yellow patches, a soil-brown apron with seed pockets, rolled sleeves, plain brass buttons. Signature: a battered moss-green watering can with a long spout, a seed with two leaves hammered into its side, and a thin glowing lime crack line along its seam; glowing light-green droplets spill from the spout. Tiny glowing seeds and leaves drift around her. Colours: moss green, straw yellow, soil brown, forest-green shadows, lime glow. Expression: cheering, beaming, encouraging.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line. The huge hat brim makes a wide flat disc across the top of the picture, tipped back so her whole face shows, sprouts bobbing on it, the entire brim inside the frame; she hugs the watering can to her chest with both arms, its spout pointing up and out to one side with a few glowing droplets spilling; lime rim light on the right edge of the hat and her face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

## Chat 6: Lio Briarshot (Grove)

### Message 1: setup and card bust (save as `lio-briarshot.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Lio Briarshot, a lean, cocky young man in his twenties, an archer of the Grove element who rewrites the field to suit his shot. Sharp green eyes with glowing lime pupils, a smug lopsided smirk, a thin thorn scratch across the bridge of his nose, light olive skin. Swept-back pale-wood blond hair, tousled, with a thorny twig and two red berries tucked behind his right ear. His left sleeve is made entirely of living green vines that wrap down his arm to his fingers, with tiny leaves and red berries; his right arm wears a fitted leaf-green leather sleeve and an archer's bracer. A fitted leaf-green jacket with a high collar, pale-wood toggles, gold filigree trim shaped like curling thorns, and a quiver strap across his chest. Signature: a living bow grown from one curved branch of pale wood, longer than he is tall, still sprouting leaves and small red berries, with a bud near the grip that opens and closes, a seed with two leaves carved into the grip, and a thin glowing lime crack line along its length. Floating around him: three thorn-shaped shards of glowing lime light circling slowly. Colours: leaf green, pale wood, thorn-red berries, gold, lime glow. Expression: show-off, smug, one eyebrow raised.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. He holds the bow upright beside him so its upper limb rises past his head as a tall vertical line with the bud open near the top, inside the frame; he twirls an arrow between the fingers of his vine hand near his chin; the three lime thorn shards circle him; lime rim light on the right edge of his hair and face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 7: Dawn Kestrel (Sun)

### Message 1: setup and card bust (save as `dawn-kestrel.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hood, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Dawn Kestrel, a slim young woman in her twenties, a lookout of the Sun element who sees trouble first and stares it down. Sharp golden eyes with white-gold pupils like a hawk's, an intent unblinking stare, a straight nose, light tan skin, and a thin stripe of gold paint running down from each eye like a falcon's marking. Short sandy hair escaping the front of her hood. A close-fitting falconer's hood in sky white with a pointed beak-like tip over the brow, a short cloak cut into sharp chevron feathers like folded wings over her shoulders, a light sand leather jerkin with plain brass buckles, and a leather falconer's glove on her left hand. Signature: a round polished brass mirror shield as wide as her torso, a ring with four short rays raised at its centre, and a thin glowing white-gold crack line running round its rim. Small white-gold glints and light motes drift around her. Colours: gold, sky white, light sand, burnt umber shadows, white-gold glow. Expression: alert, unflinching, staring trouble down.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, her body turned 30 degrees to the left and her face toward the viewer, eyes on the upper third line. She holds the round mirror shield up at her shoulder, angled so a bright white-gold starburst flashes off its face; the pointed tip of her hood is the top of her silhouette and the chevron feather cloak makes sharp points at her shoulders; white-gold rim light on the right edge of her hood and face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

## Chat 8: Orrin Stonevow (Sun)

### Message 1: setup and card bust (save as `orrin-stonevow.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, helm, armour, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Orrin Stonevow, a broad, blocky man in his forties, a sworn gate guard of the Sun element who takes the hit meant for you. A square sandstone helm built in stepped layers, with a visor covering his face down to the cheekbones; a jagged crack runs diagonally across the visor over his left eye, warm gold light glowing from inside it, and his eyes show as two glowing white-gold slits. Below the visor: a square jaw, short grey-brown stubble, a firm calm mouth, dark brown skin. Sandstone armour made of stepped square plates like a terraced wall, stepped pauldrons, brass trim with gold filigree in square step patterns, gold light glowing faintly through small cracks in the stone. A long weathered verdigris-teal cloth tabard hangs from his chest plate, its frayed edges stirring in the wind. Signature: a tower shield as tall as he is, a sandstone slab with a brass rim, a ring with four short rays carved in relief at its centre, and thin glowing gold crack lines running through it. Dust motes and small gold glints drift around him. Colours: sandstone, brass, burnt umber shadows, verdigris teal, gold glow. Expression: steady, protective, immovable.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. The top of the tower shield rises beside him as a tall flat vertical slab with its carved sun sign, inside the frame; his square helm and stepped pauldrons make a blocky silhouette; the visor crack glows gold; the teal tabard shows at his chest; gold rim light on the right edge of his helm. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

Orrin is the one Rare without art, so he gets the full Rare set (user decision, 14 Dec): messages 2 to 7 below, in the
format of `docs/rare-heroes-chatgpt-messages.md`. Send them in this same chat after the user picks the bust. He must
read apart from Sola Brightstep, the other Sun Rare: she is small, airy and open, he is a broad, closed sandstone block
that never leaves the ground. Cutscene: the `-char` layer is him slamming the tower shield down in front of him toward
the camera, braced behind it, gold light bursting through its cracks. The `-fx` layer is Bulwark itself: sandstone
slabs stacking up round the frame edges into a stepped wall with gold light in the joints, plus one brass guard line
reaching sideways, so the read is "he walls himself in and takes the hit for his neighbours", never an attack.

### Message 2: splash art (save as `orrin-stonevow-splash.png`)

```text
Same character as the bust you just made, keep his helm, cracked visor, armour, teal tabard and colours exactly. Tall 2:3 portrait image. Full character splash art, the big reveal image when he is unlocked: a heroic low-angle shot of him kneeling on one knee behind the tower shield planted in the ground in front of him, one gauntlet braced on its brass rim, at the top of a sandstone city gate. A storm of dark shadowy strikes crashes into the front of the shield and breaks apart; sunlight bursts out through the glowing cracks in the shield in hard white-gold beams. Behind him, two smaller allies shelter in the shield's shadow, only their outlines in soft focus. Dust and chips of stone fly, his teal tabard whips in the wind, a dawn sky of burnt umber and gold behind the gate towers, heavy bloom, light rays, out-of-focus dust and gold glints in the foreground. Strong diagonal composition from lower left to upper right, his visor crack glowing gold and sharp. Fills the frame edge to edge.
```

### Message 3: ultimate cut-in (save as `orrin-stonevow-cutin.png`)

```text
Same character, keep his helm, visor crack and stubble exactly. Wide 3:2 landscape image. Ultimate ability cut-in close-up: an extreme close-up of his helm and jaw from the visor slits to the chin, turned slightly toward the viewer, the instant he raises the shield. His eyes blaze white-gold through the visor slits, the diagonal crack over his left eye pouring gold light, a firm set mouth under the stubble, the brass rim of the tower shield rising across the edge of the frame, dust and stone chips flying past. Half his face lit bright gold from the side, the other half in deep burnt umber shadow. Painted speed streaks in gold and verdigris teal sweep across the background like a falling wall, over a dark blur of sandstone. High-energy, dramatic, anime cut-in style.
```

### Message 4: cutscene pose layer (save as `orrin-stonevow-char.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Cutscene action pose, strong perspective and foreshortening, camera low and close: he slams the tower shield down in front of him toward the viewer, its bottom edge striking the ground, the shield huge in the foreground with its carved sun sign and every crack blazing white-gold, his square helm and stepped pauldrons braced behind its top edge, the visor crack glowing, one gauntlet gripping the brass rim, his teal tabard snapping sideways. Lit only by the gold light from the shield cracks, near-black umber shadows on the far side. The whole figure and shield in frame. Transparent background, no detached effects, no floor, no cast shadow, only him.
```

### Message 5: cutscene effect layer (save as `orrin-stonevow-fx.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Effect layer only, no people: a wall building itself. Square sandstone slabs fly in from the edges and stack into a stepped wall along the bottom and both sides of the image, each slab edged in brass with glowing gold light pouring from the joints between them and a ring with four short rays carved on the largest one. A wide hexagon of faint gold light hangs over the centre like a shield bubble. From one side a single bright brass line shoots sideways out of the frame, as if reaching to protect someone next to him. Dust bursts and stone chips scatter toward the viewer, bloom and light rays, the centre left fairly clear. Transparent background.
```

### Message 6: cutscene background (save as `orrin-stonevow-bg.png`)

```text
Match this chat's colours, but do not draw the character. Tall 2:3 portrait image. Background only, no people: the inside of a huge sandstone city gate at dawn, stepped walls and terraced arches, a massive brass-banded gate barred shut, worn verdigris-teal banners hanging still, brass braziers glowing gold, dust drifting through shafts of low golden sunlight from arrow slits. Mostly dark, lit by burnt umber and gold glow. Low detail in the centre where a character will stand, extra empty space at every edge for a slow camera push, a little softer and darker than the character art.
```

### Message 7: full figure for the game body (save as `orrin-stonevow-figure.png`)

```text
Same character, keep everything identical. Tall 2:3 portrait image. Full body, helm to boots, standing square and planted in a calm three-quarter pose, feet wide, the tower shield resting on the ground beside him as tall as he is with one gauntlet on its brass rim, the visor crack glowing gold, the teal tabard hanging down the front of his stepped armour, a little dust settling around his boots. Whole figure and shield in frame with margin, feet visible. Transparent background, no floor, no cast shadow, only him.
```

## Chat 9: Garro Sunhammer (Sun)

### Message 1: setup and card bust (save as `garro-sunhammer.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, beard, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Garro Sunhammer, a massive, powerful man in his fifties, a forge master of the Sun element who turns every second into a hammer blow. A bald head with a warm sheen, bushy brows, eyes that glow white-gold, ruddy bronze skin, and a huge burnt-umber beard braided at the end and bound with brass rings. Enormous bare arms and shoulders; thin glowing white-gold crack lines run along his arms, across his shoulders and up the side of his neck like cracks in hot metal. A heavy leather smith's apron with hammered brass plates, gold filigree trim shaped like sun rays, thick leather straps crossing his back, and a brass collar. Signature: a huge hammer whose head is a thick hammered brass disc, a ring with four short rays embossed on its face, and a thin glowing white-gold crack line running round its rim. Forge sparks and white-gold embers trail around him. Colours: brass, burnt umber, deep gold, white-gold glow. Expression: hearty, grinning, ready to work.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. The hammer rests on his shoulder so the round brass disc head sits beside his head, about as wide as his head, inside the frame; his bare arm gripping the haft shows its glowing seams; his shoulders fill the width of the picture; sparks drift past; white-gold rim light on the right edge of his head and beard. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 10: Vey Duskling (Dusk)

### Message 1: setup and card bust (save as `vey-duskling.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, hood, scarf, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Vey Duskling, a small, slight young man of about twenty, a prankster of the Dusk element who draws a target and lets the others hit it. Mischievous half-moon violet eyes with glowing lilac pupils, crinkled with a grin hidden under his scarf, pale skin, a little lilac crescent doodled on his own left cheekbone, and a few strands of smoke-grey hair falling over his eyes. A simple outfit with few pieces: an oversized hooded scarf of soft violet wool, the hood big and round over his head and the scarf wrapped up to his nose with frayed ends hanging, a smoke-grey tunic, plain brass pins, fingerless gloves smeared with charcoal. Signature: a short stub of charcoal in a small brass holder with a crescent over a dot scratched into it, a thin glowing lilac crack line along the charcoal. Faint glowing lilac crescent doodles hang in the air around him, fading at the edges. Colours: violet, smoke grey, charcoal, plum-black shadows, lilac glow. Expression: mischievous, eyes laughing over the scarf.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. His round hood and thick scarf make one soft oval silhouette with only his laughing eyes showing between them; he holds the charcoal up near his face mid-doodle, a glowing lilac crescent just drawn in the air beside him; lilac rim light on the right edge of his hood. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 11: Quill Marrow (Dusk)

### Message 1: setup and card bust (save as `quill-marrow.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep his face, monocle, hair, costume, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Quill Marrow, a thin, hunched man in his forties, an archivist of the Dusk element who files a piece away for exactly the right moment. Patient, sly violet eyes with glowing lilac pupils, the right eye behind a round gold-rimmed monocle on a fine chain, a long nose, pale parchment-toned skin, ink stains on his fingertips, neat grey-violet hair tied back with a few loose strands. A long violet archivist's robe with ink-black panels, gold filigree trim shaped like small label frames, an ink-black cowl over his shoulders, parchment slips tucked into his collar and sleeves. Strapped across his chest, a satchel built like a tiny cabinet, with rows of small drawers with brass pulls, one drawer half open and glowing lilac inside. Signature: an oversized ink quill as long as his arm, a violet feather with a dark silver nib, a crescent over a dot engraved on the nib, and a thin glowing lilac crack line along the shaft. Floating around him: a few small glowing parchment slips and drops of ink circling slowly. Colours: violet, ink black, parchment, gold, lilac glow. Expression: absorbed and pleased, a collector who has found the exact piece.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest, three-quarter view, his body turned 30 degrees to the left and his face toward the viewer, eyes on the upper third line. He leans forward, hunched, holding a small glowing violet six-sided gem between finger and thumb up to his monocle, its light catching the lens; the giant quill is tucked behind his shoulder so its feather rises high above his head as a tall curve, inside the frame; the drawer satchel shows at his chest; the slips and ink drops circle him; lilac rim light on the right edge of his hair and face. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only him.
```

## Chat 12: Ione Duskward (Dusk)

### Message 1: setup and card bust (save as `ione-duskward.png`)

```text
I'm making original character art for my own mobile game. Every image in this chat is the same character, so keep her face, hair, coat, colours and proportions identical in every image.

STYLE (use for every image in this chat): Premium anime-style gacha game character splash art at top-tier key visual quality. High-end semi-realistic anime rendering: clean thin dark-brown lineart, soft cel shading layered with painterly gradients, glossy detailed eyes with layered iris highlights, finely rendered hair strands. Intricate ornate costume with gold filigree trim, layered fabrics, jewellery and small accessories. Cinematic lighting: strong backlight and a coloured rim light, volumetric light rays, bloom on every glowing element, floating glowing particles and sparkles, shallow depth of field with soft out-of-focus particles in the foreground. Wind-swept hair and cloth, a sense of motion. Rich saturated colour in a clear element palette, deep shadows, bright highlights. No text, no logo, no watermark, no signature, no frame.

CHARACTER: Ione Duskward, a very thin, tall woman in her thirties, a mourner of the Dusk element who fights hardest when everyone else is falling. Pale silver-grey eyes with glowing lilac pupils, a grave, steady gaze, sharp gaunt cheekbones, cool pale skin, dark plum lips. Long plum-black hair cut unevenly so it ends in ragged points around her shoulders. A thin glowing lilac crack line runs down the side of her neck from her jaw to her collarbone. A long plum-black coat with a very high stiff collar that frames her head, cold silver trim shaped like thin crescents, a ragged hem. Signature: a single long, slim curved blade like a crescent, in cold silver, a crescent over a dot engraved by the guard, and a thin glowing lilac crack line along its edge. Slow lilac motes drift around her. Colours: plum black, cold silver, lilac edge light, very little else. Expression: grave, quiet, resolved.

IMAGE 1: Square image. Card portrait: head and shoulders, cropped mid-chest. She is seen from behind: her back and shoulders turned three-quarters away from the viewer, her head turned back over her right shoulder so her face in profile and one glowing eye look toward the viewer, eyes on the upper third line. The high stiff collar frames her head; the lilac seam glows on the visible side of her neck; the silver blade is held point up behind her so it makes one long thin crescent curve across the picture, inside the frame; plenty of empty dark space on one side; lilac rim light along her collar, hair and blade. Leave about 10% empty margin on every side and nothing important in the bottom 15%. Transparent background, no cast shadow, only her.
```

## Fix messages (send only when needed)

Drift:
```text
This version drifted from the character description. Redo it and match the description exactly: same face, eye colour, face marks, hair, hood, hat or helm, every costume piece and the signature prop on the side I described, same colours. Change only what I asked for.
```

Too plain:
```text
Push it further: more ornate costume detail and gold trim, stronger rim light and bloom, more glowing particles and light rays, a more dynamic camera angle. Same character, same composition.
```

Lost at card size:
```text
This will be shown very small, about the size of a thumbnail. Keep the character exactly the same, but make the silhouette bolder: the signature prop and the head shape must read clearly at a glance, with fewer small details crossing the outline and a clean gap between the figure and the edges.
```

Background not transparent:
```text
Same image, but with a fully transparent background: remove everything behind the character, no grey, no checkerboard pattern, no shadow.
```

Wrong shape:
```text
Same image, recomposed to the exact aspect ratio I asked for, with nothing important cut off at the edges.
```
