using System.Collections;
using Heroes.Logic;
using Heroes.Logic.Bots;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The combo meter beside the boss (Lab 'combo'): pictures of one long chain in _run/fx/combo_*.png, every 8 frames.</summary>
    [Category("Combo")]
    public class ComboShots
    {
        [TearDown] public void Cleanup() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        [UnityTest]
        public IEnumerator AChainCountsUpAndSlams()
        {
            // the first board and swap whose real chain is long and fills no bar, tried on copies of the fight that is on the screen
            const string lab = "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo"; double want = 0; int links = 0, a = -1, d = 0;
            yield return FxCapture.Load(1, 0, lab); var g = FxCapture.Game.Game; for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            Assert.IsTrue(Rules.CanSwap(g), "the fight never took a swap");
            for (int s = 1; s < 200 && a < 0; s++)
            {
                var rnd = new System.Random(s); var board = GameCopy.Of(g);
                do for (int j = 0; j < 25; j++) board.gems[j] = rnd.Next(5); while (Rules.FindGroups(board).Count > 0);
                for (int j = 0; j < 25 && a < 0; j++) foreach (int by in new[] { 1, 5 })
                    {
                        if (j + by >= 25 || (by == 1 && j % 5 == 4)) continue;
                        var t = GameCopy.Of(board); t.ev.Clear();
                        if (!Rules.SwapGems(t, j, j + by)) continue; bool cast = false;
                        for (int i = 0; i < 6000 && t.res != null; i++) { cast |= t.queue.Count > 0; Rules.Step(t, 1.0 / 60); }
                        if (cast) continue; foreach (var e in t.ev) if (e.T == "combo" && e.Int("links") >= 4) { a = j; d = by; }
                        if (a >= 0) break;
                    }
                if (a >= 0) for (int j = 0; j < 25; j++) g.gems[j] = board.gems[j];
            }
            Assert.GreaterOrEqual(a, 0, "no chain of four in sight");
            want = 0; bool casts = false; FxCapture.Game.Seen += e => { if (e.T == "combo") { want += e.Num("total"); links = e.Int("links"); Debug.Log("[Combo] base " + e.Num("base") + " x" + e.Num("mul") + " = " + e.Num("total")); } if (e.T == "cine") casts = true; };
            double hp = g.boss.Hp; Assert.IsTrue(Rules.SwapGems(g, a, a + d)); int shot = 0, rest = 0;
            for (int f = 0; f < 900 && rest < 90; f++) { if (g.res == null) rest++; if (f % 8 == 0) FxCapture.Shot("combo_" + (shot++).ToString("00")); yield return null; }
            Debug.Log("[Combo] " + links + " links, total " + want + ", boss lost " + (hp - g.boss.Hp) + ", shots " + shot);
            Assert.Greater(want, 0); if (!casts) Assert.AreEqual(want, hp - g.boss.Hp, links + 1);
        }
    }
}
