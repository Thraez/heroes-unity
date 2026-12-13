using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using Heroes.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// Player smoke test: run the built game with <c>-heroes-selftest [folder]</c> and it clicks its own way from boss
    /// select through team pick into a fight with a virtual mouse (the real Input System and EventSystem path), taps a few
    /// matching swaps, saves a screenshot after each step, logs what the fight canvas draws with, and quits. Does nothing
    /// without the flag, so normal play and the Editor are untouched.
    /// </summary>
    public sealed class PlayerSelfTest : MonoBehaviour
    {
        string dir; Mouse mouse; int shot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-heroes-selftest"); if (i < 0) return;
            var go = new GameObject("PlayerSelfTest"); DontDestroyOnLoad(go);
            var t = go.AddComponent<PlayerSelfTest>();
            t.dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : Path.Combine(Application.persistentDataPath, "selftest");
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Log("start " + Screen.width + "x" + Screen.height + " -> " + dir);
            mouse = InputSystem.AddDevice<Mouse>("SelfTestMouse");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("boss-select");

            if (!ClickText("Colossus")) Log("FAIL no boss button with 'Colossus'");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("team-pick");

            if (!ClickText("Fight", exact: true)) Log("FAIL no 'Fight' button");
            yield return new WaitForSecondsRealtime(3f);
            var game = FindFirstObjectByType<HeroesGame>();
            Log(game == null ? "FAIL no HeroesGame" : "fight started=" + game.Started);
            Diagnose(game);
            yield return Shot("fight");

            for (int m = 0; m < 4 && game != null && game.Started; m++)
            {
                var g = game.Game; float wait = 0;
                while (!Rules.CanSwap(g) && wait < 8f) { wait += Time.unscaledDeltaTime; yield return null; }
                int made = g.made;
                if (!FindMove(g, out int a, out int b)) { Log("no move found"); break; }
                yield return Click(game.CellRect(a)); yield return Click(game.CellRect(b));
                yield return new WaitForSecondsRealtime(2.5f);
                Log($"move {m + 1}: swap {a}-{b}, moves made {made} -> {g.made}, boss hp {g.boss.Hp:0}");
                yield return Shot("move" + (m + 1));
            }
            Log("done"); yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        static bool FindMove(Game g, out int a, out int b)
        {
            var G = (int[])g.gems.Clone();
            for (a = 0; a < G.Length; a++)
                for (int q = 0; q < 2; q++)
                {
                    b = q == 0 ? a + 1 : a + Data.Gemc;
                    if (b >= G.Length || (q == 0 && b % Data.Gemc == 0) || Rules.FixedCell(g, a) || Rules.FixedCell(g, b)) continue;
                    int t = G[a]; G[a] = G[b]; G[b] = t;
                    bool ok = Rules.FindGroups(g, G, g.piece).Count > 0;
                    t = G[a]; G[a] = G[b]; G[b] = t;
                    if (ok) return true;
                }
            a = b = -1; return false;
        }

        bool ClickText(string text, bool exact = false)
        {
            foreach (var btn in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!btn.isActiveAndEnabled || !btn.interactable) continue;
                var label = btn.GetComponentInChildren<TMP_Text>(); if (label == null) continue;
                var s = System.Text.RegularExpressions.Regex.Replace(label.text, "<.*?>", "").Trim();
                if (exact ? s == text : s.Contains(text)) { StartCoroutine(Click((RectTransform)btn.transform)); Log("click '" + s.Split('\n')[0] + "'"); return true; }
            }
            return false;
        }

        IEnumerator Click(RectTransform rt)
        {
            var c = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left, true)); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p }.WithButton(MouseButton.Left, false)); yield return null; yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(dir, $"{++shot}-{name}.png");
            ScreenCapture.CaptureScreenshot(path); Log("shot " + path);
            yield return null;
        }

        static void Diagnose(HeroesGame game)
        {
            if (game == null) return;
            var sb = new StringBuilder("diagnose:");
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas))
                sb.Append($"\n canvas {c.name} mode={c.renderMode} cam={(c.worldCamera ? c.worldCamera.name : "none")} order={c.sortingOrder} active={c.isActiveAndEnabled}");
            foreach (var cam in Camera.allCameras) sb.Append($"\n camera {cam.name} target={(cam.targetTexture ? cam.targetTexture.name : "screen")} depth={cam.depth}");
            var texts = game.GetComponentsInChildren<TMP_Text>(true).Concat(game.canvas ? game.canvas.GetComponentsInChildren<TMP_Text>(true) : new TMP_Text[0]).Distinct().ToArray();
            sb.Append($"\n texts {texts.Length}, no font {texts.Count(t => t.font == null)}, no material {texts.Count(t => t.fontSharedMaterial == null)}, alpha0 {texts.Count(t => t.color.a <= 0.01f)}");
            foreach (var t in texts.Take(6)) sb.Append($"\n  text '{t.text}' font={(t.font ? t.font.name : "null")} mat={(t.fontSharedMaterial ? t.fontSharedMaterial.shader.name + (t.fontSharedMaterial.shader.isSupported ? "" : " UNSUPPORTED") : "null")}");
            var shaders = FindObjectsByType<Graphic>(FindObjectsSortMode.None).Select(x => x.materialForRendering ? x.materialForRendering.shader : null)
                .GroupBy(s => s == null ? "null" : s.name + (s.isSupported ? "" : " UNSUPPORTED")).Select(x => x.Key + " x" + x.Count());
            sb.Append("\n graphic shaders: " + string.Join(", ", shaders));
            var imgs = FindObjectsByType<Image>(FindObjectsSortMode.None);
            sb.Append($"\n images {imgs.Length}, no sprite {imgs.Count(i => i.sprite == null)}");
            Log(sb.ToString());
        }

        static void Log(string s) => Debug.Log("[SelfTest] " + s);
    }
}
