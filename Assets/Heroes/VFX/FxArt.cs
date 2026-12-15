using System.Collections.Generic;
using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// Painted effect textures from docs/vfx-art-list.md, loaded from Resources/VFX/&lt;name&gt;. A sheet is one row of equal
    /// cells; <see cref="Get"/> cuts cell <c>cell</c> of <c>cells</c> as its own sprite. Every call returns null when the
    /// file is missing, so each effect keeps its code-drawn shape as the fallback. A PNG that imported as a plain texture
    /// is turned into a sprite here, so no import setting is needed.
    /// White textures (all but the grey fx-glow, fx-spark, fx-smoke, fx-ring, fx-impact and fx-dust, which take any tint) have their colour painted in: draw them with a white image colour and
    /// change only alpha. Additive ones start at intensity 1 to 1.5.
    /// </summary>
    public static class FxArt
    {
        static readonly Dictionary<(string, int, int), Sprite> cache = new Dictionary<(string, int, int), Sprite>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        /// <summary>Cells per sheet from the art list (names not here are single pictures).</summary>
        static readonly Dictionary<string, int> sheets = new Dictionary<string, int>
        {
            { "ember-tongue", 4 }, { "ember-coal", 4 }, { "tide-splash", 4 }, { "tide-drop", 4 }, { "tide-foam", 4 },
            { "grove-leaf", 4 }, { "grove-bloom", 4 }, { "grove-thorn", 4 }, { "sun-glint", 4 }, { "dusk-wisp", 4 },
            { "dusk-smoke", 4 }, { "fx-smoke", 4 }, { "fx-dust", 4 }, { "fx-star", 4 }, { "fx-impact", 4 }, { "fx-spark", 4 },
            { "colossus-debris", 4 }, { "rime-shard", 4 }, { "cinder-moth", 4 }, { "dusk-shard", 4 },
        };

        /// <summary>How many cells the named sheet has (1 for a single picture).</summary>
        public static int Cells(string name) => sheets.TryGetValue(name, out var n) ? n : 1;

        /// <summary>The whole texture, or null when the file is missing.</summary>
        public static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (texCache.TryGetValue(name, out var t)) return t;
            var s = Resources.Load<Sprite>("VFX/" + name);
            t = s != null ? s.texture : Resources.Load<Texture2D>("VFX/" + name);
            texCache[name] = t;
            return t;
        }

        /// <summary>True when the painted texture is there.</summary>
        public static bool Has(string name) => Tex(name) != null;

        /// <summary>
        /// Cell <paramref name="cell"/> of the named sheet as a sprite (centre pivot), or null when the file is missing.
        /// <paramref name="cells"/> 0 reads the count from the art list.
        /// </summary>
        public static Sprite Get(string name, int cell = 0, int cells = 0)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (cells <= 0) cells = Cells(name);
            cell = ((cell % cells) + cells) % cells;
            var key = (name, cell, cells);
            if (cache.TryGetValue(key, out var hit)) return hit;
            Sprite s = null;
            var tex = Tex(name);
            if (tex != null)
            {
                float w = tex.width / (float)cells;
                s = Sprite.Create(tex, new Rect(cell * w, 0, w, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = cells > 1 ? name + "-" + cell : name; s.hideFlags = HideFlags.DontSave;
            }
            cache[key] = s;
            return s;
        }

        /// <summary>Width over height of one cell (1 when missing).</summary>
        public static float Aspect(string name, int cells = 0)
        {
            var t = Tex(name); if (t == null) return 1f;
            if (cells <= 0) cells = Cells(name);
            return t.width / (float)cells / Mathf.Max(1, t.height);
        }

        /// <summary>Forget what was loaded, so files added while the game runs are picked up.</summary>
        public static void ClearCache() { cache.Clear(); texCache.Clear(); }
    }
}
