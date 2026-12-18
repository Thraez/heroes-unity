using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.VFX
{
    /// <summary>Sprite-effect kit (spec section 2): rings, flashes, speed lines, bolts, impact frames, silhouettes.</summary>
    public static partial class Fx
    {
        static readonly System.Random rng = new System.Random(7);
        public static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static Color Hdr(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Expanding ring: radius r0 to r1 (play px) over life, fading. Thin or thick texture; a ring that grows past 250 px always uses the thin one, so a big ring stays a line.</summary>
        public static FxItem Ring(FxLayer layer, Vector2 pos, Color col, float r0, float r1, float life = 0.35f, float intensity = 3f, bool thin = false, float delay = 0, float aspect = 1f)
        {
            if (S == null) return null;
            return S.Sprite(layer, FxTex.Get(thin || r1 > 250 ? FxShape.RingThin : FxShape.Ring), pos, Vector2.one * r0 * 2, col, FxMat.Add(intensity), life, (it, p) =>
            {
                float r = Mathf.Lerp(r0, r1, Ease.OutCubic(p));
                it.rt.sizeDelta = new Vector2(r * 2, r * 2 * aspect);
                it.img.color = Hdr(col, col.a * (1 - Ease.InQuad(p)));
            }, delay);
        }

        // The painted ring's line sits at 0.92 of the half size; the drawn one at 0.82. The painting is scaled so both
        // reach the same radius, and a ring keeps inside whatever the drawn one kept inside.
        const float ArtRingScale = 0.82f / 0.92f;

        /// <summary>
        /// <see cref="Ring"/> with the painted fx-ring (grey, takes the tint) when the file is there; the drawn ring when it
        /// is missing, thin is asked for or the ring grows past 250 px. The painting is thick and bright, so its brightness is capped at <paramref name="artBright"/>.
        /// </summary>
        public static FxItem ArtRing(FxLayer layer, Vector2 pos, Color col, float r0, float r1, float life = 0.35f, float intensity = 3f, bool thin = false, float delay = 0, float artBright = 1.4f)
        {
            if (S == null) return null;
            var sp = FxArt.Pick("fx-ring");
            // a thin ring, or one that grows past 250 px, stays the drawn line: the painting scaled that big is a thick band
            if (sp == null || thin || Mathf.Max(r0, r1) > 250) return Ring(layer, pos, col, r0, r1, life, intensity, thin, delay);
            float spin = Rand(0, 360);
            return S.Sprite(layer, sp, pos, Vector2.one * r0 * 2 * ArtRingScale, Hdr(col, 0), FxMat.Add(Mathf.Min(intensity, artBright)), life, (it, p) =>
            {
                float r = Mathf.Lerp(r0, r1, Ease.OutCubic(p)) * ArtRingScale;
                it.rt.sizeDelta = new Vector2(r * 2, r * 2);
                it.rt.localRotation = Quaternion.Euler(0, 0, spin);
                it.img.color = Hdr(col, col.a * (1 - Ease.InQuad(p)));
            }, delay);
        }

        /// <summary>
        /// A painted impact burst (fx-impact, grey, one of four drawings picked by <paramref name="cell"/>) that swells from
        /// 60 percent and fades. Returns null when the file is missing, so the caller draws its own glow instead.
        /// </summary>
        public static FxItem ArtImpact(FxLayer layer, Vector2 pos, Color col, float size, float life = 0.25f, float intensity = 1.2f, float delay = 0, int cell = -1, float alpha = 1f)
        {
            if (S == null) return null;
            var sp = FxArt.Pick("fx-impact", cell < 0 ? rng.Next(4) : cell);
            if (sp == null) return null;
            float spin = Rand(0, 360);
            return S.Sprite(layer, sp, pos, Vector2.one * size * 0.6f, Hdr(col, 0), FxMat.Add(intensity), life, (it, p) =>
            {
                it.rt.sizeDelta = Vector2.one * size * (0.6f + 0.4f * Ease.OutCubic(p));
                it.rt.localRotation = Quaternion.Euler(0, 0, spin);
                it.img.color = Hdr(col, col.a * alpha * Ease.Bump(p, 0.15f));
            }, delay);
        }

        /// <summary>Soft glow blob that pops in and fades (muzzle flare, hit flash, core light).</summary>
        public static FxItem Glow(FxLayer layer, Vector2 pos, Color col, float size, float life = 0.3f, float intensity = 3f, float delay = 0, float peak = 0.15f)
        {
            if (S == null) return null;
            return S.Sprite(layer, FxTex.Get(FxShape.Glow), pos, Vector2.one * size, col, FxMat.Add(intensity), life, (it, p) =>
            {
                float k = Ease.Bump(p, peak);
                it.rt.sizeDelta = Vector2.one * size * (0.6f + 0.4f * k);
                it.img.color = Hdr(col, col.a * k);
            }, delay);
        }

        /// <summary>Full-screen colour flash, alpha a0 to 0. Respects the flash cap; returns null when capped. Reduced motion leaves
        /// it out, as it does an impact frame.</summary>
        public static FxItem Flash(Color col, float a0 = 0.8f, float life = -1, bool additive = true, bool force = false)
        {
            if (S == null || (!force && S.feel != null && S.feel.reducedMotion) || (!force && !S.FlashOk())) return null;
            if (life < 0) life = S.feel.flashFade;
            return S.Sprite(FxLayer.Screen, null, S.size / 2, S.size * 1.2f, Hdr(col, a0), additive ? FxMat.Add(1.5f) : FxMat.Alpha(), life, (it, p) =>
                it.img.color = Hdr(col, a0 * (1 - p)), 0, true);
        }

        /// <summary>
        /// Speed lines: tapered wedges aimed at <paramref name="focus"/>, from a ring between rIn and rOut, jittered every
        /// two frames (spec: element colour, never thin white lines).
        /// </summary>
        public static FxItem SpeedLines(FxLayer layer, Vector2 focus, Color col, int n = 20, float life = 0.25f, float rIn = 380, float rOut = 1500, float intensity = 2.5f, float delay = 0)
        {
            if (S == null) return null;
            var g = S.Group(layer, focus, life, null, delay);
            var lines = new List<(RectTransform rt, Image img, float ang, float len, float d)>();
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false); rt.pivot = new Vector2(1, 0.5f);
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(FxShape.Wedge); img.material = FxMat.Add(intensity); img.raycastTarget = false;
                lines.Add((rt, img, Rand(0, 360), Rand(260, 700), Rand(rIn, rOut)));
            }
            int frame = 0;
            g.tick = (it, p) =>
            {
                if ((frame++ & 1) == 0)
                    for (int i = 0; i < lines.Count; i++)
                    {
                        var L = lines[i]; float ang = L.ang + Rand(-3, 3), d = L.d * (1 - 0.25f * p) + Rand(-20, 20);
                        var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                        // root at the outside, tip pointing at the focus: the wedge texture has its root at the left
                        L.rt.anchoredPosition = dir * d; L.rt.localRotation = Quaternion.Euler(0, 0, ang + 180);
                        L.rt.sizeDelta = new Vector2(L.len * Rand(0.8f, 1.2f), 18 * Rand(0.6f, 1.3f));
                        L.rt.pivot = new Vector2(0, 0.5f);
                        L.img.color = Hdr(col, col.a * (1 - p) * Rand(0.6f, 1f));
                    }
            };
            return g;
        }

        /// <summary>
        /// Speed lines that belong to a slanted band: a few thin strokes, pointed at both ends, all lying along
        /// <paramref name="angle"/> degrees, half of them above the band and half below it. They slide along the slant (below
        /// the other way) and fade in and out. <paramref name="inner"/> is the distance from the band's middle to its edge, and
        /// <paramref name="reach"/> how far past that edge they lie, nearest and furthest. Real time.
        /// </summary>
        public static FxItem BandLines(FxLayer layer, Vector2 centre, float angle, float inner, Vector2 reach, Color col, int n, float life, Vector2 len, float thick, float slide, float intensity, float delay = 0)
        {
            if (S == null || n <= 0) return null;
            var g = S.Group(layer, centre, life, null, delay, true);
            g.rt.localRotation = Quaternion.Euler(0, 0, angle);
            var lines = new List<(RectTransform rt, Image img, Vector2 at, float a)>();
            int rows = (n + 1) / 2; float span = S.size.x * 0.9f;
            for (int i = 0; i < n; i++)
            {
                int row = i / 2; float side = (i & 1) == 0 ? 1 : -1;
                var go = new GameObject("line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false);
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(FxShape.Glow); img.material = FxMat.Add(intensity); img.raycastTarget = false; img.color = Hdr(col, 0);
                rt.sizeDelta = new Vector2(Rand(len.x, len.y), thick * Rand(0.7f, 1.2f));
                // one line to each slice of the width and of the depth, so they never bunch up
                float x = -span * 0.5f + span * (((row * 2 + (side > 0 ? 0 : 1)) % rows) + Rand(0.2f, 0.8f)) / rows;
                float y = side * (inner + Mathf.Lerp(reach.x, reach.y, (row + Rand(0.1f, 0.9f)) / rows));
                lines.Add((rt, img, new Vector2(x, y), Rand(0.6f, 1f)));
            }
            g.tick = (it, p) =>
            {
                float a = Mathf.Min(1, p / 0.15f) * Mathf.Min(1, (1 - p) / 0.35f);
                foreach (var L in lines)
                {
                    L.rt.anchoredPosition = L.at + new Vector2(Mathf.Sign(L.at.y) * slide * (p - 0.5f), 0);
                    L.img.color = Hdr(col, col.a * L.a * a);
                }
            };
            return g;
        }

        /// <summary>
        /// A glowing projectile from a to b (play px) over <paramref name="time"/>, with a fading-copy trail and an
        /// optional arc height. Calls <paramref name="arrive"/> on contact.
        /// </summary>
        public static FxItem Bolt(FxLayer layer, Vector2 a, Vector2 b, Color col, float time, float size = 90, float arc = 0, Action arrive = null, FxShape head = FxShape.Glow, float intensity = 4f, int trail = 10, float delay = 0, bool easeIn = true, bool real = false)
        {
            if (S == null) return null;
            var g = S.Group(layer, a, time, null, delay, real);
            var parts = new List<Image>();
            for (int i = 0; i <= trail; i++)
            {
                var go = new GameObject("trail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(S.Layer(layer), false); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f);
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(i == 0 ? head : FxShape.Glow); img.material = FxMat.Add(intensity); img.raycastTarget = false; img.color = Hdr(col, 0);
                rt.SetParent(g.rt, true);
                parts.Add(img);
            }
            // a streak from the head back along the path, so a fast bolt reads as one comet rather than spaced dots
            var sgo = new GameObject("streak", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var srt = (RectTransform)sgo.transform; srt.SetParent(g.rt, false); srt.anchorMin = srt.anchorMax = Vector2.zero; srt.pivot = new Vector2(0.5f, 0.5f);
            srt.SetAsFirstSibling();
            var simg = sgo.GetComponent<Image>(); simg.sprite = FxTex.Get(FxShape.Streak); simg.material = FxMat.Add(intensity); simg.raycastTarget = false; simg.color = Hdr(col, 0);
            var hist = new List<Vector2>();
            Vector2 Pos(float t) { float e = easeIn ? Ease.InQuad(t) * 0.6f + t * 0.4f : t; var p = Vector2.Lerp(a, b, e); p.y += arc * 4 * e * (1 - e); return p; }
            g.tick = (it, p) =>
            {
                var at = Pos(p) - a; hist.Insert(0, at); if (hist.Count > trail + 1) hist.RemoveAt(hist.Count - 1);
                for (int i = 0; i < parts.Count; i++)
                {
                    var rt = parts[i].rectTransform;
                    if (i >= hist.Count) { parts[i].color = Hdr(col, 0); continue; }
                    float k = 1 - (float)i / (trail + 1);
                    rt.anchoredPosition = hist[i]; rt.sizeDelta = Vector2.one * size * (i == 0 ? 1.15f : 0.35f + 0.65f * k);
                    parts[i].color = Hdr(i == 0 ? Color.Lerp(col, Color.white, 0.5f) : col, i == 0 ? 1 : 0.7f * k * k);
                }
                var tail = hist[Mathf.Min(hist.Count - 1, 5)];
                var dir = hist[0] - tail; float len = dir.magnitude;
                if (len > 1f)
                {
                    srt.anchoredPosition = (hist[0] + tail) * 0.5f;
                    srt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 180f);   // the streak root (fat end) leads
                    srt.sizeDelta = new Vector2(len + size * 0.6f, size * 0.55f);
                    simg.color = Hdr(col, 0.9f);
                }
            };
            g.done = _ => arrive?.Invoke();
            return g;
        }

        /// <summary>
        /// Clones every visible Image under <paramref name="root"/> into a layer as flat-colour silhouettes, matching
        /// their on-screen place. Used by impact frames (the struck target in white).
        /// </summary>
        public static void Silhouette(RectTransform root, FxLayer layer, Color col, Transform into, float intensity = 1.5f)
        {
            if (S == null || root == null) return;
            var dst = into != null ? into : S.Layer(layer);
            foreach (var src in root.GetComponentsInChildren<Image>(false))
            {
                if (!src.enabled || src.color.a < 0.05f) continue;
                var go = new GameObject("sil", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(dst, false);
                var s = src.rectTransform;
                rt.pivot = s.pivot; rt.sizeDelta = s.rect.size; rt.position = s.position; rt.rotation = s.rotation;
                var ls = s.lossyScale; var ps = dst.lossyScale; rt.localScale = new Vector3(ls.x / ps.x, ls.y / ps.y, 1);
                var img = go.GetComponent<Image>(); img.sprite = src.sprite; img.type = src.type; img.preserveAspect = src.preserveAspect;
                img.material = FxMat.Silhouette(intensity); img.color = col; img.raycastTarget = false;
            }
        }

        /// <summary>
        /// Two-tone impact frame (spec section 2): a fill colour over everything, the targets as silhouettes, and 10 to 16
        /// brush-stroke wedges from the contact point. <paramref name="frames"/> at 60 fps; <paramref name="inverse"/> adds
        /// one white frame with dark silhouettes for finishers. The wedges are short, as the HTML's (a cell or so); <paramref name="kit"/> gives the longer cutscene wedges. Counts against the flash cap; falls back to a local glow.
        /// </summary>
        public static void ImpactFrame(Color fill, Vector2 contact, Color stroke, RectTransform[] targets, int frames = 2, bool inverse = false, float fillAlpha = 0.95f, bool kit = false, bool silhouette = true)
        {
            if (S == null) return;
            // reduced motion: no full-screen frame, only a soft local flash at the contact point, not counted against the cap
            if (S.feel != null && S.feel.reducedMotion)
            {
                Glow(FxLayer.Impact, contact, Color.Lerp(stroke, Color.white, 0.3f), 360, 0.2f, 2f);
                return;
            }
            if (!S.FlashOk()) { Glow(FxLayer.Impact, contact, stroke, 420, 0.12f, 4f); return; }
            // an item made during another script's Update is aged in that same frame, so half a frame more keeps
            // 'frames' rendered frames on screen instead of one fewer
            float life = (frames + 0.5f) / 60f;
            var g = S.Group(FxLayer.Screen, Vector2.zero, life + (inverse ? 1 / 60f : 0), null, 0, true);
            g.rt.anchoredPosition = Vector2.zero; g.rt.pivot = Vector2.zero; g.rt.anchorMin = Vector2.zero; g.rt.anchorMax = Vector2.one; g.rt.offsetMin = g.rt.offsetMax = Vector2.zero;
            var bg = new GameObject("if_fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var brt = (RectTransform)bg.transform; brt.SetParent(g.rt, false); brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = new Vector2(-300, -300); brt.offsetMax = new Vector2(300, 300);
            var bimg = bg.GetComponent<Image>(); bimg.color = Hdr(fill, fillAlpha); bimg.raycastTarget = false;
            var silRoot = new GameObject("if_sil", typeof(RectTransform)).transform; silRoot.SetParent(g.rt, false);
            if (targets != null && silhouette) foreach (var t in targets) Silhouette(t, FxLayer.Screen, Color.white, silRoot, 2.5f);
            int n = 10 + rng.Next(7);
            var strokes = new List<Image>();
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("if_stroke", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(g.rt, false); rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0, 0.5f);
                float ang = i * 360f / n + Rand(-12, 12);
                rt.anchoredPosition = contact + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * Rand(10, 40);
                rt.localRotation = Quaternion.Euler(0, 0, ang);
                rt.sizeDelta = kit ? new Vector2(Rand(190, 580), Rand(18, 26)) : new Vector2(Rand(80, 290), Rand(14, 20));
                var img = go.GetComponent<Image>(); img.sprite = FxTex.Get(FxShape.Wedge); img.material = FxMat.Add(3f); img.color = stroke; img.raycastTarget = false;
                strokes.Add(img);
            }
            if (inverse)
                g.tick = (it, p) =>
                {
                    bool inv = it.age >= life;
                    bimg.color = inv ? Hdr(Color.white, 0.9f) : Hdr(fill, fillAlpha);
                    foreach (var im in silRoot.GetComponentsInChildren<Image>()) im.color = inv ? new Color(0.04f, 0.035f, 0.06f) : Color.white;
                    foreach (var s in strokes) s.color = inv ? new Color(0.04f, 0.035f, 0.06f, 0.9f) : stroke;
                };
        }

        /// <summary>Full-screen dim (alpha a over life with in and out ramps). For cutscenes and megas.</summary>
        public static FxItem Dim(FxLayer layer, Color col, float a, float life, float rampIn = 0.15f, float rampOut = 0.2f, bool real = false)
        {
            if (S == null) return null;
            return S.Sprite(layer, null, S.size / 2, S.size * 1.3f, Hdr(col, 0), FxMat.Alpha(), life, (it, p) =>
            {
                float t = it.age, k = Mathf.Min(rampIn > 0 ? t / rampIn : 1, rampOut > 0 ? (it.life - t) / rampOut : 1);
                it.img.color = Hdr(col, a * Mathf.Clamp01(k));
            }, 0, real);
        }
    }
}
