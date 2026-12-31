// A bot that plays more like a good person than HeroesBot does (docs/balance-report-15dec-2.md). For every move it can
// make it plays the real rules on a copy of the fight, a few times with made-up refills (never the fight's own next gems),
// and takes the move whose outcome is worth most: damage, charge, specials on the board, health kept, and what the board
// offers next. So it finds blast setups, fusions and casts that land well without any of them being coded by hand.
// HeroesBot stays as it is: the parity recordings are its fights. This file only uses the public rules, so it also builds
// against older versions of them, which is how it was checked against the owner's own results.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static Heroes.Logic.Data;

namespace Heroes.Logic.Bots
{
    /// <summary>A full copy of a fight. Nothing the rules write is shared with the original.</summary>
    public static class GameCopy
    {
        static readonly Func<object, object> shallow = (Func<object, object>)Delegate.CreateDelegate(typeof(Func<object, object>), typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic));
        static T C<T>(T o) where T : class => o == null ? null : (T)shallow(o);
        static List<T> L<T>(List<T> l) => l == null ? null : new List<T>(l);
        static T[] A<T>(T[] a) => a == null ? null : (T[])a.Clone();

        /// <summary>The copy draws from rnd; null copies the fight's own generator, so the copy plays out exactly alike.</summary>
        public static Game Of(Game g, Rng rnd = null)
        {
            var o = C(g);
            o.ev = new List<GameEvent>(); o.rnd = rnd ?? new Rng(g.rnd.State); o.lab = g.lab; o.con = g.con;
            o.team = new Hero[g.team.Length];
            for (int i = 0; i < o.team.Length; i++) { var h = C(g.team[i]); h.ShSrc = new List<ShieldSrc>(h.ShSrc.Count); foreach (var s in g.team[i].ShSrc) h.ShSrc.Add(C(s)); o.team[i] = h; }
            Hero H(Hero h) { int at = Array.IndexOf(g.team, h); return at >= 0 ? o.team[at] : h; }
            o.res = C(g.res); if (o.res != null && g.res.Pops != null) o.res.Pops = g.res.Pops.Select(C).ToList();
            o.cine = C(g.cine); o.queue = L(g.queue); o.gems = A(g.gems); o.sg = A(g.sg); o.ice = A(g.ice); o.prime = A(g.prime); o.next = A(g.next);
            o.piece = A(g.piece); for (int j = 0; j < o.piece.Length; j++) o.piece[j] = C(o.piece[j]);
            o.boss = C(g.boss); o.boss.Frost = L(g.boss.Frost); o.boss.Marks = L(g.boss.Marks); o.boss.Fires = L(g.boss.Fires); o.boss.Pages = L(g.boss.Pages); o.boss.PageOf = L(g.boss.PageOf);
            o.vault = C(g.vault); if (o.vault != null) { o.vault.Area = L(g.vault.Area); o.vault.Glass = L(g.vault.Glass); o.vault.Rnd = new Rng(g.vault.Rnd.State); }
            o.burns = g.burns.Select(C).ToList(); o.ramps = g.ramps.Select(r => { var x = C(r); x.H = H(r.H); x.Got = A(r.Got); return x; }).ToList();
            o.sun = C(g.sun); o.ban = C(g.ban); o.own = A(g.own); o.mv = A(g.mv); o.hist = g.hist.Select(A).ToList();
            o.offer = A(g.offer); o.boosts = L(g.boosts); o.hurtNow = L(g.hurtNow);
            if (g.tu != null) o.tu = new Teamup { Made = g.tu.Made, M = g.tu.M.Select(m => new TeamupMember { H = H(m.H), Base = m.Base }).ToList() };
            o.byShape = new Dictionary<string, int>(g.byShape); o.pst = new Dictionary<string, int>(g.pst);
            o.hpc = A(g.hpc); o.hpq = L(g.hpq); o.hpFires = A(g.hpFires); o.hpPaid = A(g.hpPaid); o.hpIn = A(g.hpIn); o.hpDive = A(g.hpDive); o.hpLow = A(g.hpLow); o.hpLowMove = A(g.hpLowMove);
            o.fuses = L(g.fuses); o.seeds = L(g.seeds); o.newSeeds = L(g.newSeeds); o.last = C(g.last); if (o.last != null) o.last.Sh = A(g.last.Sh);
            return o;
        }
    }

    /// <summary>What a fight looked like, gathered step by step: hook Step into a bot's AfterStep.</summary>
    public sealed class FightTally
    {
        public double[] Dealt = new double[5], Cast = new double[5];   // damage by slot; Cast is the part from big hits
        public double Low = 1;             // the least health the team had, as a share of the whole
        public double[] ByLink = new double[12];   // damage by chain link (0: outside a resolve, 11: link 11 and later)
        public int Links;
        public void Step(Game g)
        {
            foreach (var e in g.ev)
            {
                if (e.T != "bosshit") continue;
                int s = e.Int("slot"); double d = e.Num("d"); if (s < 0 || s >= 5) continue;
                Dealt[s] += d; if (e.Bool("big")) Cast[s] += d; else ByLink[g.res == null ? 0 : Math.Min(11, g.res.Chain)] += d;
            }
            double hp = 0, mx = 0; foreach (var h in g.team) if (!h.Bench) { hp += h.Hp; mx += h.Max; }
            if (hp / mx < Low) Low = hp / mx;
        }
    }

    public sealed class PlayerBot
    {
        public Lab Lab = new Lab();
        public int? Boss;
        /// <summary>A set of bosses fought in a row, in place of Boss.</summary>
        public int[] Bosses;
        public BossTweak[] Tweaks;
        public int Level = 1, Rank, Rows;
        public string[] Contracts = new string[0];
        public AbilityPick[] Abilities;
        public PiecePick[] PiecePicks;
        /// <summary>How many made-up refills each move is tried with. More is a steadier judge, not a cheat.</summary>
        public int Samples = 4;
        /// <summary>Seconds a person needs to see and make the next swap while a Rush runs.</summary>
        public double RushGap = 0.9;
        /// <summary>How much the next move the board offers counts, 0 to 1.</summary>
        public double Ahead = 0.5;
        /// <summary>How much stopping a mega counts, 0 to ignore it (for testing whether stopping it is skill or luck: see Tests/EditMode/TryingNowTests.MegaStopBotReport).</summary>
        public double MegaCare = 1;
        public VaultOpt Vault;
        /// <summary>How much opening the vault counts, 0 to play as if no vault were there.</summary>
        public double VaultCare = 1;
        /// <summary>What an hourglass is worth beside a lock (1). 0: never aimed for.</summary>
        public double GlassCare = 0.4;
        /// <summary>Two swaps as one plan while the first is free (Sola's Double Step and Light Feet): this many of the best first swaps are
        /// each judged by the best swap that can follow. 0, the default: one swap at a time, as every report before 29 Dec was made.</summary>
        public int Pair;
        /// <summary>What Pair plans: 1 a free match and the move after it, 2 a free step and the move after it, 4 also two paid moves in a row,
        /// for every hero alike. Added up.</summary>
        public int PairWhat = 3;
        /// <summary>The share of those chances it takes the time to plan. A person does not plan every swap.</summary>
        public double PairOdds = 1;
        public Action<Game> BeforeStep;  // sees the board as the step will find it
        public Action<Game> AfterStep;   // sees g.ev after each step, before the bot clears it
        public int Locks;

        // What things are worth, in points of boss damage.
        const double Blast = 220, Prism = 380, Health = 900, Down = 900, RushSecond = 90, FreeSwap = 180, Daze = 350, MegaStop = 350, CounterStop = 3000;

        Rng brng;

        // The damage a cast is worth, so that a share of a bar has a price. Utility is priced in too, roughly.
        static double Worth(Game g, Hero h)
        {
            var s = h.Sp; double x;
            switch (s.Kind)
            {
                case "stoke": case "burn": x = s.Hit + s.Pow; break;
                case "surge": x = s.Hit + s.Pow * 7; break;
                case "nukex": x = s.Pow * 5; break;
                case "lastx": x = s.Hit + s.Pow * 0.25; break;
                case "feed": case "bloom": case "convert": case "temper": x = s.Hit + 16; break;
                case "shatter": case "wash": x = s.Hit + 9; break;
                case "banish": case "ban": x = s.Hit + 6; break;
                case "frenzy": case "forge": case "doublestep": x = s.Hit + 14; break;
                case "kiln": x = s.Hit + s.Rest * 1.5; break;
                case "countdown": x = s.Hit + 3; break;
                case "fathom": x = s.Hit + 2 + 9; break;
                case "blossom": x = s.Hit + 14; break;
                case "longshot": x = s.Hit + 10; break;
                case "castnet": x = s.Hit + 10; break;
                case "gate": x = s.Hit + 2 + 6; break;
                case "wall": case "hightide": x = s.Hit + 8; break;
                case "nuke": x = s.Hit; break;
                default: x = s.Hit + 6; break;   // heals, shields, delays
            }
            return x * h.Atk * g.atkMul * (g.lab.elements ? ElMul(h.C, g.boss.D.El) : 1);
        }

        const double CageCare = 150;   // Lab 'friend': what one crack of the cage is worth

        double Value(Game g)
        {
            if (g.over && !(g.vault != null && VaultCare == 0)) return g.won ? 1e6 - 100 * g.made : -1e6 + g.dealt;
            double v = g.dealt;
            foreach (var h in g.team)
            {
                if (h.Bench) continue;
                if (h.Hp <= 0) { v -= Down; continue; }
                // the first half of a health bar matters more than the second; shields count as health, up to a point
                double f = Math.Min(1.3, (h.Hp + 0.7 * h.Shield) / h.Max); v += Health * Math.Sqrt(f);
                v += Worth(g, h) * Math.Min(1, (h.Charge + (h.Queued ? h.Need : 0)) / h.Need) * 0.9;
            }
            for (int j = 0; j < g.sg.Length; j++)
            {
                if (g.sg[j] == 0) continue;
                v += g.sg[j] == 1 ? Blast : Prism;
                if (!g.lab.fusion || Rules.FixedCell(g, j)) continue;
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + Gemc; if (b >= g.sg.Length || (q == 0 && b % Gemc == 0) || g.sg[b] == 0 || Rules.FixedCell(g, b)) continue;
                    v += g.sg[j] + g.sg[b] == 2 ? 150 : 700;   // ready to be put together
                }
            }
            if (g.rush > 0) v += RushSecond * g.rush;
            foreach (var r in g.ramps) if (r.Kind == "doublestep" && r.H.Hp > 0) v += FreeSwap * (r.N + r.Left - (r.Born > g.made ? 0 : 1));
            foreach (var h in g.team) if (h.Hp > 0) v += 0.8 * Blast * h.Shots;
            foreach (var u in g.burns) v += 0.9 * u.Per * u.Left;
            foreach (var r in g.ramps) if (r.Kind == "countdown") v += 0.9 * Math.Min(r.H.Atk * g.atkMul * r.Cap, Math.Max(r.H.Atk * g.atkMul * (r.Base + 0.5 * r.Left), r.Top));
            foreach (var r in g.ramps) if (r.Kind == "kiln") v += 0.9 * r.H.Atk * g.atkMul * (r.Base + r.Per * Math.Min(r.Cap, r.N + 0.4 * r.Left)); else if (r.Kind == "surge") v += 0.9 * r.H.Atk * r.Per * Math.Min(r.Cap, r.N + 2 * r.Left);
            var bs = g.boss; if (g.lab.@break) v += Daze * bs.Brk / bs.BrkMax;
            if (g.vuln > 0) v += 120 * g.vuln; if (g.hex > 0) v += 120 * g.hex;
            // Price a stop by the rule, never by state that goes away when the stop happens: the Cinder Moth (dropped 18 Dec) was
            // priced by "moth still out", so its kill scored less than two hits and the bot steered away from the last one.
            // Marks stay listed after the counter breaks, so they are safe.
            double stop = (bs.Marks != null ? CounterStop : MegaStop) * MegaCare; if (bs.Kind == "mega") v += bs.Broken ? stop : stop * Math.Min(1, bs.Mdmg / Math.Max(1, bs.MegaNeed));
            // Lab 'icewall': a layer is worth its share of the stop, a stopped mega keeps its worth after it fizzles (a stop on the last
            // move is still a stop), and a swap across the wall on offer is a step towards the next layer. MegaCare 0: none of it.
            if (Rules.WallOn(g.lab, bs.D))
            {
                v += MegaCare * CounterStop * g.megaFizz; stop = MegaCare * CounterStop;
                if (bs.Kind == "mega") { v += stop * (bs.Broken ? 1 : bs.Mdmg / bs.MegaNeed) - MegaStop * MegaCare * (bs.Broken ? 1 : Math.Min(1, bs.Mdmg / Math.Max(1, bs.MegaNeed))); if (Rules.WallUp(g) && Rules.LinePlays(g, bs.Wall) > 0) v += stop * 0.15; }
            }
            // Lab 'lure': every step nearer the water is worth its share of the stop. Stopped counts as with the wall.
            if (Rules.LureOn(g.lab, bs.D))
            {
                v += MegaCare * CounterStop * g.megaFizz;
                if (bs.Fires != null) v += MegaCare * (bs.Broken ? CounterStop - MegaStop : CounterStop * 0.8 * (1 - Rules.Steps(bs.Swarm, bs.Well) / (LureSteps + 1.0)));
            }
            // Lab 'curtain': every hero out is worth its share of the stop. Stopped counts as with the wall.
            if (Rules.CurtainOn(g.lab, bs.D))
            {
                v += MegaCare * CounterStop * g.megaFizz;
                if (bs.Curtain != 0) v += MegaCare * (bs.Broken ? CounterStop - MegaStop : CounterStop * 0.8 * (1 - Rules.HeroesBehind(g) / 4.0));
            }
            // Lab 'names': every page given back is worth its share of the stop. Stopped counts as with the wall.
            if (Rules.NamesOn(g.lab, bs.D))
            {
                v += MegaCare * CounterStop * g.megaFizz;
                if (bs.Pages != null) v += MegaCare * (bs.Broken ? CounterStop - MegaStop : CounterStop * 0.8 * (1 - (bs.Pages.Count - 0.3 * bs.Pages.Count(j => PageNear(g, j))) / Math.Max(1, bs.MegaNeed)));
            }
            v += 25 * Math.Min(4, bs.Timer);
            // Lab 'spread': an ember is worth the share of Wildfire it adds, on the same scale as a marked square (CounterStop for all
            // of it), and a spark half of one more. MegaCare 0 prices them at nothing, for the all-out against ignoring test.
            bool spread = Rules.SpreadOn(g.lab, bs.D);
            if (spread) v -= MegaCare * CounterStop * SpreadHit * (Rules.EmberCount(g) + 0.5 * Rules.Sparks(g).Count);
            if (g.piece != null) foreach (var p in g.piece) if (p != null && !(spread && p.K == "ember")) v -= p.K == "cage" ? CageCare * p.N : p.K == "spike" || p.K == "ember" ? 60 : p.K == "eye" ? 60 : 20;
            if (g.hpc != null) v += Pieces(g);
            if (g.vault != null) v += VaultCare * Keys(g);
            return v + Ahead * Offers(g);
        }

        // The Sealed Vault: a key, and how near the next one is.
        double Keys(Game g)
        {
            var w = g.vault; return KeyWorth * (w.Got + 0.9 * (1 - w.Area.Count / (double)(VaultSide * VaultSide)) + (w.Extra > 0 ? GlassCare * (w.Turned + 0.8 * (1 - w.Glass.Count / (double)VaultGlass)) : 0));
        }
        const double KeyWorth = 3000;

        // Lab 'names': the gem this page wants is one step away.
        static bool PageNear(Game g, int j)
        {
            int c = Rules.PageWants(g, j); if (c < 0 || Rules.FixedCell(g, j)) return false;
            foreach (int i in new[] { j - 1, j + 1, j - Gemc, j + Gemc }) if (i >= 0 && i < g.gems.Length && Rules.GemAdj(i, j) && g.gems[i] == c && !Rules.FixedCell(g, i)) return true;
            return false;
        }

        // Ambush: what the waiting shark's bite would do.
        static double Bite(Game g, Hero h) => h.Atk * g.atkMul * KitTrials.BigBite(g.lab) * (g.lab.elements ? ElMul(h.C, g.boss.D.El) : 1);

        // Hero pieces: what a piece is worth where it stands, for the moves after this one. Only the powers that pay for a good
        // place are here; everything a power does in the move itself is already in the numbers above.
        static double Pieces(Game g)
        {
            double v = 0;
            foreach (var h in g.team) if (Rules.AmbushWaits(g, h.Slot)) v += 0.2 * Bite(g, h);   // and more when a match of four is on offer, see Offers
            foreach (var h in g.team)
            {
                string key = Rules.PowerOf(h)?.Key; if (key == null || !Rules.HeroPieceOn(g, h.Slot)) continue;
                int j = Rules.HeroCell(g, h.Slot); double hit = h.Atk * g.atkMul * (g.lab.elements ? ElMul(h.C, g.boss.D.El) : 1);
                if (key == "hearth") for (int b = 0; b < g.gems.Length; b++) if (Rules.GemAdj(j, b) && g.gems[b] == h.C) v += 0.7 * HearthBurn * hit;
                if (key == "stonefall") v += 0.3 * StoneHit * hit * (g.GR - 1 - j / Gemc);   // the rows left to fall
                // Buoy: the nearer the bottom row she floats, the nearer the heal, for as much of it as the team has room for
                if (key == "buoy" && j / Gemc < g.GR - 1) foreach (var x in g.team) if (x.Hp > 0 && !x.Bench) v += 0.25 * Health * Math.Min(KitTrials.Buoy(g.lab), 1 - x.Hp / x.Max) * (j / Gemc) / (g.GR - 1);
                if (key == "temper") for (int b = 0; b < g.sg.Length; b++) if (g.sg[b] == 1 && (b / Gemc == j / Gemc || b % Gemc == j % Gemc)) v += 100;   // it would go off three wide
            }
            return v;
        }

        // The best plain sight of the next move: the match or fusion the board offers now, before anything falls.
        static double Offers(Game g)
        {
            bool both = g.hpc != null && g.lab.twocolour; var counted = new HashSet<int>();   // Lab 'twocolour': Pell's water moves with her, so a swap of her gem is seen too
            double best = 0; var G = g.gems; double bite = 0; if (g.hpAmbush != 0) foreach (var h in g.team) if (Rules.AmbushWaits(g, h.Slot)) bite += Bite(g, h);
            for (int j = 0; j < G.Length; j++)
                for (int q = 0; q < 2; q++)
                {
                    int b = q == 0 ? j + 1 : j + Gemc; if (b >= G.Length || (q == 0 && b % Gemc == 0) || (G[j] == G[b] && g.sg[j] == 0 && !(both && (g.hpc[j] >= 0 || g.hpc[b] >= 0))) || Rules.FixedCell(g, j) || Rules.FixedCell(g, b)) continue;
                    double v = 0; bool four = false;
                    int t = G[j]; G[j] = G[b]; G[b] = t; t = g.sg[j]; g.sg[j] = g.sg[b]; g.sg[b] = t; counted.Clear();
                    foreach (var x in Rules.FindGroups(g, G, g.piece, both ? Rules.SwappedHpc(g.hpc, j, b) : null))
                    {
                        int n = x.Cells.Count, m = n >= 5 ? 3 : n == 4 ? 2 : 1; double pay = 0;
                        foreach (var h in g.team) if (h.C == x.K && h.Hp > 0) pay = Math.Max(pay, h.Atk * (g.lab.elements ? ElMul(h.C, g.boss.D.El) : 1) + Worth(g, h) / h.Need);
                        four |= n >= KitTrials.AmbushMatch; v += pay * m + (n >= 5 ? Prism : n == 4 ? Blast : 0); foreach (int i in x.Cells) if (g.sg[i] != 0 && counted.Add(i)) v += 120;
                    }
                    t = G[j]; G[j] = G[b]; G[b] = t; t = g.sg[j]; g.sg[j] = g.sg[b]; g.sg[b] = t;
                    if (four) v += bite;
                    if (v > best) best = v;
                }
            return best;
        }

        static bool AtRest(Game g) => g.over || g.offer != null || Rules.CanSwap(g);
        // Time may jump while something is in flight; the rules only count seconds between steps then.
        static double Dt(Game g) => g.res != null || g.cine != null || g.queue.Count > 0 ? 3 : 1.0 / 60;

        struct Act { public int Kind, A, B; }   // 0 swap gems, 1 swap places, 2 drop the stash, 3 fire a hero
        static bool Do(Game g, Act a) => a.Kind == 0 ? Rules.SwapGems(g, a.A, a.B) : a.Kind == 1 ? Rules.SwapPlaces(g, a.A, a.B) : a.Kind == 2 ? Rules.PlaceStash(g, a.A) : Rules.FireHero(g, a.A);

        static List<Act> Acts(Game g)
        {
            var o = new List<Act>(); int n = g.gems.Length;
            for (int j = 0; j < n; j++)
            {
                if ((j + 1) % Gemc != 0) o.Add(new Act { A = j, B = j + 1 });
                if (j + Gemc < n) o.Add(new Act { A = j, B = j + Gemc });
                if (g.stash != null) o.Add(new Act { Kind = 2, A = j });
            }
            for (int s = 0; s + 1 < Gemc; s++) if (Rules.CanSwapPlaces(g, s, s + 1)) o.Add(new Act { Kind = 1, A = s, B = s + 1 });
            return o;
        }

        // The worth of doing a now, over the sample refills; null when the rules refuse it.
        double? Try(Game g, Act a, int[] seeds)
        {
            double sum = 0;
            foreach (int s in seeds)
            {
                var c = GameCopy.Of(g, new Rng(s)); if (!Do(c, a)) return null;
                for (int i = 0; i < 600 && !AtRest(c); i++) { Rules.Step(c, Dt(c)); c.ev.Clear(); }
                sum += Value(c);
            }
            return sum / seeds.Length;
        }
        // The best first swap when it may be free. A swap that costs the move is worth what it leaves, as ever. A free one is worth what
        // the best paid swap after it leaves. After a step without a match nothing falls, so every sample shares one board and is judged
        // like any other move. After a free match the player sees what fell before choosing, so each sample finds its own best second swap
        // on two refills; that reads a little high, but all first swaps are free matches then, so it reads high for all of them alike.
        Act PairBest(Game g, int[] seeds, out double top)
        {
            var plain = new List<(Act a, double v)>(); foreach (var a in Acts(g)) { var v = Try(g, a, seeds); if (v != null) plain.Add((a, v.Value)); }
            bool match = Rules.FreeSwapReady(g) ? (PairWhat & 1) != 0 : (PairWhat & 4) != 0 && !((PairWhat & 2) != 0 && Rules.FreeStepReady(g)); bool steps = (PairWhat & 2) != 0; Act best = default; top = double.NegativeInfinity; int looked = 0;
            foreach (var (a, one) in plain.OrderByDescending(x => x.v))
            {
                double v = one; var c = GameCopy.Of(g, new Rng(seeds[0])); if (!Do(c, a)) continue;
                bool free = c.made == g.made, step = free && c.pair == g.pair;   // a step opens no pair, a free match does
                if (step) { if (steps) { Rest(c); var w = Second(c, seeds); if (w != null) v = w.Value; } }
                else if (match && free == Rules.FreeSwapReady(g))
                {
                    if (looked++ >= Pair) continue;
                    double sum = 0; int n = 0;
                    foreach (int s in seeds) { c = GameCopy.Of(g, new Rng(s)); Do(c, a); Rest(c); var w = c.over ? Value(c) : Second(c, new[] { s ^ 0x2545f491, s ^ 0x1b873593 }); if (w != null) { sum += w.Value; n++; } }
                    if (n > 0) v = sum / n;
                }
                if (v > top) { top = v; best = a; }
            }
            return best;
        }
        static void Rest(Game c) { for (int i = 0; i < 600 && !AtRest(c); i++) { Rules.Step(c, Dt(c)); c.ev.Clear(); } }
        double? Second(Game c, int[] seeds) { if (!Rules.CanSwap(c)) return null; double? top = null; foreach (var b in Acts(c)) { var w = Try(c, b, seeds); if (w != null && (top == null || w > top)) top = w; } return top; }
        int[] Seeds(int n) { var o = new int[n]; for (int i = 0; i < n; i++) o[i] = (int)(brng.Next() * 2000000000); return o; }

        // Tap to fire: cast when it is worth more now than the bar is kept for (the boss is dazed, another hero is ready),
        // when the bar would be lost, or when it has waited three moves.
        bool Fire(Game g)
        {
            double best = 0; int at = -1; double now = 0; bool priced = false;
            foreach (var h in g.team)
            {
                if (!Rules.CanFire(g, h.Slot)) continue;
                if (!priced) { now = Value(g); priced = true; }
                bool soon = g.boss.Timer <= 1 && (g.boss.Kind == "drain" || Rules.BossTarget(g) == h.Slot), late = g.made - h.HeldAt >= 3;
                double v = Try(g, new Act { Kind = 3, A = h.Slot }, Seeds(Samples)).Value - now + (soon || late ? 1e5 : 0);
                if (v > best) { best = v; at = h.Slot; }
            }
            return at >= 0 && Rules.FireHero(g, at);
        }

        static readonly string[] PrefHurt = { "heal", "ward", "atk", "charge", "chain", "moves" }, PrefFine = { "atk", "chain", "charge", "ward", "heal", "moves" };
        static int Boost(Game g)
        {
            double a = 0; foreach (var h in Rules.Living(g)) a += h.Hp / h.Max;
            var p = a < 3.2 ? PrefHurt : PrefFine; return Array.IndexOf(p, g.offer[0]) <= Array.IndexOf(p, g.offer[1]) ? 0 : 1;
        }

        public BotResult Run(int seed, TeamPick[] team, int maxMoves = 600)
        {
            brng = new Rng(seed ^ 0x5bd1e995);
            var g = Rules.NewGame(new GameOptions { Seed = seed, Team = team, Mode = "moves", Lab = Lab, Contracts = Contracts, Boss = Boss, Bosses = Bosses, Tweaks = Tweaks, Level = Level, Rank = Rank, Rows = Rows, Vault = Vault, Abilities = Abilities, Pieces = PiecePicks });
            double next = 0; int it = 0;
            while (!g.over && g.made < maxMoves && it++ < 2000000)
            {
                if (g.offer != null) { Rules.PickBoost(g, Boost(g)); continue; }
                BeforeStep?.Invoke(g); Rules.Step(g, Dt(g)); AfterStep?.Invoke(g); g.ev.Clear();
                if (g.over || !Rules.CanSwap(g)) continue;
                if (g.rush > 0) { if (next <= 0) next = g.t + RushGap; if (g.t < next) continue; }
                next = 0;
                if (g.lab.tapfire && Fire(g)) continue;
                var seeds = Seeds(Samples); Act best = default; double top = double.NegativeInfinity;
                if (Pair > 0 && ((PairWhat & 1) != 0 && Rules.FreeSwapReady(g) || (PairWhat & 2) != 0 && Rules.FreeStepReady(g) || (PairWhat & 4) != 0) && (PairOdds >= 1 || brng.Next() < PairOdds)) best = PairBest(g, seeds, out top);
                else foreach (var a in Acts(g)) { var v = Try(g, a, seeds); if (v > top) { top = v.Value; best = a; } }
                if (double.IsNegativeInfinity(top) || !Do(g, best)) { if (Locks++ > 100) break; }
            }
            return new BotResult
            {
                score = g.score, stars = g.stars, hit = g.bestHit, chain = g.maxChain, fell = g.fell, dealt = g.dealt, won = g.won, t = g.t, made = g.made,
                left = g.boss.Hp / g.boss.Max, sp = g.specials, mL = g.megaLanded, mF = g.megaFizz, br = g.breaks, revives = g.revives, tu = g.teamups,
                fin = g.finishers, fus = g.fusions, spells = g.spells, stage = g.stage, outOfTime = !g.over, game = g,
            };
        }
    }
}
