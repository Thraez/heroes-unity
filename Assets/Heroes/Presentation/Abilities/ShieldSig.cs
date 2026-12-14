using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// Code-drawn pieces of Bark Ward (Shield.cs): a bark slab built from flat parts (body, grain, moss rim, knots and a
    /// white-hot cover for the lock), a root that grows along a curve, and the ward plate over the card row (the painted
    /// -fx bark ring when the hero has one, over a moss oval that stands on its own). Every piece is a child of an FxItem
    /// group the caller owns, so the shot cleans it up.
    /// </summary>
    static class ShieldSig
    {
        /// <summary>One bark slab. Long side along the larger size axis; the moss rim sits on the <c>outward</c> side.</summary>
        public sealed class Slab
        {
            public RectTransform root;
            Image body, grainA, grainB, moss, knotA, knotB, hot;
            Color bark, lit, dark, mossC, sap;

            public static Slab Build(RectTransform parent, Vector2 size, Vector2 outward, float mossPx, ShieldTuning k)
            {
                var s = new Slab { bark = k.bark, lit = k.barkLit, dark = k.barkDark, mossC = k.leaf, sap = k.sap };
                var go = new GameObject("slab", typeof(RectTransform));
                s.root = (RectTransform)go.transform; s.root.SetParent(parent, false);
                s.root.anchorMin = s.root.anchorMax = new Vector2(0.5f, 0.5f); s.root.sizeDelta = Vector2.zero;
                bool tall = size.y > size.x;
                float len = tall ? size.y : size.x, th = tall ? size.x : size.y;
                // in the slab's own frame: long axis x, thickness y; turned 90 degrees when tall
                if (tall) s.root.localRotation = Quaternion.Euler(0, 0, 90);
                // outward in the slab frame: a tall slab's outward x becomes -y after the turn
                float side = tall ? (outward.x >= 0 ? -1 : 1) : (outward.y >= 0 ? 1 : -1);
                Image P(FxShape? sh, Vector2 pos, Vector2 sz, Material m) => KindsBKit.Child(s.root, sh, pos, sz, new Color(1, 1, 1, 0), m);
                s.body = P(null, Vector2.zero, new Vector2(len, th), FxMat.Alpha());
                s.grainA = P(null, new Vector2(-len * 0.08f, -th * 0.08f), new Vector2(len * 0.55f, Mathf.Max(3, th * 0.12f)), FxMat.Alpha());
                s.grainB = P(null, new Vector2(len * 0.12f, -th * 0.3f * side), new Vector2(len * 0.4f, Mathf.Max(2, th * 0.09f)), FxMat.Alpha());
                s.moss = P(null, new Vector2(0, side * (th / 2 - mossPx / 2)), new Vector2(len * 0.86f, mossPx), FxMat.Alpha());
                s.knotA = P(FxShape.Dot, new Vector2(-len / 2 + th * 0.45f, 0), Vector2.one * th * 0.42f, FxMat.Alpha());
                s.knotB = P(FxShape.Dot, new Vector2(len / 2 - th * 0.45f, 0), Vector2.one * th * 0.42f, FxMat.Alpha());
                s.hot = P(null, Vector2.zero, new Vector2(len, th), FxMat.Add(2.5f));
                return s;
            }

            /// <summary>Alpha of the whole slab and how white-hot it is (0..1).</summary>
            public void Set(float a, float heat)
            {
                body.color = new Color(bark.r, bark.g, bark.b, a);
                grainA.color = grainB.color = new Color(dark.r, dark.g, dark.b, 0.9f * a);
                moss.color = new Color(mossC.r, mossC.g, mossC.b, a);
                knotA.color = knotB.color = new Color(lit.r, lit.g, lit.b, a);
                hot.color = Fx.Hdr(sap, a * Mathf.Clamp01(heat) * 0.85f);
            }
        }

        /// <summary>A root from <c>foot</c> to <c>tip</c> along a bowed curve: a soft green halo, a dark edge, a bark body and a lit line.</summary>
        public sealed class Root
        {
            Image[] halo, dark, body, light; Image leaf;
            Vector2 foot, ctrl, tip; float w0, w1, haloK, haloA, leafRot;
            Color mossC, darkC, barkC, litC, leafC;
            float lastGrow = -1;

            public static Root Build(RectTransform parent, Vector2 foot, Vector2 ctrl, Vector2 tip, ShieldTuning k)
            {
                int n = Mathf.Max(2, k.rootSegments);
                var r = new Root
                {
                    foot = foot, ctrl = ctrl, tip = tip, w0 = k.rootWidth, w1 = k.rootTipWidth, haloK = k.rootHalo, haloA = k.rootHaloAlpha,
                    mossC = k.moss, darkC = k.barkDark, barkC = k.bark, litC = k.barkLit, leafC = k.leaf,
                    halo = new Image[n], dark = new Image[n], body = new Image[n], light = new Image[n],
                };
                for (int i = 0; i < n; i++) r.halo[i] = KindsBKit.Child(parent, FxShape.Glow, foot, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Add(1.6f));
                for (int i = 0; i < n; i++) r.dark[i] = KindsBKit.Child(parent, null, foot, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Alpha());
                for (int i = 0; i < n; i++) r.body[i] = KindsBKit.Child(parent, null, foot, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Alpha());
                for (int i = 0; i < n; i++) r.light[i] = KindsBKit.Child(parent, null, foot, Vector2.zero, new Color(1, 1, 1, 0), FxMat.Alpha());
                r.leaf = KindsBKit.Child(parent, FxShape.Leaf, tip, k.rootLeaf, new Color(1, 1, 1, 0), FxMat.Alpha());
                var d = tip - ctrl; r.leafRot = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90 + (tip.x > foot.x ? -35 : 35);
                return r;
            }

            Vector2 At(float u) { float v = 1 - u; return v * v * foot + 2 * v * u * ctrl + u * u * tip; }

            /// <summary>Grows the root to <paramref name="grow"/> (0..1) with alpha <paramref name="a"/>.</summary>
            public void Set(float grow, float a)
            {
                int n = dark.Length;
                if (!Mathf.Approximately(grow, lastGrow))
                {
                    lastGrow = grow;
                    var prev = At(0);
                    for (int i = 0; i < n; i++)
                    {
                        var p = At((i + 1f) / n * grow);
                        var dir = p - prev; float len = dir.magnitude, rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        float w = Mathf.Lerp(w0, w1, (float)i / (n - 1));
                        var mid = (prev + p) * 0.5f;
                        Place(dark[i], mid, new Vector2(len + w * 0.6f, w), rot);
                        Place(body[i], mid, new Vector2(len + w * 0.45f, w * 0.68f), rot);
                        Place(light[i], mid, new Vector2(len + w * 0.3f, w * 0.22f), rot);
                        Place(halo[i], mid, new Vector2(len + w * haloK, w * haloK), rot);
                        prev = p;
                    }
                    var tipNow = At(grow);
                    leaf.rectTransform.anchoredPosition = tipNow;
                    leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, leafRot);
                    leaf.rectTransform.localScale = Vector3.one * Mathf.Clamp01((grow - 0.55f) / 0.35f);
                }
                bool on = grow > 0.001f;
                for (int i = 0; i < n; i++)
                {
                    dark[i].color = new Color(darkC.r, darkC.g, darkC.b, on ? a : 0);
                    body[i].color = new Color(barkC.r, barkC.g, barkC.b, on ? a : 0);
                    light[i].color = new Color(litC.r, litC.g, litC.b, on ? 0.9f * a : 0);
                    halo[i].color = Fx.Hdr(mossC, on ? haloA * a : 0);
                }
                leaf.color = new Color(leafC.r, leafC.g, leafC.b, grow > 0.55f ? a : 0);
            }

            static void Place(Image im, Vector2 at, Vector2 size, float rot)
            {
                var rt = im.rectTransform; rt.anchoredPosition = at; rt.sizeDelta = size; rt.localRotation = Quaternion.Euler(0, 0, rot);
            }
        }

        /// <summary>
        /// The ward over the card row: a moss oval (always) and, when <paramref name="plate"/> is given, the painted bark
        /// ring turned to lie along the row with its hole over the cards. Closes in from <c>wardIn</c>, slams at
        /// <c>lockAt</c> with a white-hot copy, then bursts outward and fades by <c>wardOutTo</c>.
        /// </summary>
        public static FxItem Ward(CineShot s, Sprite plate, ShieldTuning k)
        {
            var S = s.S; if (S == null) return null;
            var row = new Vector2(540, HeroesFx.Card(0).y);
            var g = S.Group(FxLayer.Impact, row, 9f, null, 0, true);
            var oval = KindsBKit.Child(g.rt, FxShape.Ring, Vector2.zero, k.wardRing, Fx.Hdr(k.moss, 0), FxMat.Add(2.4f));
            var ovalGlow = KindsBKit.Child(g.rt, FxShape.Glow, Vector2.zero, k.wardRing * 1.15f, Fx.Hdr(k.moss, 0), FxMat.Add(1.2f));
            ovalGlow.transform.SetAsFirstSibling();
            Image art = null, hot = null;
            if (plate != null)
            {
                art = KindsBKit.Child(g.rt, null, k.wardOffset, k.wardSize, new Color(1, 1, 1, 0), FxMat.Alpha(1.1f), k.wardTurn);
                art.sprite = plate;
                hot = KindsBKit.Child(g.rt, null, k.wardOffset, k.wardSize, Fx.Hdr(k.sap, 0), FxMat.Add(2f), k.wardTurn);
                hot.sprite = plate;
            }
            g.tick = (it, p) =>
            {
                float t = s.t;
                float e = Ease.OutCubic(s.Win(k.wardIn, k.lockAt));
                float since = t - k.lockAt;
                float scale, a, heat = 0, twist;
                if (since < 0) { scale = Mathf.Lerp(k.wardFrom, 1.04f, e); a = k.wardGhost * e; twist = -18 * (1 - e); }
                else
                {
                    scale = Mathf.LerpUnclamped(1.04f, 1f, Ease.OutBack(Ease.Win(since, 0, 0.08f), 2.5f));
                    a = 1; twist = 0;
                    heat = 1 - Ease.OutQuad(Ease.Win(since, 0, 0.2f));
                }
                float o = s.Win(k.wardOutFrom, k.wardOutTo);
                scale += k.wardBurst * Ease.OutCubic(o);
                a *= 1 - Ease.InQuad(o);
                if (t < k.wardIn) a = 0;
                it.rt.localScale = Vector3.one * scale;
                it.rt.localRotation = Quaternion.Euler(0, 0, twist);
                oval.color = Fx.Hdr(k.moss, a * (0.55f + 0.45f * heat));
                ovalGlow.color = Fx.Hdr(k.moss, a * 0.35f * (0.4f + 0.6f * heat));
                if (art != null) { art.color = new Color(1, 1, 1, a); hot.color = Fx.Hdr(k.sap, a * k.wardHot * heat); }
            };
            return g;
        }

        /// <summary>
        /// A thin frame round a card, real time, not owned by the shot: it outlives the cutscene and fades from moss into
        /// the HUD's own pale shield outline, so the eye keeps the ward on the card after the plates have gone.
        /// </summary>
        public static FxItem AfterFrame(int slot, ShieldTuning k)
        {
            var S = FxStage.I; if (S == null) return null;
            var c = HeroesFx.Card(slot); var sz = KindsBKit.CardSize + new Vector2(6, 6); float th = k.afterThick;
            var g = S.Group(FxLayer.Impact, c, k.afterLife, null, 0, true);
            var bars = new[]
            {
                KindsBKit.Child(g.rt, null, new Vector2(0, sz.y / 2), new Vector2(sz.x + th, th), Fx.Hdr(k.moss, 0), FxMat.Add(2f)),
                KindsBKit.Child(g.rt, null, new Vector2(0, -sz.y / 2), new Vector2(sz.x + th, th), Fx.Hdr(k.moss, 0), FxMat.Add(2f)),
                KindsBKit.Child(g.rt, null, new Vector2(sz.x / 2, 0), new Vector2(th, sz.y + th), Fx.Hdr(k.moss, 0), FxMat.Add(2f)),
                KindsBKit.Child(g.rt, null, new Vector2(-sz.x / 2, 0), new Vector2(th, sz.y + th), Fx.Hdr(k.moss, 0), FxMat.Add(2f)),
            };
            Color from = k.moss, to = k.handOff;
            g.tick = (it, p) =>
            {
                var col = Color.Lerp(from, to, Ease.InOutSine(p));
                float a = 1 - Ease.InQuad(Ease.Win(p, 0.35f, 1));
                foreach (var b in bars) b.color = Fx.Hdr(col, a);
            };
            return g;
        }
    }
}
