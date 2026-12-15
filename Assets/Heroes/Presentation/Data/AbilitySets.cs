using System.Collections.Generic;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The two ability sets of the 15 Dec first batch (docs/abilities-new.md). The new set is the code default in
    /// Logic/Data.cs; the old set (the abilities those heroes had before) lives here, so every old kind stays playable and
    /// a hero can be switched back. The owner, 15 Dec: "switch whenever ready but keep the old ones in the game in case we
    /// wanna swap them, reuse them, etc". Heroes.Editor.AbilitySetsMenu writes either set into the hero assets.
    /// Kept in Presentation, not Logic, so the editor, the rule words and the Lab preview can all read it.
    /// </summary>
    public static class AbilitySets
    {
        /// <summary>One hero's ability (and bar size, which some swaps change) in the old set.</summary>
        public sealed class Entry
        {
            public string hero; public double need; public SpDef sp;
            public Entry(string hero, double need, SpDef sp) { this.hero = hero; this.need = need; this.sp = sp; }
        }

        static SpDef S(string name, string kind, double hit, string text, double pow = 0, double rest = 0, double heal = 0) =>
            new SpDef { Name = name, Kind = kind, Hit = hit, Pow = pow, Rest = rest, Heal = heal, Text = text };

        /// <summary>The old set, as it was in Logic/Data.cs before the switch.</summary>
        public static readonly Entry[] Old =
        {
            new Entry("Lio Briarshot", 17, S("Overgrowth", "convert", 16, "Turns every gem of the most common other colour into Grove. Hits for #hitx.")),
            new Entry("Wren Gloamweaver", 16, S("Eclipse", "ban", 12, "One colour stops falling for #pow swaps: a fallen hero's, else the lowest-rarity hero's (ties: lowest level, then lowest attack). Hits for #hitx.", pow: 8)),
            new Entry("Mirel Tidecall", 16, S("Undertow", "healx", 12, "Heals the team 8% for every Tide gem on the board. Hits for #hitx.", pow: 0.08)),
            new Entry("Garro Sunhammer", 17, S("Sunforge", "forge", 18, "Rush: #pow seconds of free swaps that do not count as moves, and matches hit 50% harder. The clock waits while gems fall. Hits for #hitx.", pow: 7, rest: 0.4)),
            new Entry("Brann Ashward", 17, S("Rekindle", "revive", 14, "Raises fallen heroes at 70% health, heals the rest 40%. Hits for #hitx.", pow: 0.7, rest: 0.4)),
            new Entry("Oska Deepfang", 16, S("Riptide", "nukex", 0, "Hits for #powx attack for every Tide gem on the board, and the team heals 4% for each.", pow: 5, heal: 0.04)),
        };

        /// <summary>The old-set entry of a hero, or null when the hero did not change.</summary>
        public static Entry OldOf(string hero) { foreach (var e in Old) if (e.hero == hero) return e; return null; }

        /// <summary>The ability kinds of the old set (they no longer appear in the code defaults).</summary>
        public static IEnumerable<string> OldKinds() { foreach (var e in Old) yield return e.sp.Kind; }

        /// <summary>A hero and an ability for an old-set kind, for the Lab preview. False when no old hero had the kind.</summary>
        public static bool FindOld(string kind, out string hero, out SpDef sp)
        {
            foreach (var e in Old) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            hero = null; sp = null; return false;
        }
    }
}
