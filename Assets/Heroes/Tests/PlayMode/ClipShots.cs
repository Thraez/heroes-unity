using System;
using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Motion clips for review: stills cannot show speed or easing. Each test plays one moment at a fixed 30 fps and writes
    /// every frame at half size to _run/clips/&lt;name&gt;/0000.png, 0001.png and so on, under 4 seconds each. Explicit, so a run
    /// without a filter skips them; run them with -testPlatform PlayMode -testCategory Clips. To watch one:
    /// ffmpeg -framerate 30 -i _run/clips/cast-vessa/%04d.png -pix_fmt yuv420p vessa.mp4
    /// </summary>
    [Explicit("writes about 4500 pictures; run with -testCategory Clips"), Category("Clips")]
    public class ClipShots
    {
        const int Fps = 30, MaxFrames = 4 * Fps - 2;

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        static IEnumerator Load(int seed, int boss, string lab = "", int[] team = null)
        {
            yield return FxCapture.Load(seed: seed, boss: boss, lab: lab, team: team ?? new[] { 1, 1, 1, 1, 1 });   // sets 60 fps
            Time.captureFramerate = Fps;
            yield return FxCapture.Frames(20);
        }

        /// <summary>Load with full effects, for the row clips.</summary>
        static IEnumerator LoadFull() { yield return Load(11, 0, "tapfire"); CutsceneDirector.FastOverride = false; }

        /// <summary>Writes a frame now and on every frame after it, until <paramref name="over"/> has held for <paramref name="tail"/> frames or the clip is full.</summary>
        static IEnumerator Record(string clip, Func<bool> over, int tail, int most = MaxFrames)
        {
            int n = 0, quiet = 0;
            while (n < most && quiet <= tail)
            {
                FxCapture.ClipFrame(clip, n++);
                quiet = over() ? quiet + 1 : 0;
                yield return null;
            }
            Debug.Log("[Clip] " + clip + ": " + n + " frames at " + Fps + " fps");
        }

        static IEnumerator FeelBend(bool on)
        {
            using var settings = new HitFeelPlay.Looks(on ? HeroesSettings.HitBend : null);
            yield return Load(21, 0);
            CutsceneDirector.FastOverride = false;
            UnityEngine.Random.InitState(21);
            int n = 0;
            yield return Record(on ? "feel-bend-on" : "feel-bend-off", () =>
            {
                if (++n == 8) HitFeelPlay.BigHit(FxCapture.Game.Director);
                return n >= 45;
            }, 5);
        }

        [UnityTest, Timeout(600000)] public IEnumerator FeelBendOff() { yield return FeelBend(false); }
        [UnityTest, Timeout(600000)] public IEnumerator FeelBendOn() { yield return FeelBend(true); }

        static IEnumerator FeelStar(bool on)
        {
            using var settings = new HitFeelPlay.Looks(on ? HeroesSettings.OneStar : null);
            yield return Load(22, 0);
            CutsceneDirector.FastOverride = false;
            UnityEngine.Random.InitState(22);
            int n = 0;
            yield return Record(on ? "feel-star-on" : "feel-star-off", () =>
            {
                n++;
                if (n == 8 || n == 16 || n == 24 || n == 32)
                {
                    var fx = FxCapture.Game.Director;
                    HitFeelPlay.BlastLink(fx, n / 8 + 1);
                    var fall = new int[25];
                    fall[11] = fall[13] = fall[17] = 1;
                    fx.Play(new GameEvent("fall").Add("fall", fall));
                }
                return n >= 55;
            }, 5);
        }

        [UnityTest, Timeout(600000)] public IEnumerator FeelStarOff() { yield return FeelStar(false); }
        [UnityTest, Timeout(600000)] public IEnumerator FeelStarOn() { yield return FeelStar(true); }

        static IEnumerator FeelNext(bool on)
        {
            using var settings = new HitFeelPlay.Looks(on ? HeroesSettings.LightNext : null);
            yield return Load(23, 0);
            CutsceneDirector.FastOverride = false;
            UnityEngine.Random.InitState(23);
            int n = 0, wait = Mathf.CeilToInt((float)Data.SpecialStepT * Fps);
            var fx = FxCapture.Game.Director;
            yield return Record(on ? "feel-next-on" : "feel-next-off", () =>
            {
                if (++n == 8) HitFeelPlay.PrimeNext(fx);
                if (n == 8 + wait)
                {
                    fx.G.prime[13] = false;
                    HitFeelPlay.Blast(fx, 13, 1, 13, 14);
                }
                return n >= 45;
            }, 5);
        }

        [UnityTest, Timeout(600000)] public IEnumerator FeelNextOff() { yield return FeelNext(false); }
        [UnityTest, Timeout(600000)] public IEnumerator FeelNextOn() { yield return FeelNext(true); }

        static IEnumerator ChainComparison(bool on)
        {
            using var looks = new HitFeelPlay.Looks(null);
            var store = SettingsStore.I;
            bool saved = store.GetBool(HeroesSettings.ReadableChains);
            try
            {
                Assert.IsTrue(store.SetBool(HeroesSettings.ReadableChains, on));
                yield return LoadFull();
                UnityEngine.Random.InitState(23);
                var fx = FxCapture.Game.Director;
                int n = 0;
                yield return Record(on ? "readable-chains-after" : "readable-chains-before", () =>
                {
                    if (++n == 8) HitFeelPlay.PrimeNext(fx, 3);
                    if (n == 18)
                    {
                        fx.G.prime[13] = false;
                        HitFeelPlay.Blast(fx, 13, 1, 8, 12, 13, 14, 18);
                        fx.Play(new GameEvent("chain").Add("n", 4));
                        var fall = new int[25];
                        fall[8] = fall[13] = fall[18] = 1;
                        fx.Play(new GameEvent("fall").Add("fall", fall));
                    }
                    if (n == 28) HitFeelPlay.BlastLink(fx, 5);
                    return n >= 62;
                }, 0);
            }
            finally { store.SetBool(HeroesSettings.ReadableChains, saved); }
        }

        [UnityTest, Timeout(600000)] public IEnumerator ReadableChainsBefore() { yield return ChainComparison(false); }
        [UnityTest, Timeout(600000)] public IEnumerator ReadableChainsAfter() { yield return ChainComparison(true); }

        static IEnumerator FeelEndings(bool on)
        {
            using var settings = new HitFeelPlay.Looks(on ? HeroesSettings.Endings : null);
            yield return Load(24, 0);
            CutsceneDirector.FastOverride = false;
            UnityEngine.Random.InitState(24);
            int n = 0;
            var fx = FxCapture.Game.Director;
            yield return Record(on ? "feel-endings-on" : "feel-endings-off", () =>
            {
                n++;
                if (n == 5) fx.Play(new GameEvent("break").Add("mega", false));
                if (n == 24) HitFeelPlay.ArmMega(fx);
                if (n == 39) HitFeelPlay.CancelMega(fx);
                if (n == 67) HitFeelPlay.Defeat(fx);
                return n >= 110;
            }, 3);
            Assert.LessOrEqual(fx.S.LiveSystems, fx.S.feel.maxSystems);
        }

        [UnityTest, Timeout(600000)] public IEnumerator FeelEndingsOff() { yield return FeelEndings(false); }
        [UnityTest, Timeout(600000)] public IEnumerator FeelEndingsOn() { yield return FeelEndings(true); }

        // ---- casts: the full-length cutscene from the tap to the result. The others are hurt, so a heal or a ward has someone to help.
        static IEnumerator Cast(string clip, string slug, int slot, int pick = 1)
        {
            var picks = new[] { 1, 1, 1, 1, 1 }; picks[slot] = pick;
            yield return Load(11, 0, "tapfire", picks);
            CutsceneDirector.FastOverride = false;
            var team = FxCapture.Game.Game.team; var cine = FxCapture.Game.Director.Cine;
            if (pick > 2)
            {
                // a new game clamps picks to 0..2, so a fourth pick (Orrin, Quill) is patched onto the slot's hero
                var t = team[slot]; var d = Data.Heroes[slot][pick];
                t.Name = d.Name; t.Pick = pick; t.R = d.R; t.Sp = d.Sp.Clone(); t.Passive = d.Passive;
                Abil2Kit.RefreshRow();
            }
            Assert.AreEqual(slug, HeroArtLibrary.Slug(team[slot].Name), "wrong hero in slot " + slot);
            for (int i = 0; i < team.Length; i++) if (i != slot) team[i].Hp = Math.Round(team[i].Max * 0.5);
            yield return FxCapture.Frames(10);
            yield return FxShowcase.Fire(slot);
            bool seen = false, full = false, hit = false;
            yield return Record(clip, () =>
            {
                var s = cine.Shot; if (s != null) { seen = true; full = s.full; hit |= s.impacted; }
                return seen && s == null;
            }, 27);
            Assert.IsTrue(full && hit, clip + ": the clip does not hold a full-length cast with its hit");
        }

        [UnityTest, Timeout(600000)] public IEnumerator CastVessa() { yield return Cast("cast-vessa", "vessa-coalheart", 0); }

        static IEnumerator RepeatCastComparison(bool on)
        {
            var store = SettingsStore.I;
            bool saved = store.GetBool(HeroesSettings.BriskCasts);
            try
            {
                Assert.IsTrue(store.SetBool(HeroesSettings.BriskCasts, on));
                yield return LoadFull();
                UnityEngine.Random.InitState(11);
                var hg = FxCapture.Game;
                var g = hg.Game;
                var director = hg.Director.Cine;
                // Both clips start with a fresh Vessa. The second cast starts on the same captured frame in both clips.
                for (int i = 1; i < g.team.Length; i++) g.team[i].Hp = Math.Round(g.team[i].Max * 0.5);
                yield return FxShowcase.Fire(0);
                int n = 0;
                bool firedRepeat = false, firstFull = false, repeatFull = false, repeatSeen = false;
                int impactFrame = -1, openFrame = -1;
                yield return Record(on ? "brisk-casts-after" : "brisk-casts-before", () =>
                {
                    var shot = director.Shot;
                    if (!firedRepeat && shot != null) firstFull |= shot.full;
                    if (n == 83 && Rules.BoardFree(g) && !hg.Busy)
                    {
                        g.team[0].Charge = g.team[0].Need;
                        firedRepeat = Rules.FireHero(g, 0);
                    }
                    else if (firedRepeat && shot != null)
                    {
                        repeatSeen = true;
                        repeatFull |= shot.full;
                        if (impactFrame < 0 && shot.impacted) impactFrame = n;
                    }
                    if (repeatSeen && openFrame < 0 && Rules.CanSwap(g) && !hg.Busy) openFrame = n;
                    return ++n >= 165;
                }, 0, 166);
                Assert.IsTrue(firstFull && firedRepeat && repeatSeen);
                Assert.AreEqual(!on, repeatFull);
                Assert.Greater(impactFrame, 83);
                Assert.Greater(openFrame, impactFrame);
                Debug.Log($"[Combat animation comparison] {(on ? "after" : "before")}: repeat contact frame {impactFrame}, board open frame {openFrame} at {Fps} fps");
            }
            finally { store.SetBool(HeroesSettings.BriskCasts, saved); }
        }

        [UnityTest, Timeout(600000)] public IEnumerator BriskCastsBefore() { yield return RepeatCastComparison(false); }
        [UnityTest, Timeout(600000)] public IEnumerator BriskCastsAfter() { yield return RepeatCastComparison(true); }

        [UnityTest, Timeout(600000)] public IEnumerator CastMirel() { yield return Cast("cast-mirel", "mirel-tidecall", 1); }
        [UnityTest, Timeout(600000)] public IEnumerator CastThorne() { yield return Cast("cast-thorne", "thorne-mossback", 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastSola() { yield return Cast("cast-sola", "sola-brightstep", 3); }
        [UnityTest, Timeout(600000)] public IEnumerator CastWren() { yield return Cast("cast-wren", "wren-gloamweaver", 4); }
        [UnityTest, Timeout(600000)] public IEnumerator CastPyra() { yield return Cast("cast-pyra", "pyra-flint", 0, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator CastOska() { yield return Cast("cast-oska", "oska-deepfang", 1, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastGarro() { yield return Cast("cast-garro", "garro-sunhammer", 3, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastOrrin() { yield return Cast("cast-orrin", "orrin-stonevow", 3, 3); }
        [UnityTest, Timeout(600000)] public IEnumerator CastBrann() { yield return Cast("cast-brann", "brann-ashward", 0, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastPell() { yield return Cast("cast-pell", "pell-shoreling", 1, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator CastMoss() { yield return Cast("cast-moss", "moss-tender", 2, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator CastLio() { yield return Cast("cast-lio", "lio-briarshot", 2, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastDawn() { yield return Cast("cast-dawn", "dawn-kestrel", 3, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator CastVey() { yield return Cast("cast-vey", "vey-duskling", 4, 0); }
        [UnityTest, Timeout(600000)] public IEnumerator CastIone() { yield return Cast("cast-ione", "ione-duskward", 4, 2); }
        [UnityTest, Timeout(600000)] public IEnumerator CastQuill() { yield return Cast("cast-quill", "quill-marrow", 4, 3); }

        // ---- boss attacks: from the frame the attack starts until it has cleared the screen
        static IEnumerator Attack(string clip, int boss, string bossName, string kind)
        {
            yield return Load(5, boss);
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            StringAssert.Contains(bossName, b.D.Name);
            yield return Until(() => Rules.CanSwap(g) && BossStage.InFlight == null, "a free board");
            b.Kind = kind; b.Target = -1; b.Timer = 1; b.Broken = false; b.Mdmg = kind == "mega" ? -1e9 : 0;   // the swap that sets it off must not break the mega
            // half full bars, so a drain has something to take
            foreach (var h in g.team) if (h.Hp > 0 && !h.Queued) h.Charge = h.Need * 0.5;
            yield return FxCapture.Frames(15);
            Assert.IsTrue(AnySwap(hg), "no swap");
            // the kind, not just any beat: a board piece or a fizzle may show first
            yield return Until(() => BossStage.InFlightKind == kind, "the " + kind);
            yield return Record(clip, () => BossStage.InFlight == null, 30);
        }

        static IEnumerator Until(Func<bool> done, string what)
        {
            for (int i = 0; i < 8 * Fps && !done(); i++) yield return null;
            Assert.IsTrue(done(), "waited 8 seconds for " + what);
        }

        static bool AnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++) if ((a % 5 < 4 && hg.TrySwap(a, a + 1)) || (a < 20 && hg.TrySwap(a, a + 5))) return true;
            return false;
        }

        [UnityTest, Timeout(600000)] public IEnumerator ColossusSweep() { yield return Attack("colossus-sweep", 0, "Colossus", "sweep"); }
        [UnityTest, Timeout(600000)] public IEnumerator RimeSweep() { yield return Attack("rime-sweep", 1, "Rime", "sweep"); }
        [UnityTest, Timeout(600000)] public IEnumerator VeilDrain() { yield return Attack("veil-drain", 2, "Veil", "drain"); }
        [UnityTest, Timeout(600000)] public IEnumerator VeilVeil() { yield return Attack("veil-veil", 2, "Veil", "veil"); }
        [UnityTest, Timeout(600000)] public IEnumerator CinderSweep() { yield return Attack("cinder-sweep", 3, "Cinder", "sweep"); }
        [UnityTest, Timeout(600000)] public IEnumerator ColossusMega() { yield return Attack("colossus-mega", 0, "Colossus", "mega"); }
        [UnityTest, Timeout(600000)] public IEnumerator RimeMega() { yield return Attack("rime-mega", 1, "Rime", "mega"); }
        [UnityTest, Timeout(600000)] public IEnumerator VeilMega() { yield return Attack("veil-mega", 2, "Veil", "mega"); }
        [UnityTest, Timeout(600000)] public IEnumerator RimeDefeat()
        {
            yield return Load(5, 1); CutsceneDirector.FastOverride = false; var stage = FxCapture.Game.Director.Boss; int n = 0;
            yield return Record("rime-defeat", () => { n++; if (n == 8) stage.Die(); return n > 60; }, 5);
        }
        /// <summary>Wildfire: the wall of flame, then the fires that stay on the heroes.</summary>
        [UnityTest, Timeout(600000)] public IEnumerator CinderBurn() { yield return Attack("cinder-burn", 3, "Cinder", "mega"); }

        // ---- round 2 sheets (docs/chatgpt-effects-2.md): the stars round a dazed boss, and shields that a sweep uses up
        [UnityTest, Timeout(600000)] public IEnumerator Daze()
        {
            yield return Load(5, 0);
            FxCapture.Game.Game.vuln = Data.BrkMoves;
            int n = 0; yield return Record("daze", () => ++n >= 60, 0);
        }

        [UnityTest, Timeout(600000)] public IEnumerator ShieldBreak()
        {
            yield return Load(5, 0);
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            yield return Until(() => Rules.CanSwap(g) && BossStage.InFlight == null, "a free board");
            b.Kind = "sweep"; b.Target = -1; b.Timer = 1; foreach (var h in g.team) if (h.Hp > 0) h.Shield = 1;   // less than any hit, so every shield goes
            yield return FxCapture.Frames(15);
            Assert.IsTrue(AnySwap(hg), "no swap");
            yield return Until(() => BossStage.InFlightKind == "sweep", "the sweep");
            yield return Record("shield-break", () => BossStage.InFlight == null, 30);
        }

        // ---- round 3 sheets: the mega break over the boss (flip-counter-break), and ribbons over healed heroes (flip-heal-rise)
        static IEnumerator MegaBreak(string clip, int boss)
        {
            yield return Load(5, boss); CutsceneDirector.FastOverride = false; var stage = FxCapture.Game.Director.Boss; int n = 0;
            yield return Record(clip, () => { n++; if (n == 8) stage.MegaBreak(); return n > 60; }, 5);
        }

        [UnityTest, Timeout(600000)] public IEnumerator MegaBreakColossus() { yield return MegaBreak("mega-break-colossus", 0); }
        [UnityTest, Timeout(600000)] public IEnumerator MegaBreakVeil() { yield return MegaBreak("mega-break-veil", 2); }

        [UnityTest, Timeout(600000)] public IEnumerator TeamHeal()
        {
            yield return Load(5, 0);
            var g = FxCapture.Game.Game;
            foreach (var h in g.team) if (h.Hp > 0) h.Hp = h.Max * 0.4;
            yield return FxCapture.Frames(45);
            int n = 0; yield return Record("team-heal", () => { n++; if (n == 6) foreach (var h in g.team) if (h.Hp > 0) h.Hp = h.Max; return n > 50; }, 5);
        }

        // ---- the painted poses: the main attack of each boss from the move before it (it stands coiled) until it has settled, and a defeat
        static IEnumerator Poses(string clip, int boss, string bossName, string kind)
        {
            yield return Load(5, boss); CutsceneDirector.FastOverride = false;
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss; var stage = hg.Director.Boss;
            StringAssert.Contains(bossName, b.D.Name); Assert.IsTrue(stage.View.Posed, bossName + " has no poses");
            yield return Until(() => Rules.CanSwap(g) && BossStage.InFlight == null, "a free board");
            b.Kind = kind; b.Target = -1; b.Timer = 2; b.Broken = false; b.Mdmg = kind == "mega" ? -1e9 : 0;
            foreach (var h in g.team) if (h.Hp > 0 && !h.Queued) h.Charge = h.Need * 0.5;
            yield return FxCapture.Frames(20);
            int n = 0; bool seen = false, swapped = false; var shown = new System.Collections.Generic.List<BossPoseId>();
            yield return Record(clip, () =>
            {
                n++;
                if (n == 10) b.Timer = 1;   // the telegraph
                if (n >= 40 && !swapped) swapped = AnySwap(hg);
                if (shown.Count == 0 || shown[shown.Count - 1] != stage.PoseNow) shown.Add(stage.PoseNow);
                seen |= BossStage.InFlightKind == kind;
                return seen && BossStage.InFlight == null;
            }, 25, 6 * Fps);
            Debug.Log("[Clip] " + clip + " poses: " + string.Join(", ", shown));
            Assert.IsTrue(seen, "the " + kind + " is not in the clip"); CollectionAssert.Contains(shown, BossPoseId.Windup); CollectionAssert.Contains(shown, BossPosePlayer.For(kind, kind == "sweep", kind == "mega"));
        }

        [UnityTest, Timeout(600000)] public IEnumerator PoseColossus() { yield return Poses("pose-colossus", 0, "Colossus", "strike"); }
        [UnityTest, Timeout(600000)] public IEnumerator PoseRime() { yield return Poses("pose-rime", 1, "Rime", "slash"); }
        [UnityTest, Timeout(600000)] public IEnumerator PoseVeil() { yield return Poses("pose-veil", 2, "Veil", "strike"); }
        [UnityTest, Timeout(600000)] public IEnumerator ChargeVeil() { yield return Poses("charge-veil", 2, "Veil", "mega"); }
        [UnityTest, Timeout(600000)] public IEnumerator ChargeColossus() { yield return Poses("charge-colossus", 0, "Colossus", "mega"); }
        [UnityTest, Timeout(600000)] public IEnumerator PoseCinder() { yield return Poses("pose-cinder", 3, "Cinder", "strike"); }

        /// <summary>Lab 'wounded': a strike fells a hero that stays on its feet, then matches of its colour bring it back.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Wounded()
        {
            yield return Load(5, 0, "wounded"); CutsceneDirector.FastOverride = false;
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            yield return Until(() => Rules.CanSwap(g) && BossStage.InFlight == null, "a free board");
            b.Kind = "strike"; b.Target = 1; b.Timer = 1; var h = g.team[1]; h.Hp = 2; h.Shield = 0; foreach (var x in g.team) x.Charge = 0;
            yield return FxCapture.Frames(15);
            int n = 0, at = 0;
            yield return Record("wounded", () =>
            {
                n++;
                if (n == 5) AnySwap(hg);
                if (h.Hp <= 0 && at == 0) at = n;
                if (h.Hp <= 0 && Rules.CanSwap(g) && BossStage.InFlight == null && n > at + 45) { b.Timer = 9; if (n > 190) h.Rev = Data.WoundNeed - 0.5; Swap1(hg); }
                return at > 0 && h.Hp > 0;
            }, 40, 11 * Fps);
            Assert.Greater(at, 0, "nobody fell");
        }
        // a swap that matches colour 1 if there is one, else any
        static void Swap1(HeroesGame hg)
        {
            var g = hg.Game;
            for (int a = 0; a < 25; a++) foreach (int d in new[] { 1, 5 })
            {
                int q = a + d; if (q >= 25 || d == 1 && a % 5 == 4) continue;
                (g.gems[a], g.gems[q]) = (g.gems[q], g.gems[a]); bool ok = Rules.FindGroups(g).Exists(x => x.K == 1); (g.gems[a], g.gems[q]) = (g.gems[q], g.gems[a]);
                if (ok && hg.TrySwap(a, q)) return;
            }
            AnySwap(hg);
        }

        /// <summary>A boss gets angry: the warning pill, the move it turns, then 5, 12 and 20 moves later (the glow steps up).</summary>
        static IEnumerator Angry(string clip, int boss)
        {
            yield return Load(5, boss); CutsceneDirector.FastOverride = false;
            var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            yield return Until(() => Rules.CanSwap(g) && BossStage.InFlight == null, "a free board");
            b.Kind = "strike"; b.Timer = 9; b.From = g.made - Data.RageAfter;
            yield return FxCapture.Frames(5);
            int n = 0; bool swapped = false;
            yield return Record(clip, () =>
            {
                n++;
                if (n == 15) swapped = AnySwap(hg);
                if (n == 85) b.From = g.made - Data.RageAfter - 5;
                if (n == 105) b.From = g.made - Data.RageAfter - 12;
                if (n == 130) b.From = g.made - Data.RageAfter - 20;
                return n > 160;
            }, 2, 6 * Fps);
            Assert.IsTrue(swapped); Assert.IsTrue(Rules.Raging(g));
        }
        [UnityTest, Timeout(600000)] public IEnumerator AngryColossus() { yield return Angry("angry-colossus", 0); }
        [UnityTest, Timeout(600000)] public IEnumerator AngryRime() { yield return Angry("angry-rime", 1); }
        [UnityTest, Timeout(600000)] public IEnumerator AngryVeil() { yield return Angry("angry-veil", 2); }
        [UnityTest, Timeout(600000)] public IEnumerator AngryCinder() { yield return Angry("angry-cinder", 3); }

        /// <summary>The Colossus is hurt, reels, and goes down in its dust.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PoseDefeat()
        {
            yield return Load(5, 0); CutsceneDirector.FastOverride = false; var stage = FxCapture.Game.Director.Boss; int n = 0;
            yield return Record("pose-defeat", () => { n++; if (n == 8) stage.Flinch(); if (n == 30) stage.Die(); return n > 85; }, 5);
            Assert.AreEqual(BossPoseId.Fallen, stage.PoseNow);
        }

        // ---- the moving pictures: each flipbook over the fight screen in turn, then two as particles, then the bending trail.
        // About 45 seconds, so it has its own frame cap.
        static readonly Dictionary<string, Color> FlipTints = new Dictionary<string, Color>
        {
            { "flip-dust-puff", new Color(0.86f, 0.74f, 0.58f) }, { "flip-lightning-strike", new Color(0.62f, 0.82f, 1) }, { "flip-slash-arc", new Color(1, 0.84f, 0.5f) },
            { "flip-heal-bloom", new Color(0.5f, 1, 0.56f) }, { "flip-portal-swirl", new Color(0.95f, 0.42f, 0.72f) },
            { "flip-chain-1", new Color(1, 0.8f, 0.45f) }, { "flip-chain-2", new Color(0.5f, 0.85f, 1) }, { "flip-chain-3", new Color(0.8f, 1, 0.55f) },
            { "flip-ring", new Color(0.56f, 0.83f, 0.37f) }, { "flip-smoke", new Color(0.62f, 0.47f, 0.3f) }, { "flip-tumble-shard", new Color(0.9f, 0.85f, 1) },
            { "flip-tumble-rock", new Color(0.55f, 0.45f, 0.35f) }, { "flip-gather", new Color(0.95f, 0.5f, 0.85f) },
        };

        [UnityTest, Timeout(1200000)]
        public IEnumerator FlipbookShow()
        {
            yield return Load(11, 0);
            var s = FxStage.I; Assert.IsFalse(s.feel.reducedMotion, "Reduced motion is on: this clip would show stills");
            var at = new Vector2(540, 1450); float t = 0.2f;
            foreach (var name in FxArt.Flips)
            {
                var f = FxArt.Flip(name); float life = f.loop ? f.Length * 2 : f.Length; string n = name;
                Assert.IsTrue(FxArt.Usable(n), n + " is missing");
                float wide = n == "flip-water-wave" || n == "flip-finisher" || n == "flip-portal-swirl" ? 900 : 700;
                Assert.AreEqual(FxArt.Tintable(n), FlipTints.ContainsKey(n), n + ": a grey sheet needs a tint here, the others none");
                s.After(t, () => Fx.Flip(FxLayer.Impact, n, at, wide, life, FlipTints.TryGetValue(n, out var tint) ? tint : (Color?)null));
                t += life + 0.15f;
            }
            s.After(t, () =>
            {
                Fx.Emit(FxLayer.Impact, at, new FxBurst { count = 7, radius = 220, speedMin = 40, speedMax = 160, lifeMin = 0.7f, lifeMax = 1f, sizeMin = 220, sizeMax = 360 }.Flip("flip-fire-burst"));
                Fx.Emit(FxLayer.Impact, at - new Vector2(0, 500), new FxBurst { count = 6, box = new Vector2(800, 40), angle = 90, arc = 0, speedMin = 0, speedMax = 20, lifeMin = 1f, lifeMax = 1.3f, sizeMin = 180, sizeMax = 260 }.Flip("flip-fire-stream"));
            });
            t += 1.4f; const float fly = 1.2f;
            Vector2 Bend() { float k = Mathf.Clamp01((FxClock.T - start) / fly); return new Vector2(540 + 380 * Mathf.Sin(k * 9), 700 + 1200 * k); }
            s.After(t, () =>
            {
                start = FxClock.T;
                Fx.Trail(FxLayer.Impact, Bend, new TrailLook { art = "veil-beam", width = 110, tail = 0.45f, longest = 1200, scroll = 500 }, fly);
                Fx.Trail(FxLayer.Impact, () => Bend() + new Vector2(-140, 0), new TrailLook { art = "rime-sleet", width = 90, tail = 0.45f, longest = 1200 }, fly);
            });
            float end = t + fly + 0.6f, began = FxClock.T;
            yield return Record("flipbook-show", () => FxClock.T - began > end, 5, 56 * Fps);
        }
        static float start;

        // ---- the hero row's poses
        /// <summary>A plain hit, a shielded one, a heavy one, then a hero who falls and is brought back.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator RowHitsAndFall()
        {
            yield return LoadFull();
            var hg = FxCapture.Game; var fx = hg.Director; var team = hg.Game.team; double hp = team[2].Hp; int n = 0;
            yield return Record("row-hits", () =>
            {
                n++;
                if (n == 8) fx.CardHitBlocked(0, 1, fx.BossCentre, false);
                if (n == 24) fx.CardHitBlocked(1, 1, fx.BossCentre, true);
                if (n == 40) { fx.CardHitBlocked(2, 2, fx.BossCentre, false); team[2].Hp = 0; }
                if (n == 85) team[2].Hp = hp;
                return n > 100;
            }, 10);
        }

        /// <summary>Five links in one hero's colour, as fast as a chain runs: she strikes at most once in 0.35 s, and the last is the biggest.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator RowChainOfFive()
        {
            yield return LoadFull(); var hg = FxCapture.Game; int n = 0, strikes = 0; bool was = false;
            yield return Record("row-chain", () =>
            {
                n++; int link = (n - 8) / 8 + 1;
                if (n >= 8 && (n - 8) % 8 == 0 && link <= 5) { hg.PulseCard(0, 3, link); hg.PulseCard(link % 2 == 0 ? 3 : 1, 3, link); }
                bool on = hg.HeroPoseNow(0) == HeroPose.Strike; if (on && !was) strikes++; was = on;
                return n > 70;
            }, 5);
            Assert.That(strikes, Is.InRange(2, 4), "five links in 1.1 seconds");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RowWinCheer()
        {
            yield return LoadFull(); var hg = FxCapture.Game; hg.Game.over = hg.Game.won = true; int n = 0;
            yield return Record("row-cheer", () => ++n > 75, 10);
            Assert.AreEqual(HeroPose.Cheer, hg.HeroPoseNow(4));
        }

        // ---- the board: a real cascade. The rules are played ahead without a screen to find a fight whose first move chains far enough.
        const int WantChain = 6;

        static GameOptions Board(int seed) => new GameOptions { Seed = seed, Boss = 0, Lab = Lab.Parse("tapfire"), Team = TeamPick.Picks(new[] { 1, 1, 1, 1, 1 }) };

        static (int seed, int a, int b, int chain) LongChain()
        {
            (int seed, int a, int b, int chain) best = default;
            for (int seed = 1; seed <= 4000 && best.chain < WantChain; seed++)
                for (int m = 0; m < 50 && best.chain < WantChain; m++)
                {
                    int a = m / 2, b = m % 2 == 0 ? a + 1 : a + 5;
                    if (m % 2 == 0 ? a % 5 == 4 : a >= 20) continue;
                    var g = Rules.NewGame(Board(seed));
                    if (!Rules.SwapGems(g, a, b)) continue;
                    int steps = 0; while (g.res != null && steps++ < 600) Rules.Step(g, 1 / 60.0);
                    // it has to end inside the clip, with a moment left to see it settle
                    if (g.maxChain > best.chain && steps < 60 * MaxFrames / Fps - 30) best = (seed, a, b, g.maxChain);
                }
            return best;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BoardChain()
        {
            yield return Load(11, 0, "tapfire");
            var found = LongChain();   // after the load, when the tuned numbers are in the rules
            Assert.GreaterOrEqual(found.chain, 4, "no long chain in 4000 fights");
            var hg = FxCapture.Game; hg.StartWith(Board(found.seed));
            yield return FxCapture.Frames(20);
            var g = hg.Game;
            Assert.IsTrue(hg.TrySwap(found.a, found.b), "swap refused");
            yield return Record("board-chain", () => g.res == null, 20);
            Assert.AreEqual(found.chain, g.maxChain, "the fight on screen did not chain as the rules did alone");
        }

        // ---- a blast gem of each colour in the middle of the board, one after the other, then a wide blast of two of them
        [UnityTest, Timeout(600000)]
        public IEnumerator BoardBlasts()
        {
            yield return Load(11, 0);
            var board = FxCapture.Game.Director.Board; float began = FxClock.RealT, next = 0; int shown = 0;
            var cross = new[] { 10, 11, 13, 14, 2, 7, 17, 22 }; var wide = new[] { 5, 6, 7, 8, 9, 10, 11, 13, 14, 15, 16, 17, 18, 19, 1, 2, 3, 21, 22, 23 };
            yield return Record("board-blasts", () =>
            {
                float t = FxClock.RealT - began;
                if (shown < 7 && t >= next)
                {
                    int c = shown < 5 ? shown : shown == 5 ? 1 : 4; bool big = shown >= 5; var cells = big ? wide : cross;
                    var ks = new int[cells.Length]; for (int i = 0; i < ks.Length; i++) ks[i] = c;
                    board.Blast(new GameEvent("blast").Add("at", 12).Add("kind", big ? 3 : 1).Add("k", c).Add("cells", cells).Add("ks", ks));
                    shown++; next = t + 1.1f;
                }
                return shown == 7 && t > next;
            }, 5, 10 * Fps);
            Assert.AreEqual(7, shown);
        }

        // ---- the busiest moment: a cast that starts in the middle of a long chain. Writes what is on screen at its peak to the log.
        [UnityTest, Timeout(600000)]
        public IEnumerator WorstMoment()
        {
            using var settings = new HitFeelPlay.Looks(null, all: true);
            yield return Load(11, 0, "tapfire");
            var found = LongChain(); Assert.GreaterOrEqual(found.chain, 4, "no long chain in 4000 fights");
            CutsceneDirector.FastOverride = false;
            foreach (var kind in new[] { "nuke", "swell", "shield", "frenzy", "banish", "rekindle", "siphon", "temper" })
            {
                var hg = FxCapture.Game; hg.StartWith(Board(found.seed));
                yield return FxCapture.Frames(20);
                var g = hg.Game; var s = FxStage.I; var cine = hg.Director.Cine; string k = kind;
                Assert.IsTrue(hg.TrySwap(found.a, found.b), "swap refused");
                int systems = 0, dots = 0, flips = 0; bool cast = false, hit = false;
                // the chain has three links on screen when the cast takes over; a preview holds the rules the way a cast does
                yield return Record("worst-" + k, () =>
                {
                    if (!cast && g.maxChain >= 3) cast = cine.Preview(k);
                    if (cine.Shot != null) hit |= cine.Shot.impacted;
                    systems = Mathf.Max(systems, s.LiveSystems); dots = Mathf.Max(dots, s.LiveParticles); flips = Mathf.Max(flips, s.LiveFlips);
                    return cast && cine.Shot == null && g.res == null;
                }, 10, 10 * Fps);
                int sheets = FxArt.LoadedFlips(out long bytes);
                Debug.Log("[Load] " + k + " in a chain: " + systems + " systems of " + s.feel.maxSystems + ", " + dots + " particles, " + flips + " flipbooks, " + sheets + " sheets loaded, " + (bytes / 1048576f).ToString("0.0") + " MB");
                Assert.IsTrue(cast && hit, "no cast of " + k + " with its hit"); Assert.LessOrEqual(systems, s.feel.maxSystems, "past the cap");
            }
        }

        /// <summary>The first opening move that chains exactly twice, the everyday chain next to the long one above.</summary>
        static (int seed, int a, int b) TwoLinks()
        {
            for (int seed = 1; seed <= 400; seed++)
                for (int m = 0; m < 50; m++)
                {
                    int a = m / 2, b = m % 2 == 0 ? a + 1 : a + 5;
                    if (m % 2 == 0 ? a % 5 == 4 : a >= 20) continue;
                    var g = Rules.NewGame(Board(seed));
                    if (!Rules.SwapGems(g, a, b)) continue;
                    int steps = 0; while (g.res != null && steps++ < 600) Rules.Step(g, 1 / 60.0);
                    if (g.maxChain == 2) return (seed, a, b);
                }
            return default;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BoardChainShort()
        {
            yield return Load(11, 0, "tapfire");
            var found = TwoLinks();
            Assert.Greater(found.seed, 0, "no chain of two in 400 fights");
            var hg = FxCapture.Game; hg.StartWith(Board(found.seed));
            yield return FxCapture.Frames(20);
            var g = hg.Game;
            Assert.IsTrue(hg.TrySwap(found.a, found.b), "swap refused");
            yield return Record("board-chain-short", () => g.res == null, 20);
            Assert.AreEqual(2, g.maxChain, "the fight on screen did not chain as the rules did alone");
        }

        /// <summary>A prism in each colour, then a fusion of a blast and a prism, with the fight's own gems under them. Never more than two sheets on the board.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BoardPrisms()
        {
            yield return Load(11, 0);
            var hg = FxCapture.Game; var board = hg.Director.Board; float began = FxClock.RealT, next = 0; int shown = 0, most = 0;
            yield return Record("board-prisms", () =>
            {
                float t = FxClock.RealT - began; most = Mathf.Max(most, FxStage.I.LiveFlips);
                if (shown < 6 && t >= next)
                {
                    int c = shown; var cells = new System.Collections.Generic.List<int> { 12 }; var gems = hg.Game.gems;
                    if (c == 5) board.Fusion(11, 12, "Blast + prism");
                    else
                    {
                        for (int i = 0; i < 25; i++) if (gems[i] == c && i != 12) cells.Add(i);
                        var ks = new int[cells.Count]; for (int i = 0; i < ks.Length; i++) ks[i] = c;
                        board.Blast(new GameEvent("blast").Add("at", 12).Add("kind", 2).Add("k", c).Add("cells", cells.ToArray()).Add("ks", ks));
                    }
                    shown++; next = t + 1.1f;
                }
                return shown == 6 && t > next;
            }, 5, 10 * Fps);
            Assert.AreEqual(6, shown); Assert.That(most, Is.InRange(1, 2), "sheets on the board at once");
        }
    }
}
