using UnityEngine;
using Heroes.VFX;

namespace Heroes.Presentation
{
    /// <summary>
    /// A flipbook (FxArt.Flips) in a menu. The page's own clock drives it: <see cref="Show"/> takes seconds since it began, and
    /// before or after its length nothing is drawn. The page calls <see cref="Free"/> when it closes. Without the file it stays empty.
    /// </summary>
    public sealed class MenuFlip
    {
        readonly string name; readonly float glow; FlipGraphic g; readonly RectTransform rt;

        public MenuFlip(Transform parent, string name, Vector2 size, float glow = 1.1f)
        {
            this.name = name; this.glow = glow; rt = UiKit.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.gameObject.SetActive(false);
        }

        public RectTransform Rect => rt;
        public bool Playing => rt.gameObject.activeSelf;

        /// <summary>Draws the sheet as it is some seconds in, in a colour (white for a sheet that has its own).</summary>
        public void Show(float age, Color c)
        {
            var sheet = FxArt.Flip(name); bool on = sheet != null && age >= 0 && age < sheet.Length && FxArt.Usable(name);
            if (on && g == null)
            {
                bool add = FxArt.Additive(name); g = rt.gameObject.AddComponent<FlipGraphic>(); g.material = add ? FxMat.Add(glow) : FxMat.Alpha(glow); g.Set(FxArt.Tex(name), sheet, add, false);
            }
            if (on) { g.Show(age); g.color = c; }
            if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
        }

        /// <summary>The page closed: the picture goes, and the sheet with it. The next Show loads it again.</summary>
        public void Free() { rt.gameObject.SetActive(false); if (g != null) { Object.DestroyImmediate(g); g = null; } FxArt.Free(name); }
    }
}
