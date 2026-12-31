// The fight rules. They began as a line-by-line port of heroes.html's <script id="logic"> (lane-game-vfx, branch
// heroes-vfx); Unity leads the rules since 15 Dec and they now change on their own (one change per commit, with a test).
// No UnityEngine: a seed and the same inputs always give the same fight and the same event stream (g.ev). Keep random
// draws and floating-point operations in a fixed order; ParityTests.cs checks fingerprints recorded from Unity's bot.
using System;
using System.Collections.Generic;
using System.Linq;
using static Heroes.Logic.Data;

namespace Heroes.Logic
{
    public static partial class Rules
    {
        static void Ev(Game g, GameEvent e) => g.ev.Add(e);
        static GameEvent E(string t) => new GameEvent(t);
        static int Pick(Game g, int n) => (int)(g.rnd.Next() * n);

        public static Piece PieceAt(Game g, int j) => g.piece != null ? g.piece[j] : null;
        public static bool HasPiece(Game g, string k) { if (g.piece == null) return false; foreach (var p in g.piece) if (p != null && p.K == k) return true; return false; }
        public static bool FixedCell(Game g, int j) => g.ice[j] != 0 || (g.piece != null && g.piece[j] != null && (g.piece[j].K == "shell" || g.piece[j].K == "lock" || g.piece[j].K == "cage"));
        /// <summary>What the size of a match multiplies its damage and charge by: one more for each gem past three, up to 5 for
        /// seven. On average a chain of three still pays more than any single match (the owner, 17 Dec: chains stay on top).</summary>
        public static int SizeMul(int n) => Math.Max(1, Math.Min(5, n - 2));
        // What a chain link multiplies damage by: +15% a link up to ChainGrowTo, then ChainLateGain for each later one, so a
        // long chain's numbers still climb but do not decide the fight. The Echo boost doubles both.
        static double ChainMul(Game g, int step) => 1 + (g.chainB ? 2 : 1) * (0.15 * (Math.Min(step, ChainGrowTo) - 1) + ChainLateGain * Math.Max(0, step - ChainGrowTo));
        // What a chain link multiplies the charge it gives by: never more than ChainChargeMax. Lab 'chaintaper': from the link
        // after ChainTaperFrom on, each link charges ChainTaperStep of the one before, never under ChainTaperFloor. Damage does
        // not taper (the owner, 16 Dec: "that should be for the hero ability charge mainly, not for the damage").
        static double ChainChargeMul(Game g, int step, double cm) =>
            Math.Min(cm, ChainChargeMax) * (g.lab.chaintaper && step > ChainTaperFrom ? Math.Max(ChainTaperFloor, Math.Pow(ChainTaperStep, step - ChainTaperFrom)) : 1);

        /// <summary>The bosses a fight goes through, in their fixed order (or as given, with InOrder): the set when one is given, else the one boss, else the first three.</summary>
        public static int[] Fights(GameOptions o)
        {
            var set = o.Bosses == null ? new int[0] : o.Bosses.Where(i => i >= 0 && i < Bosses.Length).Distinct().ToArray(); if (!o.InOrder) Array.Sort(set);
            return set.Length > 0 ? set : o.Boss.HasValue ? new[] { o.Boss.Value } : Enumerable.Range(0, Run).ToArray();
        }

        public static Game NewGame(GameOptions o)
        {
            int lvIn = o.Level == 0 ? 1 : o.Level;
            int lv = Math.Max(1, Math.Min(50, lvIn)), rk = Math.Max(0, Math.Min(5, o.Rank));
            double stat = 1 + 0.02 * (lv - 1) + 0.1 * rk, ab = 1 + 0.1 * rk;
            var vo = o.Vault ?? (o.Lab != null && o.Lab.vault ? new VaultOpt { Par = 14 } : null);
            var fights = Fights(o); if (vo != null) fights = new[] { fights[0] }; bool single = fights.Length == 1;
            var lab = o.Lab != null ? o.Lab.Clone() : new Lab();
            double need = lab.swapcredit ? 0.6 : 1;
            var g = new Game { single = single, fights = fights, seed = o.Seed != 0 ? o.Seed : 1, level = lv, rank = rk, mode = o.Mode == "timed" ? "timed" : "moves", lab = lab, GR = o.Rows > 0 ? Math.Max(RowsLeast, Math.Min(RowsMost, o.Rows)) : lab.sixrows ? 6 : lab.fourrows ? 4 : 5 };
            g.team = new Hero[5];
            for (int i = 0; i < 5; i++)
            {
                TeamPick? t = o.Team != null && i < o.Team.Length ? o.Team[i] : (TeamPick?)null;
                bool fp = lab.freepick && t.HasValue && t.Value.IsPair;
                int c = fp ? Math.Max(0, Math.Min(4, t.Value.C)) : i;
                int raw = t.HasValue ? (t.Value.IsPair ? (fp ? t.Value.Pick : 0) : t.Value.Pick) : 0;
                int pick = Math.Max(0, Math.Min(Data.Heroes[c].Length - 1, raw));
                var D0 = Data.Heroes[c][pick];
                if (o.Abilities != null) foreach (var a in o.Abilities) if (a != null && a.Sp != null && a.Hero == D0.Name) { D0 = D0.Clone(); D0.Sp = a.Sp.Clone(); if (a.Need > 0) D0.Need = a.Need; break; }
                PiecePowerDef pw = null; if (o.Pieces != null) foreach (var x in o.Pieces) if (x != null && x.Hero == D0.Name) { pw = NamedPiece(x.Hero, x.Key); break; }
                pw = KitTrials.Piece(D0.Name, pw, lab); D0 = KitTrials.Of(D0, lab);   // the kit changes being tried, by Lab switch
                var H = Scaled(D0, stat, ab, need);
                g.team[i] = new Hero { C = c, Slot = i, Start = i, Pick = pick, Name = H.Name, R = H.R, Passive = H.Passive, Want = H.Want, Atk = H.Atk, Need = H.Need, Sp = H.Sp, Max = H.Hp, Hp = H.Hp, Power = pw };
            }
            g.par = single ? Bosses[fights[0]].Solo.Par : fights.Sum(i => Bosses[i].Par); if (o.Tweaks != null) { int par = o.Tweaks.Sum(x => x == null ? 0 : x.Par); if (par > 0) g.par = par; }
            if (o.Contracts != null) foreach (var k in o.Contracts.Take(ConMax)) if (Contracts.Any(c => c.Key == k)) g.con.Add(k);
            g.nCon = g.con.Count; g.score = 0; g.spUsed = false;
            if (g.con.Contains("bench")) { var h = g.team[0]; h.Hp = 0; h.Bench = true; }
            if (lab.friend) CageHero(g);
            g.tweaks = o.Tweaks; g.rnd = new Rng(g.seed); InitGems(g); SetBoss(g, single ? fights[0] : 0); if (vo != null) StartVault(g, vo);
            g.fusions = 0; if (g.lab.preview) { g.next = new int[5]; for (int i = 0; i < 5; i++) g.next[i] = GemKind(g); }
            return g;
        }

        // Lab 'friend' (The Missing Friend): one hero sits the start out in a cage on the board, the way a benched hero does. The
        // seed says who, never the hero a contract benched, and the draw takes nothing from the fight's own generator. The cage
        // stands in the middle of the board, holds its square like a shell and falls with its column.
        static void CageHero(Game g)
        {
            var l = g.team.Where(h => !h.Bench).ToList(); if (l.Count < 2) return;
            var x = l[(int)(new Rng(g.seed * 31 + 7).Next() * l.Count)]; g.friend = x.Slot; x.Hp = 0; x.Bench = true;
        }
        /// <summary>The square the cage stands on, or -1.</summary>
        public static int CageCell(Game g) { if (g.friend >= 0 && g.piece != null) for (int j = 0; j < g.piece.Length; j++) if (g.piece[j] != null && g.piece[j].K == "cage") return j; return -1; }
        /// <summary>No gem of this colour falls: its hero is still in the cage and nobody else of the team has that colour.</summary>
        public static bool CagedColour(Game g, int c) => g.friend >= 0 && g.team[g.friend].C == c && !g.team.Any(h => h.C == c && !h.Bench);
        // One crack a chain link, however many matches and blasts reached it. The last one lets the hero out: full health, its
        // own colour on that square (its piece, when pieces start on the board) and a full bar, so it attacks as soon as the board rests.
        static void CageHit(Game g, int j)
        {
            var p = g.piece[j]; if (--p.N > 0) { Ev(g, E("piece").Add("op", "dent").Add("k", "cage").Add("j", j).Add("left", p.N).Add("slot", g.friend)); return; }
            var h = g.team[g.friend]; g.piece[j] = null; g.friend = -1; g.freed = g.made; h.Bench = false; h.Hp = h.Max; h.Rev = 0; h.Charge = 0; g.gems[j] = h.C; g.sg[j] = 0; g.ice[j] = 0;
            Ev(g, E("piece").Add("op", "crack").Add("k", "cage").Add("j", j).Add("slot", h.Slot)); Ev(g, E("freed").Add("j", j).Add("slot", h.Slot).Add("c", h.C));
            if (g.hpc != null) { if (g.lab.hpstart) { g.hpc[j] = h.Slot; g.hpLow[h.Slot] = j / Gemc == g.GR - 1; } else g.hpq.Add(h.Slot); }
            AddCharge(g, h, h.Need); g.freeT = FreeBeat;
        }

        // The Sealed Vault (31 Dec): a door stands where the boss would. Nothing attacks and nothing can be hurt; the boss's clock is the
        // door's. At 0 with a key missing the door shuts and the fight is lost. What delays a boss holds the door open too.
        public const string VaultName = "The Sealed Vault";
        static void StartVault(Game g, VaultOpt o)
        {
            var v = g.vault = new VaultState { Moves = Math.Max(1, o.Moves), Keys = Math.Max(1, o.Keys), Key = Math.Max(0, o.Key), Extra = Math.Max(0, o.Extra), Glasses = o.Glasses, Rnd = new Rng(g.seed * 37 + 11) }; g.par = o.Par > 0 ? o.Par : 3 * v.Keys;
            var b = g.boss; b.D = b.D.Clone(); b.D.Name = VaultName; b.Kind = "door"; b.Alt = b.Pk = null; b.Frost = b.Marks = null; b.Target = -1; b.Timer = v.Moves;
            MarkArea(g);
        }
        // Never the same place twice in a row.
        static void MarkArea(Game g)
        {
            var v = g.vault; int at, rows = g.GR - VaultSide + 1, cols = Gemc - VaultSide + 1; do at = (int)(v.Rnd.Next() * rows) * Gemc + (int)(v.Rnd.Next() * cols); while (at == v.At);
            v.At = at; v.Area = new List<int>(); for (int r = 0; r < VaultSide; r++) for (int c = 0; c < VaultSide; c++) v.Area.Add(at + r * Gemc + c);
            MarkGlass(g); Ev(g, E("vault").Add("op", "area").Add("at", at).Add("glass", v.Glass.ToList()));
        }
        // The hourglass (31 Dec, the owner's "extenders"): three squares in a row or a column, none of them in the marked area, so each move
        // is for the lock or for time. One that is begun stays until it is turned, unless the next area lies over it. A new area brings a new one.
        static void MarkGlass(Game g)
        {
            var v = g.vault; if (v.Extra <= 0 || v.Glass.Count > 0 && !v.Glass.Any(v.Area.Contains)) return; v.Glass = new List<int>(); var all = new List<int[]>();
            for (int r = 0; r < g.GR; r++) for (int c = 0; c < Gemc; c++) foreach (int d in new[] { 1, Gemc })
                {
                    if (d == 1 ? c + VaultGlass > Gemc : r + VaultGlass > g.GR) continue;
                    var l = Enumerable.Range(0, VaultGlass).Select(i => r * Gemc + c + i * d).ToArray(); if (!l.Any(v.Area.Contains)) all.Add(l);
                }
            if (all.Count > 0) v.Glass.AddRange(all[(int)(v.Rnd.Next() * all.Count)]);
        }
        // One link of a chain: what it cleared counts for the marked area. The next area is marked at once, but this link's squares do not count for it.
        static void VaultClear(Game g, bool[] gone)
        {
            var v = g.vault; var sand = v.Glass.Where(j => gone[j]).ToList(); var hit = v.Area.Where(j => gone[j]).ToList();
            if (sand.Count > 0)
            {
                v.Glass.RemoveAll(sand.Contains); Ev(g, E("vault").Add("op", "sand").Add("cells", sand).Add("left", v.Glass.Count));
                if (v.Glass.Count == 0) { v.Turned++; g.boss.Timer += v.Extra; Ev(g, E("vault").Add("op", "extend").Add("by", v.Extra).Add("n", v.Turned)); }
            }
            VaultHit(g, hit, "gem");
        }
        static void VaultHit(Game g, List<int> hit, string why)
        {
            var v = g.vault; if (hit.Count == 0 || g.over) return;
            v.Area.RemoveAll(hit.Contains); Ev(g, E("vault").Add("op", "clear").Add("cells", hit).Add("left", v.Area.Count).Add("why", why));
            if (v.Area.Count > 0) return;
            v.Got++; Ev(g, E("vault").Add("op", "key").Add("n", v.Got)); if (v.Got >= v.Keys) { EndFight(g, true); return; }
            g.boss.Timer += v.Key; MarkArea(g);
        }
        // Nobody is there to hurt, so an ability strikes the marked area: some of its squares count as cleared.
        static void VaultCast(Game g)
        {
            var v = g.vault; if (v == null || g.over) return; var l = v.Area.ToList(); var hit = new List<int>();
            while (hit.Count < VaultStrike && l.Count > 0) { int i = (int)(v.Rnd.Next() * l.Count); hit.Add(l[i]); l.RemoveAt(i); }
            VaultHit(g, hit, "cast");
        }

        public static List<Hero> Living(Game g) { var l = new List<Hero>(5); foreach (var h in g.team) if (h.Hp > 0) l.Add(h); return l; }
        public static List<Hero> HeroesOf(Game g, int c) { var l = new List<Hero>(5); foreach (var h in g.team) if (h.C == c) l.Add(h); return l; }
        public static bool ColourLive(Game g, int c) { bool any = false, stands = false; foreach (var h in g.team) { if (h.Hp > 0) stands = true; if (h.C != c) continue; if (h.Hp > 0 || IsWounded(g, h)) return true; any = true; } return !any && stands; }   // the screen asks every frame: no lists
        /// <summary>Lab 'wounded': at 0 health and still fighting at half strength.</summary>
        public static bool IsWounded(Game g, Hero h) => g.lab.wounded && h.Hp <= 0 && !h.Bench;
        /// <summary>Whether matches (the Rising meter) bring a hero at 0 health back, and how many matches that takes. A wounded hero
        /// stays wounded once the boss is angry: without that a stalling team never fell to the Veil Tyrant.</summary>
        public static bool CanRise(Game g) => g.lab.revive || (g.lab.wounded && (g.boss == null || !Raging(g)));
        /// <summary>Whether a heal brings a hero at 0 health back. Under Wounded heroes only until the boss is angry, with the
        /// Revive meter on as well (the owner, 18 Dec): then the meter and revive abilities still raise heroes, heals do not.</summary>
        public static bool HealRaises(Game g) => g.lab.wounded ? g.boss == null || !Raging(g) : g.lab.revive;
        public static double RiseNeed(Lab lab) => lab.wounded ? WoundNeed : RevNeed;

        static void Raise(Game g, Hero h, double hp, string why)
        {
            if (h.Bench) return;
            h.Hp = Math.Min(h.Max, Math.Max(hp, 0.0001)); h.Rev = 0; g.revives++; Ev(g, E("revive").Add("c", h.C).Add("slot", h.Slot).Add("why", why)); AddCharge(g, h, 0);   // a bar kept full fires now
        }
        static void HealAll(Game g, Func<Hero, double> amt, string why)
        {
            double hf = g.con.Contains("halfheal") ? 0.5 : 1;
            foreach (var x in g.team) { if (x.Hp > 0) x.Hp = Math.Min(x.Max, x.Hp + amt(x) * hf); else if (HealRaises(g) && amt(x) > 0) Raise(g, x, Math.Max(x.Max * 0.25, amt(x)) * hf, why); }   // Heals do half: revives too; a heal of nothing raises nobody
        }
        static void SetBoss(Game g, int i)
        {
            var D = Bosses[g.single ? i : g.fights[i]]; int at = g.single ? 0 : i; var tw = g.tweaks != null && at < g.tweaks.Length ? g.tweaks[at] : null; if (tw != null && tw.Pat != null && tw.Pat.Length > 0) { D = D.Clone(); D.Pat = tw.Pat; }
            double bse = tw != null && tw.Hp > 0 ? tw.Hp : g.single ? D.Solo.Hp : D.Hp, hp = g.con.Contains("bosshp") ? JsMath.Round(bse * 1.3) : bse; g.stage = i; g.dmgMul = tw != null && tw.Dmg > 0 ? tw.Dmg : (g.single ? D.Solo.Dmg : RunDmg) * (g.lab.wounded ? WoundPay : 1); g.vuln = 0;
            g.boss = new BossState { From = g.made, D = D, Hp = hp, Max = hp, Timer = D.First, N = 0, NN = 0, Kind = "strike", Target = -1, Brk = 0, BrkMax = hp * BrkFrac, Mdmg = 0, Broken = false, Pn = 0, Alt = null, Pk = null };
            g.boss.MegaNeed = PlainNeed(g); PlanAttack(g); g.boss.Timer = Math.Max(1, D.First - (g.con.Contains("sooner") ? 1 : 0)); g.pendTick = 0;
        }
        static void NextBoss(Game g)
        {
            foreach (var x in g.team) { if (x.Bench) continue; x.Hp = x.Hp <= 0 ? x.Max * 0.3 : Math.Min(x.Max, x.Hp + x.Max * 0.2); x.Hush = 0; x.Rev = 0; AddCharge(g, x, 0); }
            var kilns = g.ramps.Where(Holds).Select(x => x.H).ToList();
            g.burns = new List<Burn>(); g.ramps.Clear(); g.pair = false; foreach (var x in kilns) AddCharge(g, x, 0); g.hex = 0; Array.Clear(g.ice, 0, g.ice.Length); for (int j = 0; j < g.piece.Length; j++) if (g.piece[j] != null && g.piece[j].K != "cage") g.piece[j] = null;
            g.rush = 0; g.rushWait = 0; g.rushGrace = 0; g.frozen = false; g.forge = false;   // a rush does not carry into the next boss
            SunOut(g);   // nor does a Sunspot
            PotOut(g); if (g.res != null) g.res.Raw = 0;
            for (int s = 0; s < g.team.Length; s++) AmbushGone(g, s, "boss");   // the shark waited for this boss
            SetBoss(g, g.stage + 1); Ev(g, E("nextboss").Add("stage", g.stage));
            if (g.lab.boosts) { g.offerWhy = "Boss down. Pick one before the next."; g.pendingOffers++; }
        }

        /// <summary>What stops a mega without a puzzle of its own: marked squares, or damage. Set again for every mega, since the last one's puzzle left its own count there.</summary>
        public static int PlainNeed(Game g) => MarksOn(g.lab, g.boss.D) ? MarkLong * MarkWide : (int)JsMath.Round(g.boss.Max * g.boss.D.MegaBreak);
        public static bool Aimed(BossState b) => b.Kind == "strike" || b.Kind == "silence" || b.Kind == "slash" || (b.Kind == "mega" && b.D.Mega.Kind == "strike");
        static void PlanAttack(Game g)
        {
            var b = g.boss; var D = b.D; var L = Living(g); bool mega = !g.lab.nomega && b.N % MegaEvery == MegaEvery - 1;
            b.Kind = mega ? "mega" : D.Pat[b.NN % D.Pat.Length]; b.Alt = null;
            if (!mega && g.lab.pieces && !LureOn(g.lab, D) && !CurtainOn(g.lab, D) && !NamesOn(g.lab, D) && b.NN % D.Pat.Length == D.PieceAt) { b.Alt = b.Kind; b.Kind = "piece"; b.Pk = D.Pieces[b.Pn % D.Pieces.Length]; if (RootsOn(g.lab, D) && b.Pk == "spike") b.Pk = "shell"; }
            b.Timer = Math.Max(1, (mega ? NamesOn(g.lab, D) ? NameMoves : D.Mega.T : D.Turns) - (g.con.Contains("sooner") ? 1 : 0)); b.Mdmg = 0; g.spUsed = false; b.Broken = false;
            b.Target = Aimed(b) && L.Count > 0 ? L[Pick(g, L.Count)].Slot : -1;
            // frost picks its cells now, not at the hit, so the board can show where it will land (polish round 5)
            b.Frost = b.Kind == "frost" ? PickFree(g, D.Ice) : null;
            b.Marks = null; b.Wall = -1; b.Fires = null; b.Swarm = b.Well = -1; b.Curtain = b.Behind = b.Freed = 0; b.Pages = b.PageOf = null; if (mega) { b.MegaNeed = PlainNeed(g); MarkCounter(g); RaiseWall(g); LandSwarm(g); DropCurtains(g); LayPages(g); }
        }
        /// <summary>Lab 'roots': this boss's mega grows roots (the Colossus, the one boss whose strikes leave shells).</summary>
        public static bool RootsOn(Lab lab, BossDef d) => lab != null && d != null && lab.roots && d.RootShells > 0;
        /// <summary>This boss's mega is stopped by clearing squares, not by damage: the boss counter, or the Colossus's roots.</summary>
        public static bool MarksOn(Lab lab, BossDef d) => lab != null && lab.counter && !SpreadOn(lab, d) && !WallOn(lab, d) && !LureOn(lab, d) && !CurtainOn(lab, d) && !NamesOn(lab, d) || RootsOn(lab, d);
        /// <summary>Lab 'spread': the Cinder Swarm's embers spread every move and feed Wildfire (the one boss whose sweeps light
        /// embers). It takes the place of the boss counter and of damage to break Wildfire.</summary>
        public static bool SpreadOn(Lab lab, BossDef d) => lab != null && d != null && lab.spread && !lab.lure && d.Embers > 0;
        /// <summary>Lab 'icewall': this boss's mega is an ice wall that only a swap across it can crack (the Rime Warden, the one
        /// boss that chills gems). It takes the place of the boss counter, of damage to break the mega, and of Chill meanwhile.</summary>
        public static bool WallOn(Lab lab, BossDef d) => lab != null && d != null && lab.icewall && d.ChillThaw > 0;
        /// <summary>The ice wall is standing: Whiteout is charging and not stopped.</summary>
        public static bool WallUp(Game g) { var b = g.boss; return b != null && b.Wall >= 0 && b.Kind == "mega" && !b.Broken; }
        /// <summary>Do these two neighbouring cells lie on either side of the line? Lines 0 to 3 stand right of that column, 4 to 7
        /// under row 0 to 3.</summary>
        public static bool Across(int line, int a, int b)
        {
            int lo = Math.Min(a, b); if (line < 0 || !GemAdj(a, b)) return false;
            return line < Gemc - 1 ? Math.Abs(a - b) == 1 && lo % Gemc == line : Math.Abs(a - b) == Gemc && lo / Gemc == line - (Gemc - 1);
        }
        /// <summary>How many swaps across this line would go now: a match, or two specials with Special fusion.</summary>
        public static int LinePlays(Game g, int line)
        {
            int n = 0; var G = g.gems;
            for (int a = 0; a < G.Length; a++) foreach (int b in new[] { a + 1, a + Gemc })
                {
                    if (b >= G.Length || !Across(line, a, b) || FixedCell(g, a) || FixedCell(g, b)) continue;
                    if (g.lab.fusion && g.sg[a] != 0 && g.sg[b] != 0) { n++; continue; }
                    int t = G[a]; G[a] = G[b]; G[b] = t; if (FindGroups(g, G, g.piece, g.hpc != null ? SwappedHpc(g.hpc, a, b) : null).Count > 0) n++; t = G[a]; G[a] = G[b]; G[b] = t;
                }
            return n;
        }
        // The wall rises on a random line that has a swap across it right now, so the threat can be answered from the board it
        // comes on. With none anywhere (a badly frozen board) any line will do: there are more moves to come.
        public static void RaiseWall(Game g)
        {
            var b = g.boss; if (!WallOn(g.lab, b.D)) return;
            var l = new List<int>(); for (int i = 0; i < Gemc - 1 + g.GR - 1; i++) if (LinePlays(g, i) > 0) l.Add(i);
            b.Wall = l.Count > 0 ? l[Pick(g, l.Count)] : Pick(g, Gemc - 1 + g.GR - 1); b.Mdmg = 0; b.MegaNeed = WallLayers;
            Ev(g, E("wall").Add("op", "rise").Add("line", b.Wall).Add("n", b.MegaNeed));
        }
        // One link of a chain that a swap across the wall began: a layer goes. The last one stops the mega and dazes the boss.
        static void CrackWall(Game g)
        {
            var b = g.boss; if (!WallUp(g)) return; b.Mdmg++; int left = b.MegaNeed - (int)b.Mdmg;
            Ev(g, E("wall").Add("op", "crack").Add("line", b.Wall).Add("n", left));
            if (left <= 0) { b.Broken = b.WallFell = true; g.vuln = Math.Max(g.vuln, BrkMoves + 1); Ev(g, E("megabreak").Add("counter", true).Add("wall", true)); }
        }
        /// <summary>Lab 'lure': this boss's mega is the swarm itself, loose over the board (the Cinder Swarm, the one boss that lights
        /// embers). It takes the place of the boss counter, of damage to break the mega, and of every piece this boss places.</summary>
        public static bool LureOn(Lab lab, BossDef d) => lab != null && d != null && lab.lure && d.Embers > 0;
        /// <summary>The swarm is loose: Wildfire is charging and not stopped.</summary>
        public static bool SwarmOut(Game g) { var b = g.boss; return b != null && b.Swarm >= 0 && b.Kind == "mega" && !b.Broken; }
        /// <summary>Steps between two cells when a step may be slanting.</summary>
        public static int Steps(int a, int b) => Math.Max(Math.Abs(a / Gemc - b / Gemc), Math.Abs(a % Gemc - b % Gemc));
        /// <summary>Where the swarm flies when the gems on a and b are swapped: one step toward the middle of the swap, slanting when it
        /// is off to both sides. It stays when the swap is right where it is.</summary>
        public static int SwarmStep(int at, int a, int b)
        {
            int dr = a / Gemc + b / Gemc - 2 * (at / Gemc), dc = a % Gemc + b % Gemc - 2 * (at % Gemc);   // in half squares, so 1 is still "here"
            return at + (Math.Abs(dr) > 1 ? Math.Sign(dr) * Gemc : 0) + (Math.Abs(dc) > 1 ? Math.Sign(dc) : 0);
        }
        /// <summary>Lab 'lure': the columns with fire in them, the swarm's own too. The heroes over them burn when Wildfire lands.</summary>
        public static bool Burning(Game g, int col) { var b = g.boss; if (b == null || b.Fires == null || b.Broken) return false; if (b.Swarm % Gemc == col) return true; foreach (int j in b.Fires) if (j % Gemc == col) return true; return false; }
        // Would the rules take this swap now for a match or two specials?
        static bool PlayAt(Game g, int a, int b)
        {
            if (FixedCell(g, a) || FixedCell(g, b)) return false; if (g.lab.fusion && g.sg[a] != 0 && g.sg[b] != 0) return true;
            var G = g.gems; int t = G[a]; G[a] = G[b]; G[b] = t; bool ok = FindGroups(g, G, g.piece, g.hpc != null ? SwappedHpc(g.hpc, a, b) : null).Count > 0; t = G[a]; G[a] = G[b]; G[b] = t; return ok;
        }
        // Wildfire starts to charge: the swarm comes down LureSteps steps from the water, where a play on the board right now brings it nearer.
        public static void LandSwarm(Game g)
        {
            var b = g.boss; if (!LureOn(g.lab, b.D)) return; var all = new List<(int at, int well)>(); var open = new List<(int at, int well)>(); var plays = new List<(int a, int b)>();
            for (int a = 0; a < g.gems.Length; a++) foreach (int c in new[] { a + 1, a + Gemc }) if (c < g.gems.Length && GemAdj(a, c) && PlayAt(g, a, c)) plays.Add((a, c));
            for (int i = 0; i < g.gems.Length; i++) for (int j = 0; j < g.gems.Length; j++) if (Steps(i, j) == LureSteps) { all.Add((i, j)); if (plays.Any(p => Steps(SwarmStep(i, p.a, p.b), j) < LureSteps)) open.Add((i, j)); }
            var l = open.Count > 0 ? open : all; var at = l[Pick(g, l.Count)]; b.Swarm = at.at; b.Well = at.well; b.Fires = new List<int>(); b.Mdmg = 0; b.MegaNeed = LureSteps;
            Ev(g, E("swarm").Add("op", "land").Add("at", b.Swarm).Add("well", b.Well));
        }
        // The player swapped the gems on a and b: the swarm flies a step that way and leaves fire where it was. Over the water it
        // drowns, every fire goes out, Wildfire stops and the boss is dazed. No match, blast, cast or falling gem comes here.
        static void LureSwarm(Game g, int a, int b)
        {
            if (!SwarmOut(g)) return; var B = g.boss; int from = B.Swarm, to = SwarmStep(from, a, b);
            if (to != from) { if (!B.Fires.Contains(from)) B.Fires.Add(from); B.Swarm = to; }
            Ev(g, E("swarm").Add("op", to == B.Well ? "drown" : to == from ? "stay" : "fly").Add("from", from).Add("at", to).Add("left", Steps(to, B.Well)));
            if (to != B.Well) return;
            B.Broken = true; g.vuln = Math.Max(g.vuln, BrkMoves + 1); Ev(g, E("megabreak").Add("counter", true).Add("lure", true));
        }
        /// <summary>Lab 'curtain': this boss's mega hides hero pieces behind two curtains (the Veil Tyrant, the one boss that veils a
        /// colour). It takes the place of the boss counter, of damage to break the mega, and of every piece this boss places. Needs
        /// Hero pieces.</summary>
        public static bool CurtainOn(Lab lab, BossDef d) => lab != null && d != null && lab.curtain && lab.heropieces && d.VeilSwaps > 0;
        /// <summary>The curtains are down: Void Verdict is charging and not stopped.</summary>
        public static bool CurtainsUp(Game g) { var b = g.boss; return b != null && b.Curtain != 0 && b.Kind == "mega" && !b.Broken; }
        /// <summary>Is this square behind a curtain?</summary>
        public static bool BehindCurtain(Game g, int j) => CurtainsUp(g) && j >= 0 && (g.boss.Curtain >> j % Gemc & 1) != 0;
        /// <summary>The standing heroes whose piece lies in these columns, a bit for each.</summary>
        static int HeroesIn(Game g, int cols) { int m = 0; for (int j = 0; j < g.gems.Length; j++) if ((cols >> j % Gemc & 1) != 0 && HeroAt(g, j) >= 0 && g.team[g.hpc[j]].Hp > 0) m |= 1 << g.hpc[j]; return m; }
        static int Bits(int m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }
        /// <summary>How many heroes are still behind the curtains.</summary>
        public static int HeroesBehind(Game g) => CurtainsUp(g) ? Bits(g.boss.Behind) : 0;
        // Can the piece on j step sideways out of these columns right now?
        static bool CanStepOut(Game g, int j, int cols)
        {
            if (FixedCell(g, j)) return false;
            foreach (int b in new[] { j - 1, j + 1 }) if (b >= 0 && b < g.gems.Length && GemAdj(j, b) && (cols >> b % Gemc & 1) == 0 && !FixedCell(g, b)) return true;
            return false;
        }
        // Void Verdict starts to charge: the curtains fall over two columns with two or three heroes behind them, each one step from
        // the light. With fewer pieces on the board they hide what there is; with none this mega is the plain one.
        public static void DropCurtains(Game g)
        {
            var b = g.boss; if (!CurtainOn(g.lab, b.D) || g.hpc == null) return; int most = 0; var l = new List<int>();
            for (int x = 0; x < Gemc; x++) for (int y = x + 1; y < Gemc; y++)
                {
                    int cols = 1 << x | 1 << y, inside = HeroesIn(g, cols), n = Bits(inside); if (n == 0 || n > CurtainMost) continue;
                    bool open = true; for (int j = 0; j < g.gems.Length; j++) if (HeroAt(g, j) >= 0 && (inside >> g.hpc[j] & 1) != 0 && !CanStepOut(g, j, cols)) open = false;
                    if (!open) continue; n = Math.Min(n, 2); if (n > most) { most = n; l.Clear(); } if (n == most) l.Add(cols);
                }
            if (l.Count == 0) return;
            b.Curtain = l[Pick(g, l.Count)]; b.Behind = HeroesIn(g, b.Curtain); b.Target = -1; b.Mdmg = 0; b.MegaNeed = Bits(b.Behind);
            Ev(g, E("curtain").Add("op", "drop").Add("cols", b.Curtain).Add("in", b.Behind).Add("n", Bits(b.Behind)));
        }
        // Looked at whenever hero pieces may have moved. A hero who came out gets some charge, once each time the curtains fall. With
        // nobody left behind them the curtains tear, Void Verdict stops and the boss is dazed.
        static void LookBehind(Game g)
        {
            if (g.hpc == null || !CurtainsUp(g)) return; var b = g.boss; int was = b.Behind, now = HeroesIn(g, b.Curtain); foreach (int s in g.hpq) if ((was >> s & 1) != 0 && g.team[s].Hp > 0) now |= 1 << s;   // matched behind the curtain, not back yet: still his
            if (was == now) return; b.Behind = now;
            for (int s = 0; s < g.team.Length; s++)
            {
                int bit = 1 << s; if (((was ^ now) & bit) == 0) continue; bool went = (now & bit) != 0;
                Ev(g, E("curtain").Add("op", went ? "in" : "out").Add("slot", s).Add("j", HeroCell(g, s)).Add("n", Bits(now)));
                if (went || (b.Freed & bit) != 0 || g.team[s].Hp <= 0) continue;
                b.Freed |= bit; AddCharge(g, g.team[s], g.team[s].Need * CurtainCharge);
            }
            if (now != 0) return;
            b.Broken = true; g.vuln = Math.Max(g.vuln, BrkMoves + 1); Ev(g, E("megabreak").Add("counter", true).Add("curtain", true));
        }
        /// <summary>This boss's mega takes the names of heroes: The Last Folio (docs/dusk-boss.md).
        /// It takes the place of the curtains, of the boss counter, of damage to break the mega, and of every piece this boss places.</summary>
        public static bool NamesOn(Lab lab, BossDef d) => d != null && d.Pages > 0;
        /// <summary>Pages lie on the board: the mega is charging and not stopped.</summary>
        public static bool PagesOut(Game g) { var b = g.boss; return b != null && b.Pages != null && b.Pages.Count > 0 && b.Kind == "mega" && !b.Broken && !g.over; }
        /// <summary>The colour the page on this square wants, or -1 when no page lies there.</summary>
        public static int PageWants(Game g, int j) { if (!PagesOut(g)) return -1; int i = g.boss.Pages.IndexOf(j); return i < 0 ? -1 : g.team[g.boss.PageOf[i]].C; }
        /// <summary>Would swapping the gems on a and b bring a page the gem it wants? Such a swap is a move even without a match.</summary>
        public static bool GivesPage(Game g, int a, int b) => PagesOut(g) && (PageWants(g, a) == g.gems[b] || PageWants(g, b) == g.gems[a]);
        // The mega starts to charge: a page for each of b.D.Pages standing heroes, on a square whose own gem is another colour, with the nearest
        // gem it wants at most NameSteps away. One step away means the board it lands on always has a swap that gives it back.
        public static void LayPages(Game g)
        {
            var b = g.boss; if (!NamesOn(g.lab, b.D)) return; var at = new List<int>(); var of = new List<int>(); var heroes = Living(g).Where(h => !h.Bench && !(g.ban != null && g.ban.C == h.C)).ToList();
            while (at.Count < b.D.Pages && heroes.Count > 0)
            {
                int n = Pick(g, heroes.Count); var h = heroes[n]; heroes.RemoveAt(n); var l = new List<int>();
                for (int j = 0; j < g.gems.Length; j++)
                {
                    if (g.gems[j] == h.C || FixedCell(g, j) || at.Contains(j)) continue; int near = 99;
                    for (int i = 0; i < g.gems.Length; i++) if (g.gems[i] == h.C && !FixedCell(g, i)) near = Math.Min(near, Math.Abs(i / Gemc - j / Gemc) + Math.Abs(i % Gemc - j % Gemc));
                    if (near <= NameSteps) l.Add(j);
                }
                var own = l.Where(j => at.All(o => o % Gemc != j % Gemc)).ToList(); if (own.Count > 0) l = own;   // a page that folds up moves its column, so each gets a column of its own
                if (l.Count > 0) { at.Add(l[Pick(g, l.Count)]); of.Add(h.Slot); }
            }
            if (at.Count == 0) return;
            b.Pages = at; b.PageOf = of; b.Target = -1; b.Mdmg = 0; b.MegaNeed = at.Count; Ev(g, E("page").Add("op", "lay").Add("cells", at.ToList()).Add("slots", of.ToList()));
        }
        // The player's own hand put gems on a and b: a page under one of them that wants its colour folds up and takes the gem with it, so the
        // column falls. With no page left the mega stops and the boss is dazed. No falling gem and no blast comes here.
        static void GiveNames(Game g, int a, int b)
        {
            if (!PagesOut(g)) return; var B = g.boss; var took = new List<int>();
            foreach (int j in a == b ? new[] { a } : new[] { a, b })
            {
                if (PageWants(g, j) != g.gems[j]) continue; int i = B.Pages.IndexOf(j), s = B.PageOf[i]; B.Pages.RemoveAt(i); B.PageOf.RemoveAt(i); B.Mdmg++; took.Add(j);
                Ev(g, E("page").Add("op", "back").Add("j", j).Add("slot", s).Add("n", B.Pages.Count));
            }
            if (took.Count == 0) return;
            if (!g.res.Fuse) AddPop(g, new Pop { At = took[0], Kind = 7, K = g.gems[took[0]], Cells = took });
            if (B.Pages.Count == 0) NamesGiven(g);
        }
        static void NamesGiven(Game g) { g.boss.Broken = true; g.vuln = Math.Max(g.vuln, BrkMoves + 1); Ev(g, E("megabreak").Add("counter", true).Add("names", true)); }
        // Eclipse (Wren) breaks every gem of her colour and stops new ones for two swaps, so nobody could answer a page of that colour: it folds up by itself.
        static void PagesBanned(Game g, int c)
        {
            if (!PagesOut(g)) return; var B = g.boss; int n = B.Pages.Count;
            for (int i = n - 1; i >= 0; i--)
            {
                int s = B.PageOf[i], j = B.Pages[i]; if (g.team[s].C != c) continue; B.Pages.RemoveAt(i); B.PageOf.RemoveAt(i); B.Mdmg++;
                Ev(g, E("page").Add("op", "back").Add("j", j).Add("slot", s).Add("n", B.Pages.Count));
            }
            if (B.Pages.Count == 0 && n > 0) NamesGiven(g);
        }
        static bool IsEmber(Piece p) => p != null && p.K == "ember";
        /// <summary>The embers on the board.</summary>
        public static int EmberCount(Game g) { int n = 0; if (g.piece != null) foreach (var p in g.piece) if (IsEmber(p)) n++; return n; }
        /// <summary>Lab 'spread': what Wildfire takes off every hero if it lands now, as a share of full health.</summary>
        public static double EmberShare(Game g) => SpreadHit * Math.Min(SpreadCap, EmberCount(g));
        static readonly int[] Side = { -Gemc, 1, Gemc, -1 };
        /// <summary>The cell on side s of j (0 up, 1 right, 2 down, 3 left), or -1 off the board.</summary>
        public static int SideCell(Game g, int j, int s)
        {
            int r = j / Gemc, c = j % Gemc;
            if ((s == 0 && r == 0) || (s == 2 && r == g.GR - 1) || (s == 1 && c == Gemc - 1) || (s == 3 && c == 0)) return -1;
            return j + Side[s];
        }
        // A cell the fire can take: a gem with no piece, no ice and no hero piece on it.
        static bool Burnable(Game g, int j) => j >= 0 && g.piece[j] == null && g.ice[j] == 0 && g.gems[j] >= 0 && HeroAt(g, j) < 0;
        /// <summary>The sparks the board shows: each ember that spreads after this move, and the cell it spreads to.</summary>
        public static List<(int from, int to)> Sparks(Game g)
        {
            var l = new List<(int, int)>(); if (g.piece == null) return l;
            for (int j = 0; j < g.piece.Length; j++) { var p = g.piece[j]; if (IsEmber(p) && p.Spark >= 0) { int t = SideCell(g, j, p.Spark); if (t >= 0) l.Add((j, t)); } }
            return l;
        }
        // The first attack of a Wildfire cycle lights SpreadSeed embers, whatever the attack is.
        static void SeedEmbers(Game g)
        {
            var free = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (Burnable(g, j)) free.Add(j);
            // straight on, not through PlaceIn: an ember never blocks a swap, so its plays check would only refuse on a board
            // that already has few plays
            for (int i = 0; i < SpreadSeed && EmberCount(g) < SpreadCap && free.Count > 0; i++)
            {
                int at = Pick(g, free.Count), j = free[at]; free.RemoveAt(at); g.piece[j] = new Piece { K = "ember", N = 0 };
                g.Pst("placed"); g.Pst("p_ember"); Ev(g, E("piece").Add("op", "place").Add("k", "ember").Add("j", j).Add("by", "seed"));
            }
            PlanSparks(g);
        }
        // Picks the sparks for the next move, a move ahead so the board can show them: SpreadMoves embers, each toward a side
        // the fire can take, never two on one cell, never past SpreadCap.
        static void PlanSparks(Game g)
        {
            var l = new List<(int j, int s)>();
            for (int j = 0; j < g.piece.Length; j++)
            {
                var p = g.piece[j]; if (!IsEmber(p)) continue; p.Spark = -1;
                for (int s = 0; s < 4; s++) { int t = SideCell(g, j, s); if (t >= 0 && Burnable(g, t)) l.Add((j, s)); }
            }
            int n = Math.Min(SpreadMoves, SpreadCap - EmberCount(g));
            for (int i = 0; i < n && l.Count > 0; i++)
            {
                var at = l[Pick(g, l.Count)]; g.piece[at.j].Spark = at.s; int t = SideCell(g, at.j, at.s);
                l.RemoveAll(x => x.j == at.j || SideCell(g, x.j, x.s) == t);
            }
        }
        // One move of the boss's clock: every ember with a spark lights the gem it points at. The spark rode the ember as it
        // fell; an ember put out took its spark with it. When the cell it points at is taken by now, it takes another side.
        static void SpreadEmbers(Game g)
        {
            var go = new List<(int j, int s)>();
            for (int j = 0; j < g.piece.Length; j++) { var p = g.piece[j]; if (IsEmber(p) && p.Spark >= 0) { go.Add((j, p.Spark)); p.Spark = -1; } }
            foreach (var (j, s) in go)
            {
                if (EmberCount(g) >= SpreadCap) break;
                int t = SideCell(g, j, s);
                if (t < 0 || !Burnable(g, t))
                {
                    var alt = new List<int>(); for (int q = 0; q < 4; q++) { int u = SideCell(g, j, q); if (u >= 0 && Burnable(g, u)) alt.Add(u); }
                    if (alt.Count == 0) continue; t = alt[Pick(g, alt.Count)];
                }
                g.piece[t] = new Piece { K = "ember", N = 0 }; g.Pst("spread");
                Ev(g, E("piece").Add("op", "spread").Add("k", "ember").Add("j", t).Add("from", j));
            }
            PlanSparks(g);
        }
        // Wildfire burns up every ember left; the next cycle starts clean.
        static void BurnOut(Game g)
        {
            for (int j = 0; j < g.piece.Length; j++) if (IsEmber(g.piece[j])) { g.piece[j] = null; Ev(g, E("piece").Add("op", "clear").Add("k", "ember").Add("j", j).Add("by", "wildfire")); }
        }
        // Lab 'spread': an ember put out says by which link of the move (1 is the player's own match, later ones falling gems) and
        // whether an ability's clear did it.
        static GameEvent Doused(Game g, GameEvent e, bool cast)
        {
            if (!SpreadOn(g.lab, g.boss.D) || g.res == null) return e;
            g.Pst(cast ? "embers_cast" : g.res.Chain <= 1 ? "embers_you" : "embers_fall");
            return e.Add("chain", g.res.Chain).Add("cast", cast);
        }
        // Boss pieces on the board, for the PieceMax cap. Embers under 'spread' have their own cap.
        static int BossPieces(Game g) { bool s = SpreadOn(g.lab, g.boss.D); int n = 0; foreach (var p in g.piece) if (p != null && p.K != "cage" && !(s && p.K == "ember")) n++; return n; }
        /// <summary>Lab 'counter': the mega being planned marks its patch, lying or standing, away from shells when it can (a
        /// shelled gem needs two matches next to it first). Does nothing with the switch off.</summary>
        public static void MarkCounter(Game g)
        {
            var b = g.boss; if (!MarksOn(g.lab, b.D)) return; bool roots = RootsOn(g.lab, b.D);
            List<int> best = null; int few = 99;
            for (int n = 0; n < 12 && few > 0; n++)
            {
                bool lying = Pick(g, 2) == 0; int w = roots ? RootStart : lying ? MarkLong : MarkWide, t = roots ? RootStart : lying ? MarkWide : MarkLong, r = Pick(g, g.GR - t + 1), c = Pick(g, Gemc - w + 1); var l = new List<int>();
                for (int y = 0; y < t; y++) for (int x = 0; x < w; x++) l.Add((r + y) * Gemc + c + x);
                int shells = l.Count(j => Shelled(g, j)); if (shells < few) { few = shells; best = l; }
            }
            b.Marks = best; b.Mdmg = 0; b.MegaNeed = roots ? RootMost : best.Count; Ev(g, E("marks").Add("cells", new List<int>(best)).Add("roots", roots));
            if (roots) { b.Mdmg = b.MegaNeed - best.Count; PlanRoot(g); }
        }
        // Lab 'roots': one shoot at a time, picked a move ahead so the board can show it. It leaves from a root still standing
        // for a square beside it that is not shelled; clear that root first and the shoot withers.
        static void PlanRoot(Game g)
        {
            var b = g.boss; b.RootTo = b.RootFrom = -1; if (b.Marks == null || b.Marks.Count >= RootMost) return;
            var l = new List<(int from, int to)>();
            for (int i = 0; i < g.gems.Length; i++) if (b.Marks.Contains(i)) for (int j = 0; j < g.gems.Length; j++) if (GemAdj(i, j) && !b.Marks.Contains(j) && !Shelled(g, j)) l.Add((i, j));
            if (l.Count == 0) return; var at = l[Pick(g, l.Count)]; b.RootFrom = at.from; b.RootTo = at.to;
        }
        // One move of the boss's clock: the shoot becomes a root, if the root it came from still stands, and the next is picked.
        static void GrowRoot(Game g)
        {
            var b = g.boss; if (!RootsOn(g.lab, b.D) || MarksLeft(g) == 0) return;
            if (b.RootTo >= 0 && b.Marks.Contains(b.RootFrom) && !b.Marks.Contains(b.RootTo) && b.Marks.Count < RootMost)
            { b.Marks.Add(b.RootTo); b.Mdmg = b.MegaNeed - b.Marks.Count; Ev(g, E("rootgrow").Add("from", b.RootFrom).Add("to", b.RootTo)); }
            PlanRoot(g);
        }
        /// <summary>The marked squares the charging mega still has; 0 when it has none, is stopped, or the switch is off.</summary>
        public static int MarksLeft(Game g) { var b = g.boss; return b != null && MarksOn(g.lab, b.D) && b.Kind == "mega" && !b.Broken && b.Marks != null ? b.Marks.Count : 0; }
        // Any gem that leaves a marked square clears the mark: matched, blasted or broken by an ability. The last one stops the
        // mega and dazes the boss. What was left of the wait still runs, so being early buys free moves.
        static void CounterClear(Game g, bool[] gone)
        {
            if (MarksLeft(g) == 0) return;
            var b = g.boss; var hit = b.Marks.Where(j => gone[j]).ToList(); if (hit.Count == 0) return;
            b.Marks.RemoveAll(j => gone[j]); b.Mdmg = b.MegaNeed - b.Marks.Count; Ev(g, E("unmark").Add("cells", hit).Add("left", b.Marks.Count));
            if (!b.Marks.Contains(b.RootFrom)) b.RootTo = b.RootFrom = -1;
            if (b.Marks.Count == 0) { b.Broken = true; g.vuln = Math.Max(g.vuln, BrkMoves + 1); Ev(g, E("megabreak").Add("counter", true)); }
        }
        // Moves of damage the Colossus remembers (g.hist), not counting the move in play (g.mv).
        public const int HistLen = 5;
        // The living hero who dealt the most over the window, or -1. At the hit (atHit) the window is g.hist as Tick left it:
        // the move that just ended went in and the oldest dropped out. Before that (the telegraph, the bots) the window is
        // read as it will be at the hit: the move in play counts and the oldest move, which that shift drops, does not.
        // Reading all of g.hist there could mark one hero while the hit landed on another. Damage dealt later in the move,
        // and burn ticks in Tick itself, can still move the target; the view follows it and shows the jump.
        public static int TopDealer(Game g, bool atHit = false)
        {
            var sum = new double[5]; int skip = !atHit && g.hist.Count >= HistLen ? g.hist.Count - HistLen + 1 : 0;
            for (int m = skip; m < g.hist.Count; m++) for (int i = 0; i < 5; i++) sum[i] += g.hist[m][i];
            for (int i = 0; i < 5; i++) sum[i] += g.mv[i];
            int best = -1; foreach (var h in Living(g)) if (sum[h.Slot] > 0 && (best < 0 || sum[h.Slot] > sum[best])) best = h.Slot;
            return best;
        }
        // The living hero with the fullest bar (share of its need; ties: the lower slot), or -1. The veil aims at it.
        public static int FullestBar(Game g) { Hero best = null; foreach (var x in Living(g)) if (best == null || x.Charge / x.Need > best.Charge / best.Need) best = x; return best != null ? best.Slot : -1; }
        // Who the planned attack hits. The view, the HUD and the bots call it with atHit false and get the hero the hit will
        // pick if nothing else changes; BossAttack calls it with atHit true.
        public static int BossTarget(Game g, bool atHit = false) { var b = g.boss; if (b.Kind == "veil") return FullestBar(g); if (b.D.Rule == "topdmg" && Aimed(b) && b.Kind != "silence" && b.Kind != "slash") { int t = TopDealer(g, atHit); if (t >= 0) return t; } return b.Target; }
        static List<int> IceCells(Game g, List<int> cells, int thaw)
        {
            var set = new List<int>(); foreach (var j in cells) if (g.ice[j] == 0 && !Warm(g, j) && !Caged(g, j)) { g.ice[j] = thaw; set.Add(j); }
            while (set.Count > 0 && CountPlays(g) < MinPlays) { g.ice[set[set.Count - 1]] = 0; set.RemoveAt(set.Count - 1); }
            return cells.Where(j => g.ice[j] != 0).ToList();
        }
        static List<int> IceRandom(Game g, int n, int thaw) => IceCells(g, PickFree(g, n), thaw);
        // n distinct random cells that are not iced now (fewer when the board has fewer).
        static List<int> PickFree(Game g, int n)
        {
            var free = new List<int>(); for (int j = 0; j < g.ice.Length; j++) if (g.ice[j] == 0 && !Caged(g, j)) free.Add(j);
            var cells = new List<int>(); for (int i = 0; i < n && free.Count > 0; i++) { int at = Pick(g, free.Count); cells.Add(free[at]); free.RemoveAt(at); }
            return cells;
        }
        // The frost hit: the cells picked when it was planned (b.Frost), less any iced since, as IceRandom would skip them;
        // a frost that was never planned (a piece turn falling back to frost, a test setting the kind) picks now.
        static List<int> IcePlanned(Game g, int n, int thaw)
        {
            var plan = g.boss.Frost; g.boss.Frost = null;
            if (plan == null) return IceRandom(g, n, thaw);
            return IceCells(g, plan.Where(j => j >= 0 && j < g.ice.Length && g.ice[j] == 0).ToList(), thaw);
        }
        static bool PlacePiece(Game g, string kind)
        {
            if (BossPieces(g) >= PieceMax) { g.Pst("full"); return false; }
            var free = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (g.piece[j] == null && g.ice[j] == 0 && g.gems[j] >= 0 && HeroAt(g, j) < 0 && ((kind != "spike" && kind != "ember") || g.team[j % Gemc].Hp > 0)) free.Add(j);
            return PlaceIn(g, kind, free, kind == "ember" ? "embers" : null);
        }
        // Place one piece of this kind on a random cell of free (a list it consumes), keeping MinPlays plays open. by names a
        // board action ("root") on the event; null for a placed-piece attack.
        static bool PlaceIn(Game g, string kind, List<int> free, string by)
        {
            for (int tries = 0; tries < 10 && free.Count > 0; tries++)
            {
                int at = Pick(g, free.Count), j = free[at]; free.RemoveAt(at);
                g.piece[j] = new Piece { K = kind, N = kind == "spike" ? PieceFuse : kind == "ember" ? EmberFuse : kind == "shell" ? ShellHits : 1 };
                if (CountPlays(g, MinPlays) < MinPlays) { g.piece[j] = null; continue; }
                g.Pst("placed"); g.Pst("p_" + kind); var e = E("piece").Add("op", "place").Add("k", kind).Add("j", j); if (by != null) e.Add("by", by); Ev(g, e); return true;
            }
            return false;
        }
        // Root (Hollow Colossus, RootShells): with Boss pieces on, a strike or a slash (its root slam) puts shells over gems in
        // the struck hero's column, within the piece cap.
        static void Root(Game g, Hero h)
        {
            int n = g.boss.D.RootShells; if (n <= 0 || !g.lab.pieces || g.over || h == null || h.Hp <= 0) return;
            for (int i = 0; i < n; i++)
            {
                if (BossPieces(g) >= PieceMax) { g.Pst("full"); return; }
                var free = new List<int>(); for (int r = 0; r < g.GR; r++) { int j = r * Gemc + h.Slot; if (g.piece[j] == null && g.ice[j] == 0 && g.gems[j] >= 0 && HeroAt(g, j) < 0) free.Add(j); }
                if (!PlaceIn(g, "shell", free, "root")) return;
            }
        }
        static void PieceTick(Game g)
        {
            var b = g.boss; var D = b.D;
            for (int j = 0; j < g.piece.Length; j++)
            {
                var p = g.piece[j]; if (p == null || (p.K != "spike" && p.K != "ember") || (p.K == "ember" && SpreadOn(g.lab, D)) || --p.N > 0) continue;   // embers under 'spread' feed Wildfire instead
                bool ember = p.K == "ember";
                g.piece[j] = null; g.Pst(ember ? "burned" : "exploded"); int col = j % Gemc; var h = g.team[col];
                Ev(g, E("piece").Add("op", "boom").Add("k", p.K).Add("j", j).Add("slot", col));
                double x = ember ? D.EmberBurn : D.Spike != 0 ? D.Spike : 1.5;
                if (h.Hp > 0) { HurtHero(g, h, D.Strike * x * BossPower(g) * g.dmgMul, 0); if (g.over) return; }
            }
            if (g.lab.wants) FlushHurt(g);
        }
        static void PieceHit(Game g, int j, bool cast = false)
        {
            var p = g.piece[j]; if (p == null) return;
            if (p.K == "spike") { g.piece[j] = null; g.Pst("defused"); Ev(g, E("piece").Add("op", "defuse").Add("k", "spike").Add("j", j)); }
            else if (p.K == "ember") { g.piece[j] = null; g.Pst("doused"); Ev(g, Doused(g, E("piece").Add("op", "defuse").Add("k", "ember").Add("j", j), cast)); }
            else if (p.K == "eye") { g.piece[j] = null; g.Pst("eyes"); Ev(g, E("piece").Add("op", "clear").Add("k", "eye").Add("j", j)); }
            else if (p.K == "shell")
            {
                g.Pst("hits");
                if (--p.N <= 0) { g.piece[j] = null; g.Pst("cracked"); var h = g.team[j % Gemc]; if (h.Hp > 0) AddCharge(g, h, ShellCharge); Ev(g, E("piece").Add("op", "crack").Add("k", "shell").Add("j", j).Add("slot", j % Gemc)); }
                else Ev(g, E("piece").Add("op", "dent").Add("k", "shell").Add("j", j));
            }
        }
        static void Hush(Game g, Hero h, int moves)
        {
            h.Charge = 0; h.Hush = moves; if (h.Queued) { h.Queued = false; g.queue.RemoveAll(q => q == h.Slot); } Ev(g, E("hush").Add("c", h.C).Add("slot", h.Slot));
        }
        // Veil (Veil Tyrant, VeilSwaps): the colour of its target, the living hero with the fullest bar (BossTarget, so the
        // telegraph shows it), stops falling for VeilSwaps swaps, through the same ban as Wren's Eclipse. It does nothing while
        // a ban is already on, or when that colour is the only one left standing.
        static void Veil(Game g, Hero best)
        {
            int n = g.boss.D.VeilSwaps; if (n <= 0 || g.ban != null) return;
            if (best == null || best.Hp <= 0 || !Living(g).Any(x => x.C != best.C)) return;
            g.ban = new Ban { C = best.C, Left = n }; Ev(g, E("veil").Add("c", best.C).Add("slot", best.Slot).Add("swaps", n));
        }
        /// <summary>Moves made on this boss, the swaps of a Rush included, so a Rush does not put its anger off.</summary>
        public static int BossMoves(Game g) => g.made - g.boss.From;
        static void CountMove(Game g) { g.made++; if (g.pair) g.pair = false; else g.turn++; if (BossMoves(g) == RageAfter + 1) Ev(g, E("rage")); }
        public static bool Raging(Game g) => BossMoves(g) > RageAfter;
        /// <summary>What the boss's hits have grown to: Grow for each attack so far, and RageGrow for each move past RageAfter.
        /// So a team that only stalls goes down in the end, however well it heals.</summary>
        public static double BossPower(Game g) => JsMath.PowInt(g.boss.D.Grow, g.boss.N) * JsMath.PowInt(RageGrow, Math.Max(0, BossMoves(g) - RageAfter));
        static void BossAttack(Game g)
        {
            var b = g.boss; var D = b.D; double mul = BossPower(g) * g.dmgMul; var M = D.Mega; string k = b.Kind;
            bool spread = SpreadOn(g.lab, D);
            if (spread && b.N % MegaEvery == 0) SeedEmbers(g);   // first, so a piece turn opening the cycle seeds too
            if (k == "mega" && spread && EmberCount(g) == 0)
            {
                // Lab 'spread': no ember left, so Wildfire fizzles and the swarm is dazed (this Tick's own count-down is done)
                g.megaFizz++; g.vuln = Math.Max(g.vuln, BrkMoves); Ev(g, E("megafizz").Add("embers", true)); b.N++; PlanAttack(g); return;
            }
            if (k == "piece")
            {
                if (PlacePiece(g, b.Pk)) { Ev(g, E("bossatk").Add("kind", "piece").Add("sweep", false).Add("target", -1).Add("pk", b.Pk)); b.Pn++; b.N++; b.NN++; PlanAttack(g); return; }
                k = b.Kind = b.Alt; b.Pn++; var L0 = Living(g); b.Target = Aimed(b) && L0.Count > 0 ? L0[Pick(g, L0.Count)].Slot : -1;
            }
            if (k == "mega" && b.Broken) { g.megaFizz++; Ev(g, E("megafizz")); b.N++; PlanAttack(g); return; }
            int tg = BossTarget(g, true);
            Hero h = tg >= 0 ? g.team[tg] : null; if (tg >= 0 && h.Hp <= 0) { var L = Living(g); h = L[Pick(g, L.Count)]; }
            bool sweepy = k == "sweep" || k == "frost" || k == "drain" || (k == "mega" && M.Kind == "sweep");
            // the hero who will guard a strike, worked out before the hit (after it the guard may be under 30%), so the view
            // sends the attack where the rules land it
            bool strikes = h != null && (k == "mega" ? M.Kind != "sweep" : k != "sweep" && k != "frost" && k != "slash" && k != "drain" && k != "veil" && k != "silence");
            var guard = strikes && (k == "mega" || CoverOf(g, h) == null) ? GuardOf(g, h) : null;
            var atk = E("bossatk").Add("kind", k).Add("sweep", sweepy).Add("target", h != null ? h.Slot : -1).Add("guard", guard != null ? guard.Slot : -1);
            if (k == "mega" && spread) atk.Add("embers", Math.Min(SpreadCap, EmberCount(g)));
            Ev(g, atk);
            if (k == "mega")
            {
                g.megaLanded++;
                double left = MarksOn(g.lab, D) && b.Marks != null ? (double)b.Marks.Count / b.MegaNeed : b.Wall >= 0 ? 1 - b.Mdmg / b.MegaNeed : -1;   // the share of the marks not cleared
                double share = spread ? EmberShare(g) : -1;   // Lab 'spread': a share of full health for each ember left
                if (spread) BurnOut(g);
                if (b.Curtain != 0)
                {
                    // Lab 'curtain': every hero still behind a curtain is struck and silenced, nobody else
                    var slots = Enumerable.Range(0, g.team.Length).Where(s => (b.Behind >> s & 1) != 0 && g.team[s].Hp > 0).ToList(); atk.Add("slots", slots);
                    foreach (int s in slots) { var x = g.team[s]; HurtHero(g, x, x.Max * CurtainHit, 0, true); if (g.over) return; if (x.Hp > 0) Hush(g, x, D.HushMoves); }
                    h = null;
                }
                else if (b.Pages != null)
                {
                    // The Last Folio: every hero whose page is still open is struck and silenced, nobody else
                    var slots = b.PageOf.Where(s => g.team[s].Hp > 0).ToList(); atk.Add("slots", slots);
                    foreach (int s in slots) { var x = g.team[s]; HurtHero(g, x, x.Max * NameHit, 0, true); if (g.over) return; if (x.Hp > 0) Hush(g, x, D.HushMoves); }
                    h = null;
                }
                else if (b.Fires != null)
                {
                    // Lab 'lure': only the heroes over a column with fire in it are hit
                    var cols = Enumerable.Range(0, Gemc).Where(c => Burning(g, c)).ToList(); atk.Add("cols", cols);
                    foreach (int c in cols) if (g.team[c].Hp > 0) { HurtHero(g, g.team[c], g.team[c].Max * FireHit, 0, true); if (g.over) return; }
                }
                else if (M.Kind == "sweep") { foreach (var x in Living(g)) { HurtHero(g, x, share >= 0 ? x.Max * share : left >= 0 ? x.Max * CounterSweep * left : D.Sweep * M.Mul * mul, 0, true); if (g.over) return; } }
                else if (h != null) { var hit = StrikeHero(g, h, left >= 0 ? h.Max * CounterHit * left : D.Strike * M.Mul * mul, D.Drain, true); if (g.over) return; Root(g, hit); h = hit; }   // whoever guarded took the hit, and the silence with it
                if (M.Ice != 0) Ev(g, E("frost").Add("cells", IceRandom(g, M.Ice, D.Thaw)));
                if (M.Hush && h != null && h.Hp > 0) Hush(g, h, D.HushMoves);
            }
            else if (k == "sweep")
            {
                foreach (var x in Living(g)) HurtHero(g, x, D.Sweep * mul, 0);
                // Embers (Cinder Swarm): with Boss pieces on, a sweep lights gems that burn their column's hero if left.
                if (!g.over && g.lab.pieces && !spread && !LureOn(g.lab, D)) for (int i = 0; i < D.Embers; i++) if (!PlacePiece(g, "ember")) break;   // under 'spread' the cycle's seeding lights them
            }
            else if (k == "frost")
            {
                foreach (var x in Living(g)) { HurtHero(g, x, D.Frost * mul, 0); if (g.over) return; }
                Ev(g, E("frost").Add("cells", IcePlanned(g, D.Ice, D.Thaw)));
            }
            else if (k == "slash" && h != null)
            {
                if (!Covered(g, h)) HurtHero(g, h, D.Slash * mul, 0);
                if (!g.over) Root(g, h);   // the root slam grows its shell before the column freezes
                if (!g.over) { var col = new List<int>(); for (int r = 0; r < g.GR; r++) col.Add(r * Gemc + h.Slot); Ev(g, E("frost").Add("cells", IceCells(g, col, D.SlashThaw)).Add("col", h.Slot)); }
            }
            else if (k == "drain")
            {
                foreach (var x in Living(g)) { if (!x.Queued) x.Charge *= 1 - D.DrainAll; }
                Ev(g, E("drainall"));
            }
            else if (k == "veil") Veil(g, h);
            else if (k == "silence" && h != null)
            {
                if (!Covered(g, h)) HurtHero(g, h, D.Strike * 0.6 * mul, 0);
                if (h.Hp > 0) Hush(g, h, D.HushMoves);
            }
            else if (h != null) { var hit = StrikeHero(g, h, D.Strike * mul, D.Drain); Root(g, hit); }
            if (g.over) return;
            b.N++; if (k != "mega") b.NN++; PlanAttack(g);
        }
        // Shields by source: the same source refreshes up to its size, different sources stack.
        static void AddShield(Hero h, string src, double p)
        {
            var e = h.ShSrc.Find(s => s.Key == src); double cur = e != null ? e.Val : 0;
            if (p > cur) { if (e != null) e.Val = p; else h.ShSrc.Add(new ShieldSrc { Key = src, Val = p }); h.Shield += p - cur; }
        }
        // Guard passive (Orrin Stonevow): a strike aimed at a neighbouring slot lands on the guard instead, at half damage, while the guard is over 30% health.
        // Returns the hero the strike landed on.
        static Hero StrikeHero(Game g, Hero h, double d, double drain, bool mega = false)
        {
            if (!mega && Covered(g, h)) return h;
            var x = GuardOf(g, h);
            if (x != null)
            {
                Ev(g, E("guard").Add("slot", x.Slot).Add("from", h.Slot)); int was = x.Blocks; HurtHero(g, x, d * 0.5, drain, mega);
                if (x.Blocks == was) Block(g, x);   // he stood in for a neighbour: that is a block with or without a shield up
                return x;
            }
            HurtHero(g, h, d, drain, mega);
            return h;
        }
        /// <summary>Cover (Orrin's piece): the hero whose working piece stands under h with its cover still ready, or null.</summary>
        public static Hero CoverOf(Game g, Hero h)
        {
            if (g.hpc != null && h != null) foreach (var x in g.team) { int j = x.CoverUsed ? -1 : PowerCell(g, x.Slot, "cover"); if (j >= 0 && j % Gemc == h.Slot) return x; }
            return null;
        }
        // An attack aimed at one hero that a Cover takes: no damage, and the cover is spent until its hero casts.
        static bool Covered(Game g, Hero h)
        {
            var x = CoverOf(g, h); if (x == null) return false;
            x.CoverUsed = true; Ev(g, PowerEvent(g, HeroCell(g, x.Slot), x.Slot, "cover").Add("for", h.Slot)); Block(g, x); return true;
        }
        // Shield Bash (Orrin) counts what he blocked: a strike he took for a neighbour, one his piece covered, or a hit his own shield took part of.
        static void Block(Game g, Hero x)
        {
            if (x.Sp.Kind != "riposte" || x.Hp <= 0 || x.Blocks >= (int)x.Sp.Cap) return;
            x.Blocks++; Ev(g, E("blocked").Add("slot", x.Slot).Add("n", x.Blocks).Add("cap", (int)x.Sp.Cap));
        }
        // The guard hero next to h who takes a strike aimed at h, or null.
        static Hero GuardOf(Game g, Hero h)
        {
            foreach (int dd in new[] { -1, 1 })
            {
                int s = h.Slot + dd; if (s < 0 || s >= g.team.Length) continue; var x = g.team[s];
                if (x.Passive == "guard" && x.Hp > 0 && x.Hp > x.Max * 0.3) return x;
            }
            return null;
        }
        static void HurtHero(Game g, Hero h, double d, double drain, bool mega = false)
        {
            if (g.hpc != null) d = Bark(g, h, d, mega);
            double a = Math.Min(h.Shield, d); h.Shield -= a; d -= a; h.Hp -= d;
            double left = a;
            for (int i = 0; i < h.ShSrc.Count; i++) { var s = h.ShSrc[i]; double t = Math.Min(left, s.Val); s.Val -= t; left -= t; if (s.Val <= 0) { h.ShSrc.RemoveAt(i); i--; } }
            double lost = drain != 0 && !h.Queued && d > 0 ? h.Charge * drain : 0; h.Charge -= lost;
            Ev(g, E("hurt").Add("c", h.C).Add("slot", h.Slot).Add("d", JsMath.Round(d)).Add("blocked", JsMath.Round(a)).Add("lost", lost));
            if (g.lab.wants && d > 0) g.hurtNow.Add(h.Slot);
            if (a > 0) Block(g, h);
            if (h.Hp <= 0)
            {
                g.fell = true; h.Downs++; h.Hp = 0; h.Rev = 0; h.Shield = 0; h.ShSrc = new List<ShieldSrc>(); Unqueue(g, h); Ev(g, E("down").Add("c", h.C).Add("slot", h.Slot)); AmbushGone(g, h.Slot, "fell");
                foreach (var r in g.ramps.ToList()) if (r.H == h) { g.ramps.Remove(r); Ev(g, E("ramp").Add("op", "lost").Add("kind", r.Kind).Add("c", r.C).Add("slot", h.Slot).Add("n", r.N)); }
                if (Living(g).Count == 0) EndFight(g, false);
                else if (g.res == null) EnsurePlay(g);
            }
        }
        /// <summary>A falling hero keeps its bar (17 Dec, the owner's word). A cast that was waiting goes back into it.</summary>
        static void Unqueue(Game g, Hero h)
        {
            if (!h.Queued) return;
            h.Queued = false; g.queue.RemoveAll(q => q == h.Slot); h.Charge = h.Need;
        }
        static void FlushHurt(Game g)
        {
            var hit = g.hurtNow; if (hit.Count == 0) return; g.hurtNow = new List<int>();
            foreach (var x in Living(g)) if (x.Want == "hurt" && hit.Any(s => s != x.Slot)) AddCharge(g, x, WantHurt);
        }
        /// <summary>The boss's own board puzzle (ice wall, swarm, curtains, pages) has already stopped this mega: a full Daze meter after that is a plain daze.</summary>
        public static bool PuzzleSolved(BossState b) => b.Kind == "mega" && b.Broken && (b.Wall >= 0 || b.Swarm >= 0 || b.Curtain != 0 || b.Pages != null);
        static void AddBreak(Game g, double amt)
        {
            var b = g.boss; if (g.over || !g.lab.@break || g.vault != null) return; b.Brk += amt;
            if (b.Brk >= b.BrkMax)
            {
                b.Brk = 0; g.vuln = BrkMoves + 1; g.breaks++;
                bool held = MarksLeft(g) > 0 || SpreadOn(g.lab, b.D) || WallUp(g) || SwarmOut(g) || CurtainsUp(g) || PagesOut(g);   // Lab 'counter' / 'spread': only the marks or the embers stop a mega; a daze buys time
                bool told = PuzzleSolved(b); if (b.Kind == "mega" && !held) b.Broken = true; else b.Timer += b.D.Turns;
                Ev(g, E("break").Add("mega", b.Kind == "mega" && !held && !told));
            }
        }
        // What a hit of d by colour c takes off the boss now.
        static double Lands(Game g, double d, int c)
        {
            if (g.hex > 0) d *= 1.5;
            if (g.vuln > 0) d *= BrkVuln;
            if (g.lab.elements) d *= ElMul(c, g.boss.D.El);
            return JsMath.Round(d);
        }
        /// <summary>Lab 'combo': the board has come to rest. The last link's multiplier counts for the whole move, so what the
        /// earlier links are short of lands now, as one hit of the hero who hit last.</summary>
        static void ComboEnd(Game g)
        {
            if (!g.lab.combo) return;
            double bse = g.potBase, mul = g.potMul, more = JsMath.Round(bse * mul) - g.potDealt; int links = g.potLinks, slot = g.potSlot, c = g.potC;
            PotOut(g); if (links == 0) return;
            more = links > 1 ? Math.Max(0, more) : 0;
            Ev(g, E("combo").Add("links", links).Add("base", bse).Add("mul", mul).Add("total", JsMath.Round(bse * mul)).Add("more", more));
            if (more > 0) HitBoss(g, more, c, false, slot, false, true);
        }
        static void PotOut(Game g) { g.potBase = g.potDealt = 0; g.potMul = 1; g.potLinks = 0; g.potSlot = -1; g.potC = 0; }
        // fin: the last hit of a combo, already worked out (ComboEnd).
        static double HitBoss(Game g, double d, int c, bool big, int slot, bool ab = false, bool fin = false, bool echo = false)
        {
            if (g.over) return 0;
            if (g.vault != null) { g.dealt += d; if (slot >= 0) g.mv[slot] += d; return 0; }   // nobody there to hurt
            double pot = -1, raw = d;
            if (!fin) { d = Lands(g, d, c); if (g.lab.combo && !ab && g.res != null) { pot = d / g.potMul; g.potBase += pot; g.potDealt += d; g.potSlot = slot; g.potC = c; } }
            if (g.lab.countswap && !fin && !ab && g.res != null) { g.res.Raw += raw / g.potMul; g.res.RawBy = slot; }
            if (d > g.bestHit) g.bestHit = d; var b = g.boss; double before = b.Hp / b.Max; b.Hp -= d; g.dealt += d; if (slot >= 0) g.mv[slot] += d;
            var hitEv = E("bosshit").Add("d", d).Add("c", c).Add("slot", slot).Add("big", big); if (pot >= 0) hitEv.Add("pot", pot); if (fin) hitEv.Add("fin", true); Ev(g, hitEv);
            if (b.Hp <= 0) { b.Hp = 0; g.killer = ab ? slot : -1; if (!g.single && g.stage < g.fights.Length - 1) NextBoss(g); else EndFight(g, true); return d; }
            if (!echo && g.ramps.Count > 0 && !g.lab.countswap) CountMark(g, raw, slot);
            if (b.Kind == "mega" && !b.Broken && b.Marks == null && !SpreadOn(g.lab, b.D) && !WallOn(g.lab, b.D) && b.Fires == null && b.Curtain == 0 && b.Pages == null) { b.Mdmg += d; if (b.Mdmg >= b.MegaNeed) { b.Broken = true; Ev(g, E("megabreak")); } }
            if (g.lab.@break && (g.lab.elements ? ElMul(c, b.D.El) == 1.5 : ab)) AddBreak(g, d);
            if (g.lab.boosts) foreach (var at in BoostAt) if (before >= at && b.Hp / b.Max < at) { g.pendingOffers++; g.offerWhy = "The boss is below " + Js.NumStr(JsMath.Round(at * 100)) + "% health."; }
            return d;
        }
        static void EndFight(Game g, bool won)
        {
            g.stars = won ? 1 + ((g.vault != null ? g.vault.Turned >= g.vault.Glasses : !g.fell) ? 1 : 0) + (g.made <= g.par ? 1 : 0) : 0;
            g.score = won ? Math.Floor(ScoreBase / Math.Max(1, g.made) * (1 + 0.25 * g.nCon)) : 0;
            g.over = true; g.won = won; g.endT = g.t; g.res = null; g.queue.Clear(); g.offer = null; g.pendingOffers = 0; Ev(g, E("over").Add("won", won));
        }

        static void AddCharge(Game g, Hero h, double amt)
        {
            if (h.Hush > 0 || g.lab.nocasts) return;
            if (g.rush > 0 && h.Sp.Kind == "frenzy" && !RushCharges) return;   // a Rush does not pay for the next one
            if (KilnOf(g, h) != null && !g.lab.tapfire) { h.Charge = Math.Min(h.Need, h.Charge + amt); return; }   // her next cast waits for this one's hit
            if (g.lab.tapfire)
            {
                bool was = h.Charge >= h.Need; h.Charge = Math.Min(h.Need, h.Charge + amt);
                if (!was && h.Charge >= h.Need) { h.HeldAt = g.made; h.Trig = g.own[h.C]; Ev(g, E("ready").Add("c", h.C).Add("slot", h.Slot)); }
                return;
            }
            h.Charge += amt;
            if (!h.Queued && h.Charge >= h.Need) { h.Charge -= h.Need; h.Queued = true; g.queue.Add(h.Slot); Ev(g, E("ready").Add("c", h.C).Add("slot", h.Slot)); }
            if (h.Queued && h.Charge > h.Need) h.Charge = h.Need;
        }
        public static bool BondedWith(Game g, Hero h)
        {
            foreach (int d in new[] { -1, 1 })
            {
                int s = h.Slot + d; if (s < 0 || s >= g.team.Length) continue; var x = g.team[s];
                if (x.Hp > 0 && (PartnerOf(h.C, h.Pick) == Data.Heroes[x.C][x.Pick] || PartnerOf(x.C, x.Pick) == Data.Heroes[h.C][h.Pick])) return true;
            }
            return false;
        }
        static bool FeatOk(Game g, Hero h) { int k = h.Pick % 3; return k == 0 ? h.Downs == 0 : k == 1 ? h.Fires >= 3 : g.killer == h.Slot; }
        public static List<string> FeatsEarned(Game g) => g.won ? g.team.Where(h => !h.Bench && FeatOk(g, h)).Select(h => h.Name).ToList() : new List<string>();
        public static bool CanFire(Game g, int slot) { if (slot < 0 || slot >= g.team.Length) return false; var h = g.team[slot]; return g.lab.tapfire && h.Hp > 0 && h.Hush <= 0 && h.Charge >= h.Need && KilnOf(g, h) == null && BoardFree(g); }
        public static bool FireHero(Game g, int slot)
        {
            if (!CanFire(g, slot)) return false;
            var h = g.team[slot]; h.Charge -= h.Need; g.cine = new Cine { C = h.C, Slot = slot, T = Data.Cine, Hit = false, Id = ++g.cineN }; Ev(g, E("cine").Add("c", h.C).Add("slot", slot));
            return true;
        }
        static void AddRev(Game g, Hero h, double amt) { if (h.Bench || h.Hp > 0) return;   // standing: the hit that beat the last boss already stood it up
            h.Rev += amt; if (h.Rev >= RiseNeed(g.lab)) Raise(g, h, h.Max * 0.25 * (g.con.Contains("halfheal") ? 0.5 : 1), "meter"); }
        static int CountGems(Game g, int c) { int s = 0; foreach (var k in g.gems) if (k == c) s++; return s; }
        // An ability clears cells through the next resolve step, so the pay, the blast event, pieces and gravity are the ones
        // every blast uses. A cast can land in the middle of a cascade: the clear then joins that cascade's next step.
        static void AddPop(Game g, Pop p)
        {
            if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false };
            if (g.res.Pops == null) g.res.Pops = new List<Pop>();
            g.res.Pops.Add(p);
        }
        // ---- ramp abilities (15 Dec, docs/abilities-new.md "Ramp round") ----
        // A new player move starts: the per-move gem counts start over, and the board's next settle ends a move.
        static void StartMove(Game g, bool second = false) { if (!second) Array.Clear(g.own, 0, g.own.Length); g.moveOpen = true; g.moveStage = g.stage; }
        // Double Step (Sola): while it runs, the first swap of each move is free if it makes a match or a fusion: no move is
        // counted, so the boss clock, the anger, the par, a ban and the ramps wait for the second one. The two are one turn.
        static Ramp StepRamp(Game g) { foreach (var r in g.ramps) if (r.Kind == "doublestep" && r.N > 0 && r.H.Hp > 0) return r; return null; }
        /// <summary>The next swap that makes a match costs no move (Double Step). Never in a Rush, whose swaps are free anyway.</summary>
        public static bool FreeSwapReady(Game g) => !(g.rush > 0) && StepRamp(g) != null;
        static void OpenFreeSwap(Game g)
        {
            var r = StepRamp(g); r.N = 0; g.turn++; g.pair = true; Array.Clear(g.own, 0, g.own.Length); StepEvent(g, r, false);
        }
        static void StepEvent(Game g, Ramp r, bool ready) => Ev(g, E("ramp").Add("op", "step").Add("kind", r.Kind).Add("c", r.C).Add("slot", r.H.Slot).Add("ready", ready).Add("n", r.N).Add("left", r.Left));
        // Gems of the caster's colour that count as "the match that triggered the cast". Bars fire by themselves: the cast
        // lands in the same move that filled the bar, so it is every gem of that colour matched in this move so far (the
        // rest of the cascade counts as it comes). Tap to fire: the bar waits, so it is the count of the move that filled it.
        static int TriggerGems(Game g, Hero h) => g.lab.tapfire ? h.Trig : g.own[h.C];
        // n gems of colour c were matched (a match group; gems a blast takes do not count).
        static void Matched(Game g, int c, int n)
        {
            g.own[c] += n;
            if (g.lab.tapfire) foreach (var x in g.team) if (x.C == c && x.HeldAt == g.made && x.Charge >= x.Need) x.Trig = g.own[c];
            foreach (var r in g.ramps) if (r.C == c && r.Kind != "wall" && !Holds(r) && r.Kind != "doublestep") RampAdd(g, r, n);
            foreach (var u in g.burns) if (u.Cap > 0 && u.C == c && u.Left > 0 && g.team[u.Slot].Hp > 0) StokeAdd(g, u, n);
        }
        static void RampAdd(Game g, Ramp r, int n)
        {
            int add = Math.Min(n, r.Cap - r.N); if (add <= 0) return;
            r.N += add;
            Ev(g, E("ramp").Add("op", "grow").Add("kind", r.Kind).Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("add", add).Add("cap", r.Cap).Add("left", r.Left));
            // the tide heals the standing as each gem is counted; it never raises the fallen, even with the Revive meter on
            // (the cast's own heal does, like every heal), or one long cascade would be a run of free revives
            if (r.Kind == "swell") { double hf = g.con.Contains("halfheal") ? 0.5 : 1; foreach (var x in g.team) if (x.Hp > 0) x.Hp = Math.Min(x.Max, x.Hp + x.Max * r.Per * add * hf); var log = LogOf(g, r.H, r.Kind); if (log != null) log.Heal += r.Per * add; }
        }
        static void StokeAdd(Game g, Burn u, int n)
        {
            u.Got += n;
            while (u.Extra < u.Cap && u.Got >= u.Need)
            {
                u.Got -= u.Need; u.Extra++; u.Left++;
                Ev(g, E("ramp").Add("op", "grow").Add("kind", "stoke").Add("c", u.C).Add("slot", u.Slot).Add("n", u.Extra).Add("add", 1).Add("cap", u.Cap).Add("left", u.Left));
            }
        }
        // A player move has ended (the board settled after a swap or a stash drop, or two heroes swapped places): every ramp
        // cast before that move began counts it, and one that has counted its last move pays off.
        static void RampMove(Game g)
        {
            if (g.sun != null && g.sun.Born < g.made && --g.sun.Left <= 0) SunOut(g);
            foreach (var r in g.ramps.ToList())
            {
                if (!g.ramps.Contains(r)) continue;
                bool step = r.Kind == "doublestep";   // it ends when she falls, and else has its free swap back for the next move
                if (!(step && r.H.Hp <= 0) && (r.Born >= g.made || --r.Left > 0)) { if (step && r.N == 0) { r.N = 1; StepEvent(g, r, true); } continue; }
                g.ramps.Remove(r); RampEnd(g, r); if (g.over) return;
            }
        }
        static void RampEnd(Game g, Ramp r)
        {
            Ev(g, E("ramp").Add("op", "end").Add("kind", r.Kind).Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("cap", r.Cap));
            double d = r.Kind == "surge" ? r.H.Atk * g.atkMul * r.Per * r.N : r.Kind == "kiln" ? KilnHit(g, r) : r.Kind == "countdown" ? CountHit(g, r) : 0; if (d <= 0) return;
            var log = LogOf(g, r.H, r.Kind); if (log != null) log.Hit += d;
            HitBoss(g, d, r.C, true, r.H.Slot, true, echo: r.Kind == "countdown");
            if (Holds(r) && !g.over && r.H.Hp > 0) AddCharge(g, r.H, 0);   // a bar that filled while she gathered fires now
        }
        // ---- the Lab's abilities of 16 Dec (docs/abilities-new.md "Third batch") ----
        // The log of the last ability, when it is this hero's and this kind; else null.
        static CastLog LogOf(Game g, Hero h, string kind) => g.last != null && g.last.By == h.Name && g.last.Kind == kind ? g.last : null;
        // Living Wall (Thorne): each gem of a match shields the living hero whose column it is in.
        static void WallMatch(Game g, List<int> cells)
        {
            foreach (var r in g.ramps)
            {
                if (r.Kind != "wall") continue;
                if (r.GotMade != g.turn) { r.GotMade = g.turn; r.Got = new double[5]; }
                var to = new List<int>(); const string src = "wall"; var log = LogOf(g, r.H, "wall");
                foreach (int j in cells)
                {
                    int s = j % Gemc; var x = g.team[s]; double add = Math.Min(r.Per, r.Cap - r.Got[s]); if (x.Hp <= 0 || add <= 0) continue;
                    var own = x.ShSrc.Find(e => e.Key == src); AddShield(x, src, (own != null ? own.Val : 0) + add);
                    r.Got[s] += add; r.N++; if (log != null) log.Sh[s] += add; if (!to.Contains(s)) to.Add(s);
                }
                if (to.Count > 0) Ev(g, E("ramp").Add("op", "grow").Add("kind", "wall").Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("to", to).Add("cap", r.Cap).Add("left", r.Left));
            }
        }
        // The ramp a hero is gathering (Kiln Pressure, Countdown), or null.
        static Ramp KilnOf(Game g, Hero h) { foreach (var r in g.ramps) if (Holds(r) && r.H == h) return r; return null; }
        // The two that gather for a while and then pay in one hit: the hero's next cast waits for it.
        static bool Holds(Ramp r) => r.Kind == "kiln" || r.Kind == "countdown";
        static double KilnHit(Game g, Ramp r) => r.H.Atk * g.atkMul * (r.Base + r.Per * r.N);
        // Countdown (Tamsin): what lands again as it stands, and a hit the boss just took (raw: before its own multipliers).
        static double CountHit(Game g, Ramp r) { double a = r.H.Atk * g.atkMul; return Math.Min(a * r.Cap, Math.Max(a * r.Base, r.Top)); }
        // The same in whole attacks of hers as they are now: the number the bomb shows.
        static int CountShown(Game g, Ramp r) => (int)JsMath.Round(CountHit(g, r) / (r.H.Atk * g.atkMul));
        static void CountMark(Game g, double raw, int slot)
        {
            foreach (var r in g.ramps)
            {
                if (r.Kind != "countdown" || raw <= r.Top) continue;
                double was = CountHit(g, r); r.Top = raw; double now = CountHit(g, r); if (now <= was) continue;
                r.N = CountShown(g, r);
                Ev(g, E("ramp").Add("op", "grow").Add("kind", "countdown").Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("add", 0).Add("from", slot).Add("cap", r.Cap).Add("left", r.Left));
            }
        }
        // A blast gem went off: one more for each kiln, until it is full.
        static void KilnBlast(Game g)
        {
            foreach (var r in g.ramps) if (r.Kind == "kiln" && r.N < r.Cap) { r.N++; Ev(g, E("ramp").Add("op", "grow").Add("kind", "kiln").Add("c", r.C).Add("slot", r.H.Slot).Add("n", r.N).Add("add", 1).Add("cap", r.Cap).Add("left", r.Left)); }
        }
        // She lets go early once her hit, as it stands, would bring the boss down.
        static void KilnEarly(Game g)
        {
            if (g.over || g.ramps.Count == 0) return;
            foreach (var r in g.ramps.ToList()) if (Holds(r) && g.ramps.Contains(r) && Lands(g, r.Kind == "kiln" ? KilnHit(g, r) : CountHit(g, r), r.C) >= g.boss.Hp) { g.ramps.Remove(r); RampEnd(g, r); if (g.over) return; }
        }
        // Cast Net (Pell): in each column the Tide gems sink to the bottom and the rest keep their order above them. Gems that
        // cannot move (ice, shells, locks) stay, and the others pass them; specials, hero pieces and boss pieces go with their
        // gem. Returns the rows each cell's gem came down (below 0: it rose), or null when nothing moved.
        static int[] SinkGems(Game g, int c)
        {
            int[] fall = null; var G = g.gems;
            for (int col = 0; col < Gemc; col++)
            {
                var at = new List<int>(); for (int r = 0; r < g.GR; r++) { int j = r * Gemc + col; if (!FixedCell(g, j)) at.Add(j); }
                var from = at.Where(j => G[j] != c).Concat(at.Where(j => G[j] == c)).ToList(); if (from.SequenceEqual(at)) continue;
                var take = from.Select(j => (G[j], g.sg[j], g.piece[j], g.prime[j], g.hpc != null ? g.hpc[j] : -1)).ToList();
                for (int i = 0; i < at.Count; i++)
                {
                    int j = at[i]; (G[j], g.sg[j], g.piece[j], g.prime[j], _) = take[i]; if (g.hpc != null) g.hpc[j] = take[i].Item5;
                    (fall ??= new int[G.Length])[j] = j / Gemc - from[i] / Gemc;
                }
            }
            return fall;
        }
        // High Tide (Mirel): the bottom row goes round to the top and the rest comes down one row. A column holding a gem that
        // cannot move (ice, shell, lock) stays as it is. Specials, hero pieces and boss pieces go with their gem. Returns the rows
        // each cell's gem came down (below 0: it rose), or null when no column could turn; cols gets the columns that did.
        static int[] TurnColumns(Game g, List<int> cols)
        {
            int[] fall = null; var G = g.gems; int last = g.GR - 1;
            for (int c = 0; c < Gemc; c++)
            {
                bool stuck = false; for (int r = 0; r <= last; r++) if (FixedCell(g, r * Gemc + c)) stuck = true; if (stuck) continue;
                int low = last * Gemc + c; var up = (G[low], g.sg[low], g.piece[low], g.prime[low], g.hpc != null ? g.hpc[low] : -1);
                fall ??= new int[G.Length]; cols.Add(c);
                for (int j = low; j >= Gemc; j -= Gemc)
                {
                    int a = j - Gemc; G[j] = G[a]; g.sg[j] = g.sg[a]; g.piece[j] = g.piece[a]; g.prime[j] = g.prime[a]; if (g.hpc != null) g.hpc[j] = g.hpc[a]; fall[j] = 1;
                }
                (G[c], g.sg[c], g.piece[c], g.prime[c], _) = up; if (g.hpc != null) g.hpc[c] = up.Item5; fall[c] = -last;
            }
            return fall;
        }
        // Heals the standing for a share of their health. Not HealAll: that would raise the fallen with the Revive switch on.
        static void HealLiving(Game g, double share) { double hf = g.con.Contains("halfheal") ? 0.5 : 1; foreach (var x in Living(g)) x.Hp = Math.Min(x.Max, x.Hp + x.Max * share * hf); }
        // Longshot (Lio): a match of three or four in a line that the player's swap made grows by one gem, the plain gem at one
        // end of it, recoloured. With no end that can grow the shot waits for the next match. The gem joins this match only, so
        // one further along in the same colour stays where it is; an end without one is taken first.
        static void Longshot(Game g, List<Group> groups)
        {
            Hero h = null; foreach (var x in g.team) if (x.Shots > 0 && x.Hp > 0) { h = x; break; } if (h == null) return;
            foreach (var gr in groups)
            {
                int n = gr.Cells.Count; if (h.Shots <= 0) return;
                if (n < 3 || n > 4 || (n == 4 && h.ShotPrism && !LongshotPrisms) || !(gr.Cells.Contains(g.res.A) || gr.Cells.Contains(g.res.B))) continue;
                bool row = gr.Cells.All(j => j / Gemc == gr.Cells[0] / Gemc), col = gr.Cells.All(j => j % Gemc == gr.Cells[0] % Gemc); if (!row && !col) continue;
                int step = row ? 1 : Gemc, lo = gr.Cells.Min(), hi = gr.Cells.Max();
                bool In(int a, int b) => b >= 0 && b < g.gems.Length && (!row || a / Gemc == b / Gemc);
                int best = -1; bool clean = false;
                foreach (var (end, to) in new[] { (hi, step), (lo, -step) })
                {
                    int b = end + to;
                    if (!In(end, b) || g.gems[b] == gr.K || g.sg[b] != 0 || g.prime[b] || g.piece[b] != null || FixedCell(g, b) || HeroAt(g, b) >= 0 || groups.Any(x => x.Cells.Contains(b))) continue;
                    bool c = !(In(b, b + to) && g.gems[b + to] == gr.K); if (best < 0 || (c && !clean)) { best = b; clean = c; }
                }
                if (best < 0) continue;
                int old = g.gems[best]; g.gems[best] = gr.K; gr.Cells.Add(best); h.Shots--; if (n == 4) h.ShotPrism = true;
                Ev(g, E("longshot").Add("cell", best).Add("c", gr.K).Add("from", old).Add("n", n + 1).Add("slot", h.Slot).Add("left", h.Shots));
            }
        }
        // Full Bloom (Linnea): the standing hero whose bloom turns this match of three into one that leaves a blast, or null.
        // Lab 'bloomown': only a match of the step right after the player's swap (or a stash drop) counts, as for Ambush. A step a cast
        // began has no swapped cells (A is -1), and every later one is falling gems.
        static Hero BloomOf(Game g, Group gr) { if (gr.Cells.Count == 3 && (!g.lab.bloomown || (g.res.Chain == 1 && g.res.A >= 0))) foreach (var x in g.team) if (x.Blooms > 0 && x.Hp > 0) return x; return null; }
        // A match group resolved: if it runs through the lit Sunspot cell, the boss waits one more move and one use is spent.
        // Read g.sun afresh for every group: an earlier group's hit can bring the next boss, which puts the light out.
        static void SunMatch(Game g, List<int> cells)
        {
            var m = g.sun; if (m == null || !cells.Contains(m.Cell)) return;
            g.boss.Timer += 1; m.Uses--;
            Ev(g, E("sunspot").Add("op", "hit").Add("cell", m.Cell).Add("uses", m.Uses).Add("moves", m.Left).Add("slot", m.Slot));
            if (m.Uses <= 0) SunOut(g);
        }
        static void SunOut(Game g)
        {
            var m = g.sun; if (m == null) return;
            g.sun = null; Ev(g, E("sunspot").Add("op", "end").Add("cell", m.Cell).Add("slot", m.Slot));
        }
        /// <summary>The column Gate Slam would break now: the one this hero's gem stands in, or the one under its card while the gem is off the board.</summary>
        public static int GateColumn(Game g, int slot) { int j = HeroCell(g, slot); return j >= 0 ? j % Gemc : slot; }
        static Ramp StartRamp(Game g, Hero h, SpDef s)
        {
            // one ramp per hero and kind: a recast lands the wave already rolling (surge) or replaces the tide (swell)
            foreach (var old in g.ramps.ToList()) if (old.H == h && old.Kind == s.Kind) { g.ramps.Remove(old); RampEnd(g, old); }
            int cap = s.Cap > 0 ? (int)s.Cap : int.MaxValue, moves = Math.Max(1, (int)s.Moves);
            var r = new Ramp { Kind = s.Kind, H = h, C = h.C, Cap = cap, Left = moves, Moves = moves, Born = g.made, Per = s.Pow, N = Math.Min(cap, TriggerGems(g, h)) };
            if (!g.over) g.ramps.Add(r);
            return r;
        }

        /// <summary>Lab 'boardcast': what the board adds to this hero's ability if it went off now. Cells are the gems that count,
        /// Add is a share: of the hit (nuke) or of the shield (shield). Cells is empty when nothing counts.</summary>
        public static (List<int> Cells, double Add) CastBonus(Game g, Hero h)
        {
            var l = new List<int>(); if (!g.lab.boardcast || h == null || h.Sp == null) return (l, 0);
            switch (h.Sp.Kind)
            {
                case "nuke": for (int j = 0; j < g.sg.Length && l.Count < CastBlasts; j++) if (g.sg[j] == 1 && g.gems[j] >= 0 && !Shelled(g, j)) l.Add(j); return (l, CastBlast * l.Count);
                case "shield": { int at = g.hpc != null && h.Hp > 0 ? HeroCell(g, h.Slot) : -1; if (at < Gemc) return (l, 0); l.Add(at); return (l, CastRow * (at / Gemc)); }
            }
            return (l, 0);
        }
        static void DoSpecial(Game g, Hero h)
        {
            h.Fires++; h.CoverUsed = false;
            var s = h.Sp; if (g.lab.bonds && BondedWith(g, h)) { s = s.Clone(); s.Hit = h.Sp.Hit * 1.1; s.Pow = IsAmtPow(s.Kind) ? h.Sp.Pow * 1.1 : h.Sp.Pow; }
            var info = E("special").Add("c", h.C).Add("slot", h.Slot).Add("kind", s.Kind); double hit = s.Hit; g.specials++;
            if (g.lab.wants) foreach (var x in Living(g)) if (x != h && x.Want == "ability") AddCharge(g, x, WantAbility);
            List<int> forged = null; double bash = 0; int[] sank = null; double flat = 0;
            var board = CastBonus(g, h); if (board.Cells.Count > 0) info.Add("board", board.Cells).Add("boardAdd", board.Add);
            if (s.Kind == "nuke") hit *= 1 + board.Add;
            var copy = s.Kind == "reread" && g.last != null && g.last.By != h.Name ? g.last : null;
            var log = new CastLog { By = h.Name, Kind = s.Kind, Slot = h.Slot }; if (s.Kind != "reread") g.last = log;
            if (s.Kind == "healx") { int n = CountGems(g, h.C); info.Add("n", n); log.Heal = s.Pow * n; HealAll(g, x => x.Max * s.Pow * n, "heal"); }
            else if (s.Kind == "castnet")
            {
                // Cast Net (Pell): the team heals Pow, then every Tide gem sinks to the bottom of its column, and each match with
                // a gem the sort moved heals Rest more. One sort a move, so a net that fills his bar again cannot run on.
                int n = 0; bool sort = g.netMove != g.turn;
                if (sort) { g.netMove = g.turn; sank = SinkGems(g, h.C); if (sank != null) { n = FindGroups(g).Count(x => x.Cells.Any(j => sank[j] != 0)); if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false }; } }
                info.Add("n", n).Add("sort", sort); log.Heal = s.Pow + s.Rest * n; HealAll(g, x => x.Max * (s.Pow + s.Rest * n), "heal");
            }
            else if (s.Kind == "hightide")
            {
                // High Tide (Mirel): the standing heal Pow, and the bottom row goes round to the top (TurnColumns). The matches that
                // makes resolve as links of the chain in play.
                var cols = new List<int>(); var stood = s.Rest > 0 ? FindGroups(g) : null; sank = TurnColumns(g, cols); if (sank != null && g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false };
                info.Add("n", sank != null ? FindGroups(g).Count : 0).Add("cols", cols); log.Heal = s.Pow;
                if (s.Rest > 0) { var made = sank != null ? MadeByTurn(g, stood, sank) : new List<Group>(); info.Add("heals", made.Count).Add("from", made.ConvertAll(x => x.Cells[x.Cells.Count / 2])); log.Heal += s.Rest * made.Count; }   // Lab 'tideheal'
                HealLiving(g, log.Heal);
            }
            else if (s.Kind == "wall")
            {
                // Living Wall (Thorne): for his next Moves moves, and what is left of this one, every matched gem gives Pow shield
                // to the hero over its column, at most Cap per hero per move (WallMatch).
                var r = StartRamp(g, h, s); info.Add("cap", r.Cap).Add("moves", r.Moves);
            }
            else if (s.Kind == "gate")
            {
                // Gate Slam (Thorne): the column his own gem stands in breaks in the next resolve step as if a blast took it (fathom): specials
                // there go off, ice breaks, shells stay. The standing hero above gets Pow shield for each gem in it, on top of what is
                // left of the last slam. With his gem off the board (before his first cast too) it is the column under his card.
                int own = HeroCell(g, h.Slot), col = GateColumn(g, h.Slot); var cells = new List<int>();
                for (int j = col; j < g.gems.Length; j += Gemc) if (!Shelled(g, j) && !g.prime[j]) cells.Add(j);
                var up = g.team[col]; double sh = up.Hp > 0 ? s.Pow * cells.Count : 0; const string src = "gate";
                if (sh > 0) { var was = up.ShSrc.Find(e => e.Key == src); AddShield(up, src, (was != null ? was.Val : 0) + sh); log.Sh[col] = sh; }
                info.Add("col", col).Add("cells", cells).Add("n", cells.Count).Add("own", own).Add("to", sh > 0 ? col : -1).Add("sh", sh);
                if (cells.Count > 0) AddPop(g, new Pop { At = own >= 0 ? own : (g.GR / 2) * Gemc + col, Kind = 8, K = h.C, N = col });
            }
            else if (s.Kind == "doublestep")
            {
                // Double Step (Sola): each of her next Moves moves opens with a free swap. Cast while a free swap still waits
                // for its paid one, that move does not eat one of them.
                var r = StartRamp(g, h, s); r.N = g.pair ? 0 : 1; r.Born = g.made + (g.pair ? 1 : 0); info.Add("moves", r.Moves).Add("ready", r.N > 0);
            }
            else if (s.Kind == "kiln")
            {
                // Kiln Pressure (Vessa): nothing lands now. She gathers for Moves moves, then hits for Hit and Rest more for each
                // blast that went off, at most Cap (RampEnd). A cast of hers already waiting goes back into her bar. Her count
                // starts at 0: StartRamp starts it at the gems matched this move, which is right for a surge or a swell only.
                var r = StartRamp(g, h, s); r.N = 0; r.Base = s.Hit; r.Per = s.Rest; hit = 0; info.Add("n", 0).Add("cap", r.Cap).Add("moves", r.Moves);
                if (h.Queued) { h.Queued = false; g.queue.RemoveAll(q => q == h.Slot); h.Charge = Math.Min(h.Need, h.Charge + h.Need); }
            }
            else if (s.Kind == "countdown")
            {
                // Countdown (Tamsin): nothing lands now. For Moves moves the boss remembers the hardest hit it takes (CountMark), and
                // then that hit lands again, at least Hit and at most Cap of her attacks (RampEnd). Her next cast waits, as Vessa's.
                var r = StartRamp(g, h, s); r.N = (int)s.Hit; r.Base = s.Hit; r.Late = g.res != null && g.res.A >= 0; hit = 0; info.Add("n", r.N).Add("cap", r.Cap).Add("moves", r.Moves);
                if (h.Queued) { h.Queued = false; g.queue.RemoveAll(q => q == h.Slot); h.Charge = Math.Min(h.Need, h.Charge + h.Need); }
            }
            else if (s.Kind == "blossom") { h.Blooms = Math.Max(1, (int)s.Pow); info.Add("n", h.Blooms); }
            else if (s.Kind == "longshot") { h.Shots = Math.Max(1, (int)s.Pow); h.ShotPrism = false; info.Add("n", h.Shots); }
            else if (s.Kind == "reread")
            {
                // Reread (Quill): the damage, healing and shields the last ability of an ally has given so far, again. Never the
                // rest of it (a raised hero, a filled bar, a wait, the board). The hit is never under his own.
                if (copy != null)
                {
                    double hf = g.con.Contains("halfheal") ? 0.5 : 1;   // not HealAll: that would raise the fallen with the Revive switch on
                    foreach (var x in Living(g)) { x.Hp = Math.Min(x.Max, x.Hp + (x.Max * copy.Heal + copy.Flat) * hf); if (copy.Sh[x.Slot] > 0) AddShield(x, "sp" + h.Start, copy.Sh[x.Slot]); }
                    info.Add("of", copy.Slot).Add("what", copy.Kind).Add("heals", copy.Heal + copy.Flat > 0).Add("shields", copy.Sh.Any(v => v > 0));
                }
            }
            else if (s.Kind == "revive") { log.Heal = s.Rest; double hf = g.con.Contains("halfheal") ? 0.5 : 1; foreach (var x in g.team) { if (x.Bench) continue; if (x.Hp <= 0) { x.Hp = x.Max * s.Pow * hf; x.Rev = 0; g.revives++; AddCharge(g, x, 0); } else x.Hp = Math.Min(x.Max, x.Hp + x.Max * s.Rest * hf); } }
            else if (s.Kind == "shield") { foreach (var x in Living(g)) { AddShield(x, "sp" + h.Start, s.Pow * (1 + board.Add)); log.Sh[x.Slot] = s.Pow * (1 + board.Add); } }
            else if (s.Kind == "selfshield") { AddShield(h, "sp" + h.Start, s.Pow); log.Sh[h.Slot] = s.Pow; }
            else if (s.Kind == "riposte")
            {
                // Shield Bash (Orrin, docs/hero-roster.md): Rest more for each attack he blocked since his last cast, at most Cap
                // (Block), then his shield goes back up. With nothing blocked the plain hit and the shield are the ability.
                hit += s.Rest * h.Blocks; info.Add("n", h.Blocks).Add("cap", (int)s.Cap); h.Blocks = 0;
                AddShield(h, "sp" + h.Start, s.Pow); log.Sh[h.Slot] = s.Pow;
            }
            else if (s.Kind == "bash")
            {
                // Shield Bash (Orrin, docs/abilities-new.md "Second batch, priced"): hits for Rest x what is left of his own
                // Bulwark shield (only the source this ability puts on him, "sp" + his starting slot, so it follows him through Swap places; Bark Ward, the Ward boost and T
                // shapes never count), then puts that shield back up to Pow. The hit reads what is left first and the shield
                // is renewed after, so the first cast hits for its plain hit only and every later cast pays for the shield
                // he kept. The extra is flat damage, not a multiple of attack: 3 x 80 = 240 at most at base numbers. Rank
                // and Bonds grow Pow (IsAmtPow), so the ceiling grows with them; team-up and boss multipliers apply to it.
                var own = h.ShSrc.Find(x => x.Key == "sp" + h.Start); double left = own != null ? own.Val : 0;
                bash = Math.Max(0, s.Rest) * left; info.Add("left", left).Add("bash", bash);
                AddShield(h, "sp" + h.Start, s.Pow); log.Sh[h.Slot] = s.Pow;
            }
            else if (s.Kind == "stun") g.boss.Timer += (int)s.Pow;
            else if (s.Kind == "sunspot")
            {
                // Sunspot (Dawn, docs/abilities-new.md "Two more ideas"): the middle cell is lit for Moves player moves (the
                // move in play at the cast is not one of them, as for a ramp). Each match group through it while it is lit
                // makes the boss wait one more move, at most Cap times (SunMatch); then it goes out. A recast puts the old
                // light out and lights a fresh one. It stays lit if she falls: the light is on the board, not on her.
                SunOut(g);
                int cell = (g.GR / 2) * Gemc + Gemc / 2, moves = Math.Max(1, (int)s.Moves), cap = Math.Max(1, (int)s.Cap);
                g.sun = new SunMark { Cell = cell, Left = moves, Uses = cap, Slot = h.Slot, Born = g.made };
                info.Add("cell", cell).Add("moves", moves).Add("cap", cap);
            }
            else if (s.Kind == "burn") g.burns.Add(new Burn { Per = h.Atk * g.atkMul * s.Pow / 4, Left = 4, C = h.C, Slot = h.Slot });
            else if (s.Kind == "hex") g.hex = (int)s.Pow + 1;
            else if (s.Kind == "surge")
            {
                // Riptide, building (Oska): the wave counts every Tide gem matched over the next Moves moves, the gems of the
                // move that triggered the cast included, at most Cap, then hits for Pow x attack for each (RampEnd).
                var r = StartRamp(g, h, s); info.Add("n", r.N).Add("cap", r.Cap == int.MaxValue ? 0 : r.Cap).Add("moves", r.Moves);
            }
            else if (s.Kind == "swell")
            {
                // Undertow, swelling (Mirel): the team heals Rest of its health at the cast and Pow more for every Tide gem
                // matched over the next Moves moves, the gems of the match that triggered the cast included, at most Cap gems.
                var r = StartRamp(g, h, s); info.Add("n", r.N).Add("cap", r.Cap == int.MaxValue ? 0 : r.Cap).Add("moves", r.Moves);
                double now = s.Rest + s.Pow * r.N; log.Heal = now; HealAll(g, x => x.Max * now, "heal");
            }
            else if (s.Kind == "stoke")
            {
                // Stoke (Pyra): Kindle's burn, Pow x attack over Moves ticks, that grows while it burns: every Rest Ember
                // gems matched add one tick, at most Cap extra. The gems of the match that triggered the cast count first.
                // An older burn of hers keeps burning but stops growing, so only the newest fire is fed.
                foreach (var o in g.burns) if (o.Slot == h.Slot) o.Cap = 0;
                int ticks = s.Moves > 0 ? (int)s.Moves : 4, need = Math.Max(1, (int)s.Rest), got = TriggerGems(g, h);
                var u = new Burn { Per = h.Atk * g.atkMul * s.Pow / ticks, Left = ticks, C = h.C, Slot = h.Slot, Cap = Math.Max(0, (int)s.Cap), Need = need };
                while (u.Extra < u.Cap && got >= need) { got -= need; u.Extra++; u.Left++; }
                u.Got = got; g.burns.Add(u);
                info.Add("n", u.Extra).Add("cap", u.Cap).Add("moves", u.Left).Add("got", u.Got).Add("need", u.Need);
            }
            else if (s.Kind == "frenzy" || s.Kind == "forge")
            {
                // Rush: swaps do not count as moves, so the boss is frozen until it ends. Rest is the grace after each resolve.
                g.rush = Math.Max(g.rush, s.Pow); g.rushMax = g.rush; g.rushRest = s.Rest; g.rushWait = 0; g.rushGrace = g.rush * RushGraceShare; g.frozen = true; g.forge = s.Kind == "forge";
            }
            else if (s.Kind == "rally") { foreach (var x in Living(g)) if (x != h) AddCharge(g, x, x.Need * s.Pow); }
            else if (s.Kind == "nukex") { int n = CountGems(g, h.C); if (RiptideCap > 0) n = Math.Min(n, RiptideCap); info.Add("n", n); hit = s.Pow * n; log.Heal = s.Heal * n; HealAll(g, x => x.Max * s.Heal * n, "heal"); }
            else if (s.Kind == "lastx")
            {
                // A benched hero (bench contract) sits out with 0 health; it is not lost health, so it counts in neither sum.
                double mx = 0, hp = 0; foreach (var x in g.team) if (!x.Bench) mx += x.Max; foreach (var x in g.team) if (!x.Bench) hp += x.Hp;
                double miss = 1 - hp / mx; info.Add("miss", miss); hit = s.Hit + s.Pow * miss;
            }
            else if (s.Kind == "ban")
            {
                var dead = g.team.Where(x => x.Hp <= 0 && x.C != h.C).ToList();
                // JS sorts the living by atk, then (only if nobody is dead) by rarity, level (always 0), atk. Both sorts are stable.
                var pick = dead.Count > 0 ? dead[0] : Living(g).Where(x => x.C != h.C).OrderBy(x => x.Atk).OrderBy(x => x.R).ThenBy(x => x.Atk).FirstOrDefault();
                if (pick != null) { g.ban = new Ban { C = pick.C, Left = (int)s.Pow }; info.Add("ban", pick.C); }
            }
            else if (s.Kind == "stash")
            {
                var cand = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == h.C && g.sg[j] == 0 && !FixedCell(g, j) && g.ice[j] == 0 && !(g.piece != null && g.piece[j] != null) && HeroAt(g, j) < 0) cand.Add(j);
                if (cand.Count > 0) { int j = cand[Pick(g, cand.Count)]; g.gems[j] = GemKind(g); g.stash = h.C; info.Add("cell", j); if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false }; }
            }
            else if (s.Kind == "convert")
            {
                int best = -1, n = 0; for (int c = 0; c < 5; c++) { if (c == h.C) continue; int k = CountGems(g, c) - HeroCellsOf(g, c); if (k > n) { n = k; best = c; } }
                if (best >= 0) { info.Add("from", best); var cells = new List<int>(); info.Add("cells", cells); for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == best && HeroAt(g, j) < 0 && !Caged(g, j)) { g.gems[j] = h.C; cells.Add(j); } }
                if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false };
            }
            else if (s.Kind == "feed")
            {
                // Overgrowth, fed (docs/abilities-new.md): the most common colour other than the ally's turns into the colour
                // of the strongest living ally (highest attack, ties to the lowest slot). With nobody else standing it grows
                // the caster's own colour. Pow above 0 caps the gems turned (the first in cell order); 0 turns them all.
                Hero ally = null; foreach (var x in g.team) if (x != h && x.Hp > 0 && (ally == null || x.Atk > ally.Atk)) ally = x;
                int to = ally != null ? ally.C : h.C, best = -1, n = 0, cap = s.Pow > 0 ? (int)s.Pow : int.MaxValue;
                for (int c = 0; c < 5; c++) { if (c == to) continue; int k = CountGems(g, c); if (k > n) { n = k; best = c; } }
                if (best >= 0)
                {
                    info.Add("from", best).Add("to", to).Add("ally", ally != null ? ally.Slot : -1); var cells = new List<int>(); info.Add("cells", cells);
                    for (int j = 0; j < g.gems.Length && cells.Count < cap; j++) if (g.gems[j] == best && HeroAt(g, j) < 0 && !Caged(g, j)) { g.gems[j] = to; cells.Add(j); }
                }
                if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false };
            }
            else if (s.Kind == "bloom")
            {
                // Overgrowth, in bloom (Lio): every gem of the most common colour (all five counted, hero pieces left out,
                // ties to the lowest colour) turns into one other colour, drawn with the seeded Pick from the colours of
                // the living heroes other than the caster. The source colour is never drawn. With nobody else to grow for
                // (alone, or the only ally's colour is the source) it grows the caster's own colour; if that is the source
                // too, nothing turns. Pow above 0 caps the gems turned (the first in cell order); 0 turns them all.
                int best = -1, n = 0, cap = s.Pow > 0 ? (int)s.Pow : int.MaxValue;
                for (int c = 0; c < 5; c++) { int k = 0; for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == c && HeroAt(g, j) < 0) k++; if (k > n) { n = k; best = c; } }
                var cand = new List<int>();
                for (int c = 0; c < 5; c++) if (c != best && g.team.Any(x => x != h && x.Hp > 0 && x.C == c)) cand.Add(c);
                int to = cand.Count > 1 ? cand[Pick(g, cand.Count)] : cand.Count == 1 ? cand[0] : h.C != best ? h.C : -1;
                if (best >= 0 && to >= 0)
                {
                    Hero ally = null; foreach (var x in g.team) if (x != h && x.Hp > 0 && x.C == to) { ally = x; break; }
                    info.Add("from", best).Add("to", to).Add("ally", ally != null ? ally.Slot : -1); var cells = new List<int>(); info.Add("cells", cells);
                    for (int j = 0; j < g.gems.Length && cells.Count < cap; j++) if (g.gems[j] == best && HeroAt(g, j) < 0 && !Caged(g, j)) { g.gems[j] = to; cells.Add(j); }
                }
                if (g.res == null) g.res = new Res { T = 0.15, Chain = 0, Swap = false };
            }
            else if (s.Kind == "shatter")
            {
                // Eclipse, shattered: every gem of the most common colour (all five counted, ties to the lowest colour) breaks
                // in the next resolve step, each paid like a gem a blast takes. The colour is fixed at the cast.
                int best = -1, n = 0; for (int c = 0; c < 5; c++) { int k = CountGems(g, c); if (k > n) { n = k; best = c; } }
                if (best >= 0)
                {
                    var cells = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == best) cells.Add(j);
                    info.Add("from", best).Add("cells", cells);
                    AddPop(g, new Pop { At = cells[cells.Count >> 1], Kind = 5, K = best });
                }
            }
            else if (s.Kind == "banish")
            {
                // Eclipse, banished (Wren): every gem of her own colour breaks in the next resolve step, each paid like a gem
                // a blast takes, and that colour stops falling for Pow swaps. Her own bar cannot fill from the board while
                // the ban lasts: that is the price. The ban is set before the clear, so the refill already leaves it out.
                // Lab 'banishkeep': nothing breaks. The gems of her colour stay until they are matched; only the ban is set.
                var cells = new List<int>(); if (!g.lab.banishkeep) for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == h.C) cells.Add(j);
                info.Add("from", h.C).Add("cells", cells).Add("ban", h.C).Add("swaps", (int)s.Pow);
                if (cells.Count > 0) AddPop(g, new Pop { At = cells[cells.Count >> 1], Kind = 5, K = h.C });
                if (s.Pow >= 1) { g.ban = new Ban { C = h.C, Left = (int)s.Pow }; PagesBanned(g, h.C); }
            }
            else if (s.Kind == "wash")
            {
                // Undertow, washed: the bottom rows (pow of them, 1 to the board's height) wash away in the next resolve step,
                // each gem paid like a gem a blast takes. Ice and spikes there go with them; shells stay.
                int rows = Math.Max(1, Math.Min(g.GR, (int)s.Pow)); var cells = new List<int>();
                for (int r = g.GR - rows; r < g.GR; r++) for (int c = 0; c < Gemc; c++) cells.Add(r * Gemc + c);
                info.Add("rows", rows).Add("cells", cells);
                AddPop(g, new Pop { At = (g.GR - 1) * Gemc + Gemc / 2, Kind = 6, K = h.C, N = rows });
            }
            else if (s.Kind == "fathom")
            {
                // Fathom Drop (Halda): Rest more for each Tide gem in the bottom Pow rows, then those rows break in the next resolve
                // step as if a blast took them (wash), so specials there go off and shells stay.
                int rows = Math.Max(1, Math.Min(g.GR, (int)s.Pow)), n = 0; var cells = new List<int>();
                for (int j = (g.GR - rows) * Gemc; j < g.gems.Length; j++) { cells.Add(j); if (g.gems[j] == h.C && !Shelled(g, j)) n++; }
                hit += s.Rest * n; info.Add("rows", rows).Add("cells", cells).Add("n", n);
                AddPop(g, new Pop { At = (g.GR - 1) * Gemc + Gemc / 2, Kind = 6, K = h.C, N = rows });
            }
            else if (s.Kind == "temper")
            {
                // Sunforge, struck: up to pow plain gems of the caster's colour become blasts where they lie, picked at random.
                // Never a gem that is already special, iced, under a piece, primed or a hero piece. No Rush (forge keeps that).
                var cand = new List<int>(); for (int j = 0; j < g.gems.Length; j++) if (g.gems[j] == h.C && g.sg[j] == 0 && !g.prime[j] && !FixedCell(g, j) && HeroAt(g, j) < 0 && !(g.piece != null && g.piece[j] != null)) cand.Add(j);
                forged = new List<int>(); int want = Math.Max(0, (int)s.Pow);
                while (forged.Count < want && cand.Count > 0) { int at = Pick(g, cand.Count); forged.Add(cand[at]); cand.RemoveAt(at); }
                foreach (int j in forged) g.sg[j] = 1;
                info.Add("cells", forged);
            }
            else if (s.Kind == "rekindle")
            {
                // Rekindle, banked: revive's numbers (fallen back at pow, the rest heal rest), and the share heal of the healing a
                // standing hero has no room for becomes a shield. One source per caster, so it never stacks with itself.
                double hf = g.con.Contains("halfheal") ? 0.5 : 1; var banked = new List<int>(); log.Heal = s.Rest;
                foreach (var x in g.team)
                {
                    if (x.Bench) continue;
                    if (x.Hp <= 0) { x.Hp = x.Max * s.Pow * hf; x.Rev = 0; g.revives++; AddCharge(g, x, 0); continue; }
                    double heal = x.Max * s.Rest * hf, spare = (heal - (x.Max - x.Hp)) * s.Heal;
                    x.Hp = Math.Min(x.Max, x.Hp + heal);
                    if (spare >= 1) { log.Sh[x.Slot] = spare; AddShield(x, "sp" + h.Start, spare); banked.Add(x.Slot); }
                }
                info.Add("banked", banked);
            }
            Ev(g, info);
            if (sank != null) { Ev(g, E("fall").Add("fall", sank)); if (g.hpc != null) Buoys(g); }
            if (forged != null) foreach (int j in forged) Ev(g, E("born").Add("j", j).Add("kind", 1));
            double mul = 1; Teamup tu = null; double p = g.lab.tapfire ? TeamupTap : TeamupAuto;
            if (g.lab.teamup)
            {
                if (g.tu == null || g.tu.Made != g.turn) g.tu = new Teamup { Made = g.turn };
                if (!g.tu.M.Any(m => m.H == h)) { tu = g.tu; mul = 1 + p * tu.M.Count; }
            }
            // Lab 'boardonly': a board-changing ability skips its own hit. The 0 hit is still sent, so the view's cast lands.
            if (g.lab.boardonly && IsBoardKind(s.Kind)) hit = 0;
            double bse = h.Atk * g.atkMul * hit + bash; if (copy != null) bse = Math.Max(bse, copy.Hit); int stage = g.stage;
            log.Hit += bse;
            double d = HitBoss(g, bse * mul, h.C, true, h.Slot, true);
            if (tu != null && !g.over && g.stage == stage)
            {
                tu.M.Add(new TeamupMember { H = h, Base = bse }); int n = tu.M.Count;
                if (n >= 2)
                {
                    foreach (var m in tu.M.Take(n - 1).ToList()) HitBoss(g, m.Base * p, m.H.C, true, m.H.Slot, true);
                    if (n == 2) g.teamups++;
                    Ev(g, E("teamup").Add("n", n).Add("slots", tu.M.Select(m => m.H.Slot).ToList()).Add("finisher", n >= 3));
                    if (n >= 3 && !g.over && g.stage == stage) { if (n == 3) g.finishers++; double sumAtk = 0; foreach (var m in tu.M) sumAtk += m.H.Atk; HitBoss(g, TeamupFinisher * (n == 3 ? sumAtk : h.Atk), h.C, true, h.Slot, true); }
                }
            }
            if (g.lab.@break && !g.over && g.stage == stage) AddBreak(g, g.boss.BrkMax * BrkAb);   // a cast that beat a boss dazes no part of the next
            if (s.Kind == "siphon") { flat = d * s.Pow; log.Flat = flat; HealAll(g, x => flat, "heal"); }
            KilnEarly(g);
        }
        public static void PickBoost(Game g, int i)
        {
            if (g.offer == null) return; string k = g.offer[i]; g.offer = null; g.boosts.Add(k); Ev(g, E("boost").Add("k", k));
            if (k == "atk") { g.atkMul *= 1.2; foreach (var r in g.ramps) if (r.Kind == "countdown") r.N = CountShown(g, r); }   // the hit it holds stays, so it is fewer of her stronger attacks
            else if (k == "heal") HealAll(g, x => x.Max * 0.4, "heal");
            else if (k == "moves") g.boss.Timer += 3;
            else if (k == "charge") { foreach (var x in Living(g)) AddCharge(g, x, x.Need * 0.5); }
            else if (k == "ward") { foreach (var x in Living(g)) AddShield(x, "boost", 60); }
            else if (k == "chain") g.chainB = true;
        }
        static void MakeOffer(Game g)
        {
            var keys = Boosts.Select(b => b.Key).Where(k => !(k == "chain" && g.chainB)).ToList();
            int at = Pick(g, keys.Count); string a = keys[at]; keys.RemoveAt(at); string b2 = keys[Pick(g, keys.Count)];
            g.offer = new[] { a, b2 }; g.offers++; Ev(g, E("offer"));
        }

        public static void Step(Game g, double dt)
        {
            if (g.offer != null) return;
            if (!g.over) g.t += dt;
            if (g.cine != null)
            {
                var k = g.cine; k.T -= dt;
                if (!k.Hit && k.T <= CineHit) { k.Hit = true; if (!g.over) { DoSpecial(g, g.team[k.Slot]); VaultCast(g); } }
                if (k.T <= 0) g.cine = null;
                return;
            }
            if (g.over) return;
            if (g.freeT > 0) { g.freeT -= dt; return; }
            if (g.queue.Count > 0)
            {
                int sl = g.queue[0]; g.queue.RemoveAt(0); var h = g.team[sl]; h.Queued = false;
                if (h.Charge >= h.Need) AddCharge(g, h, 0);
                if (h.Hp > 0) { g.cine = new Cine { C = h.C, Slot = sl, T = Data.Cine, Hit = false, Id = ++g.cineN }; Ev(g, E("cine").Add("c", h.C).Add("slot", sl)); return; }
            }
            if (g.pendingOffers != 0 && g.res == null) { g.pendingOffers--; MakeOffer(g); return; }
            if (g.rush > 0)
            {
                // The rush clock stops while gems resolve, and waits rushRest seconds after each resolve before it runs again,
                // out of a grace budget of RushGraceShare of the rush's length, so swapping the moment gems land cannot stop it for good.
                double rdt = dt;
                if (g.res != null) { rdt = 0; g.rushWait = Math.Min(g.rushRest, g.rushGrace); }
                else if (g.rushWait > 0) { rdt = 0; g.rushWait = Math.Max(0, g.rushWait - dt); g.rushGrace = Math.Max(0, g.rushGrace - dt); }
                g.rush = Math.Max(0, g.rush - rdt);
                if (g.rush == 0) { g.forge = false; g.frozen = false; g.rushWait = 0; Ev(g, E("rushend")); }
            }
            else if (g.mode == "timed" && g.res == null) { g.tickT += dt; if (g.tickT >= TickS) { g.tickT -= TickS; g.pendTick++; } }
            if (g.res != null) { g.res.T -= dt; if (g.res.T <= 0) ResolveStep(g); if (g.over || g.res != null || g.queue.Count > 0) return; }
            if (g.pendTick != 0) { g.pendTick--; Tick(g); }
            // Pell's glow can line Tide up without a swap: a frozen piece thaws, a downed Pell is raised, the ice goes. That match clears like any link.
            if (g.hpc != null && g.res == null && !g.over && g.cine == null && g.queue.Count == 0 && FindGroups(g).Count > 0) { g.links = 0; g.res = new Res { T = 0.15, Chain = 0, Swap = false }; }
        }
        // One tick of the boss's clock: a finished move (or TickS seconds in timed mode).
        static void Tick(Game g)
        {
            g.ticks++;
            g.hist.Add(g.mv); if (g.hist.Count > HistLen) g.hist.RemoveAt(0); g.mv = new double[5];
            if (g.hex > 0) g.hex--;
            if (g.vuln > 0) g.vuln--;
            foreach (var h in g.team) if (h.Hush > 0 && --h.Hush == 0) Ev(g, E("unhush").Add("c", h.C).Add("slot", h.Slot));
            bool thawed = false; for (int j = 0; j < g.ice.Length; j++) if (g.ice[j] > 0 && --g.ice[j] == 0) thawed = true;
            if (thawed) Ev(g, E("thaw"));
            if (g.vault != null) { if (--g.boss.Timer <= 0) { Ev(g, E("vault").Add("op", "shut")); EndFight(g, false); } else EnsurePlay(g); return; }
            if (g.lab.pieces) { PieceTick(g); if (g.over) return; }
            // a burn that beats a boss in a run ends that boss's burns (NextBoss clears them): the rest of the copy stops there
            int stage = g.stage;
            foreach (var u in g.burns.ToList()) { if (g.stage != stage) break; u.Left--; var log = LogOf(g, g.team[u.Slot], u.Cap > 0 || u.Extra > 0 ? "stoke" : "burn"); if (log != null) log.Hit += u.Per; HitBoss(g, u.Per, u.C, false, u.Slot, true); if (g.over) return; }
            if (g.stage != stage) return;   // nor does the rest of the tick: the next boss gets its full opening wait
            g.burns = g.burns.Where(u => u.Left > 0).ToList();
            var b = g.boss; bool fell = b.WallFell; b.WallFell = false; if (g.lab.pieces && b.Kind == "mega" && !b.Broken && HasPiece(g, "eye")) b.Timer--;
            if (SpreadOn(g.lab, b.D) && !(b.Kind == "mega" && b.Timer <= 1)) SpreadEmbers(g);   // every move but the one Wildfire lands on
            if (--b.Timer <= 0) { BossAttack(g); if (g.lab.wants) FlushHurt(g); if (!g.over) EnsurePlay(g); }
            else if (RootsOn(g.lab, b.D)) GrowRoot(g);
            else if (b.D.ChillThaw > 0 && !g.lab.nochill && !WallUp(g) && !fell)
            {
                // Chill (Rime Warden): a move with no attack still frosts one gem over. IceRandom keeps MinPlays plays open.
                var cells = IceRandom(g, 1, b.D.ChillThaw);
                if (cells.Count > 0) Ev(g, E("frost").Add("cells", cells).Add("chill", true));
            }
        }

        // Gem board: kinds 0..4 are the five colours. A banned colour does not fall in.
        public static int GemKind(Game g) { int k; do k = Pick(g, 5); while ((g.ban != null && k == g.ban.C) || CagedColour(g, k)); return k; }
        static void InitGems(Game g)
        {
            int n = Gemc * g.GR; g.gems = new int[n]; g.sg = new int[n]; g.ice = new int[n]; g.piece = new Piece[n]; g.prime = new bool[n];
            if (g.friend >= 0) g.piece[g.GR / 2 * Gemc + Gemc / 2] = new Piece { K = "cage", N = CageHits };
            if (g.lab.heropieces) StartHeroPieces(g);
            do { for (int j = 0; j < n; j++) if (HeroAt(g, j) < 0) g.gems[j] = GemKind(g); } while (FindGroups(g).Count > 0 || !HasMove(g));
            if (g.hpc != null && g.lab.hpstart) { PutHeroPieces(g); for (int tries = 0; tries < 1000 && (FindGroups(g).Count > 0 || !HasMove(g)); tries++) for (int j = 0; j < n; j++) if (HeroAt(g, j) < 0) g.gems[j] = GemKind(g); }
        }
        public static List<Group> FindGroups(Game g) => FindGroups(g, g.gems, g.piece);
        // gems/piece can be stand-ins (the bot's lookahead scores a guessed board this way).
        // hpc: where the hero pieces stand in a stand-in board (a hypothetical swap moves them too); null means g.hpc.
        public static List<Group> FindGroups(Game g, int[] gems, Piece[] piece, int[] hpc = null)
        {
            int[] G = gems;
            bool anyShell = false; if (piece != null) foreach (var p in piece) if (p != null && (p.K == "shell" || p.K == "cage")) { anyShell = true; break; }
            if (anyShell) { G = new int[gems.Length]; for (int j = 0; j < G.Length; j++) G[j] = piece[j] != null && (piece[j].K == "shell" || piece[j].K == "cage") ? -10 - j : gems[j]; }
            if (g.hpc != null)
            {
                var own = G; G = TideGlow(g, G, gems, piece, hpc ?? g.hpc);   // Pell's Tide Pool: the cell on her right counts as Tide
                if (g.lab.twocolour && G != own) return BothColours(g, own, G);
            }
            return GroupsIn(g, G);
        }
        static List<Group> GroupsIn(Game g, int[] G)
        {
            int R = g.GR, n = G.Length; var mark = new bool[n]; bool shapes = g.lab != null && g.lab.shapes;
            for (int r = 0; r < R; r++) for (int c = 0; c < Gemc; c++)
                {
                    int k = G[r * Gemc + c];
                    if (c <= Gemc - 3 && G[r * Gemc + c + 1] == k && G[r * Gemc + c + 2] == k) mark[r * Gemc + c] = mark[r * Gemc + c + 1] = mark[r * Gemc + c + 2] = true;
                    if (r <= R - 3 && G[(r + 1) * Gemc + c] == k && G[(r + 2) * Gemc + c] == k) mark[r * Gemc + c] = mark[(r + 1) * Gemc + c] = mark[(r + 2) * Gemc + c] = true;
                    if (shapes && c <= Gemc - 2 && r <= R - 2 && G[r * Gemc + c + 1] == k && G[(r + 1) * Gemc + c] == k && G[(r + 1) * Gemc + c + 1] == k) mark[r * Gemc + c] = mark[r * Gemc + c + 1] = mark[(r + 1) * Gemc + c] = mark[(r + 1) * Gemc + c + 1] = true;
                }
            var seen = new bool[n]; var groups = new List<Group>();
            for (int j = 0; j < n; j++)
            {
                if (!mark[j] || seen[j]) continue;
                int k = G[j]; var st = new List<int> { j }; var cells = new List<int>(); seen[j] = true;
                while (st.Count > 0)
                {
                    int a = st[st.Count - 1]; st.RemoveAt(st.Count - 1); cells.Add(a); int r = a / Gemc, c = a % Gemc;
                    for (int q = 0; q < 4; q++)
                    {
                        int rr = r + Dr[q], cc = c + Dc[q], b = rr * Gemc + cc;
                        if (rr < 0 || cc < 0 || rr >= R || cc >= Gemc || seen[b] || !mark[b] || G[b] != k) continue;
                        seen[b] = true; st.Add(b);
                    }
                }
                groups.Add(new Group { K = k, Cells = cells, Shape = ShapeOf(cells) });
            }
            return groups;
        }
        static readonly int[] Dr = { 1, -1, 0, 0 }, Dc = { 0, 0, 1, -1 };
        // 'L' or 'T' when a row of 3+ and a column of 3+ cross (L: they meet at both ends), 'square' for a 2x2 block, else 'line'.
        static string ShapeOf(List<int> cells)
        {
            var S = new HashSet<int>(cells);
            bool Has(int r, int c) => c >= 0 && c < Gemc && r >= 0 && S.Contains(r * Gemc + c);
            int Run(int r, int c, int dr, int dc) { int n = 0; while (Has(r + dr * (n + 1), c + dc * (n + 1))) n++; return n; }
            string best = "";
            foreach (int j in cells)
            {
                int r = j / Gemc, c = j % Gemc, lf = Run(r, c, 0, -1), rt = Run(r, c, 0, 1), up = Run(r, c, -1, 0), dn = Run(r, c, 1, 0);
                if (lf + rt >= 2 && up + dn >= 2) { if ((lf == 0 || rt == 0) && (up == 0 || dn == 0)) best = best != "" ? best : "L"; else best = "T"; }
            }
            if (best != "") return best;
            foreach (int j in cells) { int r = j / Gemc, c = j % Gemc; if (Has(r, c + 1) && Has(r + 1, c) && Has(r + 1, c + 1)) return "square"; }
            return "line";
        }
        // A play is a swap of two unfrozen gems that makes a match of a standing hero's colour.
        public static int CountPlays(Game g, int stop = 99)
        {
            var G = g.gems; int n = 0; int[] hp = g.hpc != null ? (int[])g.hpc.Clone() : null;
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + Gemc;
                    if (b >= G.Length || (q == 0 && b % Gemc == 0) || FixedCell(g, j) || FixedCell(g, b)) continue;
                    if (hp != null) { hp[j] = g.hpc[b]; hp[b] = g.hpc[j]; }
                    int tmp = G[j]; G[j] = G[b]; G[b] = tmp;
                    bool ok = false; foreach (var x in FindGroups(g, G, g.piece, hp)) if (g.team == null || ColourLive(g, x.K) || (g.lab != null && CanRise(g))) { ok = true; break; }
                    tmp = G[j]; G[j] = G[b]; G[b] = tmp;
                    if (hp != null) { hp[j] = g.hpc[j]; hp[b] = g.hpc[b]; }
                    if (ok && ++n >= stop) return n;
                }
            return n;
        }
        public static bool HasMove(Game g) => CountPlays(g, 1) > 0;
        // A swap that brings a page its gem is a move too (The Last Folio), so a board with one is not stuck.
        static bool PagePlay(Game g)
        {
            if (!PagesOut(g)) return false;
            for (int j = 0; j < g.gems.Length; j++) foreach (int b in new[] { j + 1, j + Gemc }) if (b < g.gems.Length && GemAdj(j, b) && !FixedCell(g, j) && !FixedCell(g, b) && GivesPage(g, j, b)) return true;
            return false;
        }
        static void EnsurePlay(Game g)
        {
            if (g.over || CountPlays(g, 1) > 0 || PagePlay(g)) return;
            if (g.ice.Any(v => v != 0)) { Array.Clear(g.ice, 0, g.ice.Length); Ev(g, E("thaw")); if (CountPlays(g, 1) > 0 || PagePlay(g)) return; }
            if (g.piece != null && g.piece.Any(p => p != null && (p.K == "shell" || p.K == "lock")))
            {
                g.piece = g.piece.Select(p => p != null && (p.K == "shell" || p.K == "lock") ? null : p).ToArray(); Ev(g, E("piece").Add("op", "free")); if (CountPlays(g, 1) > 0 || PagePlay(g)) return;
            }
            if (g.ban != null && !Living(g).Any(h => h.C != g.ban.C)) { Ev(g, E("unban").Add("c", g.ban.C)); g.ban = null; }
            int tries = 0;
            while (CountPlays(g, 1) == 0 && tries++ < 80) { do { for (int j = 0; j < g.gems.Length; j++) if (HeroAt(g, j) < 0) g.gems[j] = GemKind(g); } while (FindGroups(g).Count > 0); }
            Ev(g, E("shuffle"));
        }
        public static bool GemAdj(int a, int b) { int ra = a / Gemc, rb = b / Gemc; return (ra == rb && Math.Abs(a - b) == 1) || Math.Abs(a - b) == Gemc; }
        public static bool BoardFree(Game g) => !g.over && g.res == null && g.cine == null && g.queue.Count == 0 && g.offer == null && g.pendingOffers == 0;
        public static bool CanSwap(Game g) => BoardFree(g) && g.pendTick == 0;
        public static bool SwapGems(Game g, int a, int b)
        {
            if (a < 0 || b < 0 || a >= g.gems.Length || b >= g.gems.Length) return false;
            if (!CanSwap(g) || !GemAdj(a, b) || FixedCell(g, a) || FixedCell(g, b)) return false;
            var G = g.gems; var S = g.sg; bool fuse = g.lab.fusion && S[a] != 0 && S[b] != 0, gives = GivesPage(g, a, b);
            int t = G[a]; G[a] = G[b]; G[b] = t;
            bool step = false, free = false, plain = false;   // plain: only a page made it a move
            if (!fuse && FindGroups(g, G, g.piece, g.hpc != null ? SwappedHpc(g.hpc, a, b) : null).Count == 0) { step = HeroStepOk(g, a, b); if (!step && !gives) { t = G[a]; G[a] = G[b]; G[b] = t; return false; } free = step && FreeStep(g, a, b); plain = !step; }
            t = S[a]; S[a] = S[b]; S[b] = t; if (g.piece != null) { var p = g.piece[a]; g.piece[a] = g.piece[b]; g.piece[b] = p; }
            if (g.hpc != null) { t = g.hpc[a]; g.hpc[a] = g.hpc[b]; g.hpc[b] = t; }
            bool extra = !step && !plain && FreeSwapReady(g), second = g.pair; if (extra) { OpenFreeSwap(g); free = true; }
            if (!free) { CountMove(g); StartMove(g, second); }
            if (!free && g.ban != null) g.ban.Left--;   // lifted when the last swap has settled, see ResolveStep
            g.links = 0; g.res = new Res { T = 0, Chain = 0, A = a, B = b, Swap = g.mode == "moves" && !(g.rush > 0) && !free, Fuse = fuse, Cross = WallUp(g) && Across(g.boss.Wall, a, b) }; Ev(g, E("swap").Add("a", a).Add("b", b)); LureSwarm(g, a, b);
            OwnSwap(g); GiveNames(g, a, b);
            if (step) HeroStepEvent(g, a, b, free);
            if (g.hpc != null) { Buoys(g); LookBehind(g); }
            return true;
        }
        // What waits for the player's next swap, a dropped stash gem too. Linnea's seeds from the move before are ready now. Short Fuse
        // (Tamsin's piece): a fuse left by an earlier move goes off with this swap, on its space, whatever lies there now.
        static void OwnSwap(Game g)
        {
            if (g.newSeeds.Count > 0) { g.seeds.AddRange(g.newSeeds.Where(j => !g.seeds.Contains(j))); g.newSeeds.Clear(); }
            if (g.fuses.Count > 0) { g.res.Pops = g.fuses.Select(j => new Pop { At = j, Kind = 1, K = g.gems[j] }).ToList(); g.fuses.Clear(); }
        }
        // Stash (Quill Marrow): the held gem goes on any plain cell; that counts as the move's swap.
        public static bool PlaceStash(Game g, int cell)
        {
            if (g.stash == null || !BoardFree(g) || g.pendTick != 0 || FixedCell(g, cell) || g.ice[cell] != 0 || g.sg[cell] != 0 || HeroAt(g, cell) >= 0 || (g.piece != null && g.piece[cell] != null)) return false;
            g.gems[cell] = g.stash.Value; g.stash = null; bool second = g.pair; CountMove(g); StartMove(g, second);
            if (g.ban != null) g.ban.Left--;
            g.links = 0; g.res = new Res { T = 0, Chain = 0, A = cell, B = cell, Swap = g.mode == "moves" && !(g.rush > 0), Fuse = false }; Ev(g, E("stash").Add("cell", cell)); LureSwarm(g, cell, cell); OwnSwap(g); GiveNames(g, cell, cell);
            return true;
        }
        static int NextGem(Game g, int c)
        {
            if (g.next == null) return GemKind(g);
            int k = g.next[c]; if (g.ban != null && k == g.ban.C) k = GemKind(g);
            g.next[c] = GemKind(g); return k;
        }
        // Swap places (switch 'swapplaces'): two neighbouring heroes trade slots, and so columns. It costs a move.
        public static bool CanSwapPlaces(Game g, int a, int b) => g.lab.swapplaces && CanSwap(g) && !g.spUsed && a >= 0 && b >= 0 && a < Gemc && b < Gemc && Math.Abs(a - b) == 1;
        public static bool SwapPlaces(Game g, int a, int b)
        {
            if (!CanSwapPlaces(g, a, b)) return false;
            var T = g.team; var h = T[a]; T[a] = T[b]; T[b] = h; T[a].Slot = a; T[b].Slot = b; if (g.friend == a) g.friend = b; else if (g.friend == b) g.friend = a;
            foreach (var m in g.hist.Concat(new[] { g.mv })) { double v = m[a]; m[a] = m[b]; m[b] = v; }
            foreach (var u in g.burns) if (u.Slot == a) u.Slot = b; else if (u.Slot == b) u.Slot = a;
            if (g.sun != null) { if (g.sun.Slot == a) g.sun.Slot = b; else if (g.sun.Slot == b) g.sun.Slot = a; }
            // what the last ability gave follows the heroes too, or Reread would repeat a shield on whoever stands there now
            if (g.last != null) { double v = g.last.Sh[a]; g.last.Sh[a] = g.last.Sh[b]; g.last.Sh[b] = v; if (g.last.Slot == a) g.last.Slot = b; else if (g.last.Slot == b) g.last.Slot = a; }
            if (g.boss != null && g.boss.PageOf != null) for (int i = 0; i < g.boss.PageOf.Count; i++) { int s = g.boss.PageOf[i]; g.boss.PageOf[i] = s == a ? b : s == b ? a : s; }   // The Last Folio: whose page it is, with or without hero pieces
            if (g.hpc != null) SwapHeroSlots(g, a, b);
            // the move is told before a payoff at its end, so a hit is credited to the slot the hero stands in now and a
            // lethal payoff still moves the figures
            g.spUsed = true; CountMove(g); Array.Clear(g.own, 0, g.own.Length); Ev(g, E("places").Add("a", a).Add("b", b));
            int stage = g.stage; RampMove(g); if (g.over) return true;
            if (g.mode == "moves" && !(g.rush > 0) && g.stage == stage) g.pendTick++;   // a payoff that beat the boss spends no tick of the next
            return true;
        }
        static void Gravity(Game g)
        {
            var G = g.gems; var S = g.sg; var I = g.ice; var P = g.piece; var Q = g.prime; var H = g.hpc; var fall = new int[G.Length]; List<int> came = null;
            for (int c = 0; c < Gemc; c++)
            {
                var col = new List<(int k, int r, int s, int i, Piece p, bool q, int h)>();
                for (int r = g.GR - 1; r >= 0; r--) { int j = r * Gemc + c; if (G[j] >= 0) col.Add((G[j], r, S[j], I[j], P[j], Q[j], H != null ? H[j] : -1)); }
                int fresh = g.GR - col.Count;
                for (int r = g.GR - 1, n = 0; r >= 0; r--, n++)
                {
                    int j = r * Gemc + c;
                    if (n < col.Count) { var e = col[n]; G[j] = e.k; S[j] = e.s; I[j] = e.i; P[j] = e.p; Q[j] = e.q; if (H != null) H[j] = e.h; fall[j] = r - e.r; }
                    else
                    {
                        G[j] = NextGem(g, c); S[j] = 0; I[j] = 0; P[j] = null; Q[j] = false; fall[j] = fresh;
                        if (H == null) continue;
                        int s = PieceDueIn(g, c); H[j] = s; if (s >= 0) { G[j] = g.team[s].C; (came ??= new List<int>()).Add(j); }
                    }
                }
            }
            Ev(g, E("fall").Add("fall", fall));
            if (came != null) foreach (int j in came) Ev(g, Hp("back").Add("j", j).Add("slot", H[j]).Add("fall", true));   // a piece that fell in as a new gem; its cell is where it landed
        }
        // Who acts on a match of colour c: the living heroes of that colour (they split it), or with freepick and a colour nobody has,
        // one random living hero hitting with its own attack and no charge (owner false).
        public sealed class Actors { public List<Hero> hs, who; public bool owner; }
        public static Actors GetActors(Game g, int c)
        {
            var hs = HeroesOf(g, c);
            if (hs.Count == 0) { var L = Living(g); return new Actors { hs = hs, who = L.Count > 0 ? new List<Hero> { L[Pick(g, L.Count)] } : new List<Hero>(), owner = false }; }
            return new Actors { hs = hs, who = hs.Where(x => x.Hp > 0).ToList(), owner = true };
        }
        // The cells a fusion swap of specials a and b would clear (the bot scores swaps with it; ResolveStep does the real clear).
        // An estimate since specials fire one at a time: it clears the whole chain at once on the current board.
        public static InsertionSet FuseCells(Game g, int a, int b)
        {
            var G = g.gems; var S = (int[])g.sg.Clone(); int sa = S[a], sb = S[b]; var gone = new InsertionSet { a, b }; var fire = new List<int>(); var fk = new Dictionary<int, int>(); S[a] = S[b] = 0;
            bool Ok(int i) => !(g.piece[i] != null && g.piece[i].K == "shell");
            if (sa == 1 && sb == 1) { fk[b] = 3; fire.Add(b); } else if (sa == 2 && sb == 2) { fk[b] = 4; fire.Add(b); }
            else { int k = G[sa == 1 ? a : b]; for (int i = 0; i < G.Length; i++) if (G[i] == k && !gone.Contains(i) && Ok(i)) { fk[i] = 1; fire.Add(i); } }
            while (fire.Count > 0)
            {
                int j = fire[0]; fire.RemoveAt(0); int kind = fk.TryGetValue(j, out var f) && f != 0 ? f : S[j], k = G[j], r = j / Gemc, c = j % Gemc;
                for (int i = 0; i < G.Length; i++)
                {
                    int ri = i / Gemc, ci = i % Gemc;
                    if (gone.Contains(i) || !Ok(i) || !(kind == 4 || (kind == 3 && (Math.Abs(ri - r) <= 1 || Math.Abs(ci - c) <= 1)) || (kind == 1 && (ri == r || ci == c)) || (kind == 2 && G[i] == k))) continue;
                    gone.Add(i); if (S[i] != 0 && !(fk.TryGetValue(i, out var fi) && fi != 0)) fire.Add(i);
                }
            }
            return gone;
        }
        // A HashSet that iterates in insertion order (as a JS Set does); used where the bot loops over the cells.
        public sealed class InsertionSet : HashSet<int>, IEnumerable<int>
        {
            readonly List<int> order = new List<int>();
            public new bool Add(int v) { if (!base.Add(v)) return false; order.Add(v); return true; }
            public new IEnumerator<int> GetEnumerator() => order.GetEnumerator();
            IEnumerator<int> IEnumerable<int>.GetEnumerator() => order.GetEnumerator();
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => order.GetEnumerator();
        }

        static bool AnyPrimed(Game g) { if (g.prime == null) return false; foreach (var p in g.prime) if (p) return true; return false; }
        // The guard behind Data.MoveLinkMax: nothing waits to go off any more, no ability clear is left, and the plain gems are
        // dealt afresh until no match stands. Specials stay on the board, so the player keeps them. The view gets the "shuffle"
        // event it already knows. Hero pieces, ice and boss pieces stay where they are.
        static void StopMove(Game g)
        {
            Array.Clear(g.prime, 0, g.prime.Length); g.res.Pops = null; g.res.Fuse = false;
            int tries = 0; do { for (int j = 0; j < g.gems.Length; j++) { if (HeroAt(g, j) < 0) g.gems[j] = GemKind(g); else g.sg[j] = 0; } } while (FindGroups(g).Count > 0 && ++tries < 1000);
            Ev(g, E("shuffle"));
        }
        static bool Shelled(Game g, int i) => g.piece[i] != null && (g.piece[i].K == "shell" || g.piece[i].K == "cage");   // a match cannot use its gem and a blast leaves it
        static bool Caged(Game g, int i) => g.piece[i] != null && g.piece[i].K == "cage";

        // One resolve step. Specials fire one at a time (15 Dec, proposal section 3 option C): of the specials set off this
        // step (matched, caught in the blast, or primed on an earlier step) only the first fires; the rest stay on the board,
        // primed (g.prime), fall with gravity and fire one per step on the refilled board. Each such step is a chain step.
        static void ResolveStep(Game g)
        {
            var groups = FindGroups(g);
            bool pops = g.res.Pops != null && g.res.Pops.Count > 0, cast = pops;   // cast: an ability's clear is in this step
            if (g.links >= MoveLinkMax && (groups.Count > 0 || g.res.Fuse || AnyPrimed(g) || pops)) { StopMove(g); groups = FindGroups(g); pops = false; }
            if (groups.Count == 0 && !g.res.Fuse && !AnyPrimed(g) && !pops)
            {
                if (g.res.Chain == 0 && g.res.A >= 0 && g.moveOpen) AmbushSwap(g, null);   // a move without a match spends the ambush, a free step does not
                double whole = g.res.Raw * g.potMul; ComboEnd(g); if (g.over) return;
                if (g.lab.countswap && g.res.A >= 0) { CountSwap(g, whole, g.res.RawBy); if (g.over) return; }
                // the move that beats a boss in a run does not tick the next one: each boss gets its full opening wait (the owner, 18 Dec)
                if (g.res.Swap && g.moveStage == g.stage) g.pendTick++;
                // The ban covers every gem its last swap brings down, so "2 swaps" is two full swaps (the owner, 16 Dec).
                if (g.ban != null && g.ban.Left <= 0) { Ev(g, E("unban").Add("c", g.ban.C)); g.ban = null; }
                if (g.hpc != null) HeroPiecesAtRest(g);
                bool moved = g.moveOpen; g.moveOpen = false;
                g.res = null; if (moved) RampMove(g);
                if (moved && g.hpc != null && !g.over) HeroMoveEnd(g);
                EnsurePlay(g);
                return;
            }
            if (g.res.Chain == 0 && !g.res.Fuse && g.res.A >= 0) Longshot(g, groups);
            g.links++; int chain = ++g.res.Chain; if (chain > g.maxChain) g.maxChain = chain;
            double cm = ChainMul(g, chain), qm = ChainChargeMul(g, chain, cm), fm = g.forge ? 1.5 : 1; if (g.lab.combo) { g.potMul = Math.Max(g.potMul, cm); g.potLinks++; } var G = g.gems; var S = g.sg; var P = g.prime;
            var gone = new bool[G.Length]; var queue = new List<int>(); var born = new List<(int j, int k, int kind)>();
            // Specials primed on an earlier step go first, in cell order; then the ones in this step's matches.
            for (int j = 0; j < G.Length; j++) if (P[j]) queue.Add(j);
            foreach (var gr in groups) foreach (var j in gr.Cells) { gone[j] = true; if (S[j] != 0 && !queue.Contains(j)) queue.Add(j); }
            var extra = new List<int>(); var fk = new Dictionary<int, int>(); bool leaves = false;
            bool fused = g.res.Fuse;
            if (g.res.Fuse)
            {
                g.res.Fuse = false; int a = g.res.A, b = g.res.B, sa = S[a], sb = S[b]; g.fusions++;
                foreach (int i in new[] { a, b }) if (!gone[i]) { gone[i] = true; extra.Add(i); }
                S[a] = S[b] = 0; queue.Remove(a); queue.Remove(b);
                string what = "Blast + blast";
                if (sa == 1 && sb == 1) { fk[b] = 3; queue.Insert(0, b); leaves = g.lab.fuseleft; }
                else if (sa == 2 && sb == 2) { fk[b] = 4; queue.Insert(0, b); what = "Prism + prism"; }
                else
                {
                    // Every gem of the blast's colour becomes a blast; they go off one per step.
                    what = "Blast + prism"; int k = G[sa == 1 ? a : b];
                    for (int i = 0; i < G.Length; i++) if (G[i] == k && !gone[i] && !Shelled(g, i)) { S[i] = 1; if (!queue.Contains(i)) queue.Add(i); }
                }
                Ev(g, E("fusion").Add("what", what).Add("a", a).Add("b", b));
            }
            // Clears asked for by abilities (shatter, wash): paid like blast gems (extra). Shells and specials primed on an
            // earlier step stay; a special caught joins the queue like one a blast catches.
            List<(Pop p, List<int> cells)> popped = null; int cage = CageCell(g); bool knock = false;   // knock: something reached the cage this link
            if (pops)
            {
                popped = new List<(Pop, List<int>)>();
                foreach (var pop in g.res.Pops)
                {
                    var cells = new List<int>();
                    if (pop.Kind == 6) { for (int r = Math.Max(0, g.GR - pop.N); r < g.GR; r++) for (int c = 0; c < Gemc; c++) cells.Add(r * Gemc + c); }
                    else if (pop.Kind == 8) { for (int i = pop.N; i < G.Length; i += Gemc) cells.Add(i); }
                    else if (pop.Kind == 1) { for (int i = 0; i < G.Length; i++) if (i / Gemc == pop.At / Gemc || i % Gemc == pop.At % Gemc) cells.Add(i); KilnBlast(g); }
                    else if (pop.Kind == 7) cells.AddRange(pop.Plain ? pop.Cells.Where(i => Breakable(g, i)) : pop.Cells);
                    else { for (int i = 0; i < G.Length; i++) if (G[i] == pop.K) cells.Add(i); }
                    if (cage >= 0 && (pop.Kind == 6 || pop.Kind == 8 || pop.Kind == 1 || pop.Kind == 7) && cells.Contains(cage)) knock = true;   // a clear by colour finds no gem there
                    var took = cells.Where(i => !gone[i] && !Shelled(g, i) && !P[i]).ToList();
                    foreach (int i in took) { gone[i] = true; extra.Add(i); if (S[i] != 0 && !queue.Contains(i)) queue.Add(i); }
                    popped.Add((pop, took));
                }
                g.res.Pops = null;
            }
            GameEvent blast = null; List<int> hit = null; int ownCell = -1;
            if (queue.Count > 0)
            {
                int j = queue[0]; queue.RemoveAt(0); P[j] = false;
                if (!gone[j]) ownCell = j;   // a primed special still on the board: its own gem pops with its blast
                int kind = fk.TryGetValue(j, out var fkj) && fkj != 0 ? fkj : S[j], k = G[j]; var cells = new List<int>();
                if (kind == 1 && g.hpc != null && Temper(g, j)) kind = 3;
                // A primed special leaves the board as it fires. Its cell was paid when it was matched or caught, so it is not paid again.
                gone[j] = true;
                if (kind == 4) { for (int i = 0; i < G.Length; i++) cells.Add(i); }
                else if (kind == 3) { int r = j / Gemc, c = j % Gemc; for (int i = 0; i < G.Length; i++) { int ri = i / Gemc, ci = i % Gemc; if (Math.Abs(ri - r) <= 1 || Math.Abs(ci - c) <= 1) cells.Add(i); } }
                else if (kind == 1) { int r = j / Gemc, c = j % Gemc; for (int i = 0; i < Gemc; i++) cells.Add(r * Gemc + i); for (int i = 0; i < g.GR; i++) cells.Add(i * Gemc + c); }
                else { for (int i = 0; i < G.Length; i++) if (G[i] == k) cells.Add(i); }
                if (cage >= 0 && (kind == 1 || kind == 3 || kind == 4) && cells.Contains(cage)) knock = true;
                // A special primed on an earlier step stays primed when a blast crosses it: it was paid when it was set off.
                hit = cells.Where(i => !gone[i] && !Shelled(g, i) && !P[i]).ToList();
                // A prism whose own colour is already gone (Wren's Eclipse just broke all of it) would go off and hit nothing.
                // It takes the colour the board has most of instead, so a prism set off always does something.
                if (kind == 2 && hit.Count == 0)
                {
                    int best = -1, most = 0;
                    for (int c = 0; c < 5; c++) { int n = 0; for (int i = 0; i < G.Length; i++) if (G[i] == c && !gone[i] && !Shelled(g, i) && !P[i]) n++; if (n > most) { most = n; best = c; } }
                    if (best >= 0) { k = best; hit = Enumerable.Range(0, G.Length).Where(i => G[i] == best && !gone[i] && !Shelled(g, i) && !P[i]).ToList(); }
                }
                // Lab 'noblastchain': a special caught in this blast is cleared like any gem and does not go off.
                foreach (int i in hit) { gone[i] = true; extra.Add(i); if (S[i] != 0 && !g.lab.noblastchain && !queue.Contains(i)) queue.Add(i); }
                blast = E("blast").Add("at", j).Add("kind", kind).Add("k", k);
                if (kind == 1 || kind == 3) KilnBlast(g);
            }
            // The rest stay on the board, primed. A caught one keeps its place in extra (its cell is paid now, once).
            var primedNow = new List<int>();
            foreach (int q in queue) { gone[q] = false; if (!P[q]) primedNow.Add(q); P[q] = true; }
            if (popped != null)
                foreach (var (pop, took) in popped)
                {
                    var shown = took.Where(i => !P[i]).ToList();
                    var pe = E("blast").Add("at", pop.At).Add("kind", pop.Kind).Add("k", pop.K).Add("cells", shown).Add("ks", shown.Select(i => G[i]).ToList()); if (pop.Fang) pe.Add("fang", true); Ev(g, pe);
                }
            if (blast != null)
            {
                var shown = hit.Where(i => !P[i]).ToList(); if (ownCell >= 0) shown.Insert(0, ownCell);
                Ev(g, blast.Add("cells", shown).Add("ks", shown.Select(i => G[i]).ToList()));
            }
            if (primedNow.Count > 0) Ev(g, E("primed").Add("cells", primedNow).Add("ks", primedNow.Select(i => S[i]).ToList()));
            var teams = g.hpc != null ? ChainHeroPieces(g, groups, gone, extra) : null;
            foreach (var gr in groups) if ((gr.Shape == "line" || !g.lab.shapes) && (gr.Cells.Count >= 4 || BloomOf(g, gr) != null))
                {
                    // A line that holds a special still waiting to go off leaves no new special. Without this, four or more
                    // waiting specials of one colour in a line never run out: each step one goes off, the line counts as a
                    // match of four or five again and puts a new special where that one was. With no hero of that colour
                    // standing nothing even took damage, so the fight never ended (Rime Warden, seed 39595).
                    if (gr.Cells.Any(j => P[j])) continue;
                    int sw = -1; if (chain == 1) foreach (var j in gr.Cells) if (j == g.res.A || j == g.res.B) { sw = j; break; }
                    int at = sw >= 0 ? sw : gr.Cells[gr.Cells.Count >> 1];
                    if (!gone[at]) { at = -1; foreach (var j in gr.Cells) if (gone[j]) { at = j; break; } }   // never on a primed special
                    if (at >= 0 && HeroAt(g, at) >= 0) at = OffHeroCell(g, gr.Cells, gone);
                    if (at >= 0 && born.Exists(x => x.j == at)) { at = -1; foreach (int j in gr.Cells) if (gone[j] && HeroAt(g, j) < 0 && !born.Exists(x => x.j == j)) { at = j; break; } }   // Lab 'twocolour': two matches never leave their specials on one square
                    if (at < 0 || g.lab.noblasts) continue;
                    born.Add((at, gr.K, gr.Cells.Count >= 5 && !g.lab.noprisms ? 2 : 1));
                    if (gr.Cells.Count == 3) { var b = BloomOf(g, gr); b.Blooms--; Ev(g, E("bloomed").Add("cell", at).Add("c", gr.K).Add("slot", b.Slot).Add("left", b.Blooms)); }
                }
            // Lab 'fuseleft': on the cell the swap ended on, or the other one when a hero piece or a new special is there.
            if (leaves) foreach (int j in new[] { g.res.B, g.res.A }) if (gone[j] && HeroAt(g, j) < 0 && !born.Any(x => x.j == j)) { born.Add((j, G[j], 1)); Ev(g, E("fuseleft").Add("j", j)); break; }
            CounterClear(g, gone); if (g.res.Cross) CrackWall(g); var once = g.lab.twocolour ? new HashSet<int>() : null;
            foreach (var gr in groups)
            {
                int c = gr.K, n = gr.Cells.Count, sm = gr.Shape == "square" ? 1 : SizeMul(n); var A = GetActors(g, c); int K = A.who.Count; var h = K > 0 ? A.who[0] : A.hs[0]; bool alive = K > 0;
                var hurt = alive || !A.owner || !g.lab.wounded ? null : A.hs.Where(x => IsWounded(g, x)).ToList(); if (hurt != null && hurt.Count == 0) hurt = null; if (hurt != null) h = hurt[0];
                bool credit = !g.lab.swapcredit || (chain == 1 && gr.Cells.Any(j => j == g.res.A || j == g.res.B));
                Ev(g, E("match").Add("cells", gr.Cells.Where(j => !P[j]).ToList()).Add("c", c).Add("slot", h.Slot).Add("n", n).Add("sm", sm).Add("cm", cm).Add("chain", chain).Add("alive", alive).Add("rev", !alive && CanRise(g)).Add("wounded", hurt != null));
                Matched(g, c, n); WallMatch(g, Fresh(g, gr.Cells, once)); SunMatch(g, gr.Cells); SeedMatch(g, gr.Cells, c, A.who, alive);
                if (alive)
                {
                    double hm = g.hpc != null ? Shade(g, gr) : 1, did = g.dealt;
                    foreach (var x in A.who)
                    {
                        HitBoss(g, x.Atk * g.atkMul * sm * cm * fm * hm / K, x.C, false, x.Slot);
                        // Lab 'hpcharge': plain gems charge nothing; only a match through the hero's own piece does.
                        if (credit && A.owner && PieceChargeOnly(g, x)) { if (gr.Cells.Contains(HeroCell(g, x.Slot))) AddCharge(g, x, x.Need * PieceMatchCharge); }
                        else if (credit && A.owner)
                        {
                            AddCharge(g, x, sm * qm / K);
                            if (g.lab.wants && ((x.Want == "big" && n >= 4) || (x.Want == "chain" && chain >= 2) || (x.Want == "column" && gr.Cells.Any(j => j % Gemc == x.Slot)))) AddCharge(g, x, 0.5 * sm * qm / K);
                        }
                    }
                    if (g.hpc != null && !g.over) KeepTop(g, A.who, sm * cm * fm * hm, g.dealt - did);
                    // a fallen hero of the colour still fills its Rising meter while an ally of that colour stands (Free picks)
                    if (CanRise(g) && credit && A.owner) { var down = A.hs.Where(x => x.Hp <= 0 && !x.Bench).ToList(); foreach (var x in down) AddRev(g, x, sm * cm / down.Count); }
                }
                else
                {
                    if (hurt != null)
                    {
                        double did = g.dealt; foreach (var x in hurt) { HitBoss(g, x.Atk * g.atkMul * WoundHit * sm * cm * fm / hurt.Count, x.C, false, x.Slot); if (g.over) return; }
                        if (g.hpc != null) KeepTop(g, hurt, WoundHit * sm * cm * fm, g.dealt - did);
                    }
                    if (CanRise(g) && credit) { var down = A.hs.Where(x => !x.Bench).ToList(); foreach (var x in down) AddRev(g, x, sm * cm / down.Count); }   // the bench takes no share
                }
                if (g.over) return;
                ShapeDef sh = g.lab.shapes && Shapes.TryGetValue(gr.Shape, out var shd) ? shd : null;
                if (sh != null && alive)
                {
                    Ev(g, E("spell").Add("shape", gr.Shape).Add("c", c).Add("slot", h.Slot).Add("cells", gr.Cells.Where(j => !P[j]).ToList())); g.spells++;
                    g.byShape.TryGetValue(gr.Shape, out var bs); g.byShape[gr.Shape] = bs + 1;
                    if (chain > 1 && gr.Shape == "square") { g.byShape.TryGetValue("sqCascade", out var sq); g.byShape["sqCascade"] = sq + 1; }
                    if (sh.Heal != 0) foreach (var x in A.who) x.Hp = Math.Min(x.Max, x.Hp + x.Max * sh.Heal / K * (g.con.Contains("halfheal") ? 0.5 : 1));
                    if (sh.Shield != 0) foreach (var x in Living(g)) AddShield(x, "ward", sh.Shield);
                    if (sh.Wait != 0 && g.boss != null) g.boss.Timer += sh.Wait;
                    if (sh.Hit != 0) foreach (var x in A.who) HitBoss(g, x.Atk * g.atkMul * sh.Hit * cm * fm / K, x.C, true, x.Slot);
                    if (g.over) return;
                }
            }
            var per = new int[5]; foreach (int i in extra) per[G[i]]++;
            for (int c = 0; c < 5; c++)
            {
                if (per[c] == 0) continue; var A = GetActors(g, c); int K = A.who.Count;
                if (K == 0)
                {
                    if (A.owner && g.lab.wounded) { var hurt = A.hs.Where(x => IsWounded(g, x)).ToList(); foreach (var x in hurt) { HitBoss(g, x.Atk * g.atkMul * 0.5 * WoundHit * per[c] * cm * fm / hurt.Count, x.C, false, x.Slot); if (g.over) return; } }
                    if (CanRise(g) && !g.lab.swapcredit) { var down = A.hs.Where(x => !x.Bench).ToList(); foreach (var x in down) AddRev(g, x, per[c] * cm / 5 / down.Count); } continue;
                }
                foreach (var x in A.who)
                {
                    HitBoss(g, x.Atk * g.atkMul * 0.5 * per[c] * cm * fm / K, x.C, false, x.Slot);
                    if (!g.lab.swapcredit && A.owner && !PieceChargeOnly(g, x)) { AddCharge(g, x, per[c] * qm / 5 / K); if (g.lab.wants && x.Want == "special") AddCharge(g, x, 0.5 * per[c] * qm / 5 / K); }
                }
                if (CanRise(g) && !g.lab.swapcredit && A.owner) { var down = A.hs.Where(x => x.Hp <= 0 && !x.Bench).ToList(); foreach (var x in down) AddRev(g, x, per[c] * cm / 5 / down.Count); }
                if (g.over) return;
            }
            if (chain == 1 && g.res.A >= 0) { AmbushSwap(g, groups); if (g.over) return; }   // before his piece can lay a new one below
            if (g.hpc != null) { HeroPassives(g, groups); ClearHeroPieces(g, gone, born, teams, groups, g.lab.specialcombo ? hit : null); if (g.over) return; }
            if (g.piece.Any(p => p != null))
            {
                foreach (var gr in groups)
                {
                    var nb = new InsertionSet();
                    foreach (int j in gr.Cells) { int r = j / Gemc, c = j % Gemc; if (r > 0) nb.Add(j - Gemc); if (r < g.GR - 1) nb.Add(j + Gemc); if (c > 0) nb.Add(j - 1); if (c < Gemc - 1) nb.Add(j + 1); }
                    foreach (int j in nb) if (j == cage) knock = true; else if (!gone[j]) PieceHit(g, j, cast);
                }
                if (cage >= 0) { gone[cage] = false; if (knock) CageHit(g, cage); }
                for (int j = 0; j < G.Length; j++) if (gone[j] && g.piece[j] != null)
                    {
                        var p = g.piece[j]; g.piece[j] = null; if (p.K == "spike") g.Pst("defused"); else if (p.K == "ember") g.Pst("doused"); else if (p.K == "eye") g.Pst("eyes"); else if (p.K == "lock") g.Pst("locks");
                        var ce = E("piece").Add("op", "clear").Add("k", p.K).Add("j", j); Ev(g, p.K == "ember" ? Doused(g, ce, cast) : ce);
                    }
            }
            if (g.vault != null) { VaultClear(g, gone); if (g.over) return; }
            for (int j = 0; j < G.Length; j++) if (gone[j]) { G[j] = -1; S[j] = 0; g.ice[j] = 0; }
            foreach (var (j, k, kind) in born) { G[j] = k; S[j] = kind; Ev(g, E("born").Add("j", j).Add("kind", kind)); }
            if (chain > 1) Ev(g, E("chain").Add("n", chain));
            int[] stones = g.hpc != null ? Stones(g, "stonefall") : null, divers = g.hpc != null ? Stones(g, "dive") : null;
            Gravity(g); LookBehind(g); if (g.hpc != null) { Buoys(g); FlyMoths(g); Afterimages(g); ComboBursts(g); Dive(g, divers); BiteFangs(g); if (g.over) return; } g.res.T = AnyPrimed(g) ? SpecialStepT : StepT;
            if (stones != null) Stonefall(g, stones);
            KilnEarly(g);
            if (g.lab.quickchain && g.res != null) g.res.T *= ChainPace(g, chain);
            if (fused && g.lab.fuselink && g.res != null) g.res.T = Math.Max(g.res.T, FuseStepT);
        }
        // Lab 'quickchain': how much of a step is waited after link n. The last link, with nothing left to match or go off, waits in full.
        static double ChainPace(Game g, int n)
        {
            if (n <= 3 || (FindGroups(g).Count == 0 && !AnyPrimed(g) && !(g.res.Pops != null && g.res.Pops.Count > 0))) return 1;
            return Math.Max(QuickFloor, 1 - QuickStep * (n - 3));
        }
    }
}
