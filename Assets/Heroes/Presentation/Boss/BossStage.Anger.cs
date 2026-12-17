using Heroes.Presentation.Audio;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The angry boss: past Data.RageAfter moves it hits harder every move, so a red glow stands behind the figure, beats
    /// faster and grows with each of those moves, and sparks rise round it. The plate's pill says the number; this is the
    /// part a player sees without reading. Reduced motion keeps the glow, still, and drops the sparks. Numbers:
    /// BossStageTuning, "Angry boss".
    /// </summary>
    public sealed partial class BossStage
    {
        BossView angerView; Image angerGlow; float angerShown, angerBeatAt, angerSparkAcc;

        /// <summary>0 while calm, then just above 0 up to 1 at BossStageTuning.angerFullAt moves of anger.</summary>
        float AngerShare => Rules.Raging(G) ? Mathf.Clamp01((Rules.BossMoves(G) - Data.RageAfter) / Mathf.Max(1f, Tuning<BossStageTuning>.I.angerFullAt)) : 0;

        /// <summary>The move it turns angry: a word, a jolt and a low warning sound.</summary>
        public void TurnAngry()
        {
            if (View == null) return;
            var k = Tuning<BossStageTuning>.I;
            HeroesAudio.Play(SoundId.MegaWarning, 0.8f, 0.9f);
            fx.Numbers.Stamp("ANGRY", fx.BossCentre + new Vector2(0, 40), k.angerTo, 96, 1.1f, new Color(0.3f, 0.03f, 0.02f));
            View.Key(new BossPose { dy = 14, sx = 0.05f, sy = 0.07f }, 0.08f, 0.25f, 0.4f);
            S.Shake(3);
        }

        void UpdateAnger(bool live)
        {
            var k = Tuning<BossStageTuning>.I;
            if (angerView != View)
            {
                // a new boss figure: the glow goes right behind its body, in front of its painted backdrop
                angerView = View; angerShown = 0; angerSparkAcc = 0; angerBeatAt = 0;
                var go = new GameObject("AngerGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(View.root, false); rt.SetSiblingIndex(View.body.GetSiblingIndex());
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                angerGlow = go.GetComponent<Image>(); angerGlow.sprite = FxTex.Get(FxShape.Glow); angerGlow.material = FxMat.Alpha(); angerGlow.raycastTarget = false;
            }
            if (angerGlow == null) return;
            float a = AngerShare; bool on = live && a > 0;
            angerShown = Mathf.MoveTowards(angerShown, on ? 1 : 0, tickDt / 0.4f);
            angerGlow.gameObject.SetActive(angerShown > 0.001f);
            if (angerShown <= 0.001f) return;
            bool still = S.feel != null && S.feel.reducedMotion;
            angerBeatAt += tickDt * Mathf.Lerp(k.angerBeat.x, k.angerBeat.y, a);
            float beat = still ? 1f : 1f - k.angerDip * (0.5f - 0.5f * Mathf.Cos(angerBeatAt * Mathf.PI * 2));
            var col = Color.Lerp(k.angerFrom, k.angerTo, a);
            // a dazed boss is grey and out of the fight for a moment, so its anger dims with it
            float light = Mathf.Lerp(k.angerAlpha.x, k.angerAlpha.y, a) * beat * angerShown * (1 - 0.6f * View.Daze);
            angerGlow.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(k.angerSize.x, k.angerSize.y, a) * (0.94f + 0.06f * beat);
            angerGlow.color = new Color(col.r, col.g, col.b, light);   // plain blend: added light turned gold on every backdrop
            if (still || !on) { angerSparkAcc = 0; return; }
            angerSparkAcc += tickDt * Mathf.Lerp(k.angerSparks.x, k.angerSparks.y, a);
            for (int guard = 0; angerSparkAcc >= 1 && guard < 6; guard++)
            {
                angerSparkAcc -= 1;
                float side = Fx.Rand(0, 1) < 0.5f ? -1 : 1;   // at its sides, so they never hide its face
                var from = HeroesFx.BossHome + new Vector2(side * Fx.Rand(120, 330), Fx.Rand(-230, 40)); float up = Fx.Rand(180, 340), sway = Fx.Rand(-40, 40), size = k.angerSparkSize * Fx.Rand(0.6f, 1.2f);
                S.Sprite(FxLayer.BoardFx, FxTex.Get(FxShape.Dot), from, Vector2.one * size, Fx.Hdr(col, 0), FxMat.Add(1.4f), Fx.Rand(0.7f, 1.2f), (it, p) =>
                {
                    it.rt.anchoredPosition = from + new Vector2(sway * p, up * p);
                    it.img.color = Fx.Hdr(col, 0.9f * Ease.Bump(p, 0.2f));
                }, 0, true);
            }
        }
    }
}
