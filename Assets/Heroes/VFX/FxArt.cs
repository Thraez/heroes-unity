using System.Collections.Generic;
using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// Painted effect textures from docs/vfx-art-list.md, loaded from Resources/VFX/&lt;name&gt;. A sheet is one row of equal
    /// cells; <see cref="Get"/> cuts cell <c>cell</c> of <c>cells</c> as its own sprite. Every call returns null when the
    /// file is missing, so each effect keeps its code-drawn shape as the fallback. A PNG that imported as a plain texture
    /// is turned into a sprite here, so no import setting is needed.
    /// White textures (all but the grey fx-glow, fx-spark, fx-smoke, fx-ring, fx-impact, fx-dust, fx-crack, fx-gemshard and fx-contact-*, which take any tint) have their colour painted in: draw them with a white image colour and
    /// change only alpha. Additive ones start at intensity 1 to 1.5.
    /// </summary>
    public static class FxArt
    {
        static readonly Dictionary<(string, int, int), Sprite> cache = new Dictionary<(string, int, int), Sprite>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();   // the imported sprites, so Free can let them go with their texture

        /// <summary>Cells per sheet from the art list (names not here are single pictures).</summary>
        static readonly Dictionary<string, int> sheets = new Dictionary<string, int>
        {
            { "ember-tongue", 4 }, { "ember-coal", 4 }, { "tide-splash", 4 }, { "tide-drop", 4 }, { "tide-foam", 4 }, { "tide-bubble", 4 },
            { "grove-leaf", 4 }, { "grove-bloom", 4 }, { "grove-thorn", 4 }, { "grove-ward-chip", 4 }, { "sun-glint", 4 }, { "dusk-wisp", 4 },
            { "dusk-smoke", 4 }, { "fx-smoke", 4 }, { "fx-dust", 4 }, { "fx-impact", 4 }, { "fx-spark", 4 },
            { "colossus-debris", 4 }, { "rime-shard", 4 }, { "cinder-moth", 4 }, { "dusk-shard", 4 },
            { "fx-gemshard", 4 }, { "rime-spike", 4 }, { "ember-coal-heavy", 4 },
            { "vessa-anvil", 2 },   // Vessa's piece: the anvil, the hammer (Tools/flipbooks/blender/anvil.py)
            { "stone-shield", 2 }, { "sun-dent", 3 },   // Orrin: his shield whole and cracked, and three cracks of sun (Tools/flipbooks/blender/stone_shield.py)
            { "bark-plate", 3 },   // Thorne's plate: whole, cracked, nearly gone (Tools/flipbooks/blender/bark_plate.py)
        };

        /// <summary>How many cells the named sheet has (1 for a single picture).</summary>
        public static int Cells(string name) => name != null && sheets.TryGetValue(name, out var n) ? n : 1;

        // Pieces the art list calls weak at game size. Pick and Or leave them out, so an effect that asks for one keeps its
        // drawn shape until the painting is redone. Get still loads them for anyone who wants them anyway. Empty since the
        // four old ones (fx-crack, veil-ribbon, fx-spark, rime-sleet) were redone on 15 Dec.
        static readonly HashSet<string> weak = new HashSet<string>();
        // Bright on black, for FxMat.Add; every other piece is a cut-out for FxMat.Alpha.
        static readonly HashSet<string> additive = new HashSet<string>
        {
            "ember-tongue", "ember-coal", "ember-burst", "ember-wall", "sun-ray", "sun-flare", "sun-glint", "dusk-wisp", "dusk-slash",
            "dusk-sigil", "fx-glow", "fx-spark", "fx-ring", "fx-impact", "rime-sleet", "cinder-trail", "rime-front",
            "fx-crack", "fx-gemshard", "fx-contact-hook", "fx-contact-wedge", "fx-contact-arc", "tide-bubble", "cinder-moth-glow",
            "rime-burst", "sun-dome", "flip-sun-step", "flip-sun-orbit", "dusk-snap","dusk-thread", "veil-beam", "colossus-sweep-trail", "ember-arc",
            "flip-fire-burst", "flip-fire-stream", "flip-light-flash", "flip-shadow-wisp",
            "flip-lightning-strike", "flip-slash-arc", "flip-heal-bloom", "flip-portal-swirl", "flip-frost-burst",
            "flip-chain-1", "flip-chain-2", "flip-chain-3", "flip-ring", "flip-cast-fire", "flip-cast-shadow", "flip-cast-light", "flip-gather",
            "flip-shield-break", "flip-daze", "flip-counter-break", "flip-heal-rise", "flip-orb",
            "flip-kiln-jet",
            "flip-corona",
            "flip-rise",
            "flip-fuse-cross", "flip-fuse-rain", "flip-fuse-wave", "flip-rescue-light",
        };
        // Grey pieces that take any tint; every other piece has its colour painted in and wants a white tint.
        static readonly HashSet<string> grey = new HashSet<string>
        {
            "fx-glow", "fx-spark", "fx-smoke", "fx-ring", "fx-impact", "fx-dust", "fx-crack", "fx-gemshard",
            "fx-contact-hook", "fx-contact-wedge", "fx-contact-arc", "flip-dust-puff",
            "flip-ink-burst", "flip-ink-rise", "flip-hero-join",
            "flip-lightning-strike", "flip-slash-arc", "flip-heal-bloom", "flip-portal-swirl",
            "flip-chain-1", "flip-chain-2", "flip-chain-3", "flip-ring", "flip-smoke", "flip-tumble-shard", "flip-tumble-rock", "flip-gather",
            "flip-shield-break", "flip-daze", "flip-counter-break", "flip-heal-rise", "flip-orb",
            "flip-rise",
            "flip-fuse-cross", "flip-fuse-rain", "flip-fuse-wave", "flip-rescue-light", "flip-count-small", "flip-count-mid", "flip-count-big", "flip-count-loop",
        };

        // Moving pictures made by Tools/flipbooks (flips.py holds the same numbers; its scripts print the peak frame).
        static readonly Dictionary<string, FlipSheet> flips = new Dictionary<string, FlipSheet>
        {
            { "flip-fire-burst", new FlipSheet(5, 5, 25, 30, false, 8) },
            { "flip-fire-stream", new FlipSheet(6, 4, 24, 24, true, 18, true) },
            { "flip-water-wave", new FlipSheet(6, 4, 24, 20, true, 18, true) },
            { "flip-dust-puff", new FlipSheet(6, 4, 24, 30, false, 12, true) },
            { "flip-leaf-swirl", new FlipSheet(6, 5, 30, 30, false, 15, true) },
            { "flip-light-flash", new FlipSheet(5, 4, 20, 30, false, 4) },
            { "flip-shadow-wisp", new FlipSheet(6, 5, 30, 18, true, 7, true) },
            { "flip-ice-shatter", new FlipSheet(6, 4, 24, 30, false, 4) },
            { "flip-water-burst", new FlipSheet(6, 4, 24, 40, false, 8, true, 10, 17) },   // fast, and gone before its drops hang in the air: the caller throws real ones
            { "flip-lightning-strike", new FlipSheet(5, 4, 20, 30, false, 2, true) },   // frame 5 is brighter but shows two bolts at once
            { "flip-slash-arc", new FlipSheet(5, 4, 20, 30, false, 4) },
            { "flip-heal-bloom", new FlipSheet(6, 5, 30, 20, true, 12, true) },
            { "flip-finisher", new FlipSheet(4, 4, 16, 18, false, 6, true) },        // 384 px cells
            { "flip-shadow-burst", new FlipSheet(6, 5, 30, 30, false, 16) },
            { "flip-root-burst", new FlipSheet(6, 5, 30, 30, false, 8, true) },
            { "flip-portal-swirl", new FlipSheet(4, 4, 16, 14, true, 12) },          // 320 px cells (384 until 18 Dec: memory)
            { "flip-frost-burst", new FlipSheet(5, 5, 25, 30, false, 6, false, 7, 13) },           // gone before its mist fills the square cell
            // the Blender sheets (heroes-art-raw/vfx-2), packed smaller by Tools/flipbooks/pack_vfx2.py: the grids here are the game copies'
            { "flip-chain-1", new FlipSheet(4, 2, 8, 30, false, 3) },                // board, 176 px cells
            { "flip-chain-2", new FlipSheet(4, 2, 8, 15, false, 2) },                // board, every second frame, 200 px
            { "flip-chain-3", new FlipSheet(5, 2, 10, 15, false, 3) },               // board, every second frame, 224 px
            { "flip-ring", new FlipSheet(4, 4, 16, 30, false, 6) },                  // a flat ring, 336 x 136 cells
            { "flip-smoke", new FlipSheet(5, 4, 20, 30, false, 5, true) },           // 192 px
            { "flip-cast-fire", new FlipSheet(5, 4, 20, 30, false, 7) },             // 288 px cells, a hero's cast
            { "flip-cast-shadow", new FlipSheet(5, 4, 20, 30, false, 7, false, 16, 20) },
            { "flip-cast-leaf", new FlipSheet(5, 4, 20, 30, false, 8, false, 16, 20) },
            { "flip-cast-light", new FlipSheet(5, 4, 20, 30, false, 6) },
            { "flip-cast-water", new FlipSheet(5, 4, 20, 30, false, 7) },            // 288 x 186 cells: the raw cell's middle is 0.375 up
            { "flip-gather", new FlipSheet(6, 4, 24, 30, false, 17) },               // 256 px; draws in and snaps on frame 19 (BossStage.Attack)
            { "flip-tumble-shard", new FlipSheet(4, 4, 16, 30, true, 0) },           // 128 px loops, one a particle
            { "flip-tumble-rock", new FlipSheet(4, 4, 16, 30, true, 0) },
            { "flip-tumble-leaf", new FlipSheet(4, 4, 16, 30, true, 0) },
            // round 2 (docs/chatgpt-effects-2.md)
            { "flip-shield-break", new FlipSheet(4, 3, 12, 15, false, 5) },         // every second frame, 160 px: a hero's shield runs out (HeroesFx.Hurt)
            { "flip-daze", new FlipSheet(4, 4, 16, 20, true, 0) },                  // 208 x 128 cells, the band of a tilted ring: stars round a dazed boss's head
            // round 3
            { "flip-counter-break", new FlipSheet(5, 4, 20, 24, false, 5, false, 12, 20) },   // 256 px: a shell cracks, bursts on frame 4 and leaves a glow (BossStage.MegaBreak)
            { "flip-heal-rise", new FlipSheet(3, 4, 12, 15, false, 4, true, 9, 12) },          // every second frame, 168 x 174: ribbons rise beside a healed hero's face (HeroesFx.HealRise)
            { "flip-corona", new FlipSheet(4, 3, 12, 14, true, 3) }, { "flip-dusk-shatter", new FlipSheet(4, 3, 12, 24, false, 2, true) }, { "flip-shade", new FlipSheet(4, 3, 12, 16, true, 0, true) },   // Wren, Tools/flipbooks/blender: 176, 192 and 128 px cells
            { "flip-sun-step", new FlipSheet(4, 4, 16, 24, false, 6) }, { "flip-sun-orbit", new FlipSheet(4, 4, 16, 13, true, 6) },   // Sola, Tools/flipbooks/blender/sun_ribbons.py: 200 x 200 and 200 x 100 cells
            { "flip-bomb", new FlipSheet(4, 4, 16, 9, true, 0, true) }, { "flip-powder", new FlipSheet(5, 2, 10, 14, false, 4) },   // Tamsin, Tools/flipbooks/blender/bomb.py and powder.py: 160 x 192 parts that BombProp and ShortFuse lay together, and a powder blast, 230
            { "flip-kiln", new FlipSheet(5, 4, 20, 9, true, 0, true) }, { "flip-kiln-jet", new FlipSheet(6, 2, 12, 30, false, 7, true) },   // Vessa: 144 x 184 parts of her kiln that KilnProp lays together, and its fire, 168 x 224
            { "flip-bark-plate", new FlipSheet(6, 4, 24, 24, false, 9, true) },      // 160 px: Thorne's plate grows on frames 0 to 9 and bursts on 10 to 23; BarkPlates plays the halves
            { "flip-gate-split", new FlipSheet(4, 3, 12, 24, false, 2, true) },      // 208 px: a cell of the column Gate Slam splits, bark boards torn open (GateRift), Tools/flipbooks/blender/gate_split.py
            { "flip-bark-root", new FlipSheet(8, 2, 16, 60, false, 6, true) },       // 104 x 200, one board cell of a root that climbs a column
            { "flip-shield-ram", new FlipSheet(5, 2, 10, 24, false, 1, true) }, { "flip-shield-fall", new FlipSheet(4, 3, 12, 20, false, 1, true) },   // Orrin's stone shield bursts on the boss (216 px) and falls to pieces in front of a hero (176 px)
            { "flip-rise", new FlipSheet(4, 3, 12, 12, false, 4, false, 10, 12) },  // 200 px: wings of light behind a hero who stands up again (FeatureFx.Revive), Tools/flipbooks/blender/rise.py
            { "flip-tide-surge", new FlipSheet(2, 6, 12, 24, false, 6, true) },       // 432 x 144: High Tide's wave, foot melted away (BoardFx.Tide)
            { "flip-oska-shark", new FlipSheet(4, 3, 12, 24, true, 3, true) },         // 136 x 256, nose down: bites shut on frames 5 and 11 (DiveShark, Surge)
            { "flip-pell-net", new FlipSheet(4, 3, 12, 20, false, 5) }, { "flip-pell-bag", new FlipSheet(4, 2, 8, 24, false, 7, true) },   // 208 and 136 px: his net opens to frame 5 and shuts round the boss; the bag round one gem (CastNet, BoardFx.Net)
            { "flip-tide-crown", new FlipSheet(4, 3, 12, 20, false, 5, true, 7, 11) },  // 184 x 108: the splash Mirel's piece sits in, front half only (BuoyWater)
            { "flip-spring-bloom", new FlipSheet(5, 4, 20, 24, false, 9) }, { "flip-spring-burst", new FlipSheet(4, 3, 12, 16, false, 3) }, { "flip-spring-twig", new FlipSheet(2, 4, 8, 16, false, 7) }, { "flip-seedpod", new FlipSheet(4, 2, 8, 12, false, 7) }, { "flip-tumble-petal", new FlipSheet(4, 4, 16, 20, true, 8) },   // Linnea, Tools/flipbooks/blender/spring_petals.py: 136, 184, 200 x 56, 144 x 96 and 64 px cells
            { "flip-briar-arrow", new FlipSheet(2, 4, 8, 16, true, 0) }, { "flip-briar-snap", new FlipSheet(4, 4, 16, 26, false, 5, false, 14, 15) },   // Lio, Tools/flipbooks/blender/briar.py: 240 x 80, and 224 px: thorns shut round a gem on frame 6 and burst
            { "flip-ink-burst", new FlipSheet(4, 4, 16, 28, false, 5) }, { "flip-ink-rise", new FlipSheet(4, 3, 12, 18, false, 5, true) },   // Quill, Tools/flipbooks/ink.py: 224 px, and 128 x 160: grey, so the tint colours the edge of the ink
            { "flip-orb", new FlipSheet(4, 4, 16, 20, true, 0) },                  // 180 x 128 cells: a ball of energy with two rings (not played yet)
            { "flip-fathom-deep", new FlipSheet(4, 2, 8, 11, true, 0) }, { "flip-fathom-rise", new FlipSheet(4, 3, 12, 17, false, 6, true) }, { "flip-fathom-crown", new FlipSheet(4, 3, 12, 22, false, 5, true) }, { "flip-fang", new FlipSheet(2, 4, 8, 14, true, 0, true) },   // Halda: black water 240 x 100, the deep under the boss 232 x 336, the splash out of the hole 384 x 208, her eel 512 x 80 (6 frames swim, 2 with its jaw open)
            // a piece of the Rime Warden's ice wall, 208 x 128: it grows to frame 7, then loses a layer on 8 to 14, 15 to 21 and 22 to 29 (Boss/IceWall.cs steps through it)
            // a dark curtain of the Veil Tyrant, 144 x 672: it falls open on 0 to 7, sways on 8 to 15 and tears down on 16 to 23 (Boss/DarkCurtain.cs steps through it)
            { "flip-dark-curtain", new FlipSheet(12, 2, 24, 14, false, 7, true) },
            { "flip-ice-wall", new FlipSheet(5, 6, 30, 20, false, 7) },
            // Lab 'lure', 192 px: four loops of 12, fire behind and in front of a gem, then water behind and in front (Boss/LureFx.cs steps through them)
            { "flip-lure", new FlipSheet(8, 6, 48, 12, false, 3) },
            // round 3 of the ChatGPT sheets (docs/chatgpt-effects-3.md, Tools/flipbooks/pack_vfx4.py): the swarm drowns, a freed hero's light flies home (184 x 104, its head right of the middle), a scrap of the curtain
            { "flip-pool-splash", new FlipSheet(6, 4, 24, 30, false, 8, true) }, { "flip-rescue-light", new FlipSheet(4, 2, 8, 14, true, 0) }, { "flip-tumble-cloth", new FlipSheet(4, 4, 16, 24, true, 0) },
            // Lab 'fuselink': two special gems fused, simulated in Blender (Tools/flipbooks/fuse_sim.py, fuse_pack.py), played by FusionFx
            { "flip-fuse-cross", new FlipSheet(5, 4, 20, 48, false, 5, true) },      // 256 x 160: one arm of the wide cross, torn from the left edge to the right
            { "flip-fuse-rain", new FlipSheet(5, 4, 20, 40, false, 8, true) },       // light thrown up from 0.38 of its height, then falling
            { "flip-fuse-wave", new FlipSheet(5, 4, 20, 48, false, 11) },            // 288 px: one wave over the whole board
            // The Last Folio (docs/chatgpt-jobs-6.md, Tools/flipbooks/pack_vfx6.py): three claw cuts, the front of a wing beat in the middle of its cell, pages pulled in to a flash on frame 20, pages thrown out, one page that tumbles; a page on the board that folds into a bird, or tears
            { "flip-folio-claw", new FlipSheet(6, 4, 24, 30, false, 5) }, { "flip-folio-gust", new FlipSheet(6, 4, 24, 30, true, 0) }, { "flip-folio-gather", new FlipSheet(6, 4, 24, 30, false, 14) }, { "flip-folio-burst", new FlipSheet(6, 4, 24, 30, false, 8) },
            { "flip-folio-scrap", new FlipSheet(6, 4, 24, 30, true, 0) }, { "flip-page-fold", new FlipSheet(6, 4, 24, 30, false, 14) }, { "flip-page-tear", new FlipSheet(6, 4, 24, 30, false, 10) },
            // menus (Job L, docs/chatgpt-jobs-5.md), played by MenuFlip: chips fly off a landing star, light rises behind a hero who joins
            // jobs 7 (docs/chatgpt-jobs-7.md, Tools/flipbooks/pack_vfx7.py): the rings behind the chain counter, small, middle, big and the one that turns while the chain runs; a hit on the hero's cage, and the cage that bursts
            { "flip-count-small", new FlipSheet(4, 3, 12, 30, false, 3) }, { "flip-count-mid", new FlipSheet(5, 4, 20, 30, false, 8) }, { "flip-count-big", new FlipSheet(5, 4, 20, 30, false, 6) }, { "flip-count-loop", new FlipSheet(4, 3, 12, 15, true, 0) },
            { "flip-vault-lock", new FlipSheet(4, 4, 16, 30, false, 5) }, { "flip-vault-burst", new FlipSheet(5, 4, 20, 30, false, 8) }, { "flip-vault-glow", new FlipSheet(4, 3, 12, 12, true, 0) },   // jobs 8 (Tools/flipbooks/pack_vfx8.py): a lock of the vault opens, the door opens, the light in the open door
            { "flip-cage-hit", new FlipSheet(4, 4, 16, 30, false, 5) }, { "flip-cage-break", new FlipSheet(5, 4, 20, 30, false, 5) },
            { "flip-star-land", new FlipSheet(6, 4, 24, 30, false, 3) }, { "flip-hero-join", new FlipSheet(6, 4, 24, 30, false, 12, true) },
        };

        /// <summary>Every flipbook by name.</summary>
        public static IEnumerable<string> Flips => flips.Keys;
        /// <summary>The grid, speed and loop of a flipbook, or null when the name is not one. It does not look for the file: ask <see cref="Usable"/> for that.</summary>
        public static FlipSheet Flip(string name) => name != null && flips.TryGetValue(name, out var f) ? f : null;

        /// <summary>True for the pieces the art list says to hold back for now (none at the moment).</summary>
        public static bool Weak(string name) => name != null && weak.Contains(name);
        /// <summary>True when the piece is bright on black and goes on an additive material.</summary>
        public static bool Additive(string name) => name != null && additive.Contains(name);
        /// <summary>True when the piece is grey and takes an element tint; false means draw it white.</summary>
        public static bool Tintable(string name) => name != null && grey.Contains(name);

        /// <summary>True when the painting is there and is not one of the weak pieces: the test before swapping a drawn shape.</summary>
        public static bool Usable(string name) => !Weak(name) && Has(name);

        /// <summary>Like <see cref="Get"/>, but null for a weak piece too, so the caller keeps its drawn shape.</summary>
        public static Sprite Pick(string name, int cell = 0) => Weak(name) ? null : Get(name, cell);

        /// <summary>
        /// The painted sprite, or the drawn <paramref name="fallback"/> shape when the file is missing or the piece is weak.
        /// <paramref name="painted"/> says which one came back, so the caller can pick the tint, size and brightness.
        /// </summary>
        public static Sprite Or(string name, int cell, FxShape fallback, out bool painted)
        {
            var s = Pick(name, cell);
            painted = s != null;
            return painted ? s : FxTex.Get(fallback);
        }

        /// <summary>The whole texture, or null when the file is missing.</summary>
        public static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (texCache.TryGetValue(name, out var t)) return t;
            var s = Resources.Load<Sprite>("VFX/" + name);
            t = s != null ? s.texture : Resources.Load<Texture2D>("VFX/" + name);
            texCache[name] = t; if (s != null) made[name] = s;
            return t;
        }

        // Sheets whose soft foot, thin edges or dark blends show blocks at ASTC 5x5 when they are enlarged as on a phone: these keep 4x4 (SheetPackingTests).
        static readonly HashSet<string> fine = new HashSet<string> { "flip-tide-surge", "flip-tide-crown", "flip-cast-water", "flip-bark-plate", "flip-shadow-burst", "flip-water-burst" };

        /// <summary>The side of the ASTC blocks a flipbook is packed in on a phone. ArtPostprocessor.Android reads it too.</summary>
        public static int PhoneBlock(string sheet) => fine.Contains(sheet) ? 4 : 5;

        /// <summary>What a flipbook weighs on a phone: 16 bytes for each block.</summary>
        public static long PhoneBytes(string sheet, int width, int height) { int k = PhoneBlock(sheet); return 16L * ((width + k - 1) / k) * ((height + k - 1) / k); }

        /// <summary>Flipbooks loaded so far and what they weigh on a phone, for measuring.</summary>
        public static int LoadedFlips(out long bytes)
        {
            int n = 0; bytes = 0;
            foreach (var name in flips.Keys) if (texCache.TryGetValue(name, out var t) && t != null) { n++; bytes += PhoneBytes(name, t.width, t.height); }
            return n;
        }

        /// <summary>True when the picture is in memory now. Does not load it.</summary>
        public static bool Loaded(string name) => name != null && texCache.TryGetValue(name, out var t) && t != null;

        /// <summary>Takes a picture out of memory, its cut cells too. Nothing may show it any more; the next use loads it again.</summary>
        public static void Free(string name)
        {
            if (!Loaded(name)) return;
            var t = texCache[name]; texCache.Remove(name);
            foreach (var key in new List<(string, int, int)>(cache.Keys))
            {
                if (key.Item1 != name) continue;
                var cut = cache[key]; cache.Remove(key); if (cut == null) continue;
                if (Application.isPlaying) Object.Destroy(cut); else Object.DestroyImmediate(cut);
            }
            if (made.TryGetValue(name, out var sp)) { made.Remove(name); if (sp != null) Resources.UnloadAsset(sp); }
            Resources.UnloadAsset(t);
        }

        /// <summary>True when the painted texture is there.</summary>
        public static bool Has(string name) => Tex(name) != null;

        /// <summary>
        /// Cell <paramref name="cell"/> of the named sheet as a sprite (centre pivot), or null when the file is missing.
        /// <paramref name="cells"/> 0 reads the count from the art list. For a flipbook the cell is the frame.
        /// </summary>
        public static Sprite Get(string name, int cell = 0, int cells = 0)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var flip = cells <= 0 ? Flip(name) : null;
            if (cells <= 0) cells = flip != null ? flip.frames : Cells(name);
            cell = ((cell % cells) + cells) % cells;
            var key = (name, cell, cells);
            if (cache.TryGetValue(key, out var hit)) return hit;
            Sprite s = null;
            var tex = Tex(name);
            if (tex != null)
            {
                float w = tex.width / (float)cells;
                var at = flip != null ? flip.Uv(cell) : new Rect(cell * w / tex.width, 0, w / tex.width, 1);
                s = Sprite.Create(tex, new Rect(at.x * tex.width, at.y * tex.height, at.width * tex.width, at.height * tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = cells > 1 ? name + "-" + cell : name; s.hideFlags = HideFlags.DontSave;
            }
            cache[key] = s;
            return s;
        }

        /// <summary>Width over height of one cell (1 when missing).</summary>
        public static float Aspect(string name, int cells = 0)
        {
            var t = Tex(name); if (t == null) return 1f;
            var flip = cells <= 0 ? Flip(name) : null;
            if (flip != null) return t.width / (float)flip.cols / Mathf.Max(1f, t.height / (float)flip.rows);
            if (cells <= 0) cells = Cells(name);
            return t.width / (float)cells / Mathf.Max(1, t.height);
        }

        /// <summary>Forget what was loaded, so files added while the game runs are picked up.</summary>
        public static void ClearCache() { cache.Clear(); texCache.Clear(); made.Clear(); }
    }
}
