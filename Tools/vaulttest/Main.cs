// Is opening the vault aim or luck? "locks" never aims for an hourglass, "glassy" likes them as much as a lock. The same bot goes for it and plays as if it were not there, and a third one swaps at random.
// sh Tools/vaulttest/build.sh OUT; dotnet OUT/vt.dll FIGHTS ROWS KEYS MOVES,KEY,EXTRA...
using System; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    const string Now = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper,wounded,counter,roots,icewall,lure,curtain,fuselink,quickchain,revive";
    static void Main(string[] a)
    {
        int n = int.Parse(a[0]), rows = int.Parse(a[1]), keys = int.Parse(a[2]);
        foreach (int[] m in a.Skip(3).Select(x => x.Split(',').Select(int.Parse).ToArray())) foreach (string who in new[] { "aims", "locks", "glassy", "ignores", "random" })
        {
            var got = new int[n]; var tur = new int[n]; var made = new int[n]; var won = new bool[n];
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                var r = new Random(i); var team = TeamPick.Picks(Enumerable.Range(0, 5).Select(_ => r.Next(2)).ToArray()); var v = new VaultOpt { Moves = m[0], Key = m[1], Extra = m[2], Keys = keys }; Game g;
                if (who != "random") g = new PlayerBot { Lab = Lab.Parse(Now), Boss = 0, Rows = rows, Samples = 2, Vault = v, VaultCare = who == "ignores" ? 0 : 1, GlassCare = who == "locks" ? 0 : who == "glassy" ? 1 : 0.4 }.Run(i + 1, team, 100).game;
                else
                {
                    g = Rules.NewGame(new GameOptions { Seed = i + 1, Boss = 0, Rows = rows, Lab = Lab.Parse(Now), Team = team, Vault = v }); int s = 0;
                    while (!g.over && s++ < 400000) { Rules.Step(g, 1.0 / 60); g.ev.Clear(); if (!g.over && Rules.CanSwap(g)) for (int t = 0; t < 400; t++) { int x = r.Next(g.gems.Length), y = r.Next(2) == 0 ? x + 1 : x + 5; if (y < g.gems.Length && Rules.GemAdj(x, y) && Rules.SwapGems(g, x, y)) break; } }
                }
                got[i] = g.vault.Got; tur[i] = g.vault.Turned; made[i] = g.made; won[i] = g.won;
            });
            var w = Enumerable.Range(0, n).Where(i => won[i]).Select(i => made[i]).OrderBy(x => x).ToArray();
            Console.WriteLine($"keys {keys} rows {rows} moves {string.Join(",", m),-6} {who,-8} won {100.0 * w.Length / n,5:0.0}%  keys {got.Average():0.0} glasses {tur.Average():0.0}  stars per win: hourglass star {Enumerable.Range(0, n).Count(i => won[i] && tur[i] >= 3) * 100 / Math.Max(1, w.Length)}%, 14 moves {w.Count(x => x <= 14) * 100 / Math.Max(1, w.Length)}%, both {Enumerable.Range(0, n).Count(i => won[i] && tur[i] >= 3 && made[i] <= 14) * 100 / Math.Max(1, w.Length)}%  moves when won {(w.Length > 0 ? w[w.Length / 4] + " / " + w[w.Length / 2] + " / " + w[w.Length * 3 / 4] : "-")}");
        }
    }
}
