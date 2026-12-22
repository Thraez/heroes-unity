using System;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.VFX
{
    /// <summary>
    /// A moving picture: a grid of frames, read row by row from the top left, with its own speed. The list is in
    /// <see cref="FxArt"/>; the sheets come from Tools/flipbooks.
    /// </summary>
    public sealed class FlipSheet
    {
        public readonly int cols, rows, frames, peak;
        public readonly float fps;
        public readonly bool loop;
        /// <summary>It has a top and a bottom (a flame, a splash), so it should not be turned at random.</summary>
        public readonly bool stands;
        /// <summary>A one-shot whose last frames are weak (they hang, or go square) fades from this frame on and is gone at <see cref="gone"/>. Both 0: it plays to its end at full strength.</summary>
        public readonly int fade, gone;

        public FlipSheet(int cols, int rows, int frames, float fps, bool loop, int peak, bool stands = false, int fade = 0, int gone = 0)
        {
            this.cols = cols; this.rows = rows; this.frames = frames; this.fps = fps; this.loop = loop; this.peak = peak; this.stands = stands; this.fade = fade; this.gone = gone;
        }

        /// <summary>How many of the frames are shown.</summary>
        public int End => gone > 0 ? Mathf.Min(gone, frames) : frames;

        /// <summary>Seconds it takes once through.</summary>
        public float Length => End / fps;

        /// <summary>Strength of a one-shot at <paramref name="frame"/> (a running count, not a whole frame).</summary>
        public float Strength(float frame) => gone <= 0 ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(fade, End, frame));

        /// <summary>
        /// The frame that shows after <paramref name="age"/> seconds, the one it is turning into, and how far it has turned
        /// (0 to 1). A loop runs into its first frame again; a one-shot stays on its last. <paramref name="still"/> (Reduced
        /// motion) is always the peak frame.
        /// </summary>
        public void At(float age, float rate, bool still, out int now, out int next, out float mix)
        {
            if (still) { now = next = peak; mix = 0; return; }
            float f = Mathf.Max(0, age) * rate; int whole = Mathf.FloorToInt(f);
            if (loop) { now = whole % frames; next = (now + 1) % frames; mix = f - whole; return; }
            now = Mathf.Min(whole, frames - 1); next = Mathf.Min(now + 1, frames - 1); mix = now == next ? 0 : f - whole;
        }

        /// <summary>Where a frame lies in the sheet, 0 to 1 with y up.</summary>
        public Rect Uv(int frame) => new Rect(frame % cols / (float)cols, 1 - (frame / cols + 1) / (float)rows, 1f / cols, 1f / rows);

        /// <summary>
        /// How strongly the two frames are drawn. Light adds up, so it crosses over straight. A cut-out must not turn
        /// see-through half way, so there both frames are whole in the middle.
        /// </summary>
        public static void Weights(float mix, bool additive, out float now, out float next)
        {
            now = additive ? 1 - mix : Mathf.Min(1, 2 - 2 * mix);
            next = additive ? mix : Mathf.Min(1, 2 * mix);
        }
    }

    /// <summary>One flipbook on the canvas: the frame and the one it turns into, drawn as two quads of one mesh, so it is one draw call and needs nothing new from the shader.</summary>
    [RequireComponent(typeof(CanvasRenderer))]   // without it the Editor draws nothing and gives no error
    public sealed class FlipGraphic : MaskableGraphic
    {
        Texture tex; FlipSheet sheet; bool additive;
        /// <summary>Frames a second; the sheet's own until changed.</summary>
        public float Rate { get; set; }
        /// <summary>Reduced motion: it stays on the peak frame.</summary>
        public bool Still { get; private set; }
        public int Now { get; private set; }
        /// <summary>The part of the cell that is drawn, 0 to 1 with y up. Set it to cut a picture off at an edge it must not cross.</summary>
        public Rect Window { get => window; set { window = value; SetVerticesDirty(); } }
        Rect window = new Rect(0, 0, 1, 1);
        public int Next { get; private set; }
        public float Mix { get; private set; }
        public override Texture mainTexture => tex != null ? tex : base.mainTexture;

        public void Set(Texture t, FlipSheet s, bool add, bool still)
        {
            tex = t; sheet = s; additive = add; Still = still; Rate = s.fps; raycastTarget = false;
            Show(0); SetMaterialDirty();
        }

        /// <summary>Shows the sheet as it is <paramref name="age"/> seconds in.</summary>
        public void Show(float age)
        {
            sheet.At(age, Rate, Still, out int a, out int b, out float m);
            if (a == Now && b == Next && m == Mix) return;
            Now = a; Next = b; Mix = m; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sheet == null) return;
            FlipSheet.Weights(Mix, additive, out float a, out float b);
            Quad(vh, Now, a);
            if (Next != Now && b > 0) Quad(vh, Next, b);
        }

        void Quad(VertexHelper vh, int frame, float strength)
        {
            var r = GetPixelAdjustedRect(); var uv = sheet.Uv(frame);
            if (window.width < 1 || window.height < 1)
            {
                r = new Rect(r.x + r.width * window.x, r.y + r.height * window.y, r.width * window.width, r.height * window.height);
                uv = new Rect(uv.x + uv.width * window.x, uv.y + uv.height * window.y, uv.width * window.width, uv.height * window.height);
            }
            Color c = color; c.a *= strength; int i = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMin), c, new Vector2(uv.xMin, uv.yMin));
            vh.AddVert(new Vector3(r.xMin, r.yMax), c, new Vector2(uv.xMin, uv.yMax));
            vh.AddVert(new Vector3(r.xMax, r.yMax), c, new Vector2(uv.xMax, uv.yMax));
            vh.AddVert(new Vector3(r.xMax, r.yMin), c, new Vector2(uv.xMax, uv.yMin));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }

    public static partial class Fx
    {
        /// <summary>
        /// Plays one flipbook (FxArt.Flips) as a single picture, its middle at <paramref name="pos"/> and
        /// <paramref name="width"/> px wide. A one-shot plays once over <paramref name="life"/> seconds (0: its own length); a
        /// loop runs at its own speed for that long and eases in and out. <paramref name="turn"/> is in degrees. A null tint
        /// is white, which is right for every sheet but the grey ones (<see cref="FxArt.Tintable"/>): give those a colour.
        /// <para>It is an ordinary effect item, so hit-stop, slow motion and pause hold it (<paramref name="real"/>: only
        /// pause does). Reduced motion shows the peak frame, which fades in and out. With Fast effects give it a shorter life,
        /// as for any other effect. <paramref name="tick"/> can move, scale (it.rt) or recolour it (the graphic) every frame;
        /// it.age and the 0 to 1 progress say where it is. Null when the file is missing, so the caller draws its still picture.</para>
        /// </summary>
        public static FxItem Flip(FxLayer layer, string name, Vector2 pos, float width, float life = 0, Color? tint = null, float turn = 0, float intensity = 1.2f, float delay = 0, bool real = false, Action<FxItem, FlipGraphic, float> tick = null)
        {
            var sheet = FxArt.Flip(name);
            if (S == null || sheet == null || !FxArt.Usable(name)) return null;
            if (life <= 0) life = sheet.Length;
            bool add = FxArt.Additive(name), still = S.feel != null && S.feel.reducedMotion;
            var it = S.Group(layer, pos, life, null, delay, real);
            it.go.name = name;
            it.rt.sizeDelta = new Vector2(width, width / FxArt.Aspect(name)); it.rt.localRotation = Quaternion.Euler(0, 0, turn);
            var g = it.go.AddComponent<FlipGraphic>();
            g.material = add ? FxMat.Add(intensity) : FxMat.Alpha(intensity);
            g.Set(FxArt.Tex(name), sheet, add, still);
            if (!sheet.loop) g.Rate = sheet.End / life;
            var col = tint ?? Color.white; it.col = col; it.data = g;
            void Lay(float p)
            {
                g.Show(it.age);
                g.color = Hdr(col, col.a * FlipStrength(sheet.loop, still, it.age, life) * (sheet.loop || still ? 1 : sheet.Strength(it.age * g.Rate)));
                tick?.Invoke(it, g, p);
            }
            Lay(0);
            it.tick = (_, p) => Lay(p);
            return it;
        }

        /// <summary>Alpha of a flipbook over its life: whole for a one-shot, which ends by itself; eased in and out for a loop; a slower fade for the still frame.</summary>
        public static float FlipStrength(bool loop, bool still, float age, float life)
        {
            if (!loop && !still) return 1;
            float a = Mathf.Min(0.08f, life * 0.2f), b = still ? life * 0.6f : Mathf.Min(0.2f, life * 0.4f);
            return Mathf.Clamp01(age / Mathf.Max(0.001f, a)) * Mathf.Clamp01((life - age) / Mathf.Max(0.001f, b));
        }
    }
}
