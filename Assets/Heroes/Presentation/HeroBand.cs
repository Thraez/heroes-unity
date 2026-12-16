using System;
using System.Collections.Generic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace Heroes.Presentation
{
    /// <summary>Where the figure in the band is this frame, on top of its place from HeroBandTuning.</summary>
    public struct BandPose
    {
        /// <summary>Canvas pixels from its place.</summary>
        public Vector2 move;
        /// <summary>Degrees, positive tips the head to the left. It turns about the hips.</summary>
        public float lean;
        /// <summary>Extra size, 1 for none.</summary>
        public float scale;
        public static BandPose Rest => new BandPose { scale = 1 };
    }

    /// <summary>
    /// What one hero does in the cutscene band: its particles and how its figure moves. This class is the default every hero
    /// gets (its element's motes over both pictures, a trail off the prop, and a hand-off from the prop to the hero in the
    /// row, where the attack leaves). To give a hero its own, subclass it anywhere in Presentation, return the hero's slug,
    /// and override the parts that differ; the class is found by reflection, like <see cref="AbilityFx"/>.
    /// <code>
    /// public sealed class VessaBand : HeroBand
    /// {
    ///     public override string Slug => "vessa-coalheart";
    ///     public override void HandOff(CineShot s) { }          // the storyboard starts its attack at s.Launch itself
    ///     public override void Tick(CineShot s)
    ///     {
    ///         base.Tick(s);                                     // keeps the drift and the prop trail
    ///         if (s.At(0.30f, "pull")) s.Gather(FxLayer.CineMid, "kiln", coals, 320, 0.56f);
    ///     }
    /// }
    /// </code>
    /// Emit through the shot (s.Emit, s.Trail, s.Gather, s.EmitAt): those apply the Fast effects and Reduced motion counts.
    /// </summary>
    public class HeroBand
    {
        /// <summary>The hero this is for, as in HeroBandTuning.</summary>
        public virtual string Slug => "";
        /// <summary>Once, when the band has been built and before the storyboard's own Begin.</summary>
        public virtual void Begin(CineShot s) { }

        /// <summary>Every frame of the shot.</summary>
        public virtual void Tick(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I;
            // Fast effects has no drift over the eyes: it starts with the band
            if (s.At(s.Fast ? CutinBeat.BandStart(s) : 0f, "band.drift")) Drift(s);
            if (s.At(k.trailTimes.x, "band.trail")) PropTrail(s);
            if (s.At(k.handTimes.x, "band.hand")) HandOff(s);
        }

        /// <summary>The motes that run on from the eyes over the band, so the two pictures read as one shot.</summary>
        public virtual void Drift(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I;
            s.Drift(Recipe(HeroBandTuning.Of(k.drift, s.c)), k.driftEnd);
        }

        /// <summary>A thin trail that comes off the hero's prop (trailProp, else the first) while the power builds.</summary>
        public virtual void PropTrail(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I;
            s.Trail(s.PropLayer, () => s.Prop(s.look != null ? s.look.trailProp : null), Recipe(HeroBandTuning.Of(k.trail, s.c)), k.trailTimes.y);
        }

        /// <summary>The power leaves the prop and lands on the hero in the row, where the older storyboards start their attack.
        /// Override it with nothing when the storyboard starts at <see cref="CineShot.Launch"/> itself.</summary>
        public virtual void HandOff(CineShot s)
        {
            var k = Tuning<HeroBandTuning>.I;
            Vector2 from = s.Prop(s.look != null ? s.look.launchInBand : null), to = s.Card;
            if (s.Calm)
            {
                // Reduced motion: the path shows as a line that brightens, nothing flies
                var d = to - from; float a = k.handTimes.x, b = k.handTimes.y + 0.1f;
                var line = s.Own(s.S.Sprite(FxLayer.CineFront, FxTex.Get(FxShape.Streak), (from + to) / 2, new Vector2(d.magnitude, k.handLine), Fx.Hdr(s.glow, 0), FxMat.Add(1.5f), s.Real(a, b), (it, p) =>
                    it.img.color = Fx.Hdr(s.glow, Ease.Bump(p, 0.6f)), 0, true));
                line.rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                return;
            }
            var side = Vector2.Perpendicular((to - from).normalized) * k.handBow;
            var r = Recipe(HeroBandTuning.Of(k.trail, s.c)); r.rate = k.handPerSecond; r.start = k.handAtStart; r.radius = 14;
            s.Trail(FxLayer.CineFront, () =>
            {
                float u = Ease.InQuad(s.Win(k.handTimes.x, k.handTimes.y)); var mid = (from + to) / 2 + side;
                return Vector2.Lerp(Vector2.Lerp(from, mid, u), Vector2.Lerp(mid, to, u), u);
            }, r, k.handTimes.y);
        }

        /// <summary>How the figure stands this frame. Not asked under Reduced motion (the figure stands still).</summary>
        public virtual BandPose Pose(CineShot s) => LeanAndThrow(s);

        /// <summary>The default motion: it sinks and leans back while the power builds, then throws its weight forward (a caster
        /// with painted poses stays coiled here and throws it in the row). The
        /// amounts are the hero's own in HeroBandTuning.</summary>
        public static BandPose LeanAndThrow(CineShot s)
        {
            var l = s.look; if (l == null) return BandPose.Rest;
            float back = Ease.InOutSine(s.Win(0.27f, 0.5f)), go = s.posed ? 0 : Ease.OutBack(s.Win(0.55f, 0.62f), 2f), held = back * (1 - go);
            float side = s.figureRight ? 1 : -1;   // forward is toward the middle of the screen
            return new BandPose
            {
                move = new Vector2(0, 5 * Mathf.Sin(s.clock * 3f) - l.crouch * held) + l.lunge * go,
                lean = side * (l.leanForward * go - l.leanBack * held),
                scale = 1,
            };
        }

        /// <summary>A particle recipe from a tuning entry.</summary>
        public static FxBurst Recipe(HeroBandTuning.Motes m)
        {
            return new FxBurst
            {
                count = Mathf.RoundToInt(m.perSecond), rate = m.perSecond, start = m.atStart, lifeMin = m.life.x, lifeMax = m.life.y, sizeMin = m.size.x, sizeMax = m.size.y,
                speedMin = m.speed.x, speedMax = m.speed.y, angle = m.angle, arc = m.arc, noise = m.wobble, spin = m.spin, upright = m.upright, shape = FxShape.Glow,
                intensity = m.bright, fadeIn = 0.15f, radius = 10,
            }.Cols(m.tint, m.tint).Art(m.art, m.bright);
        }

        // ------------------------------------------------------------------ registry

        static Dictionary<string, Type> registry;

        /// <summary>The band for a hero slug: its own class, or the default.</summary>
        public static HeroBand Make(string slug)
        {
            if (registry == null)
            {
                registry = new Dictionary<string, Type>();
                foreach (var t in typeof(HeroBand).Assembly.GetTypes())
                {
                    if (t.IsAbstract || t == typeof(HeroBand) || !typeof(HeroBand).IsAssignableFrom(t)) continue;
                    try { registry[((HeroBand)Activator.CreateInstance(t)).Slug] = t; } catch (Exception e) { Debug.LogException(e); }
                }
            }
            return slug != null && registry.TryGetValue(slug, out var own) ? (HeroBand)Activator.CreateInstance(own) : new HeroBand();
        }
    }

    /// <summary>
    /// A cut-out picture on a grid, so cloth and hair at its edges sway while the feet, the face and the props stay put. The
    /// lean and the hop are on the transform, not in the grid, so a point on the picture is still found through it.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LivingFigure : MaskableGraphic
    {
        public const int Cols = 8, Rows = 12;
        [NonSerialized] public Sprite sprite;
        /// <summary>Points that hold still, as shares of the picture from the top left.</summary>
        [NonSerialized] public Vector2[] pins = new Vector2[0];
        [NonSerialized] public float sway, time, fadeBottom;
        /// <summary>Share of the width that fades out at each side, for a plate whose paint runs to its edge.</summary>
        [NonSerialized] public float fadeSides;
        /// <summary>Share of the height at the bottom that is not drawn at all (the part of a figure in the row the ledge hides); fadeBottom starts above it.</summary>
        [NonSerialized] public float cutBottom;
        /// <summary>Draws a trimmed picture where an Image draws it, inside its empty border, so a copy over a figure in the row has that figure's
        /// size. Off, the painted part fills the whole box: the pictures in the band are placed by eye that way.</summary>
        [NonSerialized] public bool keepBorder;
        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

        /// <summary>0..1 how much a point sways: 0 in the middle, at the feet and near a pin, 1 at the far edges.</summary>
        public static float Weight(Vector2 at, Vector2[] pins)
        {
            float w = Mathf.Pow(Mathf.Abs(at.x * 2 - 1), 1.5f) * Mathf.SmoothStep(0, 1, (1 - at.y - 0.04f) / 0.26f);
            if (pins != null)
                foreach (var p in pins)
                {
                    var d = at - p; d.y *= 1.5f;   // pictures are 2 by 3
                    w *= Mathf.SmoothStep(0, 1, (d.magnitude - 0.1f) / 0.16f);
                }
            return w;
        }

        /// <summary>The part of a picture's box that is painted, as shares (left, bottom, right, top); a tight import trims the rest away.</summary>
        public static Vector4 Painted(Sprite s)
        {
            var pad = DataUtility.GetPadding(s); var px = s.rect.size;
            return new Vector4(pad.x / px.x, pad.y / px.y, 1 - pad.z / px.x, 1 - pad.w / px.y);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null) return;
            var o = DataUtility.GetOuterUV(sprite); var r = rectTransform.rect; var full = keepBorder ? Painted(sprite) : new Vector4(0, 0, 1, 1);
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Cols; x++)
                {
                    float fx = (float)x / Cols, fy = Mathf.Lerp(cutBottom, 1, (float)y / Rows), ux = fx, uy = fy;
                    if (keepBorder)
                    {
                        // the grid covers the painted part only, from the cut up
                        fx = Mathf.Lerp(full.x, full.z, fx); fy = Mathf.Lerp(Mathf.Clamp(cutBottom, full.y, full.w), full.w, (float)y / Rows);
                        ux = Mathf.InverseLerp(full.x, full.z, fx); uy = Mathf.InverseLerp(full.y, full.w, fy);
                    }
                    var pos = new Vector2(Mathf.Lerp(r.xMin, r.xMax, fx), Mathf.Lerp(r.yMin, r.yMax, fy));
                    if (sway > 0)
                    {
                        float a = sway * Weight(new Vector2(fx, 1 - fy), pins), ph = time + fy * 3.5f + fx * 1.2f;
                        pos += new Vector2(Mathf.Sin(ph), 0.4f * Mathf.Cos(ph * 0.8f)) * a;
                    }
                    Color c = color; if (fadeBottom > 0) c.a *= Mathf.Clamp01((fy - cutBottom) / fadeBottom);
                    if (fadeSides > 0) c.a *= Mathf.SmoothStep(0, 1, Mathf.Min(fx, 1 - fx) / fadeSides);
                    vh.AddVert(pos, c, new Vector4(Mathf.Lerp(o.x, o.z, ux), Mathf.Lerp(o.y, o.w, uy), 0, 0));
                }
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    int i = y * (Cols + 1) + x;
                    vh.AddTriangle(i, i + Cols + 1, i + Cols + 2); vh.AddTriangle(i, i + Cols + 2, i + 1);
                }
        }
    }
}
