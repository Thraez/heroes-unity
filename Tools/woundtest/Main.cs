// Should a hero at 0 health stay and fight on? The same fights with every way back: none, the Revive meter, Wounded heroes (docs/wounded-heroes.md).
// Usage: dotnet st.dll FIGHTS_A_BOSS MODE. MODE: single (the four bosses alone), run (all four in a row), fight (the two-boss fight of chapter 1 the owner lost).
// LAB adds switches to the defaults. CARE=0 is a player who ignores the big attacks. DMG=1,1.5 multiplies the bosses' hits. WAYS=off,wounded6 picks the rows.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Threading.Tasks; using Heroes.Logic; using Heroes.Logic.Bots;
static class P
{
    const string Defaults = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper";
    sealed class F { public BotResult R; public int Falls, FirstDown = -1; public double DownMoves; public int Dead, Matches; }
    static string Env(string k, string d) => Environment.GetEnvironmentVariable(k) ?? d;
    static F Fight(string mode, int boss, int seed, Lab lab, double mul, double care)
    {
        var r = new Rng(seed ^ 0x1234567); var f = new F(); int made = 0;
        var team = mode == "fight" ? TeamPick.Picks(0, 0, 0, 1, 1) : TeamPick.Picks(Enumerable.Range(0, 5).Select(k => (int)(r.Next() * Data.Offered(k))).ToArray());
        var bot = new PlayerBot { Lab = lab, MegaCare = care, AfterStep = g =>
        {
            foreach (var e in g.ev) { if (e.T == "down") { f.Falls++; if (f.FirstDown < 0) f.FirstDown = g.made; } if (e.T == "match") { f.Matches++; if (e.Has("alive") && !e.Bool("alive") && !e.Bool("wounded")) f.Dead++; } }
            if (g.made > made) { f.DownMoves += (g.made - made) * g.team.Count(h => h.Hp <= 0) / 5.0; made = g.made; }
        } };
        if (mode == "single") { bot.Boss = boss; bot.Tweaks = new[] { new BossTweak { Dmg = Data.Bosses[boss].Solo.Dmg * mul } }; }
        else if (mode == "run") { bot.Bosses = new[] { 0, 1, 2, 3 }; bot.Tweaks = bot.Bosses.Select(_ => new BossTweak { Dmg = Data.RunDmg * mul }).ToArray(); }
        else { bot.Bosses = new[] { 0, 1 }; bot.Tweaks = FightTweaks(mul); }
        f.R = bot.Run(seed, team, 250); return f;
    }
    static BossTweak[] FightTweaks(double mul) => new[] { new BossTweak { Hp = 3200, Dmg = 12 * mul, Par = 1, Pat = new[] { "strike", "sweep" } }, new BossTweak { Hp = 3400, Dmg = 12 * mul, Par = 1, Pat = new[] { "strike", "sweep" } } };
    static void Main(string[] z)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int n = int.Parse(z[0]); string mode = z.Length > 1 ? z[1] : "single"; double care = double.Parse(Env("CARE", "1")); string basic = mode == "fight" ? "fusion,heropieces,chaintaper,hpstart,counter,combo,roots,icewall,fuselink,nochill" : Defaults + Env("LAB", "");
        var ways = new Dictionary<string, (string lab, double need)> { ["off"] = ("", 6), ["revive6"] = (",revive", 6), ["wounded6"] = (",wounded", 6), ["revive9"] = (",revive", 9), ["wounded9"] = (",wounded", 9), ["both6"] = (",revive,wounded", 6) };
        Console.WriteLine($"{mode}, {n} fights a boss, care {care}, lab {basic}\n\n| hits | way back | won | moves | a hero fell | won when one fell | falls | back up | share of heroes down | matches that do nothing | first fall to the loss, moves |\n|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (double mul in Env("DMG", "1").Split(',').Select(double.Parse)) foreach (var w in Env("WAYS", string.Join(",", ways.Keys)).Split(','))
        {
            Data.WoundNeed = Data.RevNeed = ways[w].need; var lab = Lab.Parse(basic + ways[w].lab); int bosses = mode == "single" ? 4 : 1; var fs = new F[n * bosses];
            Parallel.For(0, fs.Length, i => fs[i] = Fight(mode, i % 4, 9001 + 31 * (i / bosses), Lab.Parse(basic + ways[w].lab), mul, care));
            var fell = fs.Where(f => f.Falls > 0).ToList(); var lost = fell.Where(f => !f.R.won).ToList(); double Pc(double a, double b) => b == 0 ? 0 : 100 * a / b;
            Console.WriteLine($"| x{mul} | {w} | {Pc(fs.Count(f => f.R.won), fs.Length):0.0}% | {fs.Average(f => f.R.made):0.0} | {Pc(fell.Count, fs.Length):0}% | {Pc(fell.Count(f => f.R.won), fell.Count):0}% | {fs.Average(f => f.Falls):0.00} | {fs.Average(f => f.R.revives):0.00} | {Pc(fs.Sum(f => f.DownMoves), fs.Sum(f => f.R.made)):0}% | {Pc(fs.Sum(f => f.Dead), fs.Sum(f => f.Matches)):0}% | {(lost.Count == 0 ? 0 : lost.Average(f => f.R.made - f.FirstDown)):0.0} |");
            if (mode == "single" && Env("BOSSES", "") == "1") Console.WriteLine("|   | " + string.Join(", ", Enumerable.Range(0, 4).Select(b => Data.Bosses[b].Name + " " + Pc(fs.Where((f, i) => i % 4 == b).Count(f => f.R.won), n).ToString("0") + "%")) + " | | | | | | | | | |");
        }
    }
}
