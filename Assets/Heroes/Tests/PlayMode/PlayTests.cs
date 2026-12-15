using System.Collections;
using System.Collections.Generic;
using Heroes.Logic;
using Heroes.Presentation;
using Heroes.VFX;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Heroes.Tests.PlayMode
{
    [Category("Quick")]
    public class PlayTests
    {
        static bool TryAnySwap(HeroesGame hg)
        {
            for (int a = 0; a < 25; a++)
            {
                if (a % 5 < 4 && hg.TrySwap(a, a + 1)) return true;
                if (a < 20 && hg.TrySwap(a, a + 5)) return true;
            }
            return false;
        }

        [UnityTest]
        public IEnumerator SwapHitsBoss()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            HeroesGame hg = null;
            for (int i = 0; i < 120 && (hg == null || !hg.Started); i++) { yield return null; hg = Object.FindFirstObjectByType<HeroesGame>(); }
            Assert.IsNotNull(hg, "HeroesGame not in Main scene");
            Assert.IsTrue(hg.Started, "HeroesGame did not start");
            var g = hg.Game;
            double hp0 = g.boss.Hp;
            Assert.AreEqual(0, g.made);

            Assert.IsTrue(TryAnySwap(hg), "no legal swap found");
            Assert.AreEqual(1, g.made);

            float t = 0;
            while (g.boss.Hp >= hp0 && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.Less(g.boss.Hp, hp0, "boss hp did not drop within 5 s");
        }

        // ---- the cast's big pictures are gone when the shot ends. They used to lose their mask for one frame as it did, and the
        // whole painting covered the fight (polish judge 10, fix 1).

        [TearDown] public void Reset() { Time.captureFramerate = 0; CutsceneDirector.FastOverride = null; }

        /// <summary>How many of the caster's big pictures (eyes, backdrop, body, fx) are drawn in the cutscene layers now.</summary>
        static int PicturesShown(HashSet<Texture> big)
        {
            int n = 0;
            foreach (var layer in new[] { FxLayer.CineBack, FxLayer.CineMid, FxLayer.CineFront })
                foreach (var gr in FxStage.I.Layer(layer).GetComponentsInChildren<Graphic>(false))
                {
                    if (!gr.isActiveAndEnabled || !big.Contains(gr.mainTexture)) continue;
                    float a = gr.color.a;
                    foreach (var group in gr.GetComponentsInParent<CanvasGroup>()) a *= group.alpha;
                    if (a > 0.01f) n++;
                }
            return n;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NoCutscenePictureWhenTheShotEnds()
        {
            // Vessa and Mirel hand over to the row; Sola leaves the band on her own times
            foreach (int slot in new[] { 0, 1, 3 })
            {
                yield return FxCapture.Load(seed: 11, boss: 0, lab: "tapfire", team: new[] { 1, 1, 1, 1, 1 });
                CutsceneDirector.FastOverride = false;
                yield return FxCapture.Frames(30);
                var cine = FxCapture.Game.Director.Cine; string who = FxCapture.Game.Game.team[slot].Name;
                var art = HeroArtLibrary.HeroArt(who); var big = new HashSet<Texture>();
                foreach (var sp in new[] { art.bg, art.@char, art.figure, art.fx, art.cutin, art.splash }) if (sp != null) big.Add(sp.texture);
                yield return FxShowcase.Fire(slot);
                int most = 0, guard = 0;
                while (cine.Shot == null && guard++ < 120) yield return null;
                Assert.IsNotNull(cine.Shot, who + ": no cutscene");
                while (cine.Shot != null && guard++ < 900)
                {
                    int n = PicturesShown(big); most = Mathf.Max(most, n);
                    if (cine.Shot.t >= 1f) Assert.AreEqual(0, n, who + ": a cutscene picture is still up at story " + cine.Shot.t);
                    yield return null;
                }
                Assert.Greater(most, 1, who + ": the check never saw a picture, so it proves nothing");
                Assert.IsNull(cine.Shot, who + ": the shot never ended");
                // the frame the shot ended on and the ones after it: nothing in the layers, and the board looks as it does a moment later
                var seen = new List<Color32[]>();
                for (int f = 0; f < 8; f++)
                {
                    Assert.AreEqual(0, PicturesShown(big), who + ": a cutscene picture is up " + f + " frames after the shot ended");
                    seen.Add(FxCapture.Board());
                    yield return null;
                }
                var later = FxCapture.Board();
                // the fault measured 0.19 to 0.29 in the round 10 clips, a quiet board 0.00 to 0.01
                for (int f = 0; f < seen.Count; f++)
                    Assert.Less(FxCapture.Apart(seen[f], later), 0.08f, who + ": something covers the board " + f + " frames after the shot ended");
            }
        }
    }
}
