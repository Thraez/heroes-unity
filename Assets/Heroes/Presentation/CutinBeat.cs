using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>
    /// The character beat that opens a painted-art cutscene: the hero's eyes close-up (the -cutin plate, landscape 3:2)
    /// snaps in on a slanted band with thin focus lines and an eye glint, holds, and snaps out. It began as a port of
    /// fin_aCut in heroes.html; the times are in CutinBeatTuning now and shorter than there, so the hero in the band has
    /// longer to act. In full mode the director stretches them across the 0.9 s lead-in, and the real-time lifetimes
    /// follow through CineShot.Real. The hero band starts at shotStart, just before the eyes leave. The motes over the eyes
    /// are the band's own particle drift (<see cref="HeroBand.Drift"/>), which runs on over the hero.
    /// Sizes that the HTML gives in phone px (about 390 wide) are scaled by <see cref="K"/> to the 1080 wide play area.
    /// </summary>
    public static class CutinBeat
    {
        const float K = 1080f / 390f;
                static readonly Vector2 Size = new Vector2(1080, 2400);

        /// <summary>Per-hero look and landmarks. eye is the point framed on the band, eyes get a glint (fractions of the plate, y from the top).</summary>
        public sealed class Look
        {
            public Color col, hot, deep;
            public Vector2 eye; public Vector2[] eyes;
        }

        static Look Make(string col, string hot, string deep, Vector2 eye, params Vector2[] eyes) => new Look
        {
            col = HeroesPalette.Hex(col), hot = HeroesPalette.Hex(hot), deep = HeroesPalette.Hex(deep),
            eye = eye, eyes = eyes,
        };

        // Moving an eye up or down moves the rows a phone keeps of the plate: AppSizeTests then says what to do (docs/app-size.md).
        static readonly Dictionary<string, Look> Table = new Dictionary<string, Look>
        {
            // Vessa and Thorne: FIN_ART in heroes.html
            ["vessa-coalheart"] = Make("#ff7a2a", "#ffd27a", "#3a0800", new Vector2(0.51f, 0.22f), new Vector2(0.39f, 0.232f), new Vector2(0.633f, 0.182f)),
            ["thorne-mossback"] = Make("#9be04a", "#eaffd2", "#0e3a08", new Vector2(0.57f, 0.36f), new Vector2(0.407f, 0.33f), new Vector2(0.703f, 0.385f)),
            // the glint sits on the iris; Sola winks, so she has one. Eye positions read off the plates by eye; colours from the Tide, Sun and Dusk palettes
            ["mirel-tidecall"] = Make("#4aa8ff", "#bff0ff", "#10264a", new Vector2(0.57f, 0.4f), new Vector2(0.465f, 0.382f), new Vector2(0.743f, 0.397f)),
            ["sola-brightstep"] = Make("#ffd24a", "#fff6c8", "#4a3410", new Vector2(0.55f, 0.42f), new Vector2(0.44f, 0.432f)),
            ["wren-gloamweaver"] = Make("#b67bff", "#e6ccff", "#241238", new Vector2(0.725f, 0.35f), new Vector2(0.642f, 0.32f), new Vector2(0.798f, 0.374f)),
        };

        /// <summary>The irises of the twelve later heroes, read off their plates. Their colours are the element's own.</summary>
        static readonly Dictionary<string, Vector2[]> Eyes = new Dictionary<string, Vector2[]>
        {
            ["pyra-flint"] = new[] { new Vector2(0.372f, 0.348f), new Vector2(0.54f, 0.428f) },
            ["brann-ashward"] = new[] { new Vector2(0.445f, 0.283f), new Vector2(0.62f, 0.374f) },
            ["tamsin-slowfuse"] = new[] { new Vector2(0.567f, 0.333f), new Vector2(0.702f, 0.397f) },
            ["halda-fathombell"] = new[] { new Vector2(0.33f, 0.387f), new Vector2(0.486f, 0.367f) },
            ["linnea-firstbloom"] = new[] { new Vector2(0.55f, 0.393f), new Vector2(0.717f, 0.342f) },
            ["pell-shoreling"] = new[] { new Vector2(0.296f, 0.288f), new Vector2(0.463f, 0.19f) },
            ["oska-deepfang"] = new[] { new Vector2(0.433f, 0.385f), new Vector2(0.658f, 0.32f) },
            ["moss-tender"] = new[] { new Vector2(0.413f, 0.434f), new Vector2(0.612f, 0.366f) },
            ["lio-briarshot"] = new[] { new Vector2(0.346f, 0.388f), new Vector2(0.457f, 0.317f) },
            ["dawn-kestrel"] = new[] { new Vector2(0.386f, 0.371f), new Vector2(0.66f, 0.367f) },
            ["garro-sunhammer"] = new[] { new Vector2(0.632f, 0.262f), new Vector2(0.79f, 0.34f) },
            ["vey-duskling"] = new[] { new Vector2(0.302f, 0.415f), new Vector2(0.645f, 0.348f) },
            ["ione-duskward"] = new[] { new Vector2(0.544f, 0.379f), new Vector2(0.732f, 0.364f) },
            ["orrin-stonevow"] = new[] { new Vector2(0.444f, 0.298f), new Vector2(0.685f, 0.398f) },
            ["quill-marrow"] = new[] { new Vector2(0.553f, 0.273f), new Vector2(0.681f, 0.223f) },
        };

        /// <summary>The look for a hero: the table entry, or the element palette with the hero's eyes (centred ones for a hero not listed).</summary>
        public static Look LookFor(CineShot s)
        {
            if (Table.TryGetValue(HeroArtLibrary.Slug(s.hero.Name), out var l)) return l;
            if (Eyes.TryGetValue(HeroArtLibrary.Slug(s.hero.Name), out var two)) return new Look { col = s.core, hot = s.glow, deep = s.shadow, eye = (two[0] + two[1]) / 2, eyes = two };
            var u = Tuning<CutinBeatTuning>.I;
            return new Look { col = s.core, hot = s.glow, deep = s.shadow, eye = u.fallbackEye, eyes = new[] { u.fallbackEyeLeft, u.fallbackEyeRight } };
        }

        /// <summary>
        /// The part of a hero's plate the band can show, as shares of its height from the top, for a band this tall with the plate
        /// zoomed this far: the rows above and below are never seen. Same sums as in <see cref="Build"/>. Everything for a hero without their own eyes.
        /// </summary>
        public static Vector2 SeenRows(string slug, float plateTallPerWide, float bandWidth, float bandHeight, float zoom)
        {
            float eye; if (Table.TryGetValue(slug, out var l)) eye = l.eye.y; else if (Eyes.TryGetValue(slug, out var two)) eye = (two[0].y + two[1].y) / 2; else return new Vector2(0, 1);
            float dh = Mathf.Max(bandWidth * plateTallPerWide, bandHeight) * zoom, top = Mathf.Min(-bandHeight / 2, Mathf.Max(bandHeight / 2 - dh, -dh * eye));
            float from = (-bandHeight / 2 - top) / dh; return new Vector2(from, from + bandHeight / dh);
        }

        public static bool Has(CineShot s) => s.art != null && s.art.cutin != null;

        /// <summary>Story time the hero band starts to slide in: after most of the eyes close-up, or at once with no cutin plate.</summary>
        public static float BandStart(CineShot s) => Has(s) ? Tuning<CutinBeatTuning>.I.shotStart : 0.03f;
        /// <summary>Centre of the eyes band, play px.</summary>
        public static Vector2 Centre => new Vector2(Size.x / 2, Size.y * Tuning<CutinBeatTuning>.I.centreY);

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

        /// <summary>Builds the beat for the shot (call only when <see cref="Has"/>). Everything is owned by the shot.</summary>
        public static void Build(CineShot s)
        {
            if (!Has(s)) return;
            var u = Tuning<CutinBeatTuning>.I;
            float Angle = u.angle * Mathf.Rad2Deg;   // the band rises to the right
            var S = s.S; var look = LookFor(s); var sprite = s.art.cutin;
            float W = Size.x, bw = W * u.widthScale, bh = Mathf.Min(Size.y * u.heightOfScreen, W * u.heightOfWidth);
            var centre = Centre;   // 40% down from the top
            float In = u.timeIn, Out = u.timeOut, Snap = u.snap; bool calm = s.Calm;

            // the hero band pushes them out: it enters from the right for the two right-hand slots, so there they leave to the left
            float leave = s.slot <= 2 ? 1 : -1;

            float Ein(float t) => Ease.OutCubic(Mathf.Clamp01((t - In) / Snap));
            float Eout(float t) => Ease.InCubic(Mathf.Clamp01((t - (Out - Snap)) / Snap));

            // black dim behind it
            s.Own(S.Sprite(FxLayer.CineBack, null, S.size / 2, S.size * u.dimScale, new Color(0, 0, 0, 0), null, s.Real(0, u.life), (it, p) =>
                it.img.color = new Color(0, 0, 0, u.dimAlpha * Ein(s.t) * (1 - Eout(s.t))), 0, true));
            // the same few lines along the slant as the hero band has, in the element's own colour
            var ck = Tuning<CutsceneTuning>.I;
            if (!calm) s.Own(Fx.BandLines(FxLayer.CineBack, centre, Angle, bh * 0.5f, ck.bandLineReach, Fx.Hdr(s.core, u.linesAlpha), u.lines, s.Real(In, Out), ck.bandLineLength, ck.bandLineThick, ck.bandLineSlide, ck.bandLineBright));

            var root = s.Own(S.Group(FxLayer.CineMid, centre, s.Real(0, u.life), null, 0, true));
            root.rt.localRotation = Quaternion.Euler(0, 0, Angle);
            var fade = calm ? root.go.AddComponent<CanvasGroup>() : null;   // Reduced motion: it fades in and out where it stands

            Image Add(Transform parent, string name, Sprite sp, Vector2 size, Color col, Material mat)
            {
                var o = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var r = (RectTransform)o.transform; r.SetParent(parent, false); r.sizeDelta = size;
                var im = o.GetComponent<Image>(); im.sprite = sp; im.color = col; im.material = mat; im.raycastTarget = false;
                return im;
            }

            // smear of the band colour while it snaps in
            var smear = Add(root.rt, "Smear", null, new Vector2(bw, bh), Fx.Hdr(look.col, 0), null);

            // the masked band: plate, darkening gradients, glints
            var bandGo = new GameObject("CutinBand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            var band = (RectTransform)bandGo.transform; band.SetParent(root.rt, false); band.sizeDelta = new Vector2(bw, bh);
            bandGo.GetComponent<Image>().raycastTarget = false; bandGo.GetComponent<Mask>().showMaskGraphic = false;

            float iw = sprite.rect.width, ih = sprite.rect.height;
            var plate = Add(band, "Plate", sprite, Vector2.one, Color.white, null);
            var prt = plate.rectTransform; prt.pivot = new Vector2(0, 1);
            Add(band, "Shade", Gradient(), new Vector2(bw, bh), look.deep, null);

            var glints = new List<Image[]>();
            foreach (var _ in look.eyes)
                glints.Add(new[]
                {
                    Add(band, "GlintGlow", FxTex.Get(FxShape.Glow), Vector2.zero, Color.clear, FxMat.Add(u.glowMat)),
                    Add(band, "GlintStar", FxTex.Get(FxShape.Star), Vector2.zero, Color.clear, FxMat.Add(u.starMat)),
                    Add(band, "GlintCore", FxTex.Get(FxShape.Star), Vector2.zero, Color.clear, FxMat.Add(u.coreMat)),
                });

            // frame: 5 px band colour on the long edges with a 1.5 px white line just inside (unmasked)
            float bd = u.edgePx * K, wl = u.linePx * K;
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
                if (calm) { hold = 0; fade.alpha = Mathf.Max(0.002f, ein * (1 - eout)); }
                float shift = calm ? 0 : (1 - ein) * -bw + eout * bw * leave;
                it.rt.anchoredPosition = centre + new Vector2(shift, 0);
                smear.rectTransform.anchoredPosition = new Vector2(-W * u.smearSlide * (1 - ein), 0);
                smear.color = Fx.Hdr(look.col, ein < 1 && !calm ? u.smearAlpha : 0);

                // cover-fit the plate, framed so the eye sits on the band centre where the plate allows
                float k = Mathf.Max(bw / iw, bh / ih) * (u.zoomStart + u.zoomGain * hold), dw = iw * k, dh = ih * k;
                float dx = Mathf.Min(-bw / 2, Mathf.Max(bw / 2 - dw, -dw * look.eye.x)) - u.driftPx * K * hold;
                float dyTop = Mathf.Min(-bh / 2, Mathf.Max(bh / 2 - dh, -dh * look.eye.y));   // y down from the band centre, as in the HTML
                prt.sizeDelta = new Vector2(dw, dh); prt.anchoredPosition = new Vector2(dx, -dyTop);

                float gk = (T - u.glint) / u.glintTime;
                for (int e = 0; e < look.eyes.Length; e++)
                {
                    bool on = gk > 0 && gk < 1;
                    var g = glints[e]; foreach (var im in g) im.enabled = on;
                    if (!on) continue;
                    float a = Mathf.Sin(Mathf.PI * gk), r = W * u.glintMin + W * u.glintGain * a;
                    var at = new Vector2(dx + dw * look.eyes[e].x, -(dyTop + dh * look.eyes[e].y));
                    Place(g[0], at, r * u.glowScale, Fx.Hdr(look.hot, a));
                    Place(g[1], at, r * u.starScale, Fx.Hdr(look.hot, a));
                    Place(g[2], at, r * u.coreScale, Fx.Hdr(Color.white, a));
                }
            };
        }

        static void Place(Image im, Vector2 at, float size, Color c) { im.rectTransform.anchoredPosition = at; im.rectTransform.sizeDelta = Vector2.one * size; im.color = c; }
    }
}
