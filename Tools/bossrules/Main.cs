// The luck test for a boss's own board rule: the same fights by a bot that goes all out to stop the big attack, one that ignores it,
// and one that swaps at random. Call: dotnet OUTDIR/br.dll FIGHTS BOSS LABKEYS [FIRST_SEED] [Name=value,... ...] where each last part sets
// numbers of Data for one more case.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    const string Defaults = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain";   // HeroesSettings.Favourites and LabOn
    sealed class F
    {
        public bool Won; public int Moves, Stop, Land, Down, Dry, Went, Swaps; public int[] At = new int[6]; int moves; bool open, sw;
        public void See(Game g)
        {
            foreach (var e in g.ev)
            {
                if (e.T == "swap") { if (sw) Dry++; sw = open; if (open) { Swaps++; moves++; } }
                if (e.T == "fusion" || e.T == "match" && e.Int("chain") == 1) sw = false;   // a swap whose own first step holds no match is a dry one
                else if (sw && e.T == "match") { Went++; Dry++; sw = false; }   // nothing in the first step, but what fell made a match
                if (e.T == "megabreak") At[Math.Min(5, moves)]++;
                if (e.T == "megafizz") Stop++;
                if (e.T == "bossatk" && e.Str("kind") == "mega") Land++;
            }
            bool now = g.boss.Kind == "mega" && !g.boss.Broken; if (now && !open) moves = 0; open = now;
        }
    }
    static void Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; int n = int.Parse(a[0]), boss = int.Parse(a[1]), first = a.Length > 3 ? int.Parse(a[3]) : 9001; string key = a[2];
        var cases = a.Length > 4 ? a.Skip(4).ToArray() : new[] { "" };
        Console.WriteLine("| case | bot | stopped | won | moves | heroes down | swaps without a match, of those while it charges (that still started a chain) | stops on move 1/2/3/4/5 |\n|---|---|---|---|---|---|---|---|");
        foreach (string set in cases)
        {
            foreach (string kv in set.Split(',', StringSplitOptions.RemoveEmptyEntries)) { var p = kv.Split('='); var f = typeof(Data).GetField(p[0]); f.SetValue(null, Convert.ChangeType(p[1], f.FieldType)); }
            foreach (string bot in new[] { "all out", "ignores it", "random" })
            {
                var fs = new F[n];
                Parallel.For(0, n, i =>
                {
                    var f = fs[i] = new F(); int seed = first + 31 * i; var team = TeamPick.Picks(1, 1, 1, 1, 1); BotResult r; string lab = Defaults + "," + key;
                    if (bot == "random") r = new HeroesBot { Lab = Lab.Parse(lab), Boss = boss, AfterStep = f.See, Log = _ => { } }.Run(seed, team, false);
                    else r = new PlayerBot { Lab = Lab.Parse(lab), Boss = boss, MegaCare = bot == "all out" ? 1 : 0, AfterStep = f.See }.Run(seed, team, 250);
                    f.Won = r.won; f.Moves = r.made; f.Down = r.game.team.Count(h => h.Hp <= 0);
                });
                double S(Func<F, double> q) => fs.Sum(q); double due = S(f => f.Stop + f.Land);
                Console.WriteLine($"| {set} | {bot} | {100 * S(f => f.Stop) / Math.Max(1, due):0.0}% ({S(f => f.Stop)}/{due}) | {100.0 * fs.Count(f => f.Won) / n:0}% | {S(f => f.Moves) / n:0.0} | {S(f => f.Down) / n:0.00} | {100 * S(f => f.Dry) / Math.Max(1, S(f => f.Swaps)):0}% ({100 * S(f => f.Went) / Math.Max(1, S(f => f.Dry)):0}%) | {string.Join("/", Enumerable.Range(1, 5).Select(m => S(f => f.At[m])))} |");
            }
        }
    }
}
