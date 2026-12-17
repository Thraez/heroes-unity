using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Pictures of the ideas being tried since 17 Dec, into _run/fx/try_*.png.</summary>
    [Category("Trying")]
    public class TryingNowShots
    {
        static readonly int[] Team = { 1, 1, 1, 1, 1 };   // the owner's: Vessa, Mirel, Thorne, Sola, Wren
        const string Full = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,";

        [TearDown]
        public void Cleanup() { CutsceneDirector.FastOverride = null; SettingsStore.ClearSavedPlayerSettings(); }

        static IEnumerator Begin(string lab, int boss = 0, int seed = 7)
        {
            yield return FxCapture.Load(seed, boss, Full + lab, Team); var g = FxCapture.Game.Game; g.boss.Hp = g.boss.Max = 1e7; g.boss.Timer = 9;
            for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
        }
        static IEnumerator Rest(Game g, int most = 900) { for (int i = 0; i < most && !(g.res == null && g.cine == null && g.queue.Count == 0); i++) yield return null; }

        [UnityTest]
        public IEnumerator CastsReadTheBoard()
        {
            yield return Begin("boardcast"); var hg = FxCapture.Game; var g = hg.Game; int put = 0;
            for (int j = 12; j < 25 && put < 3; j++) if (g.hpc[j] < 0 && g.sg[j] == 0) { g.sg[j] = 1; put++; }
            yield return FxCapture.Frames(30); FxCapture.Shot("try_cast_1_before"); Assert.Greater(Rules.CastBonus(g, g.team[0]).Add, 0.5);
            g.queue.Add(0); g.team[0].Queued = true; bool seen = false;
            for (int i = 0; i < 400; i++) { yield return null; if (!seen && g.cine == null && g.queue.Count == 0) { seen = true; yield return FxCapture.Frames(10); FxCapture.Shot("try_cast_2_after"); break; } }
            Assert.IsTrue(seen);
        }

        [UnityTest]
        public IEnumerator HeroAndBlastCombos()
        {
            for (int slot = 0; slot < 5; slot++)
            {
                yield return Begin("specialcombo"); var hg = FxCapture.Game; var g = hg.Game; int at = Rules.HeroCell(g, slot); Assert.GreaterOrEqual(at, 0);
                int b = at % 5 < 4 ? at + 1 : at - 1; int other = Rules.HeroAt(g, b) >= 0 ? (at >= 5 ? at - 5 : at + 5) : b;
                g.sg[other] = 1; g.prime[other] = true; g.res = new Res { T = 0.1, Chain = 0 }; bool fired = false;
                for (int i = 0; i < 400 && !fired; i++) { yield return null; fired = g.hpc[at] != slot; }
                Assert.IsTrue(fired, "slot " + slot); yield return FxCapture.Frames(6); FxCapture.Shot("try_combo_" + slot + "_a"); yield return FxCapture.Frames(22); FxCapture.Shot("try_combo_" + slot + "_b");
            }
        }

        [UnityTest]
        public IEnumerator ColossusRoots()
        {
            yield return Begin("roots"); var hg = FxCapture.Game; var g = hg.Game; var b = g.boss;
            b.Kind = "mega"; b.Alt = null; b.Frost = null; b.Broken = false; b.Timer = 5; b.Target = 2; Rules.MarkCounter(g); b.Marks = new List<int> { 6, 7, 11, 12 }; b.RootFrom = 12; b.RootTo = 13;
            yield return FxCapture.Frames(70); FxCapture.Shot("try_roots_1_start");
            g.pendTick = 1; yield return FxCapture.Frames(50); Assert.AreEqual(5, b.Marks.Count); FxCapture.Shot("try_roots_2_grown");
            var gone = new List<int> { 6, 7 }; b.Marks.RemoveAll(gone.Contains); b.Mdmg = 3; hg.Director.Play(new GameEvent("unmark").Add("cells", gone).Add("left", 3));
            yield return FxCapture.Frames(14); FxCapture.Shot("try_roots_3_cut");
            b.Timer = 1; yield return FxCapture.Frames(40); FxCapture.Shot("try_roots_4_last_move");
            b.Marks.Clear(); b.Mdmg = 6; b.Broken = true; g.vuln = Data.BrkMoves + 1; hg.Director.Play(new GameEvent("megabreak").Add("counter", true));
            yield return FxCapture.Frames(20); FxCapture.Shot("try_roots_5_dropped");
        }
        //MORE
    }
}
