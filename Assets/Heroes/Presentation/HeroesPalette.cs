using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Presentation colours: element Core / Glow / Shadow (art direction palette) and per-boss accents. Data.Bosses colours
    /// are off-element for the Colossus and the Tyrant, so views read these instead. Defaults live in code; an asset at
    /// Resources/HeroesPalette overrides them when present.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Palette", fileName = "HeroesPalette")]
    public sealed class HeroesPalette : ScriptableObject
    {
        public Color[] core = { Hex("#ff6a4a"), Hex("#4aa8ff"), Hex("#5ad36c"), Hex("#ffd24a"), Hex("#b67bff") };
        public Color[] glow = { Hex("#ffb36b"), Hex("#bff0ff"), Hex("#c8ff9a"), Hex("#fff6c8"), Hex("#e6ccff") };
        public Color[] shadow = { Hex("#5a1a14"), Hex("#10264a"), Hex("#173a20"), Hex("#4a3410"), Hex("#241238") };
        public Color[] rarity = { Hex("#a7b0c2"), Hex("#5fb4ff"), Hex("#c07bff"), Hex("#ffb02e") };

        [Serializable]
        public sealed class BossCols
        {
            public string slug;
            [Tooltip("Main body tone.")] public Color body;
            [Tooltip("VFX accent: markers, shards, rays, impact strokes.")] public Color accent;
            [Tooltip("Second colour (core, eye, corona).")] public Color second;
            [Tooltip("Outline and impact-frame fill.")] public Color outline;
        }

        public BossCols[] bosses =
        {
            new BossCols { slug = "hollow-colossus", body = Hex("#3a3226"), accent = Hex("#8fd45e"), second = Hex("#c25bff"), outline = Hex("#173a20") },
            new BossCols { slug = "rime-warden", body = Hex("#1f3040"), accent = Hex("#5aa7d6"), second = Hex("#bfe6ff"), outline = Hex("#10264a") },
            new BossCols { slug = "veil-tyrant", body = Hex("#331d2a"), accent = Hex("#d9a93e"), second = Hex("#d0577f"), outline = Hex("#4a3410") },
            new BossCols { slug = "cinder-swarm", body = Hex("#2a1a14"), accent = Hex("#e0703a"), second = Hex("#ffc46b"), outline = Hex("#5a1a14") },
        };

        static HeroesPalette cached;
        public static HeroesPalette I
        {
            get
            {
                if (cached == null) { cached = Resources.Load<HeroesPalette>("HeroesPalette"); if (cached == null) cached = CreateInstance<HeroesPalette>(); }
                return cached;
            }
        }

        public static Color Core(int c) => I.core[Mathf.Clamp(c, 0, 4)];
        public static Color Glow(int c) => I.glow[Mathf.Clamp(c, 0, 4)];
        public static Color Shadow(int c) => I.shadow[Mathf.Clamp(c, 0, 4)];
        public static Color Rarity(int r) => I.rarity[Mathf.Clamp(r, 0, 3)];

        public static BossCols Boss(string bossName)
        {
            var slug = HeroArtLibrary.Slug(bossName);
            foreach (var b in I.bosses) if (b.slug == slug) return b;
            return I.bosses[0];
        }

        public static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    }
}
