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

            /// <summary>The sprite in a slot by name (bg, char, fx, figure, cutin, splash, bust, broken; break means broken). Null for an unknown name.</summary>
            public Sprite Get(string slot)
            {
                switch (slot)
                {
                    case "bg": return bg; case "char": return @char; case "fx": return fx; case "figure": return figure;
                    case "cutin": return cutin; case "splash": return splash; case "bust": return bust;
                    case "broken": case "break": return broken;
                    default: return null;
                }
            }

            /// <summary>Put a sprite in a slot by name. An unknown name does nothing.</summary>
            public void Set(string slot, Sprite s)
            {
                switch (slot)
                {
                    case "bg": bg = s; break; case "char": @char = s; break; case "fx": fx = s; break; case "figure": figure = s; break;
                    case "cutin": cutin = s; break; case "splash": splash = s; break; case "bust": bust = s; break;
                    case "broken": case "break": broken = s; break;
                }
            }
        }

        public List<Entry> heroes = new List<Entry>();
        public List<Entry> bosses = new List<Entry>();

        /// <summary>Hero slots, in the order the import looks for them (file suffix after the slug).</summary>
        public static readonly string[] HeroSlots = { "bg", "char", "fx", "figure", "cutin", "splash" };
        /// <summary>Boss slots (field names). The file suffix for broken is -break; the bust is slug.png with no suffix.</summary>
        public static readonly string[] BossSlots = { "bg", "figure", "broken", "cutin", "fx", "splash" };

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
