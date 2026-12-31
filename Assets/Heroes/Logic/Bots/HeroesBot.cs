// The careful bot (best swap every move) and the careless one (a random legal swap), including the Lab-switch scoring
// (pieces, preview, fusion, tap to fire, swap places, freepick, elements, break, wants). It began as a port of
// lane-game-vfx/heroes-bot.cjs; Unity now leads the rules, so it follows Rules.cs, not the JS. It shows the rules run and
// how far a bot gets, never whether the fight is fun. Its choices come from its own seeded generator, so a seed always
// gives the same fight; the parity tests rely on that.
using System;
using System.Collections.Generic;
using System.Linq;
using static Heroes.Logic.Data;

namespace Heroes.Logic.Bots
{
    public sealed class BotResult
    {
        public double score, dealt, hit, t, left;
        public int stars, chain, made, sp, mL, mF, br, revives, tu, fin, fus, spells, stage, lowPlays;
        public bool fell, won, outOfTime;
        public double peak;
        public Game game;
    }

    public sealed class HeroesBot
    {
        public Lab Lab = new Lab();
        public int? Boss;               // BOSS env in the JS bot
        /// <summary>Lab abilities for this fight, by hero (GameOptions.Abilities). Null: every hero has the default.</summary>
        public AbilityPick[] Abilities;
        public int[] Bosses;            // a set of bosses in a row, GameOptions.Bosses
        public BossTweak[] Tweaks;      // GameOptions.Tweaks
        public int Level = 1, Rank, Rows;     // LEVEL, RANK
        public string[] Contracts = new string[0];   // CON
        public double Pvw = 0.8;        // PVW: preview lookahead weight
        public int Locks;
        public Action<string> Log = Console.WriteLine;
        public Action<Game> AfterStep;  // sees g.ev after each step, before the bot clears it (the parity trace hooks in here)

        Rng brng;
        double Brnd() => brng == null ? 0.5 : brng.Next();

        double Cw(Game g, int c)
        {
            if (!g.lab.freepick || g.team.Select(h => h.C).Distinct().Count() == 5) return 1;
            var L = Rules.Living(g); double sum = 0; foreach (var h in L) sum += h.Atk; double mean = sum / L.Count;
            var o = L.Where(h => h.C == c).ToList();
            if (o.Count == 0) return 1;
            double so = 0; foreach (var h in o) so += h.Atk; return so / o.Count / mean;
        }
        static bool Pushing(Game g) { var b = g.boss; return b.Kind == "mega" && !b.Broken && b.Mdmg < b.MegaNeed; }
        static double Wt(Game g, int c)
        {
            double w = g.lab.elements ? ElMul(c, g.boss.D.El) : 1;
            if (g.lab.@break && g.lab.elements && w > 1) w *= g.boss.Brk / g.boss.BrkMax > 0.6 ? 1.6 : 1.3;
            return w;
        }
        static double WantMul(Game g, Group x)
        {
            if (!g.lab.wants) return 1;
            return Rules.HeroesOf(g, x.K).Any(h => h.Hp > 0 && ((h.Want == "big" && x.Cells.Count >= 4) || (h.Want == "column" && x.Cells.Any(j => j % Gemc == h.Slot)))) ? 1.25 : 1;
        }
        const double CageVal = 30;   // Lab 'friend': a match beside the cage
        static readonly double[] SpikeVal = { 0, 60, 35, 18 };
        static double PieceBonus(Game g, List<Group> groups)
        {
            if (!g.lab.pieces && g.friend < 0) return 0;
            double bonus = 0; var seen = new HashSet<int>(); int C = Gemc;
            foreach (var x in groups) foreach (int j in x.Cells)
                {
                    int r = j / C, c = j % C; var around = new List<int> { j };
                    if (r > 0) around.Add(j - C); if (r < g.GR - 1) around.Add(j + C); if (c > 0) around.Add(j - 1); if (c < C - 1) around.Add(j + 1);
                    foreach (int i in around)
                    {
                        var p = g.piece[i]; if (p == null || seen.Contains(i)) continue; seen.Add(i); bool near = i != j;
                        bonus += p.K == "spike" || p.K == "ember" ? SpikeVal[Math.Min(3, p.N)] : p.K == "eye" ? (g.boss.Kind == "mega" || g.boss.Timer <= 3 ? 24 : 14) : p.K == "cage" ? CageVal : p.K == "shell" ? (near ? 9 : 0) : (near ? 0 : 6);
                    }
                }
            return bonus;
        }
        double Lookahead(Game g, List<Group> groups)
        {
            if (!Lab.preview || g.next == null || groups.Count == 0) return 0;
            var G = g.gems; int C = Gemc, n = G.Length; var gone = new bool[n]; var B = new int[n]; var heads = new HashSet<int>();
            foreach (var x in groups) foreach (int j in x.Cells) gone[j] = true;
            for (int c = 0; c < C; c++)
            {
                int w = g.GR - 1; for (int r = g.GR - 1; r >= 0; r--) { int j = r * C + c; if (!gone[j]) B[w-- * C + c] = G[j]; }
                bool first = true; for (int r = w; r >= 0; r--) { B[r * C + c] = first ? g.next[c] : -1000 - r * C - c; if (first) heads.Add(r * C + c); first = false; }
            }
            var gr2 = Rules.FindGroups(g, B, new Piece[n]);
            double s = 0; foreach (var x in gr2) s = s + (x.Cells.Any(j => heads.Contains(j)) && Rules.ColourLive(g, x.K) ? Pvw * x.Cells.Count * x.Cells.Count : 0);
            return s;
        }
        double FusionScore(Game g, int a, int b)
        {
            if (!Lab.fusion || g.sg[a] == 0 || g.sg[b] == 0) return 0;
            double s = 0; foreach (int i in Rules.FuseCells(g, a, b)) if (g.gems[i] >= 0 && Rules.ColourLive(g, g.gems[i])) s += 4.5 * Wt(g, g.gems[i]); return s;
        }
        // Hero pieces: worth a little more to clear a piece whose power fires and to set off a group, a little less to clear a
        // passive piece. Never below -4, so the only play on the board still counts as one (a plain three is worth 6 or more).
        static double HeroBonus(Game g, List<Group> groups)
        {
            if (g.hpc == null || groups.Count == 0) return 0;
            var gone = new bool[g.hpc.Length]; foreach (var x in groups) foreach (int j in x.Cells) gone[j] = true;
            double s = 0; var chained = new List<int>();
            foreach (var t in Rules.HeroTeams(g, gone, chained)) s += t.Cells.Count >= 3 ? 18 : 5;
            for (int j = 0; j < gone.Length; j++)
            {
                if (!gone[j] || g.hpc[j] < 0 || g.team[g.hpc[j]].Hp <= 0) continue;
                var p = Rules.PowerOf(g.team[g.hpc[j]]); if (p != null) s += p.Passive ? -2 : !Rules.HeroPieceOn(g, g.hpc[j]) ? 0 : p.Key == "anvil" ? 12 : 8;
            }
            foreach (var h in g.team) if (Rules.PowerOf(h)?.Key == "shade") { var aura = Rules.PieceAuraCells(g, h.Slot); if (groups.Any(x => x.Cells.Any(aura.Contains))) s += 3; }
            foreach (var h in g.team) if (Rules.PowerOf(h)?.Key == "hearth") { var aura = Rules.PieceAuraCells(g, h.Slot); foreach (var x in groups) if (x.K == h.C) s -= 0.5 * x.Cells.Count(aura.Contains); }   // Hearth burns from gems that stay
            foreach (var h in g.team) if (Rules.PowerOf(h)?.Key == "temper") { var line = Rules.PieceAuraCells(g, h.Slot); if (groups.Any(x => x.Cells.Any(j => g.sg[j] == 1 && line.Contains(j)))) s += 8; }   // Temper makes this blast three wide
            foreach (var h in g.team)
            {
                int j = Rules.PowerOf(h)?.Key == "stonefall" && Rules.HeroPieceOn(g, h.Slot) ? Rules.HeroCell(g, h.Slot) : -1; if (j < 0 || gone[j]) continue;
                for (int b = j + Gemc; b < gone.Length; b += Gemc) if (gone[b]) s += 2;   // Stonefall: he drops a row for each
            }
            if (g.hpAmbush != 0 && groups.Any(x => x.Cells.Count >= KitTrials.AmbushMatch)) s += 24;   // Ambush: the big bite, three attacks
            return Math.Max(-4, s + 2 * chained.Count);
        }
        const double PageGift = 40;
        static readonly int[] PushSize = { 0, 0, 0, 1, 2, 3, 3 };
        List<(int a, int b, double s)> Swaps(Game g)
        {
            var o = new List<(int, int, double)>(); var G = g.gems; int C = Gemc; bool push = Pushing(g);
            double HAtk(int c) { var hs = Rules.HeroesOf(g, c).Where(h => h.Hp > 0).ToList(); if (hs.Count == 0) return g.team[0].Atk; double a = 0; foreach (var h in hs) a += h.Atk; return a / hs.Count; }
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + C;
                    if (b >= G.Length || (q == 0 && b % C == 0) || Rules.FixedCell(g, j) || Rules.FixedCell(g, b)) continue;
                    double fz = FusionScore(g, j, b);
                    int t = G[j]; G[j] = G[b]; G[b] = t; var pt = g.piece[j]; g.piece[j] = g.piece[b]; g.piece[b] = pt;
                    int ht = 0; if (g.hpc != null) { ht = g.hpc[j]; g.hpc[j] = g.hpc[b]; g.hpc[b] = ht; }
                    var gr = Rules.FindGroups(g); double pb = PieceBonus(g, gr) + Lookahead(g, gr); if (g.hpc != null) pb += HeroBonus(g, gr);
                    t = G[j]; G[j] = G[b]; G[b] = t; pt = g.piece[j]; g.piece[j] = g.piece[b]; g.piece[b] = pt;
                    if (g.hpc != null) { ht = g.hpc[j]; g.hpc[j] = g.hpc[b]; g.hpc[b] = ht; }
                    bool gives = Rules.GivesPage(g, j, b); if (gives) pb += PageGift; else if (gr.Count == 0 && fz == 0) continue;   // The Last Folio: a page can be given back without a match
                    double sum = 0; var counted = new HashSet<int>();   // a special in two matches (Lab 'twocolour') goes off once
                    foreach (var x in gr)
                    {
                        int len = x.Cells.Count; bool live = Rules.ColourLive(g, x.K);
                        double v = live ? (push ? HAtk(x.K) / 28 * PushSize[Math.Min(6, len)] * 9 * (g.lab.elements ? ElMul(x.K, g.boss.D.El) : 1) : len * len * Cw(g, x.K) * Wt(g, x.K)) : g.lab.revive ? 0.8 * len * len : 0;
                        int specials = 0; foreach (int i in x.Cells) if (g.sg[i] != 0 && counted.Add(i)) specials++;
                        sum = sum + WantMul(g, x) * v + 12 * specials + (x.Shape != "line" && live ? 20 : 0);
                    }
                    o.Add((j, b, fz + sum + pb + Brnd()));
                }
            return o;
        }
        static bool PlacesSwap(Game g)
        {
            double Hp(int s) => g.team[s].Hp > 0 ? g.team[s].Hp / g.team[s].Max : -1;
            var b = g.boss; var threats = new List<int>();
            if (b.Timer <= 1 && (b.Kind == "strike" || b.Kind == "silence" || b.Kind == "slash" || (b.Kind == "mega" && b.D.Mega.Kind == "strike"))) threats.Add(Rules.BossTarget(g));
            if (g.lab.pieces) for (int j = 0; j < g.piece.Length; j++) { var p = g.piece[j]; if (p != null && (p.K == "spike" || p.K == "ember") && p.N <= 1) threats.Add(j % Gemc); }
            foreach (int s in threats)
            {
                if (s < 0 || Hp(s) < 0 || Hp(s) >= 0.35) continue;
                var cands = new[] { s - 1, s + 1 }.Where(n => n >= 0 && n < 5 && Hp(n) > 0.6).OrderByDescending(n => Hp(n)).ToList();
                if (cands.Count > 0 && Rules.SwapPlaces(g, s, cands[0])) return true;
            }
            return false;
        }
        // The first-batch kinds whose worth depends on the board or the team at the cast (docs/abilities-new.md).
        static bool BoardKind(string k) => k == "feed" || k == "bloom" || k == "shatter" || k == "temper" || k == "rekindle";
        static int Most(Game g, int skip, out int colour)
        {
            int n = 0; colour = -1;
            for (int c = 0; c < 5; c++) { if (c == skip) continue; int k = 0; foreach (var x in g.gems) if (x == c) k++; if (k > n) { n = k; colour = c; } }
            return n;
        }
        // Is now a good moment for this hero's board ability? Shatter wants a big colour that still pays a hero; feed wants a
        // standing ally and a big colour to turn; temper wants as many plain Sun gems as it can forge; rekindle wants someone
        // down or a quarter of the team's health gone. The thresholds sit a little above the averages in the doc.
        static bool GoodTime(Game g, Hero h)
        {
            var s = h.Sp;
            switch (s.Kind)
            {
                case "shatter": { int n = Most(g, -1, out int c); return n >= 8 && Rules.ColourLive(g, c); }
                case "feed":
                    {
                        Hero ally = null; foreach (var x in g.team) if (x != h && x.Hp > 0 && (ally == null || x.Atk > ally.Atk)) ally = x;
                        return ally != null && Most(g, ally.C, out _) >= 7;
                    }
                case "bloom": { bool friend = false; foreach (var x in g.team) if (x != h && x.Hp > 0) friend = true; return friend && Most(g, -1, out _) >= 7; }
                case "temper":
                    {
                        int n = 0; for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == h.C && g.sg[j] == 0 && !Rules.FixedCell(g, j) && g.piece[j] == null) n++;
                        return n >= Math.Max(1, (int)s.Pow);
                    }
                case "rekindle":
                    {
                        double mx = 0, hp = 0; bool down = false;
                        foreach (var x in g.team) { if (x.Bench) continue; mx += x.Max; hp += x.Hp; if (x.Hp <= 0) down = true; }
                        return down || hp < mx * 0.75;
                    }
            }
            return true;
        }
        static readonly string[] PrefHurt = { "heal", "ward", "atk", "charge", "chain", "moves" }, PrefFine = { "atk", "charge", "chain", "ward", "heal", "moves" };
        int BoostPick(Game g, bool careful)
        {
            if (!careful) return (int)(Brnd() * 2);
            double a = 0; foreach (var h in Rules.Living(g)) a += h.Hp / h.Max; double hurt = 1 - a / 5;
            var pref = hurt > 0.35 ? PrefHurt : PrefFine;
            return Array.IndexOf(pref, g.offer[0]) <= Array.IndexOf(pref, g.offer[1]) ? 0 : 1;
        }

        public BotResult Run(int seed, TeamPick[] team, bool careful, string mode = "moves")
        {
            brng = new Rng(seed * 2 + (careful ? 1 : 0));
            var g = Rules.NewGame(new GameOptions { Seed = seed, Team = team, Mode = mode, Lab = Lab, Contracts = Contracts, Boss = Boss, Bosses = Bosses, Abilities = Abilities, Tweaks = Tweaks, Level = Level, Rank = Rank, Rows = Rows });
            double next = 0, peak = 0; int it = 0, volley = -1, placed = 0, lowPlays = 0;
            bool TapFire()
            {
                var hs = g.team.Where(h => Rules.CanFire(g, h.Slot)).ToList(); if (hs.Count == 0) return false;
                Hero pick = hs[0];
                if (careful)
                {
                    var b = g.boss; bool soon = b.Timer <= 1 && !(g.rush > 0); int tg = soon ? Rules.BossTarget(g) : -1; pick = null;
                    if (soon && b.Kind == "drain") pick = hs[0];
                    else if (soon && tg >= 0 && (b.Kind == "silence" || (b.Kind == "mega" && b.D.Mega.Hush) || ((b.Kind == "strike" || b.Kind == "mega") && b.D.Drain >= 0.15))) pick = hs.FirstOrDefault(h => h.Slot == tg);
                    if (pick == null)
                    {
                        // board abilities (first batch): fire one the moment the board suits it; hold one that the board
                        // does not suit out of a volley, until it has waited the usual 5 moves
                        pick = hs.FirstOrDefault(h => BoardKind(h.Sp.Kind) && GoodTime(g, h));
                        var ok = pick != null ? hs : hs.Where(h => !BoardKind(h.Sp.Kind) || g.made - h.HeldAt >= 5).ToList();
                        if (pick != null || ok.Count == 0) { }
                        else if (volley == g.made) pick = ok[0];
                        else if (ok.Count >= 2) { volley = g.made; pick = ok[0]; }
                        else if (g.made - ok[0].HeldAt >= 5) pick = ok[0];
                    }
                }
                return pick != null && Rules.FireHero(g, pick.Slot);
            }
            double gap = mode == "timed" ? (careful ? 0.8 : 2) : 0, rushGap = careful ? 0.5 : 1.2;
            while (!g.over && g.made < 3000 && it++ < 2000000)
            {
                if (g.offer != null) { Rules.PickBoost(g, BoostPick(g, careful)); continue; }
                Rules.Step(g, 1.0 / 60); AfterStep?.Invoke(g); g.ev.Clear();
                if (g.pst["placed"] != placed) { placed = g.pst["placed"]; if (Rules.CountPlays(g, MinPlays) < MinPlays) lowPlays++; }
                foreach (var h in g.team) if (h.Shield > peak) peak = h.Shield;
                if (Lab.tapfire && !g.over && TapFire()) continue;
                if (careful && Lab.swapplaces && Rules.CanSwap(g) && PlacesSwap(g)) continue;
                if (Rules.CanSwap(g) && g.t >= next)
                {
                    var s = Swaps(g).Where(x => x.s >= 1).ToList();
                    if (s.Count == 0) { if (Locks++ < 5) Log("LOCK seed " + seed + " team " + string.Join(",", team.Select(p => p.IsPair ? p.C + "," + p.Pick : p.Pick.ToString())) + " move " + g.made); continue; }
                    (int a, int b, double sc) o;
                    if (careful) { o = s[0]; foreach (var x in s) if (x.s > o.sc) o = x; }   // stable sort, descending: the first of the best
                    else o = s[(int)(Brnd() * s.Count)];
                    Rules.SwapGems(g, o.a, o.b);
                    next = g.t + (g.rush > 0 ? rushGap : gap);
                }
            }
            return new BotResult
            {
                score = g.score, stars = g.stars, hit = g.bestHit, chain = g.maxChain, fell = g.fell, dealt = g.dealt, won = g.won, t = g.t, made = g.made,
                left = g.boss.Hp / g.boss.Max, sp = g.specials, mL = g.megaLanded, mF = g.megaFizz, br = g.breaks, revives = g.revives, tu = g.teamups,
                fin = g.finishers, fus = g.fusions, spells = g.spells, peak = peak, lowPlays = lowPlays, stage = g.stage, outOfTime = !g.over, game = g,
            };
        }

        public static readonly int[][] FpTeams = { new[] { 1, 1, 1, 1, 1 }, new[] { 0, 0, 0, 0, 0 }, new[] { 2, 1, 1, 0, 0 }, new[] { 0, 2, 2, 1, 0 }, new[] { 1, 2, 0, 0, 2 } };

        // `node heroes-bot.cjs fp`: seed, moves, damage dealt, won, for the five teams, careful then careless, 8 seeds each.
        public void Fingerprint()
        {
            foreach (var t in FpTeams)
                foreach (bool careful in new[] { true, false })
                    for (int s = 1; s <= 8; s++)
                    {
                        var r = Run(s * 7919, TeamPick.Picks(t), careful);
                        Log(string.Concat(t) + " " + (careful ? "c" : "x") + " " + (s * 7919) + " " + r.made + " " + Js.NumStr(r.dealt) + " " + (r.won ? 1 : 0));
                    }
            Log("LOCKS: " + Locks);
        }

        /// <summary>The md5 of the Fingerprint text for one boss (null: the run of three), with every Lab switch off, as the
        /// parity tests check it. Heroes.Editor.BalanceMenu.PrintFingerprints prints all five.</summary>
        public static string FingerprintHash(int? boss)
        {
            var sb = new System.Text.StringBuilder();
            var bot = new HeroesBot { Boss = boss, Log = s => sb.Append(s).Append('\n') };
            bot.Fingerprint();
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                var h = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
                var o = new System.Text.StringBuilder(); foreach (var b in h) o.Append(b.ToString("x2")); return o.ToString();
            }
        }
    }
}
