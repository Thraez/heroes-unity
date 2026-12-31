// Play logs (18 Dec, the owner: "so you can see how i play, what settings i play with"). One JSON Lines file per fight:
// a header line, then one line per player action, rules event, finished move and note, then an end line. Lines are buffered
// and written at the end of each move, so a crash or a quit still leaves every finished move on disk. Nothing here throws
// into the game: a write that fails turns the log off for that fight. See docs/play-logs.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Heroes.Logic
{
    /// <summary>A tiny JSON writer and reader for the play logs. Numbers are invariant culture; doubles round-trip ("R").</summary>
    public static class PlayJson
    {
        public static void Write(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("null"); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case float f: Num(sb, f); break;
                case double d: Num(sb, d); break;
                case string s: Str(sb, s); break;
                case IDictionary<string, object> o:
                    {
                        sb.Append('{'); bool first = true;
                        foreach (var kv in o) { if (!first) sb.Append(','); first = false; Str(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value); }
                        sb.Append('}'); break;
                    }
                case IEnumerable<KeyValuePair<string, object>> kvs:
                    {
                        sb.Append('{'); bool first = true;
                        foreach (var kv in kvs) { if (!first) sb.Append(','); first = false; Str(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value); }
                        sb.Append('}'); break;
                    }
                case System.Collections.IEnumerable e:
                    {
                        sb.Append('['); bool first = true;
                        foreach (var x in e) { if (!first) sb.Append(','); first = false; Write(sb, x); }
                        sb.Append(']'); break;
                    }
                default: Str(sb, v.ToString()); break;
            }
        }

        static void Num(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append("null"); return; }
            if (d == Math.Floor(d) && Math.Abs(d) < 1e15) sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
            else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            sb.Append('"');
        }

        public static string Line(object v) { var sb = new StringBuilder(); Write(sb, v); return sb.ToString(); }

        /// <summary>Objects come back as Dictionary&lt;string, object&gt;, arrays as List&lt;object&gt;, numbers as double. Null on bad input.</summary>
        public static object Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            try { int i = 0; var v = Val(s, ref i); return v; } catch (Exception) { return null; }
        }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var o = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return o; }
                while (true)
                {
                    Ws(s, ref i); var k = (string)Val(s, ref i); Ws(s, ref i); i++; // ':'
                    o[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return o;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Val(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"')
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"')
                {
                    if (s[i] == '\\')
                    {
                        i++; char e = s[i];
                        if (e == 'n') sb.Append('\n'); else if (e == 'r') sb.Append('\r'); else if (e == 't') sb.Append('\t');
                        else if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e);
                        i++;
                    }
                    else sb.Append(s[i++]);
                }
                i++; return sb.ToString();
            }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The file side: a buffer of lines, appended to one file at each flush. Keeps at most Keep files in its folder.</summary>
    public sealed class PlayLogFile
    {
        public const int Keep = 500;
        public readonly string Path;
        readonly StringBuilder buf = new StringBuilder();
        public bool Broken { get; private set; }

        public PlayLogFile(string folder, string name)
        {
            try
            {
                Directory.CreateDirectory(folder);
                Prune(folder, Keep - 1);
                Path = System.IO.Path.Combine(folder, name);
            }
            catch (Exception) { Broken = true; }
        }

        public void Add(object line) { if (Broken) return; try { PlayJson.Write(buf, line); buf.Append('\n'); } catch (Exception) { buf.Clear(); } }

        public void Flush()
        {
            if (Broken || buf.Length == 0) return;
            try { File.AppendAllText(Path, buf.ToString(), new UTF8Encoding(false)); }
            catch (Exception) { Broken = true; }
            buf.Clear();
        }

        /// <summary>Deletes the oldest .jsonl files so at most keep stay.</summary>
        public static void Prune(string folder, int keep)
        {
            try
            {
                var files = new DirectoryInfo(folder).GetFiles("*.jsonl").OrderBy(f => f.Name, StringComparer.Ordinal).ToList();
                for (int i = 0; i < files.Count - keep; i++) { try { files[i].Delete(); } catch (Exception) { } }
            }
            catch (Exception) { }
        }
    }

    /// <summary>
    /// Watches one fight and writes it as lines. The host calls Stepped after each Rules.Step, Action before each player
    /// action reaches the rules (with the action's own result after), Event for each rules event, Tick once per frame (it
    /// closes a move when the board is still again) and End once. Every action carries the count of rules steps before it,
    /// so PlayReplay can run the same fight again from the header.
    /// </summary>
    public sealed class PlayRecorder
    {
        public const int Format = 1;
        public readonly Game G;
        public readonly PlayLogFile File;
        public int Steps { get; private set; }
        int acts;   // actions seen so far: a move line says how many came before it, so the replay checks at the same point
        public bool Ended { get; private set; }
        public bool Cheated { get; private set; }
        public Func<double> Clock = () => 0;   // real seconds, from the host

        // the move in play: what things were when it started
        bool open; int moveNo; double moveAt, lastMoveEnd = -1;
        double[] hp0, sh0, ch0; double boss0, dealt0; int stage0, bossN0, chainTop, matches, specialsMade, blasts, casts;
        readonly List<object> groups = new List<object>();
        readonly double[] hitBy = new double[5];
        // the whole fight
        readonly double[] dmgBy = new double[5]; readonly int[] castBy = new int[5]; readonly int[] fellAt = { -1, -1, -1, -1, -1 };
        readonly string[] fellTo = new string[5];
        int megaCountered, megaBroken, megaLanded, quick, places, held, pieceSwaps, specialSwaps, refused, pauses;
        string lastAtk = "";

        public PlayRecorder(Game g, PlayLogFile file) { G = g; File = file; }

        // ---------------------------------------------------------------- header

        /// <summary>Writes the header: the options (enough to rebuild the fight), the team as the rules built it, and the host's extras.</summary>
        public void Header(GameOptions o, double dt, IDictionary<string, object> extra)
        {
            var h = new Dictionary<string, object>
            {
                ["k"] = "head", ["format"] = Format, ["dt"] = dt,
                ["options"] = OptionsJson(o, G.seed),
                ["defaults"] = DefaultsJson(o),
                ["fights"] = G.fights, ["bosses"] = G.fights.Select(i => (object)Data.Bosses[i].Name).ToList(),
                ["single"] = G.single, ["mode"] = G.mode, ["level"] = G.level, ["rank"] = G.rank,
                ["labOn"] = LabOn(G.lab),
                ["team"] = G.team.Select(TeamJson).ToList(),
            };
            if (extra != null) foreach (var kv in extra) h[kv.Key] = kv.Value;
            File.Add(h); File.Flush();
        }

        // What the heroes with no pick had by default when this was written, in full and before level and rank, so a later
        // change of a default cannot change the replay. Same shape as the picks in the options.
        Dictionary<string, object> DefaultsJson(GameOptions o)
        {
            var ab = new List<object>(); var pc = new List<object>();
            foreach (var h in G.team)
            {
                var d = Data.Heroes[h.C][h.Pick];
                if (o.Abilities == null || !o.Abilities.Any(a => a != null && a.Hero == h.Name && a.Sp != null)) ab.Add(new Dictionary<string, object> { ["hero"] = h.Name, ["need"] = d.Need, ["sp"] = SpJson(d.Sp) });
                var p = Rules.PowerOf(h);
                if (h.Power == null && p != null) pc.Add(new Dictionary<string, object> { ["hero"] = h.Name, ["key"] = p.Key });
            }
            return new Dictionary<string, object> { ["abilities"] = ab, ["pieces"] = pc };
        }

        static object TeamJson(Hero h) => new Dictionary<string, object>
        {
            ["slot"] = h.Slot, ["c"] = h.C, ["pick"] = h.Pick, ["name"] = h.Name, ["rarity"] = h.R, ["hp"] = h.Max, ["atk"] = h.Atk, ["need"] = h.Need,
            ["ability"] = h.Sp != null ? h.Sp.Name : null, ["kind"] = h.Sp != null ? h.Sp.Kind : null, ["passive"] = h.Passive, ["want"] = h.Want,
            ["power"] = Rules.PowerOf(h)?.Name, ["piece"] = Rules.PowerOf(h)?.Key, ["bench"] = h.Bench,
        };

        public static List<object> LabOn(Lab lab)
        {
            var l = new List<object>(); if (lab == null) return l;
            foreach (var f in typeof(Lab).GetFields()) if (f.FieldType == typeof(bool) && (bool)f.GetValue(lab)) l.Add(f.Name);
            return l;
        }

        static object SpJson(SpDef s) => s == null ? null : new Dictionary<string, object>
        {
            ["Name"] = s.Name, ["Kind"] = s.Kind, ["Text"] = s.Text, ["Pow"] = s.Pow, ["Hit"] = s.Hit, ["Rest"] = s.Rest, ["Heal"] = s.Heal, ["Moves"] = s.Moves, ["Cap"] = s.Cap,
        };

        /// <summary>The options as JSON, with every ability pick's full numbers, so a later data change cannot change the replay.</summary>
        public static Dictionary<string, object> OptionsJson(GameOptions o, int seed) => new Dictionary<string, object>
        {
            ["seed"] = seed, ["mode"] = o.Mode ?? "moves", ["boss"] = o.Boss, ["bossList"] = o.Bosses, ["inOrder"] = o.InOrder,
            ["level"] = o.Level, ["rank"] = o.Rank, ["rows"] = o.Rows, ["vault"] = o.Vault == null ? "" : o.Vault.Keys + "," + o.Vault.Moves + "," + o.Vault.Key + "," + o.Vault.Extra, ["lab"] = string.Join(",", LabOn(o.Lab ?? new Lab())),
            ["contracts"] = o.Contracts ?? new string[0],
            ["team"] = (o.Team ?? new TeamPick[0]).Select(p => (object)new Dictionary<string, object> { ["c"] = p.C, ["pick"] = p.Pick, ["pair"] = p.IsPair }).ToList(),
            ["abilities"] = (o.Abilities ?? new AbilityPick[0]).Select(a => (object)new Dictionary<string, object> { ["hero"] = a.Hero, ["need"] = a.Need, ["sp"] = SpJson(a.Sp) }).ToList(),
            ["pieces"] = (o.Pieces ?? new PiecePick[0]).Select(p => (object)new Dictionary<string, object> { ["hero"] = p.Hero, ["key"] = p.Key }).ToList(),
            ["tweaks"] = o.Tweaks == null ? null : o.Tweaks.Select(t => t == null ? null : (object)new Dictionary<string, object> { ["hp"] = t.Hp, ["dmg"] = t.Dmg, ["par"] = t.Par, ["pat"] = t.Pat }).ToList(),
        };

        // ---------------------------------------------------------------- the board

        /// <summary>One character a square, 25 on the usual board: the gem colour 0-4, or '.' for an empty cell.</summary>
        public static string Board(Game g)
        {
            var sb = new StringBuilder(g.gems.Length);
            foreach (int k in g.gems) sb.Append(k >= 0 && k <= 9 ? (char)('0' + k) : '.');
            return sb.ToString();
        }
        static string Marks(int[] a) { if (a == null || a.All(x => x == 0)) return null; var sb = new StringBuilder(); foreach (int x in a) sb.Append(x >= 0 && x <= 9 ? (char)('0' + x) : '+'); return sb.ToString(); }

        // ---------------------------------------------------------------- actions

        public void Stepped() => Steps++;

        /// <summary>A player action about to reach the rules. Kind: swap, places, fire, stash, boost, cheat. Returns the line, to add the result to.</summary>
        public Dictionary<string, object> Action(string kind, int a, int b, IDictionary<string, object> more = null)
        {
            if (kind == "swap" || kind == "stash") Tick();   // a move left open by the frame order closes before the next one
            acts++;
            var g = G; double now = Clock();
            var l = new Dictionary<string, object> { ["k"] = "act", ["kind"] = kind, ["step"] = Steps, ["made"] = g.made, ["a"] = a, ["b"] = b, ["at"] = Math.Round(now, 3) };
            if (kind == "swap")
            {
                l["board"] = Board(g);
                var sp = Marks(g.sg); if (sp != null) l["sg"] = sp;
                var ic = Marks(g.ice); if (ic != null) l["ice"] = ic;
                if (g.hpc != null) l["hpc"] = g.hpc;
                l["ca"] = Cell(g.gems, a); l["cb"] = Cell(g.gems, b);
                bool hp = g.hpc != null && ((a >= 0 && a < g.hpc.Length && g.hpc[a] >= 0) || (b >= 0 && b < g.hpc.Length && g.hpc[b] >= 0));
                bool spc = g.sg != null && ((a >= 0 && a < g.sg.Length && g.sg[a] != 0) || (b >= 0 && b < g.sg.Length && g.sg[b] != 0));
                l["heroPiece"] = hp; l["special"] = spc; l["quick"] = g.rush > 0;
                l["sinceLast"] = lastMoveEnd < 0 ? (object)null : Math.Round(now - lastMoveEnd, 3);
                if (hp) pieceSwaps++; if (spc) specialSwaps++; if (g.rush > 0) quick++;
            }
            if (kind == "places") places++;
            if (kind == "cheat") Cheated = true;
            if (more != null) foreach (var kv in more) { l[kv.Key] = kv.Value; if (kv.Key == "held" && kv.Value is bool hb && hb) held++; }
            return l;
        }
        static object Cell(int[] a, int j) => a != null && j >= 0 && j < a.Length ? (object)a[j] : null;

        /// <summary>The action's result; opens a move when a swap was taken.</summary>
        public void Done(Dictionary<string, object> line, bool ok)
        {
            if (Ended || line == null) return;
            line["ok"] = ok;
            if (!ok && (string)line["kind"] == "swap") refused++;
            File.Add(line);
            if (ok && ((string)line["kind"] == "swap" || (string)line["kind"] == "stash")) OpenMove();
            if (!open) File.Flush();
        }

        void OpenMove()
        {
            if (open) return;
            var g = G; open = true; moveNo++; moveAt = Clock();
            hp0 = g.team.Select(h => h.Hp).ToArray(); sh0 = g.team.Select(h => h.Shield).ToArray(); ch0 = g.team.Select(h => h.Charge).ToArray();
            boss0 = g.boss.Hp; dealt0 = g.dealt; stage0 = g.stage; bossN0 = g.boss.N;
            chainTop = 0; matches = 0; specialsMade = 0; blasts = 0; casts = 0; groups.Clear(); Array.Clear(hitBy, 0, 5);
        }

        /// <summary>A note about the player, not the rules: pause, settings, lab, team, restart and the like.</summary>
        public void Note(string what, IDictionary<string, object> more = null)
        {
            if (Ended) return;
            if (what == "pause") pauses++;
            var l = new Dictionary<string, object> { ["k"] = "note", ["what"] = what, ["step"] = Steps, ["made"] = G.made, ["at"] = Math.Round(Clock(), 3) };
            if (more != null) foreach (var kv in more) l[kv.Key] = kv.Value;
            File.Add(l); if (!open) File.Flush();
        }

        // ---------------------------------------------------------------- events

        public void Event(GameEvent e)
        {
            if (Ended || e == null) return;
            var l = new List<KeyValuePair<string, object>>(e.Fields.Count + 3) { new KeyValuePair<string, object>("k", "ev"), new KeyValuePair<string, object>("t", e.T), new KeyValuePair<string, object>("step", Steps) };
            l.AddRange(e.Fields);
            File.Add(l);
            int slot = e.Has("slot") ? e.Int("slot") : -1;
            switch (e.T)
            {
                case "match":
                    matches++; chainTop = Math.Max(chainTop, Math.Max(1, e.Int("chain")));
                    groups.Add(new Dictionary<string, object> { ["c"] = e.Int("c"), ["n"] = e.Int("n"), ["chain"] = e.Int("chain") });
                    break;
                case "chain": chainTop = Math.Max(chainTop, e.Int("n")); break;
                case "special": casts++; if (slot >= 0 && slot < 5) castBy[slot]++; break;
                case "blast": blasts++; break;
                case "bosshit": if (slot >= 0 && slot < 5) { hitBy[slot] += e.Num("d"); dmgBy[slot] += e.Num("d"); } break;
                case "bossatk": lastAtk = e.Str("kind") ?? ""; if (lastAtk == "mega") megaLanded++; break;
                case "megabreak": if (e.Bool("counter")) megaCountered++; else megaBroken++; break;
                case "down": if (slot >= 0 && slot < 5 && fellAt[slot] < 0) { fellAt[slot] = G.made; fellTo[slot] = lastAtk; } break;
                case "over": Tick(true); break;
            }
        }

        // ---------------------------------------------------------------- move end

        /// <summary>Once per frame. Closes the move in play when the board is still again (or the fight is over).</summary>
        public void Tick(bool force = false)
        {
            if (Ended || !open) return;
            var g = G;
            if (!force && !g.over && !Rules.CanSwap(g)) return;
            open = false; double now = Clock(); lastMoveEnd = now;
            var heroes = new List<object>();
            for (int i = 0; i < g.team.Length; i++)
            {
                var h = g.team[i];
                heroes.Add(new Dictionary<string, object>
                {
                    ["hp"] = Math.Round(h.Hp, 2), ["dHp"] = Math.Round(h.Hp - hp0[i], 2), ["shield"] = Math.Round(h.Shield, 2), ["dShield"] = Math.Round(h.Shield - sh0[i], 2),
                    ["charge"] = Math.Round(h.Charge, 2), ["dCharge"] = Math.Round(h.Charge - ch0[i], 2), ["hit"] = Math.Round(hitBy[i], 2),
                    ["queued"] = h.Queued, ["wounded"] = Rules.IsWounded(g, h), ["down"] = h.Hp <= 0, ["rev"] = Math.Round(h.Rev, 2),
                });
            }
            var b = g.boss;
            var l = new Dictionary<string, object>
            {
                ["k"] = "move", ["n"] = moveNo, ["acts"] = acts, ["made"] = g.made, ["step"] = Steps, ["stage"] = stage0, ["stageNow"] = g.stage,
                ["secs"] = Math.Round(now - moveAt, 3), ["dealt"] = Math.Round(g.dealt - dealt0, 2),
                ["bossHp"] = Math.Round(b.Hp, 2), ["bossMax"] = b.Max, ["bossTimer"] = b.Timer, ["bossNext"] = b.Kind, ["bossAttacks"] = b.N - (g.stage == stage0 ? bossN0 : 0),
                ["mega"] = b.Kind == "mega", ["megaPushed"] = b.Kind == "mega" ? (object)Math.Round(b.Mdmg, 2) : null, ["megaNeed"] = b.Kind == "mega" ? (object)b.MegaNeed : null,
                ["marks"] = b.Marks != null ? (object)b.Marks.Count : null, ["broken"] = b.Broken, ["brk"] = Math.Round(b.Brk, 2), ["vuln"] = g.vuln,
                ["angry"] = Rules.Raging(g), ["links"] = g.links, ["chain"] = chainTop, ["matches"] = matches, ["groups"] = groups.ToList(),
                ["own"] = g.own.ToArray(), ["blasts"] = blasts, ["casts"] = casts, ["combo"] = g.lab.combo ? (object)new Dictionary<string, object> { ["base"] = Math.Round(g.potBase, 2), ["mul"] = g.potMul, ["links"] = g.potLinks } : null,
                ["heroes"] = heroes, ["rng"] = g.rnd.State, ["board"] = Board(g),
            };
            File.Add(l); File.Flush();
        }

        // ---------------------------------------------------------------- end

        /// <summary>The end line. Reason: won, lost, quit, restart, left (another fight started).</summary>
        public void End(string reason)
        {
            if (Ended) return;
            Tick(true);
            Ended = true;
            var g = G;
            if (reason == null) reason = g.over ? (g.won ? "won" : "lost") : "quit";
            var heroes = new List<object>();
            for (int i = 0; i < g.team.Length; i++)
            {
                var h = g.team[i];
                heroes.Add(new Dictionary<string, object>
                {
                    ["slot"] = i, ["name"] = h.Name, ["hp"] = Math.Round(h.Hp, 2), ["max"] = h.Max, ["fell"] = h.Downs > 0, ["downs"] = h.Downs,
                    ["fellAt"] = fellAt[i] >= 0 ? (object)fellAt[i] : null, ["fellTo"] = fellTo[i], ["dealt"] = Math.Round(dmgBy[i], 2), ["casts"] = castBy[i],
                });
            }
            File.Add(new Dictionary<string, object>
            {
                ["k"] = "end", ["reason"] = reason, ["over"] = g.over, ["won"] = g.won, ["made"] = g.made, ["moves"] = moveNo, ["steps"] = Steps,
                ["t"] = Math.Round(g.t, 3), ["secs"] = Math.Round(Clock(), 3), ["stage"] = g.stage, ["stars"] = g.stars, ["score"] = g.score,
                ["dealt"] = Math.Round(g.dealt, 2), ["bestHit"] = Math.Round(g.bestHit, 2), ["maxChain"] = g.maxChain, ["specials"] = g.specials,
                ["breaks"] = g.breaks, ["megaLanded"] = g.megaLanded, ["megaFizz"] = g.megaFizz, ["megaCountered"] = megaCountered, ["megaBroken"] = megaBroken,
                ["revives"] = g.revives, ["fellAny"] = g.fell, ["quick"] = quick, ["places"] = places, ["held"] = held, ["pieceSwaps"] = pieceSwaps,
                ["specialSwaps"] = specialSwaps, ["refused"] = refused, ["pauses"] = pauses, ["cheated"] = Cheated,
                ["bossHp"] = Math.Round(g.boss.Hp, 2), ["rng"] = g.rnd.State, ["heroes"] = heroes,
            });
            File.Flush();
        }
    }
}
