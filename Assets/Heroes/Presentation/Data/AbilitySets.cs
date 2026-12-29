using System.Collections.Generic;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The ability sets of 15 Dec (docs/abilities-new.md): the first batch, and the ramp round after it. The new set is the code default in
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

        static SpDef S(string name, string kind, double hit, string text, double pow = 0, double rest = 0, double heal = 0, double moves = 0, double cap = 0) =>
            new SpDef { Name = name, Kind = kind, Hit = hit, Pow = pow, Rest = rest, Heal = heal, Moves = moves, Cap = cap, Text = text };

        /// <summary>The old set, from before the switch. Its bars and numbers were cut with the rest in the second balance round (15 Dec).</summary>
        public static readonly Entry[] Old =
        {
            new Entry("Lio Briarshot", 11, S("Overgrowth", "convert", 8, "Turns every gem of the most common colour other than Grove into Grove. Hero pieces keep their colour. Hits for #hitx.")),
            new Entry("Wren Gloamweaver", 10, S("Eclipse", "ban", 6, "For #pow{ swap| swaps}, no new gems fall of the colour of the first fallen hero, or else of the lowest-rarity hero, then lowest attack. Never her own colour. Hits for #hitx.", pow: 4)),
            new Entry("Mirel Tidecall", 10, S("Undertow", "healx", 6, "Heals the team #pow% for every Tide gem on the board. Hits for #hitx.", pow: 0.04)),
            new Entry("Garro Sunhammer", 11, S("Sunforge", "forge", 9, "Rush: for #pow seconds the boss can't attack, and gem hits deal 50% more. Swaps still count for score. The clock waits while gems fall. Hits for #hitx.", pow: 4, rest: 0.4)),
            new Entry("Brann Ashward", 11, S("Rekindle", "revive", 7, "Raises fallen heroes at #pow% health, heals the rest #rest%. Hits for #hitx.", pow: 0.45, rest: 0.2)),
            new Entry("Oska Deepfang", 10, S("Riptide", "nukex", 0, "Hits for #powx attack for every Tide gem on the board#ripcap, and the team heals #heal% for each.", pow: 2.5, heal: 0.02)),
            new Entry("Pyra Flint", 9, S("Kindle", "burn", 4, "Hits for #hitx, then the boss burns for #powx more over your next 4 moves.", pow: 16)),
        };

        /// <summary>
        /// The first batch of 15 Dec for the heroes the ramp round changed again: what Lio, Mirel and Oska had between the
        /// two rounds. Kept so those kinds stay playable too (the Lab's ability switch offers them).
        /// </summary>
        public static readonly Entry[] Batch1 =
        {
            new Entry("Lio Briarshot", 11, S("Overgrowth", "feed", 2, "Turns up to #pow gems of the most common other colour into the colour of the standing ally with the highest attack. Hero pieces keep their colour.", pow: 5)),
            new Entry("Mirel Tidecall", 10, S("Undertow", "wash", 2, "Clears the bottom #pow{ row| rows} of gems, except gems in shells. Specials it catches go off.", pow: 1)),
            new Entry("Oska Deepfang", 10, S("Riptide", "nukex", 0, "Hits for #powx attack for every Tide gem on the board#ripcap.", pow: 3)),
            new Entry("Wren Gloamweaver", 10, S("Eclipse", "shatter", 3, "Breaks every gem of the most common colour, except gems in shells. Specials it catches go off.")),
        };

        /// <summary>
        /// The second batch (docs/abilities-new.md "Second batch, priced" and "Two more ideas"): abilities built for the Lab's
        /// ability switch only, never a code default. Their kinds count as old-set kinds, so the Lab can preview them.
        /// </summary>
        public static readonly Entry[] Batch2 =
        {
            new Entry("Orrin Stonevow", 10, S("Shield Bash", "bash", 3, "Hits for #hitx, plus #rest damage for each point left on his Shield Bash shield, then sets that shield back to #pow. Passive: above 30% health, he takes strikes aimed at a hero beside him, at half damage.", pow: 40, rest: 3)),
            new Entry("Dawn Kestrel", 9, S("Sunspot", "sunspot", 6, "Marks the middle square for this move and your next #moves. A match through it makes the boss wait one more move, up to #cap{ time| times}. Hits for #hitx.", moves: 3, cap: 1)),
        };

        /// <summary>
        /// The abilities the final kits replaced (21 Dec, docs/hero-roster.md). Their numbers are in Data.Former, because the
        /// rules need them too, to replay old logs.
        /// </summary>
        public static readonly Entry[] Former = { F("Vessa Coalheart"), F("Thorne Mossback"), F("Pell Shoreling"), F("Mirel Tidecall"), F("Sola Brightstep"), F("Lio Briarshot"), F("Quill Marrow"), F("Orrin Stonevow") };
        static Entry F(string hero) { var f = Data.FormerOf(hero); return new Entry(hero, f.Need, f.Sp); }

        /// <summary>Defaults that went back to the Lab after 21 Dec. A log written since then carries its defaults itself (PlayRecorder), so Data.Former needs no line for them.</summary>
        public static readonly Entry[] Later =
        {
            new Entry("Thorne Mossback", 10, S("Living Wall", "wall", 6, "Hits for #hitx. For the rest of this move and your next #moves, every gem you match gives #pow shield to the standing hero above it, up to #cap per hero per move.", pow: 12, moves: 2, cap: 36)),
        };

        /// <summary>One ability a hero can be given for a fight in place of its data (the Lab's ability switch).</summary>
        public sealed class Variant
        {
            /// <summary>Stable key saved in the settings. Two variants of one hero can share a kind, so this is not the kind.</summary>
            public string id;
            /// <summary>Short words for the Lab row, said so that the difference from the other variants is plain.</summary>
            public string label;
            public double need; public SpDef sp;
            public Variant(string id, string label, Entry e) { this.id = id; this.label = label; need = e.need; sp = e.sp; }
            /// <summary>The pick the rules take (GameOptions.Abilities): a copy, so a fight never changes this table.</summary>
            public AbilityPick Pick(string hero) => new AbilityPick { Hero = hero, Sp = sp.Clone(), Need = need };
        }

        static Entry In(Entry[] set, string hero) { foreach (var e in set) if (e.hero == hero) return e; return null; }

        static readonly Dictionary<string, Variant[]> variants = new Dictionary<string, Variant[]>
        {
            { "Lio Briarshot", new[] { new Variant("bloom", "Overgrowth: turns a colour into an ally's", In(Former, "Lio Briarshot")), new Variant("feed", "Turns gems into the strongest ally's colour", In(Batch1, "Lio Briarshot")), new Variant("convert", "Turns a colour into Grove", In(Old, "Lio Briarshot")) } },
            { "Wren Gloamweaver", new[] { new Variant("shatter", "Breaks the most common colour", In(Batch1, "Wren Gloamweaver")), new Variant("ban", "Stops a colour falling", In(Old, "Wren Gloamweaver")) } },
            { "Mirel Tidecall", new[] { new Variant("swell", "Undertow: heals for the Tide you match", In(Former, "Mirel Tidecall")), new Variant("wash", "Clears the bottom rows", In(Batch1, "Mirel Tidecall")), new Variant("healx", "Heals for Tide gems on the board", In(Old, "Mirel Tidecall")) } },
            { "Garro Sunhammer", new[] { new Variant("forge", "Rush with harder matches", In(Old, "Garro Sunhammer")) } },
            { "Brann Ashward", new[] { new Variant("revive", "Raises and heals, no shield", In(Old, "Brann Ashward")) } },
            { "Oska Deepfang", new[] { new Variant("nukex", "Hits for Tide gems on the board", In(Batch1, "Oska Deepfang")), new Variant("nukex-heal", "Hits for Tide gems on the board, and heals", In(Old, "Oska Deepfang")) } },
            { "Pyra Flint", new[] { new Variant("burn", "A burn that does not grow", In(Old, "Pyra Flint")) } },
            { "Dawn Kestrel", new[] { new Variant("sunspot", "Match the middle to delay the boss", In(Batch2, "Dawn Kestrel")) } },
            { "Pell Shoreling", new[] { new Variant("siphon", "Siphon: heals from the hit", In(Former, "Pell Shoreling")) } },
            // "livingwall", not "wall": saves from when it was a Lab choice hold "wall", and those now mean the default, Gate Slam
            { "Thorne Mossback", new[] { new Variant("livingwall", "Living Wall: matches shield", In(Later, "Thorne Mossback")), new Variant("shield", "Bark Ward: a shield for everyone", In(Former, "Thorne Mossback")) } },
            { "Vessa Coalheart", new[] { new Variant("nuke", "Kiln Burst: one hit at once", In(Former, "Vessa Coalheart")) } },
            { "Sola Brightstep", new[] { new Variant("frenzy", "Quickstep: a six second rush", In(Former, "Sola Brightstep")) } },
            { "Quill Marrow", new[] { new Variant("stash", "Stash: keeps a Dusk gem for later", In(Former, "Quill Marrow")) } },
            { "Orrin Stonevow", new[] { new Variant("selfshield", "Bulwark: a hit and his shield", In(Former, "Orrin Stonevow")), new Variant("bash", "Hits with the shield he kept", In(Batch2, "Orrin Stonevow")) } },
        };
        static readonly Variant[] none = new Variant[0];

        /// <summary>The heroes that have more than one ability to choose from, in roster order.</summary>
        public static IEnumerable<string> VariantHeroes()
        {
            foreach (var col in Data.Heroes) foreach (var h in col) if (variants.ContainsKey(h.Name)) yield return h.Name;
        }

        /// <summary>The abilities a hero can be given besides the one in its data (newest first). Empty for most heroes.</summary>
        public static Variant[] Variants(string hero) => hero != null && variants.TryGetValue(hero, out var v) ? v : none;

        /// <summary>A hero's variant by id, or null (an empty or unknown id means: the ability in the hero's data).</summary>
        public static Variant VariantOf(string hero, string id)
        {
            if (!string.IsNullOrEmpty(id)) foreach (var v in Variants(hero)) if (v.id == id) return v;
            return null;
        }

        /// <summary>The old-set entry of a hero, or null when the hero did not change.</summary>
        public static Entry OldOf(string hero) { foreach (var e in Old) if (e.hero == hero) return e; return null; }

        /// <summary>The ability kinds of the old set (they no longer appear in the code defaults).</summary>
        public static IEnumerable<string> OldKinds()
        {
            var seen = new HashSet<string>();
            foreach (var e in Old) if (seen.Add(e.sp.Kind)) yield return e.sp.Kind;
            foreach (var e in Batch1) if (seen.Add(e.sp.Kind)) yield return e.sp.Kind;
            foreach (var e in Batch2) if (seen.Add(e.sp.Kind)) yield return e.sp.Kind;
            foreach (var e in Former) if (seen.Add(e.sp.Kind)) yield return e.sp.Kind;
            foreach (var e in Later) if (seen.Add(e.sp.Kind)) yield return e.sp.Kind;
        }

        /// <summary>A hero and an ability for an old-set kind, for the Lab preview. False when no old hero had the kind.</summary>
        public static bool FindOld(string kind, out string hero, out SpDef sp)
        {
            foreach (var e in Batch1) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            foreach (var e in Old) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            foreach (var e in Batch2) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            foreach (var e in Former) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            foreach (var e in Later) if (e.sp.Kind == kind) { hero = e.hero; sp = e.sp.Clone(); return true; }
            hero = null; sp = null; return false;
        }
    }
}
