// The journey's fights with the player bot, on every core and without Unity. The final table comes from ChapterReport in Unity.
// jb.dll N FIGHTS TEAMS   FIGHTS: all, or places in the journey such as 5,6,9 (a fork plays both its ways, one after the other)   TEAMS: any of commons,best,full,any,easier,random, or a team such as 21013, heroes, first (the fixed first boards), or seeds (boards 1 to N won with three stars)
// SETS (optional): try other numbers without touching the code, for a one-boss fight or all bosses alike: 5:hp=4000,dmg=2,stars=20;6:dmg=3
// jb.dll N daily 2026-12-30 60 [SETS]: today's fight (DailyRecipe) of 60 dates, N boards each. SETS by boss: 0:dmg=6,hp=12000;3:dmg=5
// "best": for each way the Rare choices can go, the dearest team a player has at that fight on a first run (FirstRun stars a fight,
// the bot's own mean). "full": the same with three stars everywhere before it.
using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
using Heroes.Logic; using Heroes.Logic.Bots; using Heroes.Presentation;
static class JB
{
    const double FirstRun = 2.2;
    static int Place(string s) => s[0] == 's' ? JourneyData.SpecialFrom + int.Parse(s.Substring(1)) - 1 : int.Parse(s) - 1;
    static double Q(List<double> l, double p) { if (l.Count == 0) return 0; l.Sort(); return l[Math.Min(l.Count - 1, (int)(p * l.Count))]; }
    /// The heroes at the door of a fight: every fight before it won with this many stars, choices in this order.
    static Owned At(JourneyData j, int fight, double stars, string[] order)
    { if (j.IsSpecial(fight)) fight = j.Opener(fight) + 1;
        var choice = new Dictionary<string, string>();
        while (true) { var o = Ownership.Of(j, i => i < fight ? (int)(stars * (i + 1)) - (int)(stars * i) : 0, id => choice.TryGetValue(id, out var s) ? s : null); if (o.PendingFight < 0) return o; choice[j.Fights[o.PendingFight].id] = order.First(o.Pending.Contains); }
    }
    static int[] Best(Owned o) => Enumerable.Range(0, 5).Select(c => Enumerable.Range(0, Data.Offered(c)).Where(i => o.Has(c, i)).OrderByDescending(i => Data.Heroes[c][i].R).First()).ToArray();
    static int[] Any(Owned o, int seed) { var r = new Rng(seed * 31 + 5); return Enumerable.Range(0, 5).Select(c => { var l = Enumerable.Range(0, Data.Offered(c)).Where(i => o.Has(c, i)).ToArray(); return l[(int)(r.Next() * l.Length)]; }).ToArray(); }
    /// "heroes": how often each hero is in a winning team, over random teams of what a player can own. Tells strong from weak.
    static void Heroes(JourneyData j, int i, int n, string[] rares)
    {
        var f = j.Fights[i]; var os = rares.Select(r => At(j, i, FirstRun, new[] { r }.Concat(rares).ToArray())).ToArray(); var teams = new int[n][]; var won = new bool[n];
        Parallel.For(0, n, s => { int seed = s * 7919 + 13; teams[s] = Any(os[s % 3], seed); var o = j.Chapter(i).Options(f, TeamPick.Picks(teams[s]), false, seed); won[s] = new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Rows = o.Rows, Tweaks = o.Tweaks, Contracts = o.Contracts }.Run(seed, o.Team).won; });
        Console.WriteLine($"{i + 1,2} {f.name}: {100.0 * won.Count(w => w) / n:0}% of {n}");
        for (int c = 0; c < 5; c++) Console.WriteLine("   " + string.Join("  ", Enumerable.Range(0, 4).Where(p => teams.Any(t => t[c] == p)).Select(p => { var w = Enumerable.Range(0, n).Where(s => teams[s][c] == p).ToList(); return Data.Heroes[c][p].Name.Split(' ')[0] + " " + (100.0 * w.Count(s => won[s]) / w.Count).ToString("0") + "%"; })));
    }
    /// "daily": every date's own boss and team, on N boards of its own (the real fight has one board a day).
    static void Daily(int n, DateTime from, int days, string sets)
    {
        var k = new DailyTuning(); foreach (var one in sets.Split(';', StringSplitOptions.RemoveEmptyEntries)) foreach (var kv in one.Split(':')[1].Split(',')) { var p = kv.Split('='); double v = double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); var b = k.bosses[int.Parse(one.Split(':')[0])]; if (p[0] == "hp") b.hp = v; else b.dmg = v; }
        var rows = Enumerable.Range(0, days).Select(d => DailyRecipe.For(from.AddDays(d), k)).Select(day =>
        {
            var res = new BotResult[n];
            Parallel.For(0, n, s => { var o = DailyRecipe.Options(day, k); int seed = s * 7919 + day.Seed; res[s] = new PlayerBot { Lab = o.Lab, Boss = o.Boss, Tweaks = o.Tweaks }.Run(seed, o.Team); });
            return (day, res);
        }).ToList();
        string Line(IEnumerable<BotResult> all) { var l = all.ToList(); var won = l.Where(r => r.won).ToList(); var mv = won.Select(r => (double)r.made).ToList(); return $"{100.0 * won.Count / l.Count,5:0.0}%  moves {Q(mv, .5)} ({Q(mv, .1)} to {Q(mv, .9)})  three stars {100.0 * won.Count(r => r.stars == 3) / Math.Max(1, won.Count):0}%"; }
        foreach (var (day, res) in rows) Console.WriteLine($"{day.Ds} {Data.Bosses[day.Boss].Name,-20} power {DailyRecipe.Cost(day.Team),2}  {string.Join(" ", day.Team.Select((p, c) => Data.Heroes[c][p].Name.Split(' ')[0])),-34} {Line(res)}");
        foreach (var g in rows.GroupBy(r => r.day.Boss).OrderBy(g => g.Key)) Console.WriteLine($"{Data.Bosses[g.Key].Name,-20} {g.Count(),2} days  {Line(g.SelectMany(r => r.res))}  days from {g.Min(r => 100 * r.res.Count(x => x.won) / n)} to {g.Max(r => 100 * r.res.Count(x => x.won) / n)}%");
        foreach (var g in rows.GroupBy(r => DailyRecipe.Cost(r.day.Team)).OrderBy(g => g.Key)) Console.WriteLine($"power {g.Key} {g.Count(),2} days  {Line(g.SelectMany(r => r.res))}");
        Console.WriteLine("all  " + Line(rows.SelectMany(r => r.res)));
    }
    static void Main(string[] a)
    {
        if (a.Length > 3 && a[1] == "daily") { Daily(int.Parse(a[0]), DateTime.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture), int.Parse(a[3]), a.Length > 4 ? a[4] : ""); return; }
        int n = int.Parse(a[0]); var j = JourneyData.CreateWithCodeDefaults(); var kinds = a[2].Split(','); var rares = new[] { "vessa-coalheart", "thorne-mossback", "wren-gloamweaver" };
        if (a.Length > 3) foreach (var one in a[3].Split(';'))
        {
            var q = one.Split(':'); var at = q[0].Split('/'); var f = j.Step(Place(at[0])); var set = at.Length > 1 ? new[] { f.sides[int.Parse(at[1])].boss } : f.IsFork ? f.sides.Select(x => x.boss).ToArray() : f.bosses;   // 22/0:hp=9000 is the first way of a fork
            foreach (var kv in q[1].Split(',')) { var p = kv.Split('='); double v = double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); if (p[0] == "stars") f.starMoves = (int)v; else foreach (var b in set) { if (p[0] == "hp") b.hp = v; else if (p[0] == "hpx") b.hp *= v; else if (p[0] == "dmg") b.dmg = v; } }
        }
        string add = Environment.GetEnvironmentVariable("LAB"); double hits = double.Parse(Environment.GetEnvironmentVariable("DMGX") ?? "1", System.Globalization.CultureInfo.InvariantCulture);   // LAB=wounded switches on, LAB=-wounded off, in every fight; DMGX=1.2 multiplies every hit
        foreach (var f in j.Fights) { if (!string.IsNullOrEmpty(add)) f.on = add[0] == '-' ? f.on.Where(x => x != add.Substring(1)).ToArray() : f.on.Append(add).ToArray(); foreach (var b in f.IsFork ? f.sides.Select(x => x.boss) : f.bosses) b.dmg *= hits; }
        var fights = a[1] == "all" ? Enumerable.Range(0, j.Count) : a[1].Split(',').Select(Place);   // s1 is the special level of chapter 1
        foreach (var (i, f) in fights.SelectMany(x => j.IsSpecial(x) ? new[] { (x, j.Step(x)) } : !j.Fights[x].wayOrder ? j.Playable.Where(p => p.step == x) : Enumerable.Range(0, 16).Select(w => (x, j.InWayOrder(x, s => w >> Enumerable.Range(j.FirstOf(j.ChapterOf(x)), s - j.FirstOf(j.ChapterOf(x))).Count(k => j.Fights[k].IsFork) & 1))).GroupBy(t => string.Concat(t.Item2.bosses.Select(b => b.boss))).Select(g => g.First())))
        {
            if (kinds.Contains("first")) { var f1 = f; if (f1.firstSeed > 0) { var o = j.Chapter(i).Options(f1, null, false, f1.firstSeed); var r = new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks }.Run(f1.firstSeed, o.Team); Console.WriteLine($"{f1.id} first board {f1.firstSeed}: won {r.won}, {r.stars} stars, {r.made} moves"); } continue; }
            if (kinds.Contains("seeds")) { var f2 = f; Console.WriteLine(f2.id + ": " + string.Join(", ", Enumerable.Range(1, n).AsParallel().AsOrdered().Select(x => { var o = j.Chapter(i).Options(f2, null, false, x); return (x, r: new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks }.Run(x, o.Team)); }).Where(x => x.r.won && x.r.stars == 3).Select(x => x.x + " (" + x.r.made + ")").Take(8))); continue; }
            if (kinds.Contains("heroes")) { Heroes(j, i, n, rares); continue; }
            var rows = new List<(string who, Func<int, int[]> team, bool easier, bool rnd)>();
            if (kinds.Contains("commons") || !f.freeTeam) rows.Add(("commons", s => new int[5], false, false));
            foreach (var (kind, stars) in new[] { ("best", FirstRun), ("full", 3) }) if (f.freeTeam && kinds.Contains(kind)) foreach (var g in rares.Select(r => Best(At(j, i, stars, new[] { r }.Concat(rares).ToArray()))).GroupBy(t => string.Concat(t))) { var t = g.First(); rows.Add((kind + " " + g.Key, s => t, false, false)); }
            if (f.freeTeam && kinds.Contains("any")) { var os = rares.Select(r => At(j, i, FirstRun, new[] { r }.Concat(rares).ToArray())).ToArray(); rows.Add(("any", s => Any(os[s % 3], s), false, false)); }
            foreach (var k in kinds.Where(k => k.Length == 5 && k.All(char.IsDigit))) { var t = k.Select(ch => ch - '0').ToArray(); rows.Add((k, s => t, false, false)); }
            if (kinds.Contains("easier")) rows.Add(("easier", s => new int[5], true, false)); if (kinds.Contains("random")) rows.Add(("random", s => new int[5], false, true));
            foreach (var row in rows)
            {
                var res = new BotResult[n]; var loop = new bool[n];
                Parallel.For(0, n, s =>
                {
                    int seed = s * 7919 + 13; var o = j.Chapter(i).Options(f, TeamPick.Picks(row.team(seed)), row.easier, seed); double dealt = -1; int since = 0;
                    Action<Game> step = g => { if (g.dealt != dealt) { dealt = g.dealt; since = g.made; } else if (g.made - since >= 10) loop[s] = true; };
                    res[s] = row.rnd ? new HeroesBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Rows = o.Rows, Tweaks = o.Tweaks, Contracts = o.Contracts, Log = _ => { }, AfterStep = step }.Run(seed, o.Team, false)
                        : new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Rows = o.Rows, Tweaks = o.Tweaks, Contracts = o.Contracts, AfterStep = step }.Run(seed, o.Team);
                });
                var won = res.Where(r => r.won).ToList(); var mv = won.Select(r => (double)r.made).ToList();
                Console.WriteLine($"{(j.IsSpecial(i) ? "s" + (j.ChapterOf(i) + 1) : (i + 1).ToString()),2} {(j.Step(i).IsFork ? f.id : j.Step(i).wayOrder ? "last " + string.Join("+", f.bosses.Select(b => b.boss)) : f.name),-20} {row.who,-12} {100.0 * won.Count / n,5:0.0}%  moves {Q(mv, .5)} ({Q(mv, .1)} to {Q(mv, .9)})  stars {string.Join("/", new[] { 1, 2, 3 }.Select(k => (100.0 * won.Count(r => r.stars == k) / Math.Max(1, won.Count)).ToString("0")))}  mean {(won.Count == 0 ? 0 : won.Average(r => r.stars)):0.00}  looped {100.0 * Enumerable.Range(0, n).Count(k => loop[k] && !res[k].won) / n:0.0}%");
            }
        }
    }
}
