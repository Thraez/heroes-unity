using System;
using System.Linq;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The pieces of Wren's Eclipse payoff (Ban.cs): moths that fly on the cutscene timeline, the veil laid on each banned
    /// gem, the painted -fx plate masked to the boss panel, and the guess of the banned colour before the rules pick it.
    /// Everything is driven from the shot's timeline (<see cref="CineShot.SinceImpact"/>), so it stretches with full mode
    /// and keeps moving through hit-stop, and every item fades over <see cref="BanTuning.heldFade"/> before the shot is cut.
    /// </summary>
    internal static class BanSig
    {
        /// <summary>Fades a held item over the last frames of the shot instead of popping off when it is cut at t 1.35.</summary>
        public static FxItem Held(CineShot s, BanTuning k, FxItem it)
        {
            if (it == null) return null;
            var inner = it.tick; var w = k.heldFade;
            it.tick = (x, p) =>
            {
                inner?.Invoke(x, p);
                float f = 1 - s.Win(w.x, w.y);
                if (f < 1 && x.img != null) { var c = x.img.color; c.a *= f; x.img.color = c; }
            };
            return it;
        }

        /// <summary>
        /// The colour the rules will ban, worked out the same way Rules does it (a fallen hero's colour, else the lowest
        /// rarity living hero's, ties by attack), so the board can be marked before the hit. -1 when there is no pick.
        /// </summary>
        public static int Predict(Game g, Hero caster)
        {
            if (g == null || g.team == null || caster == null) return -1;
            var dead = g.team.Where(x => x.Hp <= 0 && x.C != caster.C).ToList();
            var pick = dead.Count > 0 ? dead[0] : Rules.Living(g).Where(x => x.C != caster.C).OrderBy(x => x.Atk).OrderBy(x => x.R).ThenBy(x => x.Atk).FirstOrDefault();
            return pick != null ? pick.C : -1;
        }

        static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float u) { float v = 1 - u; return v * v * a + 2 * v * u * c + u * u * b; }
        static Vector2 BezD(Vector2 a, Vector2 c, Vector2 b, float u) => 2 * (1 - u) * (c - a) + 2 * u * (b - c);

        static void Place(FxItem it, Vector2 a, Vector2 c, Vector2 b, float u)
        {
            it.rt.anchoredPosition = Bez(a, c, b, u);
            var d = BezD(a, c, b, Mathf.Clamp(u, 0.02f, 0.98f));
            // the moth shape points up (+y), so turn it a quarter less than the flight direction
            if (d.sqrMagnitude > 1) it.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
        }

        /// <summary>
        /// One moth from <paramref name="from"/> to <paramref name="to"/> on a bent path, leaving at <paramref name="launch"/>
        /// timeline seconds after the hit and arriving <paramref name="travel"/> later, with a trail of fading ghosts. A
        /// perching moth stays at the end with slow wing beats; any other fades out on arrival. <paramref name="arrive"/>
        /// runs once on the frame it lands.
        /// </summary>
        public static void Moth(CineShot s, BanTuning k, Vector2 from, Vector2 to, float bend, float launch, float travel, Vector2 size, bool perch, Action arrive, float alpha = 1f)
        {
            var mid = (from + to) / 2; var dir = to - from;
            var side = dir.sqrMagnitude > 1 ? new Vector2(-dir.y, dir.x).normalized : Vector2.up;
            var ctrl = mid + side * bend;
            var tex = FxTex.Get(FxShape.Moth);
            var duskC = k.dusk; var mothC = k.moth; float flap = k.flap;
            // trail ghosts first, so the moth itself draws over them
            for (int g = Mathf.Max(0, k.trail); g >= 1; g--)
            {
                float lag = 0.016f * g, ga = 0.6f * alpha * (1 - (g - 1f) / Mathf.Max(1, k.trail));
                var gs = size * (1 - 0.12f * g);
                s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, gs, Fx.Hdr(duskC, 0), FxMat.Add(2.2f), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float u = Ease.Win(since, launch + lag, launch + lag + travel);
                    bool on = since >= launch + lag && u < 1;
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.img.color = Fx.Hdr(duskC, on ? ga : 0);
                }, 0, true)));
            }
            bool landed = false;
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, size, Fx.Hdr(mothC, 0), FxMat.Add(2.8f), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                if (since < launch) { it.img.color = Fx.Hdr(mothC, 0); return; }
                float u = Ease.Win(since, launch, launch + travel);
                if (u < 1)
                {
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.rt.sizeDelta = size;
                    it.rt.localScale = new Vector3(0.25f + 0.75f * Mathf.Abs(Mathf.Sin(since * flap * Mathf.PI)), 1, 1);
                    it.img.color = Fx.Hdr(mothC, alpha * Mathf.Min(1, u * 6 + 0.3f));
                    return;
                }
                if (!landed) { landed = true; arrive?.Invoke(); }
                if (perch)
                {
                    it.rt.anchoredPosition = to;
                    it.rt.localRotation = Quaternion.Euler(0, 0, -18);
                    it.rt.sizeDelta = k.perchSize;
                    it.rt.localScale = new Vector3(0.6f + 0.4f * Mathf.Abs(Mathf.Sin(since * flap * 0.3f * Mathf.PI)), 1, 1);
                    it.img.color = Fx.Hdr(mothC, alpha);
                }
                else
                {
                    float f = 1 - Ease.Win(since, launch + travel, launch + travel + 0.06f);
                    it.rt.localScale = Vector3.one * (1 + 0.5f * (1 - f));
                    it.img.color = Fx.Hdr(mothC, alpha * f);
                }
            }, 0, true)));
        }

        /// <summary>
        /// The veil on one banned gem, settling from <paramref name="at"/> timeline seconds after the hit: a violet halo
        /// the shape of the gem just outside it, and the drained colour laid over the gem so it reads grey and dark.
        /// </summary>
        public static void Veil(CineShot s, BanTuning k, int j, int c, int sg, float at)
        {
            var cell = HeroesFx.Cell(j);
            var sp = BoardLook.Gem(c, sg); if (sp == null) sp = FxTex.Get(FxShape.Gem);
            var duskC = k.dusk; var dr = k.drained; float vin = Mathf.Max(0.01f, k.veilIn), drain = k.drainAlpha;
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * k.boardGemSize * k.haloScale, Fx.Hdr(duskC, 0), FxMat.Silhouette(2.6f, true), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.rt.localScale = Vector3.one * (1 + 0.18f * (1 - Ease.OutCubic(v)));
                it.img.color = Fx.Hdr(duskC, 0.95f * v);
            }, 0, true)));
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * k.boardGemSize, new Color(dr.r, dr.g, dr.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin * 1.5f);
                it.img.color = new Color(dr.r, dr.g, dr.b, drain * Ease.OutQuad(v));
            }, 0, true)));
        }

        /// <summary>
        /// The hero's painted -fx plate added over the visible boss panel at the hit, masked to the panel so it never
        /// spills onto the board, its dark hole laid over the moon. Does nothing when the hero has no -fx plate.
        /// </summary>
        public static void Plate(CineShot s, BanTuning k, Vector2 sky)
        {
            var art = s.art; if (art == null || art.fx == null) return;
            var go = new GameObject("BanPlateMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var rt = (RectTransform)go.transform; rt.SetParent(s.S.Layer(FxLayer.Impact), false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = k.panelCentre; rt.sizeDelta = k.panelSize;
            var mi = go.GetComponent<Image>(); mi.raycastTarget = false;
            go.GetComponent<Mask>().showMaskGraphic = false;
            s.Own(go);

            var pg = new GameObject("BanPlate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var prt = (RectTransform)pg.transform; prt.SetParent(rt, false);
            var r = art.fx.rect;
            prt.sizeDelta = new Vector2(k.plateWidth, k.plateWidth * r.height / Mathf.Max(1, r.width));
            prt.pivot = k.plateHole;   // the slam scales around the hole, which sits on the moon
            var home = sky - k.panelCentre;
            prt.anchoredPosition = home;
            var img = pg.GetComponent<Image>(); img.sprite = art.fx; img.material = FxMat.Add(1.3f); img.color = Fx.Hdr(Color.white, 0); img.raycastTarget = false;

            float peak = k.plateAlpha, from = k.plateFrom; var w = k.heldFade;
            s.Own(s.S.Group(FxLayer.Impact, Vector2.zero, 9f, (it, p) =>
            {
                if (prt == null) return;
                float since = s.SinceImpact;
                float slam = Ease.OutCubic(Ease.Win(since, 0, 0.22f));
                prt.localScale = Vector3.one * Mathf.Lerp(from, 1f, slam);
                prt.anchoredPosition = home + new Vector2(0, 30 * Ease.OutQuad(Ease.Win(since, 0, 0.4f)));
                float a = peak * Ease.Win(since, 0, 0.03f) * (1 - 0.5f * Ease.Win(since, 0.12f, 0.3f)) * (1 - s.Win(w.x, w.y));
                img.color = Fx.Hdr(Color.white, a);
            }, 0, true));
        }
    }
}
