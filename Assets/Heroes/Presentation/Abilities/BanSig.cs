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
    /// The moth art and the thin-lined rings are drawn once in code here (no asset).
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

        static Sprite mothSprite; static Vector4 mothKey;

        /// <summary>
        /// The moth drawn once in code (no asset): four rounded wings, the upper pair <see cref="BanTuning.upperWing"/>
        /// times the lower, shading from <see cref="BanTuning.wingInner"/> by the body to <see cref="BanTuning.wingOuter"/>
        /// at the tips and rims, and a dark body down the middle. Points up (+y). The wings span 96% of the sprite width.
        /// Built again only when the tuning colours change.
        /// </summary>
        public static Sprite MothSprite(BanTuning k)
        {
            var key = new Vector4(k.wingInner.r + k.wingInner.g * 3 + k.wingInner.b * 7, k.wingOuter.r + k.wingOuter.g * 3 + k.wingOuter.b * 7,
                k.mothBody.r + k.mothBody.g * 3 + k.mothBody.b * 7, k.upperWing);
            if (mothSprite != null && key == mothKey) return mothSprite;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "ban_moth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            float up = Mathf.Max(0.5f, k.upperWing);
            // upper wing: centre, half axes and tilt (tips raised); the lower wing is the same shape 1 / upperWing the size
            Vector2 uc = new Vector2(0.5f, 0.2f), ur = new Vector2(0.46f, 0.4f); float ua = 28 * Mathf.Deg2Rad;
            Vector2 lr = ur / up, lc = new Vector2(0.34f, -0.2f - lr.y * 0.75f); float la = -32 * Mathf.Deg2Rad;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, ax = Mathf.Abs(u);
                    float du = Ell(ax, v, uc, ur, ua), dl = Ell(ax, v, lc, lr, la);
                    float wa = Mathf.Max(Mathf.Clamp01((1 - du) / 0.07f), Mathf.Clamp01((1 - dl) / 0.09f));
                    float d = Mathf.Min(du, dl);
                    // lighter by the body, darker out to the tips, and a darker rim so each wing reads on its own
                    float g = Mathf.Clamp01(Mathf.Max((ax - 0.06f) / 0.85f, Mathf.SmoothStep(0.72f, 1f, d)));
                    var col = Color.Lerp(k.wingInner, k.wingOuter, g);
                    // the body: a slim dark ellipse and a round head
                    float bd = Mathf.Sqrt(u * u / (0.085f * 0.085f) + (v + 0.04f) * (v + 0.04f) / (0.5f * 0.5f));
                    float hd = Mathf.Sqrt(u * u + (v - 0.5f) * (v - 0.5f)) / 0.1f;
                    float ba = Mathf.Max(Mathf.Clamp01((1 - bd) / 0.25f), Mathf.Clamp01((1 - hd) / 0.25f));
                    col = Color.Lerp(col, k.mothBody, ba);
                    col.a = Mathf.Max(wa, ba);
                    px[y * N + x] = col;
                }
            tex.SetPixels(px); tex.Apply(false, true);
            mothSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            mothSprite.name = "ban_moth"; mothKey = key;
            return mothSprite;
        }

        // distance of (x, y) from an ellipse's centre in units of its half axes, the ellipse turned by ang
        static float Ell(float x, float y, Vector2 c, Vector2 r, float ang)
        {
            float dx = x - c.x, dy = y - c.y, cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
            float rx = dx * cs + dy * sn, ry = -dx * sn + dy * cs;
            return Mathf.Sqrt(rx * rx / (r.x * r.x) + ry * ry / (r.y * r.y));
        }

        static readonly System.Collections.Generic.Dictionary<int, Sprite> rings = new System.Collections.Generic.Dictionary<int, Sprite>();

        /// <summary>Sprite size for a ring of <paramref name="diameter"/> (middle of the line) and line <paramref name="width"/>.</summary>
        public static float RingBox(float diameter, float width) => diameter + width + 8;

        /// <summary>
        /// A ring with a line exactly <paramref name="width"/> canvas pixels wide when the sprite is drawn at
        /// <see cref="RingBox"/>, which the shared ring textures cannot give at small sizes. Cached per size.
        /// </summary>
        public static Sprite RingSprite(float diameter, float width)
        {
            int key = Mathf.RoundToInt(diameter) * 1000 + Mathf.RoundToInt(width * 10);
            if (rings.TryGetValue(key, out var sp) && sp != null) return sp;
            const int N = 256;
            float box = RingBox(diameter, width), mid = diameter / box, half = width / box, soft = 1.2f / box;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "ban_ring", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2 - 1, v = (y + 0.5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01((half - Mathf.Abs(r - mid)) / soft + 0.5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            sp = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = "ban_ring"; rings[key] = sp;
            return sp;
        }

        /// <summary>
        /// One moth from <paramref name="from"/> to <paramref name="to"/> on a bent path, leaving at <paramref name="launch"/>
        /// timeline seconds after the hit and arriving <paramref name="travel"/> later, with a soft violet glow under it and
        /// a trail of fading ghosts. A perching moth stays at the end with slow wing beats; any other fades out on arrival.
        /// <paramref name="arrive"/> runs once on the frame it lands. The wings are drawn in their own colours (alpha blend),
        /// so the moth reads violet and dark rather than as added white light.
        /// </summary>
        public static void Moth(CineShot s, BanTuning k, Vector2 from, Vector2 to, float bend, float launch, float travel, Vector2 size, bool perch, Action arrive, float alpha = 1f)
        {
            var mid = (from + to) / 2; var dir = to - from;
            var side = dir.sqrMagnitude > 1 ? new Vector2(-dir.y, dir.x).normalized : Vector2.up;
            var ctrl = mid + side * bend;
            var tex = MothSprite(k);
            float flap = k.flap;
            // trail ghosts first, so the moth itself draws over them
            for (int g = Mathf.Max(0, k.trail); g >= 1; g--)
            {
                float lag = 0.016f * g, ga = k.trailAlpha * alpha * (1 - (g - 1f) / Mathf.Max(1, k.trail));
                var gs = size * (1 - 0.12f * g);
                s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, gs, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
                {
                    float since = s.SinceImpact;
                    float u = Ease.Win(since, launch + lag, launch + lag + travel);
                    bool on = since >= launch + lag && u < 1;
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.img.color = new Color(1, 1, 1, on ? ga : 0);
                }, 0, true)));
            }
            bool landed = false;
            var moth = s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, tex, from, size, new Color(1, 1, 1, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float since = s.SinceImpact;
                if (since < launch) { it.img.color = new Color(1, 1, 1, 0); return; }
                float u = Ease.Win(since, launch, launch + travel);
                if (u < 1)
                {
                    Place(it, from, ctrl, to, Ease.OutCubic(u));
                    it.rt.sizeDelta = size;
                    it.rt.localScale = new Vector3(0.35f + 0.65f * Mathf.Abs(Mathf.Sin(since * flap * Mathf.PI)), 1, 1);
                    it.img.color = new Color(1, 1, 1, alpha * Mathf.Min(1, u * 6 + 0.3f));
                    return;
                }
                if (!landed) { landed = true; arrive?.Invoke(); }
                if (perch)
                {
                    it.rt.anchoredPosition = to;
                    it.rt.localRotation = Quaternion.Euler(0, 0, -18);
                    it.rt.sizeDelta = k.perchSize;
                    it.rt.localScale = new Vector3(0.6f + 0.4f * Mathf.Abs(Mathf.Sin(since * flap * 0.3f * Mathf.PI)), 1, 1);
                    it.img.color = new Color(1, 1, 1, alpha);
                }
                else
                {
                    float f = 1 - Ease.Win(since, launch + travel, launch + travel + 0.06f);
                    it.rt.localScale = Vector3.one * (1 + 0.5f * (1 - f));
                    it.img.color = new Color(1, 1, 1, alpha * f);
                }
            }, 0, true)));
            if (moth == null) return;
            // the glow follows the moth: made after it so it ticks after it (no lag), then moved under it in draw order
            float gsz = k.mothGlowSize * size.x / Mathf.Max(1, k.mothSize.x), glowA = k.mothGlowAlpha; var glowC = k.mothGlow;
            var glow = s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Glow), from, Vector2.one * gsz, Fx.Hdr(glowC, 0), FxMat.Add(1f), 9f, (it, p) =>
            {
                if (moth.go == null) { it.img.color = Fx.Hdr(glowC, 0); return; }
                it.rt.anchoredPosition = moth.rt.anchoredPosition;
                float sc = moth.rt.sizeDelta.x / Mathf.Max(1, size.x);
                it.rt.sizeDelta = Vector2.one * gsz * sc;
                it.img.color = Fx.Hdr(glowC, glowA * moth.img.color.a);
            }, 0, true)));
            if (glow != null && glow.rt != null) glow.rt.SetSiblingIndex(moth.rt.GetSiblingIndex());
        }

        /// <summary>
        /// The veil on one banned gem, settling from <paramref name="at"/> timeline seconds after the hit. Back to front: a
        /// soft violet halo 1.2 times the gem, a 6 px violet outline the shape of the gem, a copy of the gem itself (so the
        /// outline sits behind it and only shows round its edge), and the drained violet tint over the gem so it reads dead.
        /// </summary>
        public static void Veil(CineShot s, BanTuning k, int j, int c, int sg, float at)
        {
            var cell = HeroesFx.Cell(j);
            var sp = BoardLook.Gem(c, sg); var face = Color.white;
            if (sp == null) { sp = FxTex.Get(FxShape.Gem); face = HeroesPalette.Core(c); }   // the board tints the plain shape when there is no gem art
            var dr = k.drained; float vin = Mathf.Max(0.01f, k.veilIn), drain = k.drainAlpha, gem = k.boardGemSize;
            var halo = k.haloColour; float haloA = k.haloAlpha; var line = k.veilOutline;
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem * k.haloScale, new Color(halo.r, halo.g, halo.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.rt.localScale = Vector3.one * (1 + 0.12f * (1 - Ease.OutCubic(v)));
                it.img.color = new Color(halo.r, halo.g, halo.b, haloA * v);
            }, 0, true)));
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem * k.outlineScale, new Color(line.r, line.g, line.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.img.color = new Color(line.r, line.g, line.b, v);
            }, 0, true)));
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem, new Color(face.r, face.g, face.b, 0), FxMat.Alpha(), 9f, (it, p) =>
            {
                float v = Ease.Win(s.SinceImpact, at, at + vin);
                it.img.color = new Color(face.r, face.g, face.b, v);
            }, 0, true)));
            s.Own(Held(s, k, s.S.Sprite(FxLayer.Impact, sp, cell, Vector2.one * gem, new Color(dr.r, dr.g, dr.b, 0), FxMat.Silhouette(1f), 9f, (it, p) =>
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
