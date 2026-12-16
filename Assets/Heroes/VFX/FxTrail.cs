using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.VFX
{
    /// <summary>
    /// Where a moving point has been, newest first, with the age of every place. It lets go of places older than
    /// <see cref="tail"/> seconds and of anything more than <see cref="longest"/> px behind.
    /// </summary>
    public sealed class TrailPath
    {
        public float tail = 0.35f, longest = 700;
        const float Step = 6;   // px between kept places; closer ones only move the newest
        readonly List<Vector2> at = new List<Vector2>(); readonly List<float> age = new List<float>();
        /// <summary>Px the point has come since the start; the paint is pinned to this, so it lies still on the path.</summary>
        public float Travelled { get; private set; }
        public float Length { get; private set; }
        public int Count => at.Count;

        /// <summary>Everything gets <paramref name="dt"/> older; then the point is where it is now (null: it has stopped, and the tail runs out). A place that is not a number is left out.</summary>
        public void Advance(Vector2? now, float dt)
        {
            for (int i = 0; i < age.Count; i++) age[i] += dt;
            if (now is Vector2 p && float.IsFinite(p.x) && float.IsFinite(p.y))
            {
                if (at.Count > 0) Travelled += Vector2.Distance(p, at[0]);
                if (at.Count > 1 && Vector2.Distance(p, at[1]) < Step) { at[0] = p; age[0] = 0; }
                else { at.Insert(0, p); age.Insert(0, 0); }
            }
            // the last place is kept until the one before it is too old as well, and slides up to it, so the end runs in smoothly
            while (at.Count > 1 && age[at.Count - 2] >= tail) Drop();
            if (at.Count == 1 && age[0] >= tail) Drop();
            Length = 0;
            for (int i = 1; i < at.Count; i++)
            {
                float d = Vector2.Distance(at[i - 1], at[i]);
                if (i == at.Count - 1 && age[i] > tail) d *= Mathf.InverseLerp(age[i - 1], age[i], tail);
                Length += d;
                if (Length >= longest) { Length = longest; while (at.Count > i + 2) Drop(); break; }
            }
        }

        void Drop() { at.RemoveAt(at.Count - 1); age.RemoveAt(age.Count - 1); }

        /// <summary>The place <paramref name="d"/> px back along the path, on a smooth curve through the kept places.</summary>
        public Vector2 Back(float d)
        {
            if (at.Count == 0) return Vector2.zero;
            for (int i = 1; i < at.Count; i++)
            {
                float seg = Vector2.Distance(at[i - 1], at[i]);
                if (d <= seg || i == at.Count - 1)
                {
                    if (seg < 0.001f) return at[i];
                    float t = Mathf.Clamp01(d / seg); Vector2 b = at[i - 1], c = at[i], a = at[Mathf.Max(0, i - 2)], e = at[Mathf.Min(at.Count - 1, i + 1)];
                    return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * t * t + (3 * b - a - 3 * c + e) * t * t * t);
                }
                d -= seg;
            }
            return at[0];
        }
    }

    /// <summary>How a bending trail looks. Sizes in canvas px, times in seconds.</summary>
    public sealed class TrailLook
    {
        /// <summary>A painted strip from Resources/VFX whose ends match (veil-beam, rime-sleet, dusk-thread, tide-wash). Null or missing: plain colour. Any other painting is laid once over the whole trail, its right end at the head.</summary>
        public string art;
        public Color col = Color.white;
        public float intensity = 1.3f;
        public bool additive = true;
        public float width = 60;             // at the head
        public float end = 0.15f;            // share of the width left at the tail
        public float tail = 0.35f;           // seconds a place stays lit
        public float longest = 700;          // px
        public float tile = 0;               // px one length of the strip covers (0: its own shape at this width)
        public float scroll = 300;           // px a second the paint runs back along the trail; 0 under Reduced motion
        public float soft = 8;               // px the sides fade over
        public int samples = 32;
    }

    /// <summary>A bending strip: places, widths and alphas from head to tail, with the texture running along it. Play px from the corner of the play area.</summary>
    [RequireComponent(typeof(CanvasRenderer))]   // without it the Editor draws nothing and gives no error
    public sealed class FxRibbon : MaskableGraphic
    {
        [NonSerialized] public Vector2[] pos; [NonSerialized] public float[] wid, alpha, along;
        [NonSerialized] public int count; [NonSerialized] public float soft; [NonSerialized] public Texture tex;
        public override Texture mainTexture => tex != null ? tex : base.mainTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (pos == null || count < 2) return;
            for (int i = 0; i < count; i++)
            {
                var t = pos[Mathf.Min(count - 1, i + 1)] - pos[Mathf.Max(0, i - 1)];
                t = t.sqrMagnitude < 1e-6f ? Vector2.right : t.normalized;
                var n = new Vector2(t.y, -t.x);   // head first, so this points to the top of the painting as it flies right
                float h = wid[i] * 0.5f, s = Mathf.Min(soft, h), k = h > 0 ? s / (2 * h) : 0;
                Color c = color; c.a *= Mathf.Clamp01(alpha[i]); var e = c; e.a = 0;
                vh.AddVert(pos[i] - n * h, e, new Vector2(along[i], 0)); vh.AddVert(pos[i] - n * (h - s), c, new Vector2(along[i], k));
                vh.AddVert(pos[i] + n * (h - s), c, new Vector2(along[i], 1 - k)); vh.AddVert(pos[i] + n * h, e, new Vector2(along[i], 1));
            }
            for (int i = 0; i < count - 1; i++)
                for (int j = i * 4; j < i * 4 + 3; j++) { vh.AddTriangle(j, j + 4, j + 5); vh.AddTriangle(j, j + 5, j + 1); }
        }

        /// <summary>
        /// Lays the strip on a path: full width behind a round nose, narrowing to the tail and fading over its last part. The
        /// places crowd towards the head, where the nose needs them.
        /// </summary>
        public void Lay(TrailPath path, TrailLook k, float run, bool tiles)
        {
            int n = pos.Length; float len = path.Length, w = k.width * Mathf.Clamp01(len / Mathf.Max(1, k.width));
            if (len < 2 || w < 1) { count = 0; SetVerticesDirty(); return; }
            float tile = k.tile > 0 ? k.tile : tex != null ? k.width * tex.width / Mathf.Max(1, tex.height) : 1, nose = Mathf.Max(1, w * 0.5f);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1), d = len * f * Mathf.Lerp(f, 1, 0.25f), q = d / len, c = 1 - Mathf.Clamp01(d / nose);
                pos[i] = path.Back(d);
                wid[i] = w * Mathf.Lerp(1, k.end, q) * Mathf.Sqrt(Mathf.Max(0, 1 - c * c));
                alpha[i] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1, q));
                along[i] = tiles ? (path.Travelled - d + run) / tile : 1 - q;
            }
            count = n; SetVerticesDirty();
        }
    }

    public static partial class Fx
    {
        /// <summary>
        /// A trail that bends: a ribbon behind <paramref name="point"/> (px of the layer, asked every frame) with a painted
        /// strip running along it. It is the drawn partner of <see cref="Follow"/>, which leaves particles behind the same kind
        /// of point; use both on one point for a bolt that sheds sparks. The point is followed for <paramref name="life"/>
        /// seconds, then the tail runs in. Hit-stop and pause hold it (<paramref name="real"/>: only pause does). Reduced motion stops the paint from running; holding the point still is up to the caller.
        /// </summary>
        public static FxItem Trail(FxLayer layer, Func<Vector2> point, TrailLook look, float life, float delay = 0, bool real = false)
        {
            if (S == null || point == null) return null;
            var it = S.Group(layer, Vector2.zero, life + look.tail, null, delay, real);
            it.go.name = "trail"; it.rt.pivot = Vector2.zero; it.rt.anchoredPosition = Vector2.zero; it.rt.sizeDelta = S.size;   // the whole play area, so nothing culls it
            var r = it.go.AddComponent<FxRibbon>(); int n = Mathf.Max(4, look.samples);
            r.raycastTarget = false; r.pos = new Vector2[n]; r.wid = new float[n]; r.alpha = new float[n]; r.along = new float[n]; r.soft = look.soft;
            r.tex = FxArt.Usable(look.art) ? FxArt.Tex(look.art) : null;
            r.material = look.additive ? FxMat.Add(look.intensity) : FxMat.Alpha(look.intensity); r.color = look.col;
            bool tiles = r.tex != null && r.tex.wrapModeU == TextureWrapMode.Repeat, still = S.feel != null && S.feel.reducedMotion;
            var path = new TrailPath { tail = look.tail, longest = look.longest }; float last = 0; it.data = path;
            it.tick = (x, _) =>
            {
                float dt = x.age - last; last = x.age;
                if (dt <= 0 && path.Count > 0) return;   // hit-stop or pause: the whole ribbon stands
                path.Advance(x.age <= life ? point() : (Vector2?)null, dt);
                r.Lay(path, look, still ? 0 : x.age * look.scroll, tiles);
            };
            return it;
        }
    }
}
