// The chapter's bot report: every fight with the player bot and with random swaps. Explicit, because it takes minutes.
// CHAPTER_N fights per row (default 200), CHAPTER_CODE=1 reads the code defaults in place of the asset. Written to
// _run/chapter-bots.md. Bots measure how often a fight is won and how long it is, never whether it is fun or how a real
// beginner does.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;

namespace Heroes.Tests.EditMode
{
    public class ChapterReport
    {
        static JourneyData Chapter() => Environment.GetEnvironmentVariable("CHAPTER_CODE") == "1" ? JourneyData.CreateWithCodeDefaults() : JourneyData.I;
        static double Q(List<double> l, double p) { if (l.Count == 0) return 0; l.Sort(); return l[Math.Min(l.Count - 1, (int)(p * l.Count))]; }
        static string F(double v) => v.ToString("0", CultureInfo.InvariantCulture);

        /// <summary>What the player has at the door of a fight on a first run, for each of the three ways the first choice of a Rare can go. The bot's own mean is about 2.2 stars a fight.</summary>
        static Owned[] AtTheDoor(JourneyData j, int fight)
        {
            const double each = 2.2; var rares = new[] { "vessa-coalheart", "thorne-mossback", "wren-gloamweaver" };
            return rares.Select(first =>
            {
                var choice = new Dictionary<string, string>();
                while (true)
                {
                    var o = Ownership.Of(j, i => i < fight ? (int)(each * (i + 1)) - (int)(each * i) : 0, id => choice.TryGetValue(id, out var s) ? s : null); if (o.PendingFight < 0) return o;
                    choice[j.Fights[o.PendingFight].id] = new[] { first }.Concat(rares).First(o.Pending.Contains);
                }
            }).ToArray();
        }

        static IEnumerable<int> Has(Owned o, int c) => Enumerable.Range(0, Data.Offered(c)).Where(i => o.Has(c, i));
        /// <summary>One hero per colour out of what the player has, the same for a seed.</summary>
        static TeamPick[] AnyTeam(Owned o, int seed) { var r = new Rng(seed * 31 + 5); return TeamPick.Picks(Enumerable.Range(0, 5).Select(c => { var l = Has(o, c).ToArray(); return l[(int)(r.Next() * l.Length)]; }).ToArray()); }
        /// <summary>The rarest hero the player has in every colour.</summary>
        static TeamPick[] Dearest(Owned o) => TeamPick.Picks(Enumerable.Range(0, 5).Select(c => Has(o, c).OrderByDescending(i => Data.Heroes[c][i].R).First()).ToArray());

        [Test, Explicit, Timeout(3000000), Category("ChapterBots")]
        public void BotsPlayEveryFight()
        {
            int n = int.TryParse(Environment.GetEnvironmentVariable("CHAPTER_N"), out var x) ? x : 200; var c = Chapter(); var only = Environment.GetEnvironmentVariable("CHAPTER_ONLY");
            var sb = new StringBuilder("| Fight | Boss health | Bot | Wins | Moves, median (10% to 90%) | 1/2/3 stars | Lowest team health | Lost by looping |\n|---|---|---|---|---|---|---|---|\n");
            var lost = new StringBuilder();
            foreach (var (i, f) in c.Playable)
            {
                var own = AtTheDoor(c, i); if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains((i + 1).ToString())) continue;
                foreach (var who in f.freeTeam ? new[] { "player", "player, dearest team", "player, any team", "player, easier", "random" } : new[] { "player", "player, easier", "random" })
                {
                    if (who == "player, easier" && !f.hard) continue;
                    var res = new BotResult[n]; var low = new double[n]; var loop = new bool[n];
                    Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, s =>
                    {
                        int seed = s * 7919 + 13; var o = c.Chapter(i).Options(f, who == "player, any team" ? AnyTeam(own[s % 3], seed) : who == "player, dearest team" ? Dearest(own[s % 3]) : TeamPick.Picks(0, 0, 0, 0, 0), who == "player, easier", seed); var tally = new FightTally();
                        // the player bot can fall into moving one hero piece to and fro for good (a swap a face may make without a match);
                        // no person does, so a loss with ten moves in a row that did nothing is told apart
                        double dealt = -1; int since = 0; Action<Game> step = g => { tally.Step(g); if (g.dealt != dealt) { dealt = g.dealt; since = g.made; } else if (g.made - since >= 10) loop[s] = true; };
                        res[s] = who == "random" ? new HeroesBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks, Contracts = o.Contracts, Log = _ => { }, AfterStep = step }.Run(seed, o.Team, false)
                            : new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks, Contracts = o.Contracts, AfterStep = step }.Run(seed, o.Team);
                        low[s] = 100 * tally.Low;
                    });
                    // a loss with the clock running out is a stuck board or a bot that gave up, not a beaten team: worth knowing apart
                    foreach (var (r, s) in res.Select((r, s) => (r, s))) if (!r.won && who != "random") lost.Append(f.id).Append(' ').Append(who).Append(" seed ").Append(s * 7919 + 13).Append(r.outOfTime ? " STUCK" : loop[s] ? " looped" : " beaten").Append(" after ").Append(r.made).Append(" moves, boss ").Append(F(100 * r.left)).Append("% left\n");
                    var won = res.Where(r => r.won).ToList(); var mv = won.Select(r => (double)r.made).ToList();
                    sb.Append("| ").Append(i + 1).Append(" ").Append(f.name).Append(c.Fights[i].IsFork ? ", " + Data.Bosses[f.bosses[0].boss].Name : "").Append(" | ").Append(string.Join(" + ", f.bosses.Select(b => F(b.hp)))).Append(" | ").Append(who).Append(" | ").Append(F(100.0 * won.Count / n)).Append("% | ")
                      .Append(F(Q(mv, .5))).Append(" (").Append(F(Q(mv, .1))).Append(" to ").Append(F(Q(mv, .9))).Append(") | ")
                      .Append(string.Join("/", new[] { 1, 2, 3 }.Select(k => F(100.0 * won.Count(r => r.stars == k) / Math.Max(1, won.Count))))).Append(" | ").Append(F(Q(low.ToList(), .5))).Append("% | ").Append(F(100.0 * Enumerable.Range(0, n).Count(k => loop[k] && !res[k].won) / n)).Append("% |\n");
                }
            }
            if (string.IsNullOrEmpty(only) || only.Contains("today"))
                for (int b = 0; b < 4; b++)   // the single fight a player gets from the menu with the default settings, to compare the length
                {
                    var mv = new double[n]; var lab = Lab.Parse("elements,teamup,break,pieces,fusion,heropieces,hpstart,combo,chaintaper"); int boss = b;
                    Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, s => { var r = new PlayerBot { Lab = lab, Boss = boss }.Run(s * 7919 + 13, TeamPick.Picks(1, 1, 1, 1, 1)); mv[s] = r.won ? r.made : -1; });
                    var won = mv.Where(m => m > 0).ToList();
                    sb.Append("| Today: ").Append(Data.Bosses[b].Name).Append(" | ").Append(F(Data.Bosses[b].Solo.Hp)).Append(" | player | ").Append(F(100.0 * won.Count / n)).Append("% | ").Append(F(Q(won, .5))).Append(" (").Append(F(Q(won, .1))).Append(" to ").Append(F(Q(won, .9))).Append(") | | | |\n");
                }
            Directory.CreateDirectory("_run"); File.WriteAllText("_run/chapter-bots.md", sb.ToString()); File.WriteAllText("_run/chapter-losses.txt", lost.ToString()); TestContext.WriteLine(sb.ToString());
        }

        /// <summary>First boards where the new thing can be made at once, that the player bot also wins.</summary>
        [Test, Explicit, Timeout(3000000), Category("ChapterSeeds")]
        public void FirstBoards()
        {
            var c = Chapter(); var sb = new StringBuilder();
            foreach (var f in c.chapters[0].fights)
            {
                int size = f.point == "blast" || f.point == "fuse" ? 4 : f.point == "prism" ? 5 : 3; var found = new List<string>();
                for (int s = 1; s < 60000 && found.Count < 4; s++)
                {
                    var o = c.chapters[0].Options(f, null, false, s); var g = Rules.NewGame(o);
                    if (!TutorialCoach.FindSwap(g, size, out _, out _)) continue;
                    var r = new PlayerBot { Lab = o.Lab, Boss = o.Boss, Bosses = o.Bosses, Tweaks = o.Tweaks }.Run(s, o.Team); if (r.won && r.stars == 3) found.Add(s + " (" + r.made + " moves)");
                }
                sb.Append(f.id).Append(": ").Append(string.Join(", ", found)).Append("\n");
            }
            Directory.CreateDirectory("_run"); File.WriteAllText("_run/chapter-seeds.txt", sb.ToString()); TestContext.WriteLine(sb.ToString());
        }
    }
}
