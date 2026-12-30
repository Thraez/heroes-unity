// Boards of other sizes. Two calls:
//   dotnet OUTDIR/bd.dll fights N [ROWS:HEALTH ...]    N fights on each boss with the real rules on 4 to 7 rows (five columns), by the player bot, today's
//     switches. HEALTH multiplies the boss's health, so that boards can be compared in fights of the same length
//   dotnet OUTDIR/bd.dll plain N     N random swaps on plain boards of any width, height and number of colours: no heroes, no boss, no special gems
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    const string Defaults = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain,names";   // HeroesSettings.Favourites and LabOn
    sealed class F
    {
        public bool Won; public int Made, Swaps, Plays, Few, Links, Long, Huge, Gems, Born, Casts, Shuffles, Stop, Land, Down; public double First, Later, T; int chain; bool open;
        public void Before(Game g) { if (Rules.CanSwap(g) && !ready) { int n = Rules.CountPlays(g); Plays += n; if (n <= 3) Few++; Swaps++; ready = true; } }
        bool ready;
        public void See(Game g)
        {
            foreach (var e in g.ev)
            {
                if (e.T == "swap") { Close(); open = true; ready = false; }
                if (e.T == "match") { chain = Math.Max(chain, e.Int("chain")); Gems += e.Ints("cells").Count; last = e.Int("chain"); }
                if (e.T == "born") Born++;
                if (e.T == "special") Casts++;
                if (e.T == "shuffle") Shuffles++;
                if (e.T == "bosshit" && !e.Bool("big")) { if (last <= 1) First += e.Num("d"); else Later += e.Num("d"); }
                if (e.T == "megafizz") Stop++;
                if (e.T == "bossatk" && e.Str("kind") == "mega") Land++;
            }
        }
        int last;
        public void Close() { if (open) { Links += chain; if (chain >= 3) Long++; if (chain >= 6) Huge++; } chain = 0; open = false; }
    }
    static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; int n = int.Parse(a[1]);
        if (a[0] == "plain") { Plain(n); return; }
        Console.WriteLine("| rows | team | won | moves | sec a move | plays a turn | turns with 3 plays or fewer | links a move | 3+ links | 6+ links | gems a move | special gems a move | casts a move | plain damage from links after the first | megas stopped | heroes down | shuffles a fight |\n|" + string.Concat(Enumerable.Repeat("---|", 17)));
        foreach (int pick in new[] { 0, 1 }) foreach (string part in a.Length > 2 ? a.Skip(2).ToArray() : new[] { "4:1", "5:1", "6:1", "7:1" })
        {
            int rows = int.Parse(part.Split(':')[0]); double hp = double.Parse(part.Split(':')[1]);
            var fs = new F[5 * n]; int R = rows;
            Parallel.For(0, fs.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 4) }, i =>
            {
                var f = fs[i] = new F(); var r = new PlayerBot { Lab = Lab.Parse(Defaults), Boss = i % 5, Rows = R, Tweaks = new[] { new BossTweak { Hp = Data.Bosses[i % 5].Solo.Hp * hp } }, BeforeStep = f.Before, AfterStep = f.See }.Run(7001 + 31 * i, TeamPick.Picks(pick, pick, pick, pick, pick), 200);
                f.Close(); f.Won = r.won; f.Made = r.made; f.T = r.t; f.Down = r.game.team.Count(h => h.Hp <= 0);
            });
            double S(Func<F, double> q) => fs.Sum(q); double sw = Math.Max(1, S(f => f.Swaps)), mv = Math.Max(1, S(f => f.Made)); int N = fs.Length;
            Console.WriteLine($"| {R}, health x{hp} | {(pick == 0 ? "Commons" : "Rares")} | {100.0 * fs.Count(f => f.Won) / N:0}% | {mv / N:0.0} | {S(f => f.T) / mv:0.0} | {S(f => f.Plays) / sw:0.0} | {100 * S(f => f.Few) / sw:0}% | {S(f => f.Links) / mv:0.00} | {100 * S(f => f.Long) / mv:0}% | {100 * S(f => f.Huge) / mv:0.0}% | {S(f => f.Gems) / mv:0.0} | {S(f => f.Born) / mv:0.00} | {S(f => f.Casts) / mv:0.00} | {100 * S(f => f.Later) / Math.Max(1, S(f => f.First + f.Later)):0}% | {100 * S(f => f.Stop) / Math.Max(1, S(f => f.Stop + f.Land)):0}% | {S(f => f.Down) / N:0.0} | {S(f => f.Shuffles) / N:0.00} |");
        }
    }

    // ---- plain boards ----
    static void Plain(int n)
    {
        Console.WriteLine("| wide x high | colours | squares | plays a turn | turns with 3 plays or fewer | boards with no play | links a move | 3+ links | 6+ links |\n|---|---|---|---|---|---|---|---|---|");
        foreach (int cols in new[] { 5, 4 }) foreach (var (W, H) in new[] { (4, 5), (5, 4), (5, 5), (5, 6), (5, 7), (6, 5), (6, 6), (7, 5), (7, 7), (8, 8) })
        {
            long plays = 0, few = 0, dead = 0, links = 0, three = 0, six = 0; object key = new object();
            Parallel.For(0, 12, t =>
            {
                var rng = new Random(100 * t + W * 7 + H); long p1 = 0, f1 = 0, d1 = 0, l1 = 0, t1 = 0, s1 = 0; var G = new int[W * H]; void Fill() { do for (int j = 0; j < G.Length; j++) G[j] = rng.Next(cols); while (Marks(G, W, H, out _)); }
                Fill();
                for (int i = 0; i < n / 12; i++)
                {
                    var can = new List<(int, int)>();
                    for (int j = 0; j < G.Length; j++) for (int q = 0; q < 2; q++) { int b = q == 0 ? j + 1 : j + W; if (b >= G.Length || q == 0 && b % W == 0 || G[j] == G[b]) continue; (G[j], G[b]) = (G[b], G[j]); if (Marks(G, W, H, out _)) can.Add((j, b)); (G[j], G[b]) = (G[b], G[j]); }
                    if (can.Count == 0) { d1++; Fill(); continue; }
                    p1 += can.Count; if (can.Count <= 3) f1++; var (x, y) = can[rng.Next(can.Count)]; (G[x], G[y]) = (G[y], G[x]); int chain = 0;
                    while (Marks(G, W, H, out var m)) { chain++; for (int c = 0; c < W; c++) { int w = H - 1; for (int r = H - 1; r >= 0; r--) if (!m[r * W + c]) { G[w * W + c] = G[r * W + c]; w--; } for (; w >= 0; w--) G[w * W + c] = rng.Next(cols); } }
                    l1 += chain; if (chain >= 3) t1++; if (chain >= 6) s1++;
                }
                lock (key) { plays += p1; few += f1; dead += d1; links += l1; three += t1; six += s1; }
            });
            double k = Math.Max(1, n / 12 * 12 - dead); Console.WriteLine($"| {W} x {H} | {cols} | {W * H} | {plays / k:0.0} | {100 * few / k:0}% | {100.0 * dead / (n / 12 * 12):0.0}% | {links / k:0.00} | {100 * three / k:0}% | {100 * six / k:0.0}% |");
        }
    }
    static bool Marks(int[] G, int W, int H, out bool[] m)
    {
        m = new bool[G.Length]; bool any = false;
        for (int r = 0; r < H; r++) for (int c = 0; c < W; c++)
        {
            int j = r * W + c, k = G[j]; if (c <= W - 3 && G[j + 1] == k && G[j + 2] == k) { m[j] = m[j + 1] = m[j + 2] = any = true; }
            if (r <= H - 3 && G[j + W] == k && G[j + 2 * W] == k) { m[j] = m[j + W] = m[j + 2 * W] = any = true; }
        }
        return any;
    }
}
