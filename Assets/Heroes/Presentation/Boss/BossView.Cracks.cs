using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>Setting "Boss breaks at half health": light shows through cracks in the figure from then until it falls. The cracks
    /// are cut to the figure's own outline, so they follow every painted pose and never hang in the air.</summary>
    public abstract partial class BossView
    {
        RectTransform crackRoot; Image crackMask; Image[] crackLines; Image crackDark; float crackAt = -1, crackGone;
        /// <summary>The cracks are open (read by tests).</summary>
        public bool Cracked => crackRoot != null;

        /// <summary>Colour of the light in the cracks.</summary>
        protected virtual Color CrackColour => pal.accent;

        /// <summary>Shows the broken pose for a moment, where the boss has one.</summary>
        protected virtual void BrokenPose(float hold) { }

        /// <summary>The big moment itself: it reels in its broken pose while the cracks tear open.</summary>
        public void CrackOpen()
        {
            if (crackRoot != null) return; var k = Tuning<BossBreakTuning>.I;
            BrokenPose(k.pose); Key(new BossPose { dy = -40, sy = -0.14f, rot = 6 }, 0.05f, 0.3f, 0.5f); Flinch(true);
            var art = FxArt.Get("fx-crack", 0); if (art == null || Targets == null || Targets.Length == 0) return;
            var go = new GameObject("Cracks", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            crackRoot = (RectTransform)go.transform; crackMask = go.GetComponent<Image>(); crackMask.raycastTarget = false; go.GetComponent<Mask>().showMaskGraphic = false;
            var dk = new GameObject("dark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); crackDark = dk.GetComponent<Image>(); crackDark.raycastTarget = false;
            var dr = crackDark.rectTransform; dr.SetParent(crackRoot, false); dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
            crackLines = new Image[k.lines.Length];
            for (int i = 0; i < crackLines.Length; i++)
            {
                var o = new GameObject("crack" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); var im = o.GetComponent<Image>(); crackLines[i] = im;
                im.sprite = art; im.raycastTarget = false; im.material = FxMat.Add(k.bright); im.rectTransform.SetParent(crackRoot, false);
            }
            crackAt = HeroesFx.Now; crackGone = 1; StepCracks(0);
        }

        // Every frame: sit on the picture shown now, in its shape, and breathe. A boss that falls loses the light.
        void StepCracks(float dt)
        {
            if (crackRoot == null) return; var k = Tuning<BossBreakTuning>.I;
            var on = Targets != null && Targets.Length > 0 ? Targets[0] : null; var pic = on != null ? on.GetComponent<Image>() : null;
            if (crackRoot.gameObject.activeSelf != (pic != null && pic.sprite != null)) crackRoot.gameObject.SetActive(!crackRoot.gameObject.activeSelf);
            if (pic == null || pic.sprite == null) return;
            if (crackRoot.parent != on) { crackRoot.SetParent(on, false); crackRoot.anchorMin = Vector2.zero; crackRoot.anchorMax = Vector2.one; crackRoot.offsetMin = crackRoot.offsetMax = Vector2.zero; crackRoot.localScale = Vector3.one; }
            if (crackMask.sprite != pic.sprite) { crackMask.sprite = pic.sprite; crackMask.preserveAspect = pic.preserveAspect; crackDark.sprite = pic.sprite; crackDark.preserveAspect = pic.preserveAspect; }
            if (fx.Boss != null && fx.Boss.Dead || fx.Boss != null && fx.Boss.InTransition) crackGone = Mathf.MoveTowards(crackGone, 0, dt / 0.6f);
            float t = HeroesFx.Now - crackAt, open = Calm ? 1 : Ease.OutCubic(Mathf.Clamp01(t / 0.18f)), hot = Mathf.Exp(-t * 2.2f), br = Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2 * k.beat);
            var col = Color.Lerp(CrackColour, Color.white, k.white + 0.25f * hot); crackDark.color = new Color(0.03f, 0.02f, 0.06f, k.dark * open * crackGone); var size = crackRoot.rect.size;
            for (int i = 0; i < crackLines.Length; i++)
            {
                var l = k.lines[i]; var rt = crackLines[i].rectTransform;
                rt.anchoredPosition = new Vector2((l.x - 0.5f) * size.x, (l.y - 0.5f) * size.y); rt.sizeDelta = Vector2.one * l.z * size.y * Mathf.Lerp(0.3f, 1, open); rt.localRotation = Quaternion.Euler(0, 0, l.w);
                crackLines[i].color = Fx.Hdr(col, crackGone * Mathf.Min(1, Mathf.Lerp(k.alpha.x, k.alpha.y, br) + hot));
            }
        }
    }
}
