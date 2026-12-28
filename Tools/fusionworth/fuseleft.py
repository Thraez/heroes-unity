"""Adds the Lab switch 'fuseleft' to a copy of the rules (argv[1] is the copy's Logic folder), so boards from old logs can be measured
with the rules they were played on. A blast + blast fusion leaves one blast where the two met. Does nothing if the rules have it."""
import io, sys
def sub(f, prs):
    p=sys.argv[1]+"/"+f; s=io.open(p,encoding="utf-8",newline="").read().replace("\r\n","\n")
    for a,b in prs:
        assert s.count(a)==1,(f,a,s.count(a)); s=s.replace(a,b)
    io.open(p,"w",encoding="utf-8",newline="").write(s)
if "fuseleft" in io.open(sys.argv[1]+"/Game.cs",encoding="utf-8").read(): sys.exit()
sub("Game.cs",[("        public bool wounded;\n","""        public bool wounded;
        // fuseleft (22 Dec, round 4 item 2): a blast + blast fusion leaves one blast where the two met.
        public bool fuseleft;
""")])
sub("Rules.cs",[
("            var extra = new List<int>(); var fk = new Dictionary<int, int>();\n","            var extra = new List<int>(); var fk = new Dictionary<int, int>(); bool leaves = false;\n"),
("if (sa == 1 && sb == 1) { fk[b] = 3; queue.Insert(0, b); }","if (sa == 1 && sb == 1) { fk[b] = 3; queue.Insert(0, b); leaves = g.lab.fuseleft; }"),
("            CounterClear(g, gone);","""            // Lab 'fuseleft': on the cell the swap ended on, or the other one when a hero piece or a new special is there.
            if (leaves) foreach (int j in new[] { g.res.B, g.res.A }) if (gone[j] && HeroAt(g, j) < 0 && !born.Any(x => x.j == j)) { born.Add((j, G[j], 1)); Ev(g, E("fuseleft").Add("j", j)); break; }
            CounterClear(g, gone);""")])
