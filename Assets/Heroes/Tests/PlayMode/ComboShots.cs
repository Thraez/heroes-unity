using System.Collections;
using Heroes.Logic;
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
            var rares = new TeamPick[5]; for (int i = 0; i < 5; i++) rares[i] = TeamPick.Pair(i, 1);   // the team the scene loads. No pieces at the start: the scene lays them on other cells
            // the first seed and swap whose real chain is long and fills no bar
            int seed = 0, a = -1, d = 0; const string lab = "heropieces,elements,teamup,break,pieces,fusion,combo"; double want = 0; int links = 0;
            for (int s = 1; s < 80 && a < 0; s++)
                for (int j = 0; j < 25 && a < 0; j++) foreach (int by in new[] { 1, 5 })
                    {
                        if (j + by >= 25 || (by == 1 && j % 5 == 4)) continue;
                        var t = Rules.NewGame(new GameOptions { Seed = s, Boss = 0, Mode = "moves", Lab = Lab.Parse(lab), Team = rares }); t.ev.Clear();
                        if (!Rules.SwapGems(t, j, j + by)) continue; bool cast = false;
                        for (int i = 0; i < 6000 && t.res != null; i++) { cast |= t.queue.Count > 0; Rules.Step(t, 1.0 / 60); }
                        if (cast) continue; foreach (var e in t.ev) if (e.T == "combo" && e.Int("links") >= 4) { seed = s; a = j; d = by; want = e.Num("total"); links = e.Int("links"); }
                        if (a >= 0) break;
                    }
            Assert.GreaterOrEqual(a, 0, "no chain of four in sight");
            yield return FxCapture.Load(seed, 0, lab); var g = FxCapture.Game.Game; for (int i = 0; i < 600 && !Rules.CanSwap(g); i++) yield return null;
            want = 0; bool casts = false; FxCapture.Game.Seen += e => { if (e.T == "combo") { want += e.Num("total"); links = e.Int("links"); Debug.Log("[Combo] base " + e.Num("base") + " x" + e.Num("mul") + " = " + e.Num("total")); } if (e.T == "cine") casts = true; };
            double hp = g.boss.Hp; Assert.IsTrue(Rules.SwapGems(g, a, a + d)); int shot = 0, rest = 0;
            for (int f = 0; f < 900 && rest < 90; f++) { if (g.res == null) rest++; if (f % 8 == 0) FxCapture.Shot("combo_" + (shot++).ToString("00")); yield return null; }
            Debug.Log("[Combo] " + links + " links, total " + want + ", boss lost " + (hp - g.boss.Hp) + ", shots " + shot);
            Assert.Greater(want, 0); if (!casts) Assert.AreEqual(want, hp - g.boss.Hp, links + 1);
        }
    }
}
