using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The character beat that opens a painted-art cutscene: the hero's eyes close-up (the -cutin plate, landscape 3:2)
    /// snaps in on a slanted band with thin focus lines, motes drifting up and an eye glint, holds, and snaps out. Port of
    /// fin_aCut in heroes.html on the FAST timeline (FIN_TB.fast: cin 0 to 0.3, snap 0.04, glint 0.17); in full mode the
    /// director stretches that timeline across the 0.9 s lead-in, and the real-time lifetimes follow through CineShot.Real. The shared 2.5D band
    /// starts at <see cref="ShotStart"/> (0.27), so the two overlap for a moment like the HTML shot.
    /// Sizes that the HTML gives in phone px (about 390 wide) are scaled by <see cref="K"/> to the 1080 wide play area.
    /// </summary>
    public static class CutinBeat
    {
        public const float In = 0f, Out = 0.3f, Snap = 0.04f, Glint = 0.17f, ShotStart = 0.27f;
        const float K = 1080f / 390f;
        const float Angle = 0.13f * Mathf.Rad2Deg;   // the band rises to the right
        static readonly Vector2 Size = new Vector2(1080, 2400);

        /// <summary>Per-hero look and landmarks. eye is the point framed on the band, eyes get a glint (fractions of the plate, y from the top).</summary>
        public sealed class Look
        {
            public Color col, hot, deep; public Color[] motes;
            public Vector2 eye; public Vector2[] eyes;
        }

        static Look Make(string col, string hot, string deep, string m0, string m1, string m2, Vector2 eye, params Vector2[] eyes) => new Look
        {
            col = HeroesPalette.Hex(col), hot = HeroesPalette.Hex(hot), deep = HeroesPalette.Hex(deep),
            motes = new[] { HeroesPalette.Hex(m0), HeroesPalette.Hex(m1), HeroesPalette.Hex(m2) }, eye = eye, eyes = eyes,
        };

        static readonly Dictionary<string, Look> Table = new Dictionary<string, Look>
        {
            // Vessa and Thorne: FIN_ART in heroes.html
            ["vessa-coalheart"] = Make("#ff7a2a", "#ffd27a", "#3a0800", "#ffb060", "#ff7a2a", "#fff4d6", new Vector2(0.51f, 0.22f), new Vector2(0.39f, 0.23f), new Vector2(0.63f, 0.19f)),
            ["thorne-mossback"] = Make("#9be04a", "#eaffd2", "#0e3a08", "#b8ff7a", "#8fd35a", "#eaffd2", new Vector2(0.57f, 0.36f), new Vector2(0.44f, 0.34f), new Vector2(0.7f, 0.38f)),
            // eye positions read off the plates by eye; colours from the Tide, Sun and Dusk palettes
            ["mirel-tidecall"] = Make("#4aa8ff", "#bff0ff", "#10264a", "#bff0ff", "#4aa8ff", "#ffffff", new Vector2(0.57f, 0.4f), new Vector2(0.42f, 0.36f), new Vector2(0.73f, 0.42f)),
            ["sola-brightstep"] = Make("#ffd24a", "#fff6c8", "#4a3410", "#fff6c8", "#ffd24a", "#ffffff", new Vector2(0.55f, 0.42f), new Vector2(0.48f, 0.45f), new Vector2(0.71f, 0.33f)),
            ["wren-gloamweaver"] = Make("#b67bff", "#e6ccff", "#241238", "#e6ccff", "#b67bff", "#ffffff", new Vector2(0.55f, 0.37f), new Vector2(0.45f, 0.355f), new Vector2(0.64f, 0.38f)),
        };

        /// <summary>The look for a hero: the table entry, or the element palette with centred eyes.</summary>
        public static Look LookFor(CineShot s)
        {
            if (Table.TryGetValue(HeroArtLibrary.Slug(s.hero.Name), out var l)) return l;
            return new Look { col = s.core, hot = s.glow, deep = s.shadow, motes = new[] { s.glow, s.core, Color.white }, eye = new Vector2(0.5f, 0.4f), eyes = new[] { new Vector2(0.38f, 0.4f), new Vector2(0.62f, 0.4f) } };
        }

        public static bool Has(CineShot s) => s.art != null && s.art.cutin != null;

        /// <summary>How much later than the timeline start the shared band begins: 0 with no cutin plate.</summary>
        public static float Lead(CineShot s) => Has(s) ? ShotStart - 0.03f : 0f;

        static Sprite gradient;
        static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "cutin_grad" };
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f, d = Mathf.Min(v, 1 - v);            // 0 at an edge, 0.5 in the middle
                float a = 0.8f * Mathf.Clamp01(1 - d / 0.25f);          // 0.8 at the edge fading to 0 by a quarter in
                tex.SetPixel(0, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 1f);
            return gradient;
        }

        static float Rnd(int i) { float v = Mathf.Sin(i * 12.9898f) * 43758.5453f; return v - Mathf.Floor(v); }

        /// <summary>Builds the beat for the shot (call only when <see cref="Has"/>). Everything is owned by the shot.</summary>
        public static void Build(CineShot s)
        {
            if (!Has(s)) return;
            var S = s.S; var look = LookFor(s); var sprite = s.art.cutin;
            float W = Size.x, bw = W * 1.7f, bh = Mathf.Min(Size.y * 0.3f, W * 0.62f);
            var centre = new Vector2(W / 2, Size.y * 0.6f);   // 40% down from the top

            float Ein(float t) => Ease.OutCubic(Mathf.Clamp01((t - In) / Snap));
            float Eout(float t) => Ease.InCubic(Mathf.Clamp01((t - (Out - Snap)) / Snap));

            // black dim behind it
            s.Own(S.Sprite(FxLayer.CineBack, null, S.size / 2, S.size * 1.3f, new Color(0, 0, 0, 0), null, s.Real(0, 0.4f), (it, p) =>
                it.img.color = new Color(0, 0, 0, 0.5f * Ein(s.t) * (1 - Eout(s.t))), 0, true));
            // thin focus lines on the eyes, pulsing with the beat
            s.Own(Fx.SpeedLines(FxLayer.CineBack, centre, Fx.Hdr(look.hot, 0.35f), 22, s.Real(In, Out), 300, 1300, 2f));

            var root = s.Own(S.Group(FxLayer.CineMid, centre, s.Real(0, 0.4f), null, 0, true));
            root.rt.localRotation = Quaternion.Euler(0, 0, Angle);

            Image Add(Transform parent, string name, Sprite sp, Vector2 size, Color col, Material mat)
            {
                var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)o.transform; r.SetParent(parent, false); r.sizeDelta = size;
                var im = o.GetComponent<Image>(); im.sprite = sp; im.color = col; im.material = mat; im.raycastTarget = false;
                return im;
            }

            // smear of the band colour while it snaps in
            var smear = Add(root.rt, "Smear", null, new Vector2(bw, bh), Fx.Hdr(look.col, 0), null);

            // the masked band: plate, darkening gradients, motes, glints
            var bandGo = new GameObject("CutinBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var band = (RectTransform)bandGo.transform; band.SetParent(root.rt, false); band.sizeDelta = new Vector2(bw, bh);
            bandGo.GetComponent<Image>().raycastTarget = false; bandGo.GetComponent<Mask>().showMaskGraphic = false;

            float iw = sprite.rect.width, ih = sprite.rect.height;
            var plate = Add(band, "Plate", sprite, Vector2.one, Color.white, null);
            var prt = plate.rectTransform; prt.pivot = new Vector2(0, 1);
            Add(band, "Shade", Gradient(), new Vector2(bw, bh), look.deep, null);

            const int Motes = 18;
            var motes = new Image[Motes];
            for (int i = 0; i < Motes; i++) motes[i] = Add(band, "Mote", FxTex.Get(FxShape.Glow), Vector2.zero, Color.clear, FxMat.Add(1.5f));
            var glints = new List<Image[]>();
            foreach (var _ in look.eyes)
                glints.Add(new[]
                {
                    Add(band, "GlintGlow", FxTex.Get(FxShape.Glow), Vector2.zero, Color.clear, FxMat.Add(2f)),
                    Add(band, "GlintStar", FxTex.Get(FxShape.Star), Vector2.zero, Color.clear, FxMat.Add(2.5f)),
                    Add(band, "GlintCore", FxTex.Get(FxShape.Star), Vector2.zero, Color.clear, FxMat.Add(3f)),
                });

            // frame: 5 px band colour on the long edges with a 1.5 px white line just inside (unmasked)
            float bd = 5 * K, wl = 1.5f * K;
            var strips = new[]
            {
                Add(root.rt, "EdgeT", null, new Vector2(bw, bd), look.col, null), Add(root.rt, "EdgeB", null, new Vector2(bw, bd), look.col, null),
                Add(root.rt, "LineT", null, new Vector2(bw, wl), Color.white, null), Add(root.rt, "LineB", null, new Vector2(bw, wl), Color.white, null),
            };
            strips[0].rectTransform.anchoredPosition = new Vector2(0, bh / 2); strips[1].rectTransform.anchoredPosition = new Vector2(0, -bh / 2);
            strips[2].rectTransform.anchoredPosition = new Vector2(0, bh / 2 - bd - wl / 2); strips[3].rectTransform.anchoredPosition = new Vector2(0, -bh / 2 + bd + wl / 2);

            root.tick = (it, p) =>
            {
                float T = s.t, ein = Ein(T), eout = Eout(T);
                float hold = Mathf.Clamp01((T - In - Snap) / (Out - In - 2 * Snap));
                float shift = (1 - ein) * -bw + eout * bw;
                it.rt.anchoredPosition = centre + new Vector2(shift, 0);
                smear.rectTransform.anchoredPosition = new Vector2(-W * 0.5f * (1 - ein), 0);
                smear.color = Fx.Hdr(look.col, ein < 1 ? 0.35f : 0);

                // cover-fit the plate, framed so the eye sits on the band centre where the plate allows
                float k = Mathf.Max(bw / iw, bh / ih) * (1.04f + 0.07f * hold), dw = iw * k, dh = ih * k;
                float dx = Mathf.Min(-bw / 2, Mathf.Max(bw / 2 - dw, -dw * look.eye.x)) - 6 * K * hold;
                float dyTop = Mathf.Min(-bh / 2, Mathf.Max(bh / 2 - dh, -dh * look.eye.y));   // y down from the band centre, as in the HTML
                prt.sizeDelta = new Vector2(dw, dh); prt.anchoredPosition = new Vector2(dx, -dyTop);

                for (int i = 0; i < Motes; i++)
                {
                    float life = (T * (0.35f + 0.3f * Rnd(i + 950)) + Rnd(i + 960)) % 1f;
                    float x = (Rnd(i + 970) - 0.5f) * W * 1.3f + Mathf.Sin(T * 2 + i) * 8 * K, y = -bh / 2 + life * bh, r = (2 + 4 * Rnd(i + 980)) * K;
                    motes[i].rectTransform.anchoredPosition = new Vector2(x, y); motes[i].rectTransform.sizeDelta = Vector2.one * r * 4;
                    motes[i].color = Fx.Hdr(look.motes[i % 3], 0.8f * Mathf.Sin(Mathf.PI * life));
                }

                float gk = (T - Glint) / 0.16f;
                for (int e = 0; e < look.eyes.Length; e++)
                {
                    bool on = gk > 0 && gk < 1;
                    var g = glints[e]; foreach (var im in g) im.enabled = on;
                    if (!on) continue;
                    float a = Mathf.Sin(Mathf.PI * gk), r = W * 0.05f + W * 0.09f * a;
                    var at = new Vector2(dx + dw * look.eyes[e].x, -(dyTop + dh * look.eyes[e].y));
                    Place(g[0], at, r * 1.4f, Fx.Hdr(look.hot, a));
                    Place(g[1], at, r * 2f, Fx.Hdr(look.hot, a));
                    Place(g[2], at, r * 0.9f, Fx.Hdr(Color.white, a));
                }
            };
        }

        static void Place(Image im, Vector2 at, float size, Color c) { im.rectTransform.anchoredPosition = at; im.rectTransform.sizeDelta = Vector2.one * size; im.color = c; }
    }
}
