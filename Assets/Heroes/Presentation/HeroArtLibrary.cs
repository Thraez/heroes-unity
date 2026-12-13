using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>
    /// Painted art per hero and per boss, keyed by slug (name lowercased, spaces to hyphens, a leading "the-" dropped for
    /// bosses). Made by Heroes.Editor.ArtImport into Resources/HeroArtLibrary.asset. Any slot can be empty: views fall back
    /// to code-built placeholders. Cut-out slots (char, fx, figure, bust, broken) are RGBA; bg, cutin, splash are opaque.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Art Library", fileName = "HeroArtLibrary")]
    public sealed class HeroArtLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string slug;
            public Sprite bg, @char, fx, figure, cutin, splash, bust, broken;
        }

        public List<Entry> heroes = new List<Entry>();
        public List<Entry> bosses = new List<Entry>();

        /// <summary>Hero slots, in the order the import looks for them (file suffix after the slug).</summary>
        public static readonly string[] HeroSlots = { "bg", "char", "fx", "figure", "cutin", "splash" };
        /// <summary>Boss slots (file suffix after the slug). The ChatGPT doc and the import both use these names.</summary>
        public static readonly string[] BossSlots = { "bg", "figure", "broken", "cutin", "fx" };

        static HeroArtLibrary cached; static bool tried;
        public static HeroArtLibrary I
        {
            get
            {
                if (cached == null && !tried) { tried = true; cached = Resources.Load<HeroArtLibrary>("HeroArtLibrary"); }
                return cached;
            }
        }

        public static string Slug(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var s = name.Trim().ToLowerInvariant().Replace(' ', '-');
            if (s.StartsWith("the-")) s = s.Substring(4);
            return s;
        }

        public Entry Hero(string name) => Find(heroes, Slug(name));
        public Entry Boss(string name) => Find(bosses, Slug(name));

        static Entry Find(List<Entry> list, string slug)
        {
            foreach (var e in list) if (e != null && e.slug == slug) return e;
            return null;
        }

        public static Entry HeroArt(string name) => I != null ? I.Hero(name) : null;
        public static Entry BossArt(string name) => I != null ? I.Boss(name) : null;
    }
}
