using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// The pose pictures of the five heroes in the fight (Resources/Poses/&lt;slug&gt;/&lt;pose&gt;.png). Only the team's are in
    /// memory: <see cref="Keep"/> loads them when a fight starts, so the first cast has nothing to load, and frees the rest.
    /// About 0.3 MB a pose on a phone. A hero with any pose missing has none, and keeps the old figure.
    /// </summary>
    public static class HeroPoseArt
    {
        public const string Folder = "Poses";
        static readonly string[] Files = { "base", "idle-b", "windup", "strike", "follow", "hurt", "down", "cheer" };

        sealed class Set { public readonly Sprite[] art = new Sprite[Files.Length]; public readonly bool[] made = new bool[Files.Length]; public bool whole; }
        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();

        /// <summary>The resource path of one pose.</summary>
        public static string PathOf(string slug, HeroPose p) => Folder + "/" + slug + "/" + Files[(int)p];

        /// <summary>True when the hero's poses are in memory.</summary>
        public static bool Has(string slug) => sets.TryGetValue(slug, out var s) && s.whole;

        /// <summary>True when this one pose is in memory.</summary>
        public static bool Loaded(string slug, HeroPose p) => sets.TryGetValue(slug, out var s) && s.art[(int)p] != null;

        /// <summary>One pose, or the base when that one was freed or never painted; null for a hero without poses.</summary>
        public static Sprite Get(string slug, HeroPose p)
        {
            if (!sets.TryGetValue(slug, out var s) || !s.whole) return null;
            var a = s.art[(int)p]; return a != null ? a : s.art[(int)HeroPose.Base];
        }

        /// <summary>Loads the poses of these heroes and frees every other hero's. Call it after the figures have let go of the old ones.</summary>
        public static void Keep(ICollection<string> slugs)
        {
            foreach (var old in new List<string>(sets.Keys)) if (!slugs.Contains(old)) { Free(old, null); sets.Remove(old); }
            var k = Tuning<HeroPoseTuning>.I;
            foreach (var slug in slugs)
            {
                var look = k.Find(slug); if (look == null) continue;
                if (!sets.TryGetValue(slug, out var s)) sets[slug] = s = new Set();
                s.whole = true;
                for (int i = 0; i < Files.Length; i++)
                {
                    var p = (HeroPose)i; if (p == HeroPose.IdleB && !look.idleB) continue;
                    if (s.art[i] == null) s.art[i] = Load(PathOf(slug, p), out s.made[i]);
                    if (s.art[i] == null) { s.whole = false; Debug.LogWarning("[Poses] no " + PathOf(slug, p) + ": the hero keeps the old figure"); break; }
                }
                if (!s.whole) { Free(slug, null); sets.Remove(slug); }
            }
        }

        /// <summary>The fight is over: frees all of a hero's poses but the base and the one that shows.</summary>
        public static void Trim(string slug, HeroPose showing) => Free(slug, showing);

        /// <summary>Frees everything. The figures must not show a pose any more.</summary>
        public static void FreeAll() { Keep(new string[0]); }

        static void Free(string slug, HeroPose? keep)
        {
            if (!sets.TryGetValue(slug, out var s)) return;
            for (int i = 0; i < s.art.Length; i++)
            {
                if (s.art[i] == null || (keep != null && (i == (int)keep.Value || i == (int)HeroPose.Base))) continue;
                var sp = s.art[i]; var tex = sp.texture; s.art[i] = null;
                if (s.made[i]) Object.Destroy(sp); else Resources.UnloadAsset(sp);
                if (tex != null) Resources.UnloadAsset(tex);
            }
        }

        internal static Sprite Load(string path, out bool made)
        {
            made = false;
            var sp = Resources.Load<Sprite>(path); if (sp != null) return sp;
            // imported as a plain picture: make the sprite here, so no import setting is needed
            var tex = Resources.Load<Texture2D>(path); if (tex == null) return null;
            made = true; sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = path; sp.hideFlags = HideFlags.DontSave; return sp;
        }
    }
}
