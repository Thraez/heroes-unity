using System;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Presentation colours: element Core / Glow / Shadow (art direction palette) and per-boss accents. Data.Bosses colours
    /// are off-element for the Colossus and the Tyrant, so views read these instead. Defaults live in code; an asset at
    /// Resources/HeroesPalette overrides them when present (Heroes/Data/Build assets from code defaults makes it).
    /// Boss colours: the look colours on each BossAsset in the catalog win over the bosses list here (body, rim, accent,
    /// core feed body, rim, accent, second). Outline always comes from this list.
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
            [Tooltip("Main body tone. The boss asset's body wins when the catalog lists it.")] public Color body;
            [Tooltip("VFX accent: markers, shards, rays, impact strokes. The boss asset's accent wins when the catalog lists it.")] public Color accent;
            [Tooltip("Second colour (core, eye, corona). The boss asset's core wins when the catalog lists it.")] public Color second;
            [Tooltip("Outline and impact-frame fill. Only set here.")] public Color outline;
            [Tooltip("Rim light. The boss asset's rim wins when the catalog lists it. No view reads it yet.")] public Color rim;

            public BossCols Copy() => (BossCols)MemberwiseClone();
        }

        public BossCols[] bosses =
        {
            new BossCols { slug = "hollow-colossus", body = Hex("#3a3226"), accent = Hex("#8fd45e"), second = Hex("#c25bff"), outline = Hex("#173a20"), rim = Hex("#8fd45e") },
            new BossCols { slug = "rime-warden", body = Hex("#1f3040"), accent = Hex("#5aa7d6"), second = Hex("#bfe6ff"), outline = Hex("#10264a"), rim = Hex("#5aa7d6") },
            new BossCols { slug = "veil-tyrant", body = Hex("#331d2a"), accent = Hex("#d9a93e"), second = Hex("#d0577f"), outline = Hex("#4a3410"), rim = Hex("#d9a93e") },
            new BossCols { slug = "cinder-swarm", body = Hex("#2a1a14"), accent = Hex("#e0703a"), second = Hex("#ffc46b"), outline = Hex("#5a1a14"), rim = Hex("#e0703a") },
            new BossCols { slug = "last-folio", body = Hex("#20152e"), accent = Hex("#a77be8"), second = Hex("#f3e6c8"), outline = Hex("#1c1030"), rim = Hex("#8a5cd0") },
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

        /// <summary>
        /// Colours for a boss: the palette entry with the look colours of the catalog's BossAsset laid over it. Returns a
        /// copy, so nothing here ever writes into a loaded asset.
        /// </summary>
        public static BossCols Boss(string bossName)
        {
            var slug = HeroArtLibrary.Slug(bossName);
            BossCols found = null;
            foreach (var b in I.bosses) if (b != null && b.slug == slug) { found = b; break; }
            if (found == null) found = I.bosses[0];
            var cols = found.Copy();
            var asset = FindBossAsset(bossName, slug);
            if (asset != null) { cols.body = asset.body; cols.rim = asset.rim; cols.accent = asset.accent; cols.second = asset.core; }
            return cols;
        }

        static BossAsset FindBossAsset(string bossName, string slug)
        {
            var cat = HeroesCatalog.I;
            if (cat == null) return null;
            var a = cat.Boss(bossName);
            if (a != null) return a;
            foreach (var b in cat.bosses) if (b != null && (b.slug == slug || HeroArtLibrary.Slug(b.bossName) == slug)) return b;
            return null;
        }

        public static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    }
}
