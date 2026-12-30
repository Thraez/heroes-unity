using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>Lab 'names' on the real screen: the pages lie down, one is given back, and the attack lands on the others. Stills go to _run/fx/names-*.png.</summary>
    [Category("Hunt")]
    public class NamesPlay
    {
        static Game G => FxCapture.Game.Game;
        [TearDown] public void Cleanup() { SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; }

        [UnityTest]
        public IEnumerator PagesLieDownFoldUpAndLand()
        {
            yield return FxCapture.Load(7, 2, "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,wounded,counter,curtain,names", new[] { 1, 1, 1, 1, 1 }); G.boss.Hp = G.boss.Max = 1e7; G.boss.Timer = 9; foreach (var h in G.team) h.Charge = 0;
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            var b = G.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1; yield return FxCapture.Frames(150);
            for (int i = 0; i < 300 && !Rules.CanSwap(G); i++) yield return null;
            Assert.IsTrue(Rules.PagesOut(G)); FxCapture.Shot("names-pages"); yield return null;
            int n = G.boss.Pages.Count, j = G.boss.Pages[0], c = Rules.PageWants(G, j), from = new[] { j - 1, j + 1, j - 5, j + 5 }.First(i => i >= 0 && i < 25 && Rules.GemAdj(i, j) && G.gems[i] == c && !Rules.FixedCell(G, i));
            Assert.IsTrue(Rules.SwapGems(G, from, j)); Assert.Less(G.boss.Pages.Count, n); yield return FxCapture.Frames(18); FxCapture.Shot("names-back");
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            yield return FxCapture.Frames(30); if (!Rules.PagesOut(G)) yield break;
            G.boss.Timer = 1; yield return FxCapture.Frames(20); FxCapture.Shot("names-last"); yield return null; G.pendTick = 1; yield return FxCapture.Frames(75); FxCapture.Shot("names-hit"); yield return FxCapture.Frames(90); Assert.IsFalse(Rules.PagesOut(G));
        }
    }
}
