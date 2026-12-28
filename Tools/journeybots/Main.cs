// The journey's fights with the player bot, on every core and without Unity. The final table comes from ChapterReport in Unity.
// jb.dll N FIGHTS TEAMS   FIGHTS: all, or places in the journey such as 5,6,9   TEAMS: any of commons,best,any,easier,random
// "best": for each way the Rare choices can go, the dearest team a player with three stars everywhere has at that fight.
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
using Heroes.Logic; using Heroes.Logic.Bots; using Heroes.Presentation;
static class JB
{
    static double Q(List<double> l, double p) { if (l.Count == 0) return 0; l.Sort(); return l[Math.Min(l.Count - 1, (int)(p * l.Count))]; }
    /// The heroes at the door of a fight: every fight before it won with this many stars, choices in this order.
    static Owned At(JourneyData j, int fight, int stars, string[] order)
    {
        var choice = new Dictionary<string, string>();
        while (true) { var o = Ownership.Of(j, i => i < fight ? stars : 0, id => choice.TryGetValue(id, out var s) ? s : null); if (o.PendingFight < 0) return o; choice[j.Fights[o.PendingFight].id] = order.First(o.Pending.Contains); }
    }
    static int[] Best(Owned o) => Enumerable.Range(0, 5).Select(c => Enumerable.Range(0, Data.Offered(c)).Where(i => o.Has(c, i)).OrderByDescending(i => Data.Heroes[c][i].R).First()).ToArray();
    static int[] Any(Owned o, int seed) { var r = new Rng(seed * 31 + 5); return Enumerable.Range(0, 5).Select(c => { var l = Enumerable.Range(0, Data.Offered(c)).Where(i => o.Has(c, i)).ToArray(); return l[(int)(r.Next() * l.Length)]; }).ToArray(); }
    static void Main(string[] a)
    {
        int n = int.Parse(a[0]); var j = JourneyData.CreateWithCodeDefaults(); var kinds = a[2].Split(','); var rares = new[] { "vessa-coalheart", "thorne-mossback", "wren-gloamweaver" };
        var fights = a[1] == "all" ? Enumerable.Range(0, j.Count) : a[1].Split(',').Select(x => int.Parse(x) - 1);
        foreach (int i in fights)
        {
            var f = j.Fights[i]; var rows = new List<(string who, Func<int, int[]> team, bool easier, bool rnd)>();
            if (kinds.Contains("commons") || !f.freeTeam) rows.Add(("commons", s => new int[5], false, false));
            if (f.freeTeam && kinds.Contains("best")) foreach (var g in rares.Select(r => Best(At(j, i, 3, new[] { r }.Concat(rares).ToArray()))).GroupBy(t => string.Concat(t))) { var t = g.First(); rows.Add(("best " + g.Key, s => t, false, false)); }
            if (f.freeTeam && kinds.Contains("any")) { var os = rares.Select(r => At(j, i, 2, new[] { r }.Concat(rares).ToArray())).ToArray(); rows.Add(("any", s => Any(os[s % 3], s), false, false)); }
            if (kinds.Contains("easier")) rows.Add(("easier", s => new int[5], true, false)); if (kinds.Contains("random")) rows.Add(("random", s => new int[5], false, true));
            foreach (var row in rows)
            {
                var res = new BotResult[n]; var loop = new bool[n];
                Parallel.For(0, n, s =>
                {
                    int seed = s * 7919 + 13; var o = j.Chapter(i).Options(f, TeamPick.Picks(row.team(seed)), row.easier, seed); double dealt = -1; int since = 0;
                    Action<Game> step = g => { if (g.dealt != dealt) { dealt = g.dealt; since = g.made; } else if (g.made - since >= 10) loop[s] = true; };
                    res[s] = row.rnd ? new HeroesBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks, Contracts = o.Contracts, Log = _ => { }, AfterStep = step }.Run(seed, o.Team, false)
                        : new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks, Contracts = o.Contracts, AfterStep = step }.Run(seed, o.Team);
                });
                var won = res.Where(r => r.won).ToList(); var mv = won.Select(r => (double)r.made).ToList();
                Console.WriteLine($"{i + 1,2} {f.name,-20} {row.who,-12} {100.0 * won.Count / n,5:0.0}%  moves {Q(mv, .5)} ({Q(mv, .1)} to {Q(mv, .9)})  stars {string.Join("/", new[] { 1, 2, 3 }.Select(k => (100.0 * won.Count(r => r.stars == k) / Math.Max(1, won.Count)).ToString("0")))}  looped {100.0 * Enumerable.Range(0, n).Count(k => loop[k] && !res[k].won) / n:0.0}%");
            }
        }
    }
}
