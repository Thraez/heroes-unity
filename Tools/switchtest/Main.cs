// What does one Lab switch change? Bots play the same seeds with it off and on (docs/iteration-plan.md, round 4, items 1 and 2).
// The dropped 'castfinale' prototype is in commit a31ea29; the tool of the commit after it still takes its pace (CINE).
// 1. Whole fights: the same seeds with a Lab switch off and on, over all four bosses, played by the player bot.
// 2. Pairs: every move of the fights with the switch off is played again from the same board with the switch off and on (PAIRS=1). A pair counts
//    when a cast came while the chain still had something to clear, so both sides are the same until that cast.
// Times are the rules' own clock: fixed steps of 1/60 s from the swap until the board takes the next one. Effects may hold it longer.
// Usage: dotnet st.dll FIGHTS_A_BOSS [FIRST_SEED]. SWITCH=fuseleft is the switch, LAB=,quickchain adds switches to both sides, TEAM=any draws a legal team for each fight, RUN=1 plays runs of three bosses.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    const string Defaults = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper";
    struct M { public int Links, Casts, AtCast; public double Time, Dealt; public bool Mid, Over, Clear; }
    sealed class F { public BotResult R; public List<M> Moves = new List<M>(); public List<(M off, M on)> Pairs = new List<(M, M)>(); public int Falls, Megas, HeldHit, Most, Now, Stops, Left, Stayed, At = -1; }
    static string sw;
    static Lab With(string lab, bool on) => Lab.Parse(Defaults + lab + (on ? "," + sw : ""));
    // one move played out from the board before it, by the rules' clock
    static M Play(Game at, int a, int b, Lab lab, Rng rnd)
    {
        var g = GameCopy.Of(at, rnd); g.lab = lab; var m = new M(); double was = g.dealt; int sp = g.specials; if (!Rules.SwapGems(g, a, b)) return m;
        int n = 0; for (; n < 60000 && !g.over && !Rules.CanSwap(g) && g.offer == null; n++)
        {
            Rules.Step(g, 1.0 / 60); if (g.res != null) m.Links = Math.Max(m.Links, g.res.Chain);
            foreach (var e in g.ev) if (e.T == "blast" && e.Int("kind") >= 5) m.Clear = true;
            foreach (var e in g.ev) if (e.T == "ready" && m.AtCast == 0 && g.res != null && (Rules.FindGroups(g).Count > 0 || g.prime.Any(p => p))) { m.AtCast = Math.Max(1, m.Links); m.Mid = true; }
            g.ev.Clear();
        }
        m.Time = n / 60.0; m.Casts = g.specials - sp; m.Dealt = g.dealt - was; m.Over = g.over; return m;
    }
    static F Fight(int boss, int seed, TeamPick[] team, string lab, bool on, bool pairs)
    {
        var f = new F(); Game rest = null; Lab off = With(lab, false), onn = With(lab, true), mine = on ? onn : off;
        var bot = new PlayerBot { Lab = mine, Boss = boss < 0 ? (int?)null : boss, AfterStep = g =>
        {
            if (g.queue.Count > 0 && g.ev.Any(e => e.T == "hurt" || e.T == "bossatk")) f.HeldHit++;
            foreach (var e in g.ev)
            {
                if (e.T == "swap") f.Now = 0; if (e.T == "finale") f.Most = Math.Max(f.Most, ++f.Now); if (e.T == "shuffle") f.Stops++;
                if (e.T == "down") f.Falls++; if (e.T == "bossatk" && e.Str("kind") == "mega") f.Megas++;
                if (e.T != "swap" || rest == null) continue;
                int a = e.Int("a"), b = e.Int("b"); f.Moves.Add(Play(rest, a, b, mine, null));
                if (pairs) for (int s = 0; s < 3; s++) { int q = seed * 31 + g.made * 977 + s; var x = Play(rest, a, b, off, new Rng(q)); if (x.Mid) f.Pairs.Add((x, Play(rest, a, b, onn, new Rng(q)))); }
            }
            // Lab 'fuseleft': follow the blast a fusion leaves until the board rests, or it goes off
            foreach (var e in g.ev)
            {
                if (e.T == "blast" && e.Int("at") == f.At && e.Int("kind") <= 3) f.At = -1;
                if (e.T == "fuseleft") { f.At = e.Int("j"); f.Left++; }
                if (e.T == "fall" && f.At >= 0) { var d = e.Ints("fall"); int to = -1; for (int r = f.At / 5; r < 5; r++) { int j = r * 5 + f.At % 5; if (j - d[j] * 5 == f.At && r >= d[j]) to = j; } f.At = to; }
            }
            if (f.At >= 0 && (g.over || Rules.CanSwap(g))) { if (g.sg[f.At] != 0) f.Stayed++; f.At = -1; }
            rest = !g.over && Rules.CanSwap(g) ? GameCopy.Of(g) : null;
        } };
        f.R = bot.Run(seed, team, 250); return f;
    }
    static double Avg(IEnumerable<double> x) { var l = x.ToList(); return l.Count == 0 ? 0 : l.Average(); }
    static double Med(IEnumerable<double> x) { var l = x.OrderBy(v => v).ToList(); return l.Count == 0 ? 0 : l[l.Count / 2]; }
    static void Main(string[] z)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; int n = int.Parse(z[0]), first = z.Length > 1 ? int.Parse(z[1]) : 9001;
        string Env(string k, string d) => Environment.GetEnvironmentVariable(k) ?? d; sw = Env("SWITCH", ""); string lab = Env("LAB", ""); bool any = Env("TEAM", "") == "any"; if (typeof(Lab).GetField(sw) == null) throw new Exception("SWITCH=<a Lab switch>, not '" + sw + "'");
        Console.WriteLine($"{sw}, {n} fights a boss, seeds from {first}, lab {Defaults}{lab}, team {(any ? "any" : "starting five")}\n");
        Console.WriteLine("| boss | switch | won | moves | links a move | longest | damage a move | casts a fight | heroes down | megas landed | fusions | moves of 8+ links | their time, median | with casts | their time, mean | median |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        var all = new[] { new List<F>(), new List<F>() }; int bosses = Data.Bosses.Length; bool run = Env("RUN", "") == "1";   // RUN=1: runs of three bosses in place of single fights
        for (int b = 0; b < (run ? 1 : bosses); b++) for (int on = 0; on < 2; on++)
            {
                var fs = new F[n]; int bb = b; bool o = on == 1;
                Parallel.For(0, n, i => { int seed = first + 31 * i; var r = new Rng(seed ^ 0x1234567); var team = any ? TeamPick.Picks(Enumerable.Range(0, 5).Select(k => (int)(r.Next() * 3)).ToArray()) : TeamPick.Picks(1, 1, 1, 1, 1); fs[i] = Fight(run ? -1 : bb, seed, team, lab, o, !o && Env("PAIRS", "") == "1"); });
                all[on].AddRange(fs); Row(run ? "Run of three" : Data.Bosses[b].Name, on, fs);
            }
        Row("**All**", 0, all[0]); Row("**All**", 1, all[1]);
        if (all[1].Sum(f => f.Left) > 0) Console.WriteLine($"\nBlasts left by a fusion: {all[1].Sum(f => f.Left)}, of those {100.0 * all[1].Sum(f => f.Stayed) / all[1].Sum(f => f.Left):0}% still there when the board came to rest.");
        var ps = all[0].SelectMany(f => f.Pairs).Where(p => !p.off.Over && !p.on.Over).ToList(); if (ps.Count == 0) return;
        Console.WriteLine("\n| pairs: a cast came before the chain was done | count | links off / on | change | casts off / on | damage off / on | time off / on, mean | change |\n|---|---|---|---|---|---|---|---|");
        void Pair(string name, List<(M off, M on)> l) { double A(Func<(M off, M on), double> q) => Avg(l.Select(q)); double lo = A(p => p.off.Links), ln = A(p => p.on.Links), to = A(p => p.off.Time), tn = A(p => p.on.Time); Console.WriteLine($"| {name} | {l.Count} | {lo:0.00} / {ln:0.00} | {100 * (ln / lo - 1):+0.0;-0.0}% | {A(p => p.off.Casts):0.00} / {A(p => p.on.Casts):0.00} | {A(p => p.off.Dealt):0} / {A(p => p.on.Dealt):0} | {to:0.00} / {tn:0.00} | {100 * (tn / to - 1):+0.0;-0.0}% |"); }
        Pair("all", ps); foreach (var (lo, hi) in new[] { (1, 2), (3, 4), (5, 7), (8, 99) }) Pair($"first cast due at link {lo} to {hi}", ps.Where(p => p.off.AtCast >= lo && p.off.AtCast <= hi).ToList());
        Console.WriteLine($"\nWith the switch on: a boss hit while a cast waited {all[1].Sum(f => f.HeldHit)} times, most finales in one move {all[1].Max(f => f.Most)}, boards dealt afresh {all[0].Sum(f => f.Stops)} off and {all[1].Sum(f => f.Stops)} on, longest chain {all[0].Max(f => f.R.chain)} off and {all[1].Max(f => f.R.chain)} on.\n");
        for (int k = 8; k <= 12; k++) { var a = all[0].SelectMany(f => f.Moves).Where(m => m.Links == k && m.Casts > 0).ToList(); var b = all[1].SelectMany(f => f.Moves).Where(m => m.Links == k && m.Casts > 0).ToList(); if (a.Count > 0 && b.Count > 0) Console.WriteLine($"{k} links with casts: {a.Count} and {b.Count} moves, {Avg(a.Select(m => m.Time)):0.00} s off, {Avg(b.Select(m => m.Time)):0.00} s on, {100 * (Avg(b.Select(m => m.Time)) / Avg(a.Select(m => m.Time)) - 1):+0;-0}%; casts {Avg(a.Select(m => (double)m.Casts)):0.00} and {Avg(b.Select(m => (double)m.Casts)):0.00}"); }
        Console.WriteLine();
        var big = ps.Where(p => p.off.Links + p.on.Links >= 16).ToList(); Pair("mean of both sides 8+ links", big);
        foreach (int k in new[] { 1, 2, 3 }) Pair($"  of those, {k}{(k == 3 ? " or more" : "")} casts on both sides", big.Where(p => Math.Min(p.off.Casts, 3) == k && Math.Min(p.on.Casts, 3) == k).ToList());
        Pair("a cast cleared gems with the switch off", ps.Where(p => p.off.Clear).ToList()); Pair("a cast cleared gems on either side", ps.Where(p => p.off.Clear || p.on.Clear).ToList());
    }
    static void Row(string name, int on, IList<F> fs)
    {
        var mv = fs.SelectMany(f => f.Moves).ToList(); var lg = mv.Where(m => m.Links >= 8).ToList(); var lc = lg.Where(m => m.Casts > 0).ToList();
        Console.WriteLine($"| {name} | {(on == 1 ? "on" : "off")} | {100.0 * fs.Count(f => f.R.won) / fs.Count:0.0}% | {Avg(fs.Select(f => (double)f.R.made)):0.0} | {Avg(mv.Select(m => (double)m.Links)):0.00} | {Avg(fs.Select(f => (double)f.R.chain)):0.0} | {fs.Sum(f => f.R.dealt) / fs.Sum(f => f.R.made):0} | {Avg(fs.Select(f => (double)f.R.sp)):0.00} | {Avg(fs.Select(f => (double)f.Falls)):0.00} | {Avg(fs.Select(f => (double)f.Megas)):0.00} | {Avg(fs.Select(f => (double)f.R.fus)):0.00} | {100.0 * lg.Count / mv.Count:0.0}% | {Med(lg.Select(m => m.Time)):0.00} | {lc.Count} | {Avg(lc.Select(m => m.Time)):0.00} | {Med(lc.Select(m => m.Time)):0.00} |");
    }
}
