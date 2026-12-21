// The luck test: the same fights by a bot that goes all out to stop Whiteout, one that ignores it, and one that swaps at random.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    // Today's defaults: HeroesSettings.Favourites and LabOn.
    const string Defaults = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper";
    const int Warden = 1;
    sealed class F
    {
        public bool Won; public int Moves, Stop, Land, Chains, ChainMoves, Charging, Across, Layers, OneSwap, Coal, Coals, Down, Rests, NoPlay; public int[] LineStop = new int[8], LineDue = new int[8], At = new int[5]; int line = -1, moves; bool rested; public double ChargeDealt, ChargeDone;
        int cur, inSwap; bool open; double was; readonly int[] coal = new int[5]; bool cross;
        public void See(Game g)
        {
            if (g.ev.Any(e => e.T == "swap")) { if (cur > 0) { Chains += cur; ChainMoves++; } cur = 0; inSwap = 0; cross = false; if (open) { Charging++; var s = g.ev.First(e => e.T == "swap"); if (Rules.Across(g.boss.Wall, s.Int("a"), s.Int("b"))) { Across++; cross = true; } } }
            if (g.res != null) cur = Math.Max(cur, g.res.Chain);
            if (open) ChargeDealt += g.dealt - was; was = g.dealt;
            foreach (var e in g.ev)
            {
                if (e.T == "wall" && e.Str("op") == "crack") { Layers++; inSwap++; if (e.Int("n") == 0 && inSwap == Data.WallLayers) OneSwap++; }
                if (e.T == "megafizz") Stop++;
                if (e.T == "bossatk" && e.Str("kind") == "mega") Land++;
                // the seed idea, watched and not played: five coals start in the top row and sink as gems below them clear
                if (e.T == "fall" && open) { var f = e.Ints("fall"); for (int c = 0; c < 5; c++) { int kept = 0; for (int r = 0; r < 5; r++) { int d = f[r * 5 + c], from = r - d; if (from > coal[c]) kept++; } coal[c] = Math.Min(4, coal[c] + (4 - coal[c] - kept)); } }
                if (e.T == "megafizz" || e.T == "bossatk" && e.Str("kind") == "mega") { Coals += 5; Coal += coal.Count(r => r == 4); }
            }
            bool now = g.boss.Kind == "mega"; if (now && !open) Array.Clear(coal, 0, 5); open = now && !(g.lab.icewall && g.boss.Broken); if (now && g.boss.Broken) open = false;
            if (g.boss.Wall >= 0 && line < 0) { line = g.boss.Wall; LineDue[line]++; moves = 0; }
            if (line >= 0) { if (g.ev.Any(e => e.T == "swap")) { moves++; rested = false; } if (g.ev.Any(e => e.T == "megabreak")) { LineStop[line]++; At[Math.Min(4, moves)]++; } if (g.boss.Wall < 0) { line = -1; rested = false; } }
            if (Rules.WallUp(g) && Rules.CanSwap(g) && !rested) { rested = true; Rests++; if (Rules.LinePlays(g, g.boss.Wall) == 0) NoPlay++; }
            if (cur > 0 && g.over) { Chains += cur; ChainMoves++; cur = 0; }
        }
    }
    static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; int n = int.Parse(a[0]), first = a.Length > 1 ? int.Parse(a[1]) : 9001; var notes = new List<string>();
        var layers = (Environment.GetEnvironmentVariable("LAYERS") ?? "3").Split(',').Select(int.Parse).ToArray();
        var cases = new List<(string name, string lab, int layers)>(); if (Environment.GetEnvironmentVariable("BASE") != "0") { cases.Add(("Today (damage stops it)", "", 3)); cases.Add(("Boss counter", ",counter", 3)); }
        foreach (int l in layers) cases.Add(("Ice wall, " + l + " layers", ",icewall", l));
        Console.WriteLine("| case | bot | stopped | won | moves | heroes down | links a move | damage a move while charging | swaps across, of moves while charging | stops done by one swap | coal reached the bottom by itself |\n|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var (name, lab, ly) in cases)
        {
            Data.WallLayers = ly;
            foreach (var bot in new[] { "all out", "ignores it", "random" })
            {
                var fs = new F[n];
                Parallel.For(0, n, i =>
                {
                    var f = fs[i] = new F(); int seed = first + 31 * i; var team = TeamPick.Picks(1, 1, 1, 1, 1); BotResult r;
                    if (bot == "random") r = new HeroesBot { Lab = Lab.Parse(Defaults + lab), Boss = Warden, AfterStep = f.See, Log = _ => { } }.Run(seed, team, false);
                    else r = new PlayerBot { Lab = Lab.Parse(Defaults + lab), Boss = Warden, MegaCare = bot == "all out" ? 1 : 0, AfterStep = f.See }.Run(seed, team, 250);
                    f.Won = r.won; f.Moves = r.made; f.Down = r.game.team.Count(h => h.Hp <= 0);
                });
                double S(Func<F, double> q) => fs.Sum(q); string By(int from) { double st = S(f => f.LineStop.Skip(from).Take(4).Sum()), du = S(f => f.LineDue.Skip(from).Take(4).Sum()); return $"{100 * st / Math.Max(1, du):0}%"; }
                if (lab == ",icewall") notes.Add($"{name}, {bot}: no swap across on {100 * S(f => f.NoPlay) / Math.Max(1, S(f => f.Rests)):0}% of moves with the wall up; stopped between columns {By(0)}, between rows {By(4)}; stops on move 1/2/3/4: {string.Join("/", new[] { 1, 2, 3, 4 }.Select(m => S(f => f.At[m])))}."); int due = (int)S(f => f.Stop + f.Land);
                Console.WriteLine($"| {name} | {bot} | {100 * S(f => f.Stop) / Math.Max(1, due):0.0}% ({S(f => f.Stop)}/{due}) | {100.0 * fs.Count(f => f.Won) / n:0.0}% | {S(f => f.Moves) / n:0.0} | {S(f => f.Down) / n:0.00} | {S(f => f.Chains) / Math.Max(1, S(f => f.ChainMoves)):0.00} | {S(f => f.ChargeDealt) / Math.Max(1, S(f => f.Charging)):0} | {(lab == ",icewall" ? $"{100 * S(f => f.Across) / Math.Max(1, S(f => f.Charging)):0}%" : "-")} | {S(f => f.OneSwap)} | {100 * S(f => f.Coal) / Math.Max(1, S(f => f.Coals)):0}% |");
            }
        }
        Console.WriteLine(); foreach (var x in notes) Console.WriteLine(x);
    }
}
