// The balance report: runs the bot over every boss and a spread of legal teams with whatever numbers are live in Data
// (so the caller applies the shipped catalog first) and writes win rate, moves and damage per hero as markdown.
// It measures how far a bot gets, never whether a fight is fun. Pure C#, so it runs in EditMode, in an editor method
// (Heroes.Editor.BalanceMenu.WriteReport) and in a plain console build.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using static Heroes.Logic.Data;

namespace Heroes.Logic.Bots
{
    public static class BalanceReport
    {
        public sealed class Options
        {
            public Lab Lab = new Lab();
            public int Seeds = 4;          // per team, boss and bot
            public int Teams = 20;         // how many legal teams, spread evenly over all of them
            public string LabName = "";    // printed in the header
        }

        sealed class HeroStat { public int fights; public double dealt, abil, team, moves; public int fires, downs; }
        sealed class BossStat { public int n, nc, winC, winX, movesWinC, winsCounted; public double leftLoss; public int losses; public double dealt; }

        /// <summary>Every legal team (one hero per colour, cost at most the budget), each slot a (colour, pick) pair so the
        /// fourth Sun and Dusk heroes can be picked. Run with freepick on: with five different colours it changes nothing else.</summary>
        public static List<TeamPick[]> LegalTeams()
        {
            var o = new List<TeamPick[]>(); var p = new int[5];
            void Go(int c)
            {
                if (c == 5)
                {
                    var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, p[i]);
                    if (TeamCost(t) <= Budget) o.Add(t);
                    return;
                }
                for (int k = 0; k < Data.Heroes[c].Length; k++) { p[c] = k; Go(c + 1); }
            }
            Go(0);
            return o;
        }

        /// <summary>n teams spread evenly over the legal list, always including the five fingerprint teams.</summary>
        public static List<TeamPick[]> Spread(int n)
        {
            var all = LegalTeams(); var o = new List<TeamPick[]>();
            foreach (var fp in HeroesBot.FpTeams) { var t = new TeamPick[5]; for (int i = 0; i < 5; i++) t[i] = TeamPick.Pair(i, fp[i]); o.Add(t); }
            int left = Math.Max(0, n - o.Count);
            for (int i = 0; i < left && all.Count > 0; i++)
            {
                var t = all[(int)((long)i * all.Count / left)];
                if (!o.Any(x => Key(x) == Key(t))) o.Add(t);
            }
            return o;
        }

        static string Key(TeamPick[] t) => string.Concat(t.Select(x => x.Pick));
        static string F(double v, string f = "0.0") => v.ToString(f, CultureInfo.InvariantCulture);

        /// <summary>Runs the fights and returns the report as markdown.</summary>
        public static string Run(Options op)
        {
            var lab = (op.Lab ?? new Lab()).Clone(); lab.freepick = true;
            var teams = Spread(op.Teams);
            var heroes = new Dictionary<string, HeroStat>(); var bosses = new Dictionary<string, BossStat>();
            foreach (var col in Data.Heroes) foreach (var h in col) heroes[h.Name] = new HeroStat();
            var fights = new List<(string name, int? boss)> { ("Run of three", null) };
            for (int b = 0; b < Data.Bosses.Length; b++) fights.Add((Data.Bosses[b].Name, b));
            int locks = 0, unfinished = 0;
            foreach (var (fname, boss) in fights)
            {
                var bs = bosses[fname] = new BossStat();
                foreach (var team in teams)
                    foreach (bool careful in new[] { true, false })
                        for (int s = 1; s <= op.Seeds; s++)
                        {
                            var bySlot = new double[5]; var abSlot = new double[5];
                            var bot = new HeroesBot { Lab = lab, Boss = boss, Log = _ => { } };
                            bot.AfterStep = g =>
                            {
                                foreach (var e in g.ev)
                                    if (e.T == "bosshit") { int sl = e.Int("slot"); if (sl >= 0 && sl < 5) { bySlot[sl] += e.Num("d"); if (e.Bool("big")) abSlot[sl] += e.Num("d"); } }
                            };
                            var r = bot.Run(s * 7919 + 13, team, careful);
                            locks += bot.Locks; if (r.outOfTime) unfinished++;
                            var g2 = r.game; double tot = bySlot.Sum();
                            bs.n++; bs.dealt += r.dealt;
                            if (careful) { bs.nc++; if (r.won) { bs.winC++; bs.movesWinC += r.made; bs.winsCounted++; } }
                            else if (r.won) bs.winX++;
                            if (!r.won) { bs.losses++; bs.leftLoss += r.left; }
                            foreach (var h in g2.team)
                            {
                                if (h.Bench) continue;
                                var st = heroes[h.Name]; st.fights++; st.dealt += bySlot[h.Slot]; st.abil += abSlot[h.Slot]; st.team += tot; st.moves += Math.Max(1, r.made);
                                st.fires += h.Fires; st.downs += h.Downs;
                            }
                        }
            }
            int perBot = teams.Count * op.Seeds;
            var sb = new StringBuilder();
            sb.Append("# Balance report\n\n");
            sb.Append("Bot fights with the numbers live in the rules data. Lab: ").Append(string.IsNullOrEmpty(op.LabName) ? "as given" : op.LabName)
              .Append(" (free picks on only to allow the fourth Sun and Dusk heroes; with five colours it changes nothing else). Level 1, rank 0, no contracts.\n");
            sb.Append(teams.Count).Append(" teams, ").Append(op.Seeds).Append(" seeds, careful and careless bot: ").Append(perBot).Append(" fights per bot per row. ");
            sb.Append("Locks: ").Append(locks).Append(", unfinished: ").Append(unfinished).Append(".\n\n");
            sb.Append("Teams (pick per colour Ember, Tide, Grove, Sun, Dusk): ").Append(string.Join(" ", teams.Select(Key))).Append("\n\n");
            sb.Append("## Bosses\n\n| Fight | Careful win | Careless win | Moves in a careful win | Boss health left in a loss | Damage per fight |\n|---|---|---|---|---|---|\n");
            foreach (var (fname, _) in fights)
            {
                var b = bosses[fname];
                sb.Append("| ").Append(fname).Append(" | ").Append(F(100.0 * b.winC / Math.Max(1, b.nc), "0")).Append("% | ")
                  .Append(F(100.0 * b.winX / Math.Max(1, b.n - b.nc), "0")).Append("% | ")
                  .Append(b.winsCounted > 0 ? F((double)b.movesWinC / b.winsCounted) : "-").Append(" | ")
                  .Append(b.losses > 0 ? F(100.0 * b.leftLoss / b.losses, "0") + "%" : "-").Append(" | ")
                  .Append(F(b.dealt / Math.Max(1, b.n), "0")).Append(" |\n");
            }
            sb.Append("\n## Heroes\n\nAll fights above where the hero was on the team. Damage counts every hit on the boss credited to its slot; ability share is the part from big hits (abilities, team-ups, shapes); burn ticks count as plain hits.\n\n");
            sb.Append("| Hero | Fights | Damage per fight | Per move | Share of team damage | Ability share | Fires per fight | Downs per fight |\n|---|---|---|---|---|---|---|---|\n");
            for (int c = 0; c < Data.Heroes.Length; c++)
                foreach (var h in Data.Heroes[c])
                {
                    var st = heroes[h.Name]; if (st.fights == 0) { sb.Append("| ").Append(h.Name).Append(" | 0 | - | - | - | - | - | - |\n"); continue; }
                    sb.Append("| ").Append(h.Name).Append(" | ").Append(st.fights).Append(" | ").Append(F(st.dealt / st.fights, "0")).Append(" | ")
                      .Append(F(st.dealt / st.moves)).Append(" | ").Append(F(100.0 * st.dealt / Math.Max(1, st.team), "0")).Append("% | ")
                      .Append(F(100.0 * st.abil / Math.Max(1, st.dealt), "0")).Append("% | ").Append(F((double)st.fires / st.fights, "0.00")).Append(" | ")
                      .Append(F((double)st.downs / st.fights, "0.00")).Append(" |\n");
                }
            return sb.ToString();
        }
    }
}
