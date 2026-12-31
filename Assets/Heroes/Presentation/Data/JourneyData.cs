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
        // ---- the special levels: beside the path, so they are not in that list. Chapter n's (0 the first) have the places SpecialFrom + n and SpecialFrom + SpecialStep + n.
        public const int SpecialFrom = 1000, SpecialStep = 100;
        static int Which(int special) => (special - SpecialFrom) / SpecialStep;
        static int Home(int special) => (special - SpecialFrom) % SpecialStep;
        public bool IsSpecial(int fight) => fight >= SpecialFrom && Home(fight) < chapters.Count && chapters[Home(fight)].SpecialAt(Which(fight)) != null;
        /// <summary>The places of one chapter's special levels.</summary>
        public IEnumerable<int> SpecialsOf(int chapter) { for (int k = 0; k < ChapterData.MostSpecials; k++) if (IsSpecial(SpecialFrom + k * SpecialStep + chapter)) yield return SpecialFrom + k * SpecialStep + chapter; }
        /// <summary>The places of all special levels.</summary>
        public IEnumerable<int> Specials => Enumerable.Range(0, chapters.Count).SelectMany(SpecialsOf);
        /// <summary>The fight on the path that opens a special level when it is won.</summary>
        public int Opener(int special) { var c = chapters[Home(special)]; return FirstOf(Home(special)) + Mathf.Max(1, Math.Min(c.AfterAt(Which(special)), c.fights.Count)) - 1; }
        /// <summary>The fight at a place, on the path or a special level. Null when there is none.</summary>
        public ChapterFight Step(int fight) { if (IsSpecial(fight)) return chapters[Home(fight)].SpecialAt(Which(fight)); var f = Fights; return fight >= 0 && fight < f.Count ? f[fight] : null; }

        /// <summary>
        /// A wayOrder fight as it is played: its bosses in the order the player first chose them at the forks before it, then those never
        /// chosen. way gives the side first won at a step, below 0 while there is none.
        /// </summary>
        public ChapterFight InWayOrder(int step, Func<int, int> way)
        {
            var f = Step(step); if (!f.wayOrder) return f; var fights = Fights; var met = new List<int>();
            int until = IsSpecial(step) ? Opener(step) + 1 : step;   // a special level knows the forks up to the fight that opens it
            for (int i = FirstOf(ChapterOf(step)); i < until; i++) if (fights[i].IsFork && way(i) >= 0) { int b = fights[i].sides[way(i)].boss.boss; if (!met.Contains(b)) met.Add(b); }
            return new ChapterFight { id = f.id, name = f.name, news = f.news, teach = f.teach, point = f.point, bosses = f.bosses.OrderBy(b => met.Contains(b.boss) ? met.IndexOf(b.boss) : met.Count).ToArray(), wayOrder = true,
                freeTeam = f.freeTeam, team = f.team, on = f.on, held = f.held, contract = f.contract, firstSeed = f.firstSeed, seedFrom = f.seedFrom, seedTo = f.seedTo, starMoves = f.starMoves, hideTrait = f.hideTrait, hard = f.hard, rows = f.rows, place = f.place, vault = f.vault };
        }

        /// <summary>Every fight that can be started, with its step: both ways of a fork are fights of their own. For the tests and the bots.</summary>
        public List<(int step, ChapterFight fight)> Playable
        {
            get
            {
                var l = new List<(int, ChapterFight)>(); var fights = Fights;
                for (int i = 0; i < fights.Count; i++) if (!fights[i].IsFork) l.Add((i, fights[i])); else for (int s = 0; s < fights[i].sides.Count; s++) l.Add((i, fights[i].Side(s)));
                return l;
            }
        }
        public int IndexOf(string id) => Fights.FindIndex(f => f.id == id);
        /// <summary>The place in the whole journey of a chapter's first fight.</summary>
        public int FirstOf(int chapter) { int n = 0; for (int i = 0; i < chapter && i < chapters.Count; i++) n += chapters[i].fights.Count; return n; }
        /// <summary>Which chapter (0 is the first) a fight belongs to.</summary>
        public int ChapterOf(int fight) { if (IsSpecial(fight)) return Home(fight); int c = 0; while (c < chapters.Count - 1 && fight >= FirstOf(c + 1)) c++; return c; }
        /// <summary>The chapter a fight belongs to: its rules for Easier, and how its fights are built.</summary>
        public ChapterData Chapter(int fight) => chapters[ChapterOf(fight)];
        /// <summary>A fight's number inside its chapter, 1 for the first. A special level has none.</summary>
        public int Number(int fight) => fight - FirstOf(ChapterOf(fight)) + 1;
        public bool EndsChapter(int fight) => !IsSpecial(fight) && Number(fight) == Chapter(fight).fights.Count;
    }
}
