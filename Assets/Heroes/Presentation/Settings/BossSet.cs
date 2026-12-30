using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Heroes.Logic;

namespace Heroes.Presentation
{
    /// <summary>
    /// The bosses of the next fight as the "boss" setting saves them: "run" for the first three, "2" for one boss, "0,3" for
    /// any other set. They are always fought in the order of Data.Bosses.
    /// </summary>
    public static class BossSet
    {
        public const string RunValue = "run";

        /// <summary>The bosses of a saved value, in order. Null when the value is none.</summary>
        public static int[] Parse(string value)
        {
            if (value == RunValue) return Enumerable.Range(0, Data.Run).ToArray();
            if (string.IsNullOrEmpty(value)) return null;
            var l = new List<int>();
            foreach (var part in value.Split(','))
            {
                if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int i) || i >= Data.Bosses.Length || l.Contains(i)) return null;
                l.Add(i);
            }
            l.Sort(); return l.ToArray();
        }

        /// <summary>How a set is saved. The first three are "run", as they always were.</summary>
        public static string Value(IEnumerable<int> set)
        {
            var l = set.Distinct().OrderBy(i => i).ToArray();
            return IsRun(l) ? RunValue : string.Join(",", l.Select(i => i.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>All the bosses that are no secret (Data.MainBosses) are in it.</summary>
        public static bool HasEveryMain(int[] set) { for (int i = 0; i < Data.MainBosses; i++) if (System.Array.IndexOf(set, i) < 0) return false; return true; }
        public static bool IsRun(int[] set) => set != null && set.Length == Data.Run && set.SequenceEqual(Enumerable.Range(0, Data.Run));

        /// <summary>The set with one boss added, or taken out when it was in.</summary>
        public static int[] Toggle(int[] set, int boss) => (set.Contains(boss) ? set.Where(i => i != boss) : set.Append(boss)).OrderBy(i => i).ToArray();

        static string Short(int i) => Data.Bosses[i].Name.Split(' ').Last();

        /// <summary>"The Rime Warden" for one, "2 bosses in a row" for more.</summary>
        public static string Title(int[] set) => set.Length == 1 ? Data.Bosses[set[0]].Name : set.Length + " bosses in a row";
        /// <summary>"Colossus, Warden, Tyrant"</summary>
        public static string Names(int[] set) => string.Join(", ", set.Select(Short));
    }
}
