using System.Collections;
using System.IO;
using Heroes.Logic;
using Heroes.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Heroes.Tests.PlayMode
{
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
        public IEnumerator SwapHitsBossAndScreenshot()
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

            // a second move for a busier screenshot
            t = 0;
            while (!Rules.CanSwap(g) && t < 8f) { t += Time.deltaTime; yield return null; }
            if (Rules.CanSwap(g)) TryAnySwap(hg);
            yield return new WaitForSeconds(0.25f);

            // the screenshot is 1080x2400 whatever the editor's Game view is: one canvas pixel per RT pixel
            var scaler = Object.FindFirstObjectByType<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
            var cam = Camera.main;
            var rt = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            yield return null; yield return null;   // let the canvas re-measure against the new target size
            cam.Render();
            Debug.Log("[HeroesTest] canvas rect " + ((RectTransform)scaler.transform).rect.size);
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1080, 2400, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0); tex.Apply();
            RenderTexture.active = old; cam.targetTexture = prev;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../_run/scene.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log("[HeroesTest] screenshot " + path + " made=" + g.made + " bossHp=" + g.boss.Hp + "/" + g.boss.Max);
        }
    }
}
