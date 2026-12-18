# Writes a measuring copy of Rules.cs (argv[2]) from the real one (argv[1]). The game itself is never changed.
import sys
s=open(sys.argv[1]).read()
for old,new in [
 ("            if (g.res.Chain == 0 && !g.res.Fuse && g.res.A >= 0) Longshot(g, groups);","            ChainLuck.Step(g, groups); if (g.res.Chain == 0 && !g.res.Fuse && g.res.A >= 0) Longshot(g, groups);"),
 ("            Gravity(g); if (g.hpc != null) { FlyMoths","            ChainLuck.Grav(g); Gravity(g); if (g.hpc != null) { FlyMoths"),
 ("                ComboEnd(g); if (g.over) return;","                ChainLuck.End(g); ComboEnd(g); if (g.over) return;"),
 ("G[j] = NextGem(g, c); S[j] = 0;","G[j] = NextGem(g, c); for (int t = 0; ChainLuck.NoLuck && g.res != null && g.res.Chain >= 1 && t < 6 && ChainLuck.Makes(g, j, G[j]); t++) G[j] = GemKind(g); S[j] = 0;")]:
    assert old in s, old
    s=s.replace(old,new,1)
open(sys.argv[2],'w').write(s)
