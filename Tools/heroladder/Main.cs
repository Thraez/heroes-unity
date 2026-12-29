// Every hero against the others of its colour, with the player bot and without Unity (docs/hero-roster.md, "The ladder by bots").
// For each seed the other four heroes stay the same and only one colour's hero changes. One line per fight goes into a CSV; ladder.py
// makes the tables. At most 8 fights run at once.
// hl.dll OUT.csv SEEDS FIGHTS OTHERS COLOURS [key=value ...]
//   FIGHTS   n0 to n3: the four normal single fights with the game's default switches. j10, j17, j18, j20 ...: fights of the journey, 1 to 20
//   OTHERS   commons, random (any of the 20, drawn once a seed), rares, or five digits such as 11011
//   COLOURS  0 to 4 joined by commas, or a single hero such as 3.1 (colour 3, second in its list), or all
//   lab=a,b  more Lab switches, on in every fight     pair=6  the bot looks at two swaps when the first is free (PlayerBot.Pair)
//   what=3  1 plans a free match, 2 a free step, 4 also two paid moves in a row for every hero; added up     odds=0.5  plans only that share of its chances
//   skip=1000  start at that seed     samples=4     what stands in front of @ is a try-out number, this program only:
//   need@3.1=9  hp@  atk@  hit@  pow@  rest@  moves@  cap@   kind@3.1=nuke (the hit and nothing else)   sp@3.1=3.0 (takes that hero's ability)
//   piece@3.1=none, or a hero such as 3.0 whose power it takes      glint=0  buoy=0.1  bark=0.5  bite=1  bigbite=3: the piece numbers
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Threading.Tasks;
using Heroes.Logic; using Heroes.Logic.Bots; using Heroes.Presentation;
static class HL
{
    const string Normal = "elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper";   // HeroesSettings.Favourites and LabOn
    static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    static HeroDef At(string s) => Data.Heroes[s[0] - '0'][s[2] - '0'];
    static void Patch(string k, string v)
    {
        if (k == "glint") { Data.GlintWait = (int)D(v); return; }
        if (k == "buoy") { Data.BuoyHeal = D(v); return; }
        if (k == "bark") { Data.BarkTake = D(v); return; }
        if (k == "bite") { KitTrials.AmbushBite = D(v); return; }
        if (k == "bigbite") { KitTrials.AmbushBig = D(v); return; }
        var q = k.Split('@'); var h = At(q[1]);
        switch (q[0])
        {
            case "need": h.Need = D(v); break; case "hp": h.Hp = D(v); break; case "atk": h.Atk = D(v); break;
            case "hit": h.Sp.Hit = D(v); break; case "pow": h.Sp.Pow = D(v); break; case "rest": h.Sp.Rest = D(v); break; case "moves": h.Sp.Moves = D(v); break; case "cap": h.Sp.Cap = D(v); break;
            case "kind": h.Sp.Kind = v; break; case "sp": h.Sp = At(v).Sp.Clone(); break;
            case "piece": if (v == "none") Data.PiecePowers.Remove(h.Name); else Data.PiecePowers[h.Name] = Data.PiecePowers[At(v).Name]; break;
            default: throw new ArgumentException(k);
        }
    }
    sealed class Row { public bool won; public int made, swaps, attacks, casts, free, steps; public double hp, share, dealt; }
    static void Main(string[] a)
    {
        int n = int.Parse(a[1]), pair = 0, skip = 0, samples = 4, what = 3; double odds = 1; string lab = "";
        foreach (var kv in a.Skip(5)) { int e = kv.IndexOf('='); string k = kv.Substring(0, e), v = kv.Substring(e + 1); if (k == "lab") lab = v; else if (k == "pair") pair = int.Parse(v); else if (k == "what") what = int.Parse(v); else if (k == "odds") odds = D(v); else if (k == "skip") skip = int.Parse(v); else if (k == "samples") samples = int.Parse(v); else Patch(k, v); }
        var j = JourneyData.CreateWithCodeDefaults(); var others = a[3].Split(','); var cols = (a[4] == "all" ? "0,1,2,3,4" : a[4]).Split(',');
        using var w = new StreamWriter(a[0]); w.WriteLine("fight,others,seed,colour,hero,team,won,made,swaps,attacks,hp,casts,share,free,steps,dealt");
        foreach (var fight in a[2].Split(',')) foreach (var ctx in others)
        {
            // the fights to play: one for each seed and team, shared by the colours that ask for the same team
            var jobs = new Dictionary<(int, string), Row>(); var want = new List<(int seed, int c, int p, string team)>();
            for (int s = skip; s < skip + n; s++)
            {
                int seed = s * 7919 + 13; var r = new Rng(seed * 31 + 5); int[] t = ctx == "commons" ? new int[5] : ctx == "rares" ? new[] { 1, 1, 1, 1, 1 } : ctx == "random" ? Enumerable.Range(0, 5).Select(c => (int)(r.Next() * 4)).ToArray() : ctx.Select(x => x - '0').ToArray();
                foreach (var col in cols) { int c = col[0] - '0'; foreach (int p in col.Length == 3 ? new[] { col[2] - '0' } : new[] { 0, 1, 2, 3 }) { var u = (int[])t.Clone(); u[c] = p; string key = string.Concat(u); jobs[(seed, key)] = null; want.Add((seed, c, p, key)); } }
            }
            var keys = jobs.Keys.ToArray(); var rows = new Row[keys.Length];
            Parallel.For(0, keys.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Environment.ProcessorCount / 2) }, i => rows[i] = Play(j, fight, keys[i].Item1, keys[i].Item2.Select(x => x - '0').ToArray(), lab, pair, what, odds, samples));
            for (int i = 0; i < keys.Length; i++) jobs[keys[i]] = rows[i];
            foreach (var x in want) { var o = jobs[(x.seed, x.team)]; w.WriteLine(string.Join(",", new object[] { fight, ctx, x.seed, x.c, x.p, x.team, o.won ? 1 : 0, o.made, o.swaps, o.attacks, o.hp.ToString("0.000"), Casts[(o, x.c)], Shares[(o, x.c)], o.free, o.steps, o.dealt.ToString("0") }.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)))); }
            w.Flush(); Casts.Clear(); Shares.Clear(); Console.WriteLine($"{DateTime.Now:HH:mm:ss} {fight} {ctx} {keys.Length} fights, {100.0 * rows.Count(r => r.won) / rows.Length:0.0}% won");
        }
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<(Row, int), string> Casts = new System.Collections.Concurrent.ConcurrentDictionary<(Row, int), string>(), Shares = new System.Collections.Concurrent.ConcurrentDictionary<(Row, int), string>();
    static Row Play(JourneyData j, string fight, int seed, int[] team, string lab, int pair, int what, double odds, int samples)
    {
        var picks = TeamPick.Picks(team); GameOptions o; int at = int.Parse(fight.Substring(1));
        if (fight[0] == 'n') o = new GameOptions { Lab = Lab.Parse(Normal + "," + lab), Boss = at, Contracts = new string[0] };
        else { var f = j.Fights[at - 1]; o = j.Chapter(at - 1).Options(f, picks, false, seed); o.Lab = Lab.Parse(string.Join(",", f.on.Concat(f.held)) + "," + lab); }
        var r = new Row(); var tally = new FightTally(); var casts = new int[5]; int stage = 0, turns = 0;
        var bot = new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks, Contracts = o.Contracts, Samples = samples, Pair = pair, PairWhat = what, PairOdds = odds };
        bot.AfterStep = g =>
        {
            tally.Step(g); if (g.stage == stage) r.attacks += Math.Max(0, g.boss.N - turns); stage = g.stage; turns = g.boss.N;
            foreach (var e in g.ev)
            {
                if (e.T == "swap") r.swaps++;
                else if (e.T == "special") casts[e.Int("slot")]++;
                else if (e.T == "ramp" && e.Str("op") == "step" && !e.Bool("ready")) r.free++;
                else if (e.T == "hpiece" && e.Str("op") == "step" && e.Bool("free")) r.steps++;
            }
        };
        var b = bot.Run(seed, picks); r.won = b.won; r.made = b.made; r.dealt = b.dealt;
        r.hp = b.won ? b.game.team.Sum(h => Math.Max(0, h.Hp)) / b.game.team.Sum(h => h.Max) : 0;
        double all = Math.Max(1, tally.Dealt.Sum()); for (int c = 0; c < 5; c++) { Casts[(r, c)] = casts[c].ToString(); Shares[(r, c)] = (tally.Dealt[c] / all).ToString("0.000", CultureInfo.InvariantCulture); }
        return r;
    }
}
