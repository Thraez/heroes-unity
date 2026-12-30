using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Heroes.Logic;
using UnityEngine;

namespace Heroes.Presentation
{
    /// <summary>Which part of the page a card sits in.</summary>
    public enum DiscoveryGroup { Fusion, Teamup, Break }

    /// <summary>The picture of a card, as names and numbers: the page turns it into sprites. Gems are pairs of colour and kind
    /// (0 plain, 1 blast, 2 prism); heroes are pairs of colour and pick; boss is the element of the boss, or -1.</summary>
    public sealed class DiscoveryArt
    {
        public int[] Gems = new int[0];
        public int[] Heroes = new int[0];
        public int Boss = -1;
        /// <summary>The flipbook (FxArt.Flips) that plays when the card is tapped, over the picture.</summary>
        public string Loop;
        /// <summary>Colour of a grey sheet, which takes a tint.</summary>
        public Color Tint = Color.white;
    }

    /// <summary>One thing that can be found: a fusion, a team-up or a way to stop a boss's mega.</summary>
    public sealed class DiscoveryEntry
    {
        /// <summary>Stable, saved. Never shown, never reused for another card.</summary>
        public string Key, Name, Hint;
        public DiscoveryGroup Group;
        /// <summary>What it does, built on request so the numbers always come from the rules data.</summary>
        public Func<string> Text;
        /// <summary>True when this rules event, given what the fight showed before it, is this card.</summary>
        public Func<GameEvent, bool, bool> Test;
        public DiscoveryArt Art;
    }

    /// <summary>
    /// Round 1, bet 5 (docs/iteration-plan.md). The list of things the Discoveries page knows, how a rules event is turned
    /// into one of them, and the keys the player has found, saved in PlayerPrefs. Plain code with no screens, so tests can
    /// feed it events. It only listens while the setting "Discoveries" is on, in real fights, and never shows a move.
    /// </summary>
    public static class Discoveries
    {
        public const string PrefsKey = "heroes.discoveries";

        /// <summary>Whether the setting is on. Tests replace it.</summary>
        public static Func<bool> Enabled = () => SettingsStore.I.GetBool(HeroesSettings.Discoveries);
        public static bool On => Enabled();

        /// <summary>Raised on the first time a card is found, after it is saved.</summary>
        public static event Action<DiscoveryEntry> Found;

        static string Pc(double v) => (v * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static string Words(int n) { string[] w = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" }; return n >= 0 && n < w.Length ? w[n] : n.ToString(CultureInfo.InvariantCulture); }

        static bool Fused(GameEvent e, string what) => e.T == "fusion" && e.Str("what") == what;
        static bool Pieces(GameEvent e, string op) => e.T == "hpiece" && e.Str("op") == op;

        static readonly DiscoveryEntry[] all = Make();

        /// <summary>Every card, in the order of the page.</summary>
        public static IReadOnlyList<DiscoveryEntry> All => all;

        public static DiscoveryEntry Entry(string key) { foreach (var x in all) if (x.Key == key) return x; return null; }

        static DiscoveryEntry[] Make()
        {
            var l = new List<DiscoveryEntry>();
            void Add(string key, DiscoveryGroup g, string name, string hint, Func<string> text, Func<GameEvent, bool, bool> test, DiscoveryArt art) =>
                l.Add(new DiscoveryEntry { Key = key, Group = g, Name = name, Hint = hint, Text = text, Test = test, Art = art });

            // ---- fusions: two special gems swapped together (the event names which) ----
            Add("fuse-blast-blast", DiscoveryGroup.Fusion, "Two blasts", "Two gems that clear lines, side by side.",
                () => "Swap two blasts together. They clear a cross three rows and three columns wide.",
                (e, r) => Fused(e, "Blast + blast"), new DiscoveryArt { Gems = new[] { 0, 1, 1, 1 }, Loop = "flip-fire-burst" });
            Add("fuse-blast-prism", DiscoveryGroup.Fusion, "Blast and prism", "A line gem and a colour gem, side by side.",
                () => "Swap a blast and a prism together. Every gem of the blast's colour turns into a blast and they go off one by one.",
                (e, r) => Fused(e, "Blast + prism"), new DiscoveryArt { Gems = new[] { 0, 1, 0, 2 }, Loop = "flip-light-flash" });
            Add("fuse-prism-prism", DiscoveryGroup.Fusion, "Two prisms", "Two colour gems, side by side.",
                () => "Swap two prisms together. They clear every gem on the board that is not in a shell.",
                (e, r) => Fused(e, "Prism + prism"), new DiscoveryArt { Gems = new[] { 3, 2, 4, 2 }, Loop = "flip-ring", Tint = new Color(1f, 0.85f, 0.45f) });

            // ---- hero team-ups: hero pieces cleared next to each other, and heroes casting on the same move ----
            Add("team-side-by-side", DiscoveryGroup.Teamup, "Side by side", "Two hero faces on the board, cleared next to each other.",
                () => "Hero pieces cleared side by side each gain " + Num(Data.PieceTeamCharge) + " extra charge, once a move.",
                (e, r) => Pieces(e, "team"), new DiscoveryArt { Heroes = new[] { 0, 1, 1, 1 }, Loop = "flip-ring", Tint = new Color(1f, 0.82f, 0.35f) });
            Add("team-three-together", DiscoveryGroup.Teamup, "Three together", "Three hero faces touching, cleared in one go.",
                () => "Three or more hero pieces together also land one shared hit for their added attack, once a move.",
                (e, r) => Pieces(e, "team") && e.Bool("joint"), new DiscoveryArt { Heroes = new[] { 0, 1, 1, 1, 2, 1 }, Loop = "flip-light-flash" });
            Add("team-in-a-blast", DiscoveryGroup.Teamup, "Face in a blast", "A hero face caught by a special gem.",
                () => "A hero piece caught by a blast or a prism does something extra, set by its piece power.",
                (e, r) => Pieces(e, "combo"), new DiscoveryArt { Heroes = new[] { 0, 1 }, Gems = new[] { 0, 1 }, Loop = "flip-fire-burst" });
            Add("team-cast", DiscoveryGroup.Teamup, "Cast together", "Two heroes with full bars at once.",
                () => "Each extra hero casting on the same move adds " + Pc(Data.TeamupAuto) + " damage (" + Pc(Data.TeamupTap) + " with tap to fire).",
                (e, r) => e.T == "teamup" && e.Int("n") >= 2, new DiscoveryArt { Heroes = new[] { 1, 1, 3, 1 }, Loop = "flip-cast-light" });
            Add("team-finisher", DiscoveryGroup.Teamup, "Finisher", "Three heroes with full bars at once.",
                () => "Three or more heroes casting on the same move add one shared hit, " + Num(Data.TeamupFinisher) + " times their added attack.",
                (e, r) => e.T == "teamup" && e.Bool("finisher"), new DiscoveryArt { Heroes = new[] { 0, 1, 1, 1, 3, 1 }, Loop = "flip-finisher" });

            // ---- boss breaks: a charging mega stopped, one card for each way ----
            Add("break-damage", DiscoveryGroup.Break, "Beaten down", "Pile on the damage while a big attack charges.",
                () => "Deal " + MegaBreakRange() + " of the boss's health while its mega charges and the mega stops.",
                (e, r) => e.T == "megabreak" && !e.Bool("counter"), new DiscoveryArt { Boss = 3, Loop = "flip-slash-arc" });
            Add("break-daze", DiscoveryGroup.Break, "Dazed", "Fill the boss's Daze meter before its big attack lands.",
                () => "A full Daze meter stops a charging mega. The boss also takes " + Pc(Data.BrkVuln - 1) + " more damage for " + Words(Data.BrkMoves) + " moves.",
                (e, r) => e.T == "break" && e.Bool("mega"), new DiscoveryArt { Boss = 1, Loop = "flip-daze" });
            Add("break-counter", DiscoveryGroup.Break, "Counter", "Clear the marked squares before a big attack lands.",
                () => "Break the gem on each of the " + Words(Data.MarkLong * Data.MarkWide) + " marked squares before the mega lands. It stops and the boss is dazed.",
                (e, r) => e.T == "megabreak" && e.Bool("counter") && !r, new DiscoveryArt { Boss = 1, Loop = "flip-counter-break" });
            Add("break-roots", DiscoveryGroup.Break, "Roots cut", "Cut down what the Colossus grows while its arm is raised.",
                () => "Roots grow on the board, " + Words(Data.RootStart * Data.RootStart) + " at first and up to " + Words(Data.RootMost) + ". Break the gem on each one and the arm drops.",
                (e, r) => e.T == "megabreak" && e.Bool("counter") && r, new DiscoveryArt { Boss = 2, Loop = "flip-root-burst" });
            Add("break-embers", DiscoveryGroup.Break, "Fires out", "Put out the Cinder Swarm's fires before its big attack.",
                () => "Clear an ember's gem or match next to it to put it out. With none left, Wildfire fizzles and the swarm is dazed.",
                (e, r) => e.T == "megafizz" && e.Bool("embers"), new DiscoveryArt { Boss = 0, Loop = "flip-fire-stream" });
            return l.ToArray();
        }

        // "5 to 6%" from the bosses that have a mega; one number when they agree.
        static string MegaBreakRange()
        {
            var v = Data.Bosses.Where(b => b.MegaBreak > 0).Select(b => b.MegaBreak).ToList();
            if (v.Count == 0) return "a share";
            double lo = v.Min(), hi = v.Max();
            return Math.Abs(hi - lo) < 1e-9 ? Pc(lo) : Num(lo * 100) + " to " + Pc(hi);
        }

        // ---- what a rules event is ----

        /// <summary>
        /// Turns rules events into card keys, with the one thing an event does not say: whether the mega that just broke had
        /// roots on it (the event "marks" says so, ahead of the "megabreak"). One for each fight.
        /// </summary>
        public sealed class Recogniser
        {
            bool roots;
            public void Reset() { roots = false; }
            /// <summary>The keys this event is, usually none.</summary>
            public List<string> See(GameEvent e)
            {
                if (e.T == "marks") roots = e.Bool("roots");
                var o = new List<string>();
                foreach (var x in all) if (x.Test(e, roots)) o.Add(x.Key);
                return o;
            }
        }

        // ---- what the player has found ----

        static HashSet<string> found; static readonly List<string> order = new List<string>();

        /// <summary>Every saved key, known or not: a key a later version drops stays in the file.</summary>
        public static IReadOnlyCollection<string> Saved { get { Load(); return found; } }
        public static bool IsFound(string key) { Load(); return found.Contains(key); }
        /// <summary>Cards found, of the cards there are now.</summary>
        public static int FoundCount { get { Load(); int n = 0; foreach (var x in all) if (found.Contains(x.Key)) n++; return n; } }

        static void Load()
        {
            if (found != null) return;
            found = new HashSet<string>(StringComparer.Ordinal);
            foreach (var k in PlayerPrefs.GetString(PrefsKey, "").Split(',')) { var t = k.Trim(); if (t.Length > 0) found.Add(t); }
        }

        /// <summary>Forget what is in memory, so the next read comes from PlayerPrefs (tests, and after the prefs changed).</summary>
        public static void Reload() { found = null; Load(); }

        /// <summary>The sorted comma list, as saved.</summary>
        public static string Serialise(IEnumerable<string> keys) { var l = keys.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList(); l.Sort(StringComparer.Ordinal); return string.Join(",", l); }

        static void Save() { PlayerPrefs.SetString(PrefsKey, Serialise(found)); PlayerPrefs.Save(); }

        /// <summary>Marks a card found and saves. True the first time only. Records nothing while the setting is off.</summary>
        public static bool Record(string key)
        {
            if (!On) return false;
            Load(); if (!found.Add(key)) return false;
            Save(); var x = Entry(key); if (x != null) Found?.Invoke(x); return true;
        }

        /// <summary>Wipes everything found (tests). The page has no such button: nothing here is a score.</summary>
        public static void ForgetAll() { found = new HashSet<string>(StringComparer.Ordinal); PlayerPrefs.DeleteKey(PrefsKey); }

        // ---- listening ----

        static readonly Recogniser recogniser = new Recogniser(); static Game watched;

        /// <summary>A real fight started: listen to it. Not for the Lab's stand-in fight, the tutorial, today's fight or a launcher fight.</summary>
        public static void Begin(Game g) { watched = g; recogniser.Reset(); }
        /// <summary>Stop listening: the fight was a tool (tutorial, launcher), today's fight, or a test button changed it.</summary>
        public static void Stop() { watched = null; }
        public static bool Listening => watched != null && On;

        /// <summary>One rules event of the running fight. Does nothing unless a real fight is being listened to and the setting is on.</summary>
        public static void See(GameEvent e)
        {
            if (watched == null || !On) return;
            foreach (var key in recogniser.See(e)) Record(key);
        }
    }
}
