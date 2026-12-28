using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>A hero who joins once the player has this many stars.</summary>
    [Serializable]
    public sealed class StarStep
    {
        [Min(1)] public int stars = 20;
        [Tooltip("The hero's slug, such as brann-ashward.")] public string hero;
    }

    /// <summary>
    /// The journey (docs/journey.md): the chapters in order, the heroes a new player has, and the heroes that stars open. The
    /// fights of all chapters count as one list, so a fight is named by its place in the whole journey. Which hero a fight
    /// brings stands on the fight (ChapterFight.joins). Resources/Journey.asset is written by Heroes, Data, Build assets.
    /// </summary>
    [CreateAssetMenu(menuName = "Heroes/Journey", fileName = "Journey")]
    public sealed class JourneyData : ScriptableObject
    {
        public List<ChapterData> chapters = new List<ChapterData>();
        [Tooltip("Slugs of the heroes everyone starts with: one per colour.")] public string[] starters = CodeStarters();
        [Tooltip("Heroes that stars open, lowest first.")] public List<StarStep> starSteps = CodeSteps();

        static JourneyData cached;
        /// <summary>The asset, or the code defaults while there is none.</summary>
        public static JourneyData I
        {
            get
            {
                if (cached == null) cached = Resources.Load<JourneyData>("Journey");
                if (cached == null || cached.chapters.Count == 0 || cached.chapters.Contains(null)) cached = CreateWithCodeDefaults();
                return cached;
            }
            set => cached = value;
        }
        public static void ClearCache() { cached = null; ChapterData.ClearCache(); }

        /// <summary>A journey in memory with these chapters and the code's starters and star steps.</summary>
        public static JourneyData Of(params ChapterData[] chapters)
        {
            var j = CreateInstance<JourneyData>(); j.hideFlags = HideFlags.DontSave; j.chapters = new List<ChapterData>(chapters); return j;
        }

        public static JourneyData CreateWithCodeDefaults() => Of(Enumerable.Range(0, ChapterData.CodeChapters).Select(n => ChapterData.CreateWithCodeDefaults(n)).ToArray());

        public static string[] CodeStarters() => new[] { "pyra-flint", "pell-shoreling", "moss-tender", "dawn-kestrel", "vey-duskling" };
        public static List<StarStep> CodeSteps() => new List<StarStep>
        {
            new StarStep { stars = 28, hero = "brann-ashward" }, new StarStep { stars = 41, hero = "garro-sunhammer" }, new StarStep { stars = 47, hero = "ione-duskward" },
            new StarStep { stars = 52, hero = "halda-fathombell" }, new StarStep { stars = 56, hero = "linnea-firstbloom" },
        };

        // ---------------------------------------------------------------- the fights as one list

        public List<ChapterFight> Fights { get { var l = new List<ChapterFight>(); foreach (var c in chapters) l.AddRange(c.fights); return l; } }
        public int Count { get { int n = 0; foreach (var c in chapters) n += c.fights.Count; return n; } }
        public int IndexOf(string id) => Fights.FindIndex(f => f.id == id);
        /// <summary>The place in the whole journey of a chapter's first fight.</summary>
        public int Start(int chapter) { int n = 0; for (int i = 0; i < chapter && i < chapters.Count; i++) n += chapters[i].fights.Count; return n; }
        /// <summary>Which chapter (0 is the first) a fight belongs to.</summary>
        public int ChapterOf(int fight) { int c = 0; while (c < chapters.Count - 1 && fight >= Start(c + 1)) c++; return c; }
        /// <summary>The chapter a fight belongs to: its rules for Easier, and how its fights are built.</summary>
        public ChapterData Chapter(int fight) => chapters[ChapterOf(fight)];
        /// <summary>A fight's number inside its chapter, 1 for the first.</summary>
        public int Number(int fight) => fight - Start(ChapterOf(fight)) + 1;
        public bool EndsChapter(int fight) => Number(fight) == Chapter(fight).fights.Count;
    }
}
