using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// Marks a string field (or each entry of a string array) as a rules word, such as an ability kind or an attack in a
    /// boss pattern. The Editor drawer offers the valid words as a dropdown; the value is still stored as a plain string,
    /// so WriteTo and the parity tests do not change. The word lists come from RuleWords.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class RuleWordAttribute : PropertyAttribute
    {
        public readonly string Kind;
        public RuleWordAttribute(string kind) { Kind = kind; }
    }

    /// <summary>
    /// The valid rules words, read from the code defaults in Logic/Data.cs (never a hand-kept table), and checks for the
    /// catalog validator. Word kinds: kind (ability), passive, want, pattern, megakind, piece, rule.
    /// </summary>
    public static class RuleWords
    {
        public const string Kind = "kind", Passive = "passive", Want = "want", Pattern = "pattern", MegaKind = "megakind", Piece = "piece", Rule = "rule";

        static Dictionary<string, string[]> words;

        /// <summary>The words the rules know for this kind, sorted. Empty for an unknown kind.</summary>
        public static string[] Valid(string kind)
        {
            if (words == null) Build();
            return kind != null && words.TryGetValue(kind, out var w) ? w : new string[0];
        }

        /// <summary>Kinds where an empty value is allowed and means "none".</summary>
        public static bool AllowsEmpty(string kind) => kind == Passive || kind == Want || kind == Rule;

        public static bool IsValid(string kind, string word)
        {
            if (string.IsNullOrEmpty(word)) return AllowsEmpty(kind);
            return Array.IndexOf(Valid(kind), word) >= 0;
        }

        // From the code snapshots (HeroesCatalog.CodeHero and CodeBoss), so a tuned play session does not change the lists.
        static void Build()
        {
            var kinds = new SortedSet<string>(); var passives = new SortedSet<string>(); var pats = new SortedSet<string>();
            var megas = new SortedSet<string>(); var pieces = new SortedSet<string>(); var rules = new SortedSet<string>();
            for (int c = 0; c < Data.Heroes.Length; c++)
                for (int p = 0; p < Data.Heroes[c].Length; p++)
                {
                    var h = HeroesCatalog.CodeHero(c, p);
                    if (h.Sp != null && !string.IsNullOrEmpty(h.Sp.Kind)) kinds.Add(h.Sp.Kind);
                    if (!string.IsNullOrEmpty(h.Passive)) passives.Add(h.Passive);
                }
            // the old ability set stays playable (AbilitySets), so its kinds stay valid words
            foreach (var k in AbilitySets.OldKinds()) kinds.Add(k);
            for (int i = 0; i < Data.Bosses.Length; i++)
            {
                var b = HeroesCatalog.CodeBoss(i);
                if (b.Pat != null) foreach (var w in b.Pat) if (!string.IsNullOrEmpty(w)) pats.Add(w);
                if (b.Mega != null && !string.IsNullOrEmpty(b.Mega.Kind)) megas.Add(b.Mega.Kind);
                if (b.Pieces != null) foreach (var w in b.Pieces) if (!string.IsNullOrEmpty(w)) pieces.Add(w);
                if (!string.IsNullOrEmpty(b.Rule)) rules.Add(b.Rule);
            }
            var wants = new SortedSet<string>(Data.Wants.Keys);
            words = new Dictionary<string, string[]>
            {
                { Kind, Arr(kinds) }, { Passive, Arr(passives) }, { Want, Arr(wants) }, { Pattern, Arr(pats) },
                { MegaKind, Arr(megas) }, { Piece, Arr(pieces) }, { Rule, Arr(rules) },
            };
        }

        static string[] Arr(SortedSet<string> s) { var a = new string[s.Count]; s.CopyTo(a); return a; }

        /// <summary>True when a hero of this name is in the rules (live Data, safe to call from OnValidate).</summary>
        public static bool IsHeroName(string name)
        {
            foreach (var col in Data.Heroes) foreach (var h in col) if (h.Name == name) return true;
            return false;
        }

        /// <summary>True when a boss of this name is in the rules (live Data, safe to call from OnValidate).</summary>
        public static bool IsBossName(string name)
        {
            foreach (var b in Data.Bosses) if (b.Name == name) return true;
            return false;
        }

        /// <summary>
        /// Adds a line to problems for every [RuleWord] field of o (and of its nested data blocks) that holds a word the
        /// rules do not know. path names the object in the message.
        /// </summary>
        public static void Check(object o, string path, List<string> problems)
        {
            if (o == null) return;
            foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var v = f.GetValue(o);
                var a = f.GetCustomAttribute<RuleWordAttribute>();
                if (a != null)
                {
                    if (v is string s) { if (!IsValid(a.Kind, s)) problems.Add($"{path}.{f.Name}: '{s}' is not a {a.Kind} word. Valid: {string.Join(", ", Valid(a.Kind))}"); }
                    else if (v is string[] arr)
                        for (int i = 0; i < arr.Length; i++)
                            if (!IsValid(a.Kind, arr[i])) problems.Add($"{path}.{f.Name}[{i}]: '{arr[i]}' is not a {a.Kind} word. Valid: {string.Join(", ", Valid(a.Kind))}");
                    continue;
                }
                if (v != null && f.FieldType.IsClass && f.FieldType != typeof(string) && !f.FieldType.IsArray
                    && !typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType) && f.FieldType.IsSerializable)
                    Check(v, path + "." + f.Name, problems);
            }
        }
    }
}
