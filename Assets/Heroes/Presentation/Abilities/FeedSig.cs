using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Feed (Lio's Overgrowth, fed) that convert does not have: who gets fed, the convert look in the fed
    /// ally's colour, the vine from the board down to that ally's card and the flower that opens on the card.
    /// Everything is alpha blended except one soft light, and nothing is drawn over a card's name or bars: the vine
    /// ends above the card top and the flower sits there.
    /// </summary>
    static class FeedSig
    {
        static FxStage S => FxStage.I;
        static readonly ConvertTuning[] tuned = new ConvertTuning[5];
        static readonly ConvertTuning[] tunedFrom = new ConvertTuning[5];

        /// <summary>
        /// The slot Lio feeds, the same pick the rules make: the living other hero with the highest attack, ties to the
        /// left-most. -1 when nobody else stands (the rules then grow Lio's own colour).
        /// </summary>
        public static int Ally(Game g, int caster)
        {
            if (g == null || g.team == null) return -1;
            int best = -1;
            for (int i = 0; i < g.team.Length; i++)
            {
                var x = g.team[i];
                if (i == caster || x.Hp <= 0) continue;
                if (best < 0 || x.Atk > g.team[best].Atk) best = i;
            }
            return best;
        }

        /// <summary>
        /// The convert look with its flowers, leaves and marks in colour <paramref name="to"/>. A runtime copy, one for
        /// each colour and kept for the session: the growth wave goes on reading it after the hit, and the tuning asset
        /// on disk must never be written to at play time.
        /// </summary>
        public static ConvertTuning Tuned(int to)
        {
            to = Mathf.Clamp(to, 0, 4);
            var src = Tuning<ConvertTuning>.I;
            if (tuned[to] != null && tunedFrom[to] == src) return tuned[to];
            if (tuned[to] != null) Object.Destroy(tuned[to]);
            var f = Tuning<FeedTuning>.I;
            var u = Object.Instantiate(src); u.hideFlags = HideFlags.DontSave;
            u.petalColour = HeroesPalette.Core(to);
            u.petalTipColour = HeroesPalette.Glow(to);
            u.markColour = Color.Lerp(src.markColour, HeroesPalette.Core(to), f.markTint);
            tuned[to] = u; tunedFrom[to] = src;
            return u;
        }

        /// <summary>
        /// The feed: a vine runs from the board (where the arrow stuck) down to just above the fed ally's card, and a
        /// flower in the ally's colour opens there while the card lights up. Real time, so it shows through the hit-stop.
        /// </summary>
        public static void Vine(HeroesFx fx, Vector2 from, int slot, int to, ConvertTuning u)
        {
            if (S == null || slot < 0) return;
            var f = Tuning<FeedTuning>.I;
            var at = HeroesFx.CardTop(slot) + f.cardOffset;
            S.After(f.vineDelay, () => ConvertSig.Lash(from, at, u), true);
            S.After(f.bloomDelay, () =>
            {
                Flower(at, HeroesPalette.Core(to), HeroesPalette.Glow(to), u.pollenColour, f);
                if (fx != null) fx.CardGlow(slot, f.cardGlow);
            }, true);
        }

        /// <summary>A flower opening at <paramref name="at"/>: outer and inner petals, a soft light under it and leaves thrown.</summary>
        public static void Flower(Vector2 at, Color outerCol, Color innerCol, Color pollenCol, FeedTuning f)
        {
            if (S == null) return;
            float open = Mathf.Max(0.001f, f.openTime), life = open + f.holdTime + f.fadeTime;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life, null, 0, true);
            SiphonSig.Anchor(g.rt);
            var light = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Glow), at, Vector2.zero, Fx.Hdr(innerCol, 0), FxMat.Alpha());
            int n = Mathf.Max(3, f.petals);
            var outer = new List<Image>(); var inner = new List<Image>();
            for (int i = 0; i < n; i++) outer.Add(Petal(g.rt, at, outerCol));
            for (int i = 0; i < n; i++) inner.Add(Petal(g.rt, at, innerCol));
            var pollen = SiphonSig.Part(g.rt, FxTex.Get(FxShape.Dot), at, Vector2.zero, Fx.Hdr(pollenCol, 0), FxMat.Alpha());
            bool still = S.feel != null && S.feel.reducedMotion;
            float a0 = Fx.Rand(0, 360);
            g.tick = (it, p) =>
            {
                float t = it.age;
                float k = Ease.OutBack(Mathf.Clamp01(t / open), 1.5f);
                float kin = Ease.OutBack(Mathf.Clamp01((t - 0.03f) / open), 1.5f);
                float fade = Mathf.Clamp01((t - open - f.holdTime) / Mathf.Max(0.001f, f.fadeTime));
                float a = f.petalAlpha * (1 - Ease.InQuad(fade));
                float turn = still ? 0 : f.turn * Mathf.Clamp01(t / Mathf.Max(0.001f, life));
                for (int i = 0; i < n; i++)
                {
                    float ang = a0 + turn + i * 360f / n;
                    Lay(outer[i], at, ang, f.petalBase, new Vector2(f.petalSize.x * Mathf.Min(1.2f, k), f.petalSize.y * k), Fx.Hdr(outerCol, k > 0 ? a : 0));
                    Lay(inner[i], at, ang + 180f / n, f.petalBase * 0.6f, new Vector2(f.petalSize.x * Mathf.Min(1.2f, kin), f.petalSize.y * kin) * f.innerPetalScale, Fx.Hdr(innerCol, kin > 0 ? a : 0));
                }
                float lk = Mathf.Clamp01(k);
                light.rectTransform.sizeDelta = Vector2.one * f.glowSize * (0.6f + 0.4f * lk);
                light.color = Fx.Hdr(innerCol, f.glowAlpha * lk * (1 - fade));
                pollen.rectTransform.sizeDelta = Vector2.one * f.petalSize.x * 0.6f * Mathf.Clamp01(kin);
                pollen.color = Fx.Hdr(pollenCol, kin > 0 ? a : 0);
            };
            if (f.leafCount > 0)
            {
                var leaves = new FxBurst { count = f.leafCount, lifeMin = 0.35f, lifeMax = 0.6f, speedMin = f.leafSpeedMin, speedMax = f.leafSpeedMax, sizeMin = f.leafSizeMin, sizeMax = f.leafSizeMax, angle = 90, arc = 200, gravity = f.leafGravity, shape = FxShape.Leaf, spin = 500, additive = false, intensity = 1f, shrink = false }.Cols(outerCol, innerCol);
                leaves.end = new Color(innerCol.r, innerCol.g, innerCol.b, 0);
                Fx.Emit(FxLayer.Impact, at, leaves);
            }
        }

        static Image Petal(RectTransform parent, Vector2 at, Color col)
        {
            var img = SiphonSig.Part(parent, ConvertSig.Petal, at, Vector2.zero, Fx.Hdr(col, 0), FxMat.Alpha());
            img.rectTransform.pivot = new Vector2(0.5f, 0);
            return img;
        }

        static void Lay(Image img, Vector2 at, float ang, float from, Vector2 size, Color col)
        {
            var d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
            img.rectTransform.anchoredPosition = at + d * from;
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, ang - 90);
            img.rectTransform.sizeDelta = size;
            img.color = col;
        }
    }
}
