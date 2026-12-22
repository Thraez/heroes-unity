using System.IO;
using System.Linq;
using System.Text;
using Heroes.VFX;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heroes.Tests
{
    /// <summary>
    /// What each ASTC block size does to the effect sheets, for ArtPostprocessor.Android. By hand: it packs every sheet at 4x4, 5x5 and 6x6,
    /// unpacks it, and writes the difference to _run/astc.txt and one frame of each, side by side, to _run/astc/.
    /// </summary>
    public class SheetPackingTests
    {
        [Test, Explicit]
        public void CompareBlockSizes()
        {
            Directory.CreateDirectory("_run/astc"); var o = new StringBuilder();
            foreach (var n in FxArt.Flips.ToArray())
            {
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false); src.LoadImage(File.ReadAllBytes("Assets/Heroes/Resources/VFX/" + n + ".png")); var a = src.GetPixels32();
                var flip = FxArt.Flip(n); int cw = src.width / flip.cols, ch = src.height / flip.rows, f = flip.peak, x0 = f % flip.cols * cw, y0 = src.height - (f / flip.cols + 1) * ch;
                var sheet = new Texture2D(cw * 4, ch, TextureFormat.RGBA32, false); sheet.SetPixels(0, 0, cw, ch, Over(src.GetPixels(x0, y0, cw, ch), n)); o.Append(n.PadRight(24)).Append((src.width * src.height / 1048576f).ToString("0.00")); int i = 1;
                foreach (var fmt in new[] { TextureFormat.ASTC_4x4, TextureFormat.ASTC_5x5, TextureFormat.ASTC_6x6 })
                {
                    var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false); t.SetPixels32(a); t.Apply(); EditorUtility.CompressTexture(t, fmt, UnityEditor.TextureCompressionQuality.Normal);
                    var b = t.GetPixels32(); double e = 0; for (int k = 0; k < a.Length; k++) for (int c = 0; c < 3; c++) { double d = (a[k][c] * a[k].a - b[k][c] * b[k].a) / 255.0; e += d * d; }
                    o.Append("  ").Append(fmt).Append(" ").Append((10 * System.Math.Log10(255 * 255 / System.Math.Max(1e-9, e / (a.Length * 3.0)))).ToString("0.0"));
                    var u = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false); u.SetPixels32(b); sheet.SetPixels(cw * i++, 0, cw, ch, Over(u.GetPixels(x0, y0, cw, ch), n)); Object.DestroyImmediate(t); Object.DestroyImmediate(u);
                }
                o.AppendLine(); sheet.Apply(); File.WriteAllBytes("_run/astc/" + n + ".png", sheet.EncodeToPNG()); Object.DestroyImmediate(src); Object.DestroyImmediate(sheet);
            }
            File.WriteAllText("_run/astc.txt", o.ToString());
        }

        // On a middle dark ground: added for a bright sheet, laid over for a cut-out one.
        static Color[] Over(Color[] c, string n) => c.Select(p => FxArt.Additive(n) ? new Color(0.15f + p.r * p.a, 0.14f + p.g * p.a, 0.2f + p.b * p.a, 1) : new Color(Mathf.Lerp(0.15f, p.r, p.a), Mathf.Lerp(0.14f, p.g, p.a), Mathf.Lerp(0.2f, p.b, p.a), 1)).ToArray();
    }
}
