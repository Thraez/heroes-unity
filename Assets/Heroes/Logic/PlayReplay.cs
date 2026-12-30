// Runs a play log again through the rules: the fight is rebuilt from the header's options and seed, stepped with the
// header's dt, and each player action goes in after the same number of steps it did in play. The rules are deterministic
// from that, so a log written by this build replays to the same end. A log from an older build may part ways after a
// balance change; Run says at which move.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Heroes.Logic
{
    public sealed class PlayAction { public string Kind; public int Step, A, B; public bool Ok; public string Cheat; }

    public sealed class PlayLogData
    {
        public Dictionary<string, object> Head, End;
        public List<PlayAction> Actions = new List<PlayAction>();
        public List<Dictionary<string, object>> Moves = new List<Dictionary<string, object>>();
        public bool Cheated;
    }

    public sealed class ReplayResult
    {
        public Game Game;
        public bool Matches;        // same moves, outcome and random state as the end line
        public int FirstDiff = -1;  // the first move (n) whose random state or board differs, or -1
        public string Why = "";
    }

    public static class PlayReplay
    {
        public static PlayLogData Load(string path) => Parse(File.ReadAllLines(path));

        /// <summary>Reads the lines; a cut-off last line (a crash mid-write) is skipped.</summary>
        public static PlayLogData Parse(IEnumerable<string> lines)
        {
            var d = new PlayLogData();
            foreach (var line in lines)
            {
                if (!(PlayJson.Parse(line) is Dictionary<string, object> o) || !(o.TryGetValue("k", out var kv) && kv is string k)) continue;
                switch (k)
                {
                    case "head": d.Head = o; break;
                    case "end": d.End = o; break;
                    case "move": d.Moves.Add(o); break;
                    case "act":
                        var a = new PlayAction { Kind = (string)o["kind"], Step = I(o, "step"), A = I(o, "a"), B = I(o, "b"), Ok = o.TryGetValue("ok", out var okv) && okv is bool ob && ob, Cheat = o.TryGetValue("cheat", out var c) ? c as string : null };
                        if (a.Kind == "cheat") d.Cheated = true;
                        d.Actions.Add(a); break;
                }
            }
            return d;
        }

        static int I(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double x ? (int)x : 0;
        static double D(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double x ? x : 0;
        static string S(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;

        static List<AbilityPick> AbilityPicks(Dictionary<string, object> o) => !(o.TryGetValue("abilities", out var al) && al is List<object> l) ? new List<AbilityPick>() : l.Cast<Dictionary<string, object>>().Select(a =>
        {
            var s = a["sp"] as Dictionary<string, object>;
            return new AbilityPick
            {
                Hero = S(a, "hero"), Need = D(a, "need"),
                Sp = s == null ? null : new SpDef { Name = S(s, "Name"), Kind = S(s, "Kind"), Text = S(s, "Text"), Pow = D(s, "Pow"), Hit = D(s, "Hit"), Rest = D(s, "Rest"), Heal = D(s, "Heal"), Moves = D(s, "Moves"), Cap = D(s, "Cap") },
            };
        }).ToList();
        static List<PiecePick> PiecePicks(Dictionary<string, object> o) => o.TryGetValue("pieces", out var pl) && pl is List<object> l ? l.Cast<Dictionary<string, object>>().Select(p => new PiecePick { Hero = S(p, "hero"), Key = S(p, "key") }).ToList() : new List<PiecePick>();

        /// <summary>The fight's options from a header, with every hero's ability and piece as they were when it was played.</summary>
        public static GameOptions Options(Dictionary<string, object> head)
        {
            var o = (Dictionary<string, object>)head["options"];
            var team = ((List<object>)o["team"]).Cast<Dictionary<string, object>>()
                .Select(t => t.TryGetValue("pair", out var p) && p is bool pb && pb ? TeamPick.Pair(I(t, "c"), I(t, "pick")) : TeamPick.Of(I(t, "pick"))).ToArray();
            var ab = AbilityPicks(o); var pc = PiecePicks(o);
            if (head.TryGetValue("defaults", out var dd) && dd is Dictionary<string, object> def)
            {
                foreach (var a in AbilityPicks(def)) if (!ab.Any(x => x.Hero == a.Hero)) ab.Add(a);
                foreach (var p in PiecePicks(def)) if (!pc.Any(x => x.Hero == p.Hero)) pc.Add(p);
            }
            else if (head.TryGetValue("team", out var tl) && tl is List<object> heroes)
                // A log from before the defaults were written down: a hero with no pick had the default of its day.
                foreach (var h in heroes.Cast<Dictionary<string, object>>())
                {
                    var f = Data.FormerOf(S(h, "name")); if (f == null) continue;
                    if (S(h, "kind") == f.Sp.Kind && !ab.Any(x => x.Hero == f.Hero)) ab.Add(new AbilityPick { Hero = f.Hero, Need = f.Need, Sp = f.Sp.Clone() });
                    if (f.Piece != null && !pc.Any(x => x.Hero == f.Hero)) pc.Add(new PiecePick { Hero = f.Hero, Key = f.Piece });
                }
            // Lab 'ambush' (28 Dec, gone since Ambush is Oska's own piece) also turned a picked Dive into Ambush.
            if ((S(o, "lab") ?? "").Split(',').Contains("ambush")) foreach (var p in pc) if (p.Hero == "Oska Deepfang" && p.Key == "dive") p.Key = "ambush";
            var tw = o.TryGetValue("tweaks", out var twv) && twv is List<object> twl ? twl.Select(x => x is Dictionary<string, object> t ? new BossTweak { Hp = D(t, "hp"), Dmg = D(t, "dmg"), Par = I(t, "par"), Pat = t.TryGetValue("pat", out var pt) && pt is List<object> ps ? ps.Cast<string>().ToArray() : null } : null).ToArray() : null;
            return new GameOptions
            {
                Seed = I(o, "seed"), Team = team, Mode = S(o, "mode") ?? "moves", Lab = Lab.Parse(S(o, "lab")),
                Contracts = o.TryGetValue("contracts", out var cl) && cl is List<object> cs ? cs.Cast<string>().ToArray() : new string[0],
                Boss = o.TryGetValue("boss", out var b) && b is double bd ? (int?)(int)bd : null,
                Bosses = o.TryGetValue("bossList", out var bl) && bl is List<object> bs ? bs.Select(x => (int)(double)x).ToArray() : null,
                InOrder = o.TryGetValue("inOrder", out var io) && io is bool given && given,   // not in logs from before 29 Dec: the fixed order
                Level = Math.Max(1, I(o, "level")), Rank = I(o, "rank"), Rows = I(o, "rows"), Abilities = ab.ToArray(), Pieces = pc.ToArray(), Tweaks = tw,
            };
        }

        /// <summary>Plays the actions into a fresh fight. cheat applies a test button (the rules do not know them); null skips them.</summary>
        public static ReplayResult Run(PlayLogData d, Action<Game, string> cheat = null)
        {
            var g = Rules.NewGame(Options(d.Head));
            double dt = d.Head.TryGetValue("dt", out var dv) && dv is double dd ? dd : 1.0 / 60;
            int endSteps = d.End != null ? I(d.End, "steps") : (d.Actions.Count > 0 ? d.Actions[d.Actions.Count - 1].Step + 6000 : 0);
            var r = new ReplayResult { Game = g };
            int steps = 0, ai = 0, mi = 0;
            while (true)
            {
                while (true)
                {
                    while (mi < d.Moves.Count && I(d.Moves[mi], "step") == steps && I(d.Moves[mi], "acts") == ai) Check(r, g, d.Moves[mi++]);
                    if (!(ai < d.Actions.Count && d.Actions[ai].Step == steps)) break;
                    var a = d.Actions[ai++];
                    switch (a.Kind)
                    {
                        case "swap": Rules.SwapGems(g, a.A, a.B); break;
                        case "places": Rules.SwapPlaces(g, a.A, a.B); break;
                        case "fire": Rules.FireHero(g, a.A); break;
                        case "stash": Rules.PlaceStash(g, a.A); break;
                        case "boost": if (g.offer != null) Rules.PickBoost(g, a.A); break;
                        case "cheat": cheat?.Invoke(g, a.Cheat); break;
                    }
                }
                if (steps >= endSteps) break;
                Rules.Step(g, dt); g.ev.Clear(); steps++;
                if (steps > 50000000) break;
            }
            if (d.End == null) { r.Why = "no end line"; return r; }
            bool same = g.made == I(d.End, "made") && g.over == (d.End["over"] is bool ov && ov) && g.won == (d.End["won"] is bool w && w) && g.rnd.State == I(d.End, "rng");
            r.Matches = same && r.FirstDiff < 0;
            if (!same && r.Why == "") r.Why = "end differs: made " + g.made + " vs " + I(d.End, "made") + ", won " + g.won + ", rng " + g.rnd.State + " vs " + I(d.End, "rng");
            return r;
        }

        static void Check(ReplayResult r, Game g, Dictionary<string, object> m)
        {
            if (r.FirstDiff >= 0) return;
            if (g.rnd.State != I(m, "rng") || PlayRecorder.Board(g) != S(m, "board"))
            {
                r.FirstDiff = I(m, "n");
                r.Why = "move " + r.FirstDiff + " differs (rng " + g.rnd.State + " vs " + I(m, "rng") + ")";
            }
        }
    }
}
