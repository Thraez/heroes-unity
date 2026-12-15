using System.Collections;
using System.IO;
using Heroes.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Heroes.Tests.PlayMode
{
    /// <summary>
    /// Helpers for effect screenshots: load Main with fixed 60 fps frames (Time.captureFramerate, so effect timing is
    /// exact frame by frame), and grab the camera into a 1080 x 2400 RenderTexture saved under _run/fx/.
    /// </summary>
    public static class FxCapture
    {
        public static HeroesGame Game;
        static RenderTexture target;

        public static IEnumerator Load(int seed = 7, int boss = -1, string lab = "", int[] team = null)
        {
            Time.captureFramerate = 60;
            // the review strips are timed on the fast 1.2 s cutscene; ShowcaseFullMode switches to full after loading
            CutsceneDirector.FastOverride = true;
            SceneManager.LoadScene("Main");
            yield return null;
            HeroesGame hg = null;
            for (int i = 0; i < 120 && (hg == null || !hg.Started); i++) { yield return null; hg = Object.FindFirstObjectByType<HeroesGame>(); }
            hg.seed = seed; hg.boss = boss; hg.lab = lab; if (team != null) hg.team = team;
            hg.StartGame();
            var scaler = Object.FindFirstObjectByType<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
            Game = hg;
            // render into a fixed 1080x2400 target for the whole test so the canvas measures against it
            if (target == null) target = new RenderTexture(1080, 2400, 24, RenderTextureFormat.ARGB32);
            Camera.main.targetTexture = target;
            yield return null; yield return null;
        }

        public static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Renders the main camera into a 1080x2400 target and saves _run/fx/name.png.</summary>
        public static void Shot(string name)
        {
            var cam = Camera.main;
            var rt = target;
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1080, 2400, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1080, 2400), 0, 0); tex.Apply();
            RenderTexture.active = old;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../_run/fx/" + name + ".png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("[FxShot] " + path);
        }

        static RenderTexture half; static Texture2D halfTex;
        /// <summary>One frame of a motion clip at half size, _run/clips/clip/0007.png. Frame 0 clears what an older run left there.</summary>
        public static void ClipFrame(string clip, int n)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../_run/clips/" + clip));
            Directory.CreateDirectory(dir);
            if (n == 0) foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);
            if (half == null) half = new RenderTexture(540, 1200, 0, RenderTextureFormat.ARGB32);
            if (halfTex == null) halfTex = new Texture2D(540, 1200, TextureFormat.RGB24, false);
            var cam = Camera.main; cam.targetTexture = target; cam.Render();
            Graphics.Blit(target, half);
            var old = RenderTexture.active; RenderTexture.active = half;
            halfTex.ReadPixels(new Rect(0, 0, 540, 1200), 0, 0); halfTex.Apply();
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(dir, n.ToString("0000") + ".png"), halfTex.EncodeToPNG());
        }
    }
}
