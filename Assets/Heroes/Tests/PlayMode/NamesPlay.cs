using System.Collections;
using System.Linq;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
    /// <summary>The Last Folio on the real screen: the pages lie down, one is given back, and the attack lands on the others. Stills go to _run/fx/names-*.png.</summary>
    [Category("Hunt")]
    public class NamesPlay
    {
        static Game G => FxCapture.Game.Game;
        [TearDown] public void Cleanup() { SettingsStore.ClearSavedPlayerSettings(); Time.captureFramerate = 60; }

        [UnityTest]
        public IEnumerator ItRakesOneHeroAndBeatsItsWingsOverAll()
        {
            yield return FxCapture.Load(7, Data.Folio, "heropieces,hpstart,elements,teamup,break,fusion,combo,wounded", new[] { 1, 1, 1, 1, 1 }); G.boss.Hp = G.boss.Max = 1e7; foreach (var h in G.team) { h.Charge = 0; h.Max = h.Hp = 1e5; }
            foreach (var kind in new[] { "strike", "sweep" })
            {
                for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
                var b = G.boss; b.N = b.NN = kind == "strike" ? 2 : 1; b.Kind = kind; b.Alt = null; b.Timer = 1; b.Target = 1; yield return FxCapture.Frames(40); FxCapture.Shot("folio-" + kind + "-0"); yield return null;
                G.pendTick = 1; foreach (int f in new[] { 14, 8, 8, 10, 14 }) { yield return FxCapture.Frames(f); FxCapture.Shot("folio-" + kind + "-" + (f + shots++)); }
                yield return FxCapture.Frames(90);
            }
            var stage = FxCapture.Game.GetComponentInChildren<HeroesFx>(); if (stage == null) stage = Object.FindFirstObjectByType<HeroesFx>();
            stage.Boss.View.OnMegaBreak(); yield return FxCapture.Frames(16); FxCapture.Shot("folio-end-1"); yield return FxCapture.Frames(120);
            stage.Boss.View.Die(); yield return FxCapture.Frames(60); FxCapture.Shot("folio-end-2");
        }

        [UnityTest]
        public IEnumerator FreePlayOffersItOnlyWithItsSwitch()
        {
            HeroesApp app = null; yield return ChapterFlow.Open(a => app = a); app.Store.SetBool(HeroesSettings.AllOpen, true);
            foreach (bool on in new[] { false, true })
            {
                app.Store.SetBool("names", on); app.OpenBossSelect(); yield return FxCapture.Frames(4); Assert.AreEqual(on, app.BossOpen(Data.Folio));
                var card = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Boss" + Data.Folio); Assert.AreEqual(on, card != null);
                if (on) { var list = (RectTransform)card.parent; list.anchoredPosition = new Vector2(0, list.rect.height - ((RectTransform)list.parent).rect.height); yield return FxCapture.Frames(3); FxCapture.Shot("folio-menu"); }
                app.OpenHome(); yield return FxCapture.Frames(2);
            }
        }
        int shots = 10;

        [UnityTest]
        public IEnumerator PagesLieDownFoldUpAndLand()
        {
            yield return FxCapture.Load(7, Data.Folio, "heropieces,hpstart,elements,teamup,break,pieces,fusion,combo,wounded,counter,curtain", new[] { 1, 1, 1, 1, 1 }); G.boss.Hp = G.boss.Max = 1e7; G.boss.Timer = 9; foreach (var h in G.team) h.Charge = 0;
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            var b = G.boss; b.N = b.NN = 2; b.Kind = "strike"; b.Alt = null; b.Frost = null; b.Timer = 1; b.Target = 1; G.pendTick = 1; yield return FxCapture.Frames(12); FxCapture.Shot("names-cutin"); yield return FxCapture.Frames(138);
            for (int i = 0; i < 300 && !Rules.CanSwap(G); i++) yield return null;
            Assert.IsTrue(Rules.PagesOut(G)); FxCapture.Shot("names-pages"); yield return null;
            int n = G.boss.Pages.Count, j = G.boss.Pages[0], c = Rules.PageWants(G, j), from = new[] { j - 1, j + 1, j - 5, j + 5 }.First(i => i >= 0 && i < 25 && Rules.GemAdj(i, j) && G.gems[i] == c && !Rules.FixedCell(G, i));
            Assert.IsTrue(Rules.SwapGems(G, from, j)); Assert.Less(G.boss.Pages.Count, n); yield return FxCapture.Frames(18); FxCapture.Shot("names-back");
            for (int i = 0; i < 900 && !Rules.CanSwap(G); i++) yield return null;
            yield return FxCapture.Frames(30); if (!Rules.PagesOut(G)) yield break;
            G.boss.Timer = 1; yield return FxCapture.Frames(20); FxCapture.Shot("names-last"); yield return null; G.pendTick = 1; yield return FxCapture.Frames(33); FxCapture.Shot("names-land"); yield return FxCapture.Frames(42); FxCapture.Shot("names-hit"); yield return FxCapture.Frames(90); Assert.IsFalse(Rules.PagesOut(G));
        }
    }
}
