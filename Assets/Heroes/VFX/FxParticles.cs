using UnityEngine;

namespace Heroes.VFX
{
    /// <summary>
    /// A particle recipe, all in canvas px and seconds. Build one with a preset (<see cref="Fx.Sparks"/> and friends)
    /// and adjust fields, then <see cref="Fx.Emit"/> it. Systems are code-built Shuriken, simulated in the layer's local
    /// space with hierarchy scaling, so they shake and zoom with the game and sizes read as canvas pixels.
    /// </summary>
    public sealed class FxBurst
    {
        public int count = 20;
        public float lifeMin = 0.4f, lifeMax = 0.8f;
        public float speedMin = 200, speedMax = 600;
        public float sizeMin = 10, sizeMax = 24;
        public float radius = 6;                 // spawn circle radius
        public float arc = 360, angle = 0;       // emit arc (degrees) and its centre direction (0 = right, 90 = up)
        public float gravity = 0;                // px/s^2 downward (negative rises)
        public float drag = 0;                   // grows with the square of the speed in px/s: from about 0.01 a particle stands still within a frame. To slow one down, use settle
        public float settle = 0;                 // > 0: flies out and comes to rest. Loses speed evenly, so it gets about speed / settle px far (4: 1000 px/s goes 250 px). Reduced motion sends half
        public float spin = 0;                   // degrees/s random spin range
        public float intensity = 2f;             // HDR boost: above 1 blooms
        public bool additive = true;
        public FxShape shape = FxShape.Dot;
        public bool stretch = false; public float stretchScale = 0.06f;   // velocity stretched sparks
        public Color core = Color.white, glow = Color.white, end = new Color(1, 1, 1, 0);
        public bool shrink = true;               // size goes to 0 over life
        public float sizeGrow = 1f;              // end size multiplier when not shrinking (smoke)
        public float inward = 0;                 // > 0: particles start on a ring of this radius and fly to the centre
        public float orbit = 0;                  // degrees/s swirl around the centre
        public float noise = 0;                  // px wobble
        public float rate = 0;                   // > 0: continuous emission per second instead of one burst
        public float duration = 0;               // continuous emission length (0 with rate: forever)
        public float speed = 1f;                 // simulation speed multiplier
        public int sortOffset = 1;               // added to the layer order
        public bool trail = false;               // with Follow: the emitter moves and the particles already out stay where they were (false: they ride along)
        public Vector2 box;                      // above zero: spawn anywhere in a box of this size instead of a circle; particles leave along angle and arc
        public float boxAngle = 0;               // degrees the box is turned (a slanted cutscene band)
        public bool real = false;                // ignores hit-stop and slow-mo; still stands still while the game is paused
        public int start = 0;                    // with rate: this many at once on the first frame, so a drift does not begin empty
        public float fadeIn = 0;                 // share of the life (0 to 0.5) a particle takes to appear
        public bool upright = false;             // no random turn at birth (drops, flames)
        public string art;                       // painted sheet name (FxArt, 4 x 1 cells, random start frame); null or missing: the shape
        public int artCell = -1;                 // 0 and up: every particle shows this cell of the sheet; -1: a random cell each

        public float carry = 0;                  // trail only: share of the moving point's speed new particles leave with, along its way (0: they stand where they are dropped)
        public float swirl = 0;                  // trail only: px the place they leave from swings to either side of the path, so the trail swirls
        public string flip;                      // flipbook name (FxArt.Flip): every particle plays it, once over its life or round and round when it loops

        public FxBurst Clone() => (FxBurst)MemberwiseClone();
        public FxBurst Count(int n) { count = n; return this; }
        /// <summary>Lets the particles fly out and come to rest about speed / <paramref name="k"/> px away, in place of the recipe's drag.</summary>
        public FxBurst Settle(float k) { settle = k; drag = 0; return this; }
        /// <summary>
        /// Switches this recipe to a painted sheet when the file is there and the piece is not a weak one; otherwise leaves
        /// it alone, so the drawn shape and its colours stay as the fallback. A painted piece is drawn on its own blend
        /// (FxArt.Additive) at <paramref name="bright"/>, white unless it is a grey piece that takes the tint, with sizes
        /// times <paramref name="sizeMul"/> (a painting has empty space round it that a drawn shape does not).
        /// Use square-celled sheets: a particle is a square, so a tall or wide cell would be squashed.
        /// </summary>
        public FxBurst Art(string name, float bright = 1.2f, float sizeMul = 1f, int cell = -1)
        {
            if (!FxArt.Usable(name)) return this;
            art = name; artCell = cell; additive = FxArt.Additive(name); intensity = bright; shape = FxShape.Dot; stretch = false;
            sizeMin *= sizeMul; sizeMax *= sizeMul;
            if (!FxArt.Tintable(name)) { core = glow = Color.white; end = new Color(1, 1, 1, 0); }
            return this;
        }
        /// <summary>
        /// Switches this recipe to a flipbook when the file is there; otherwise leaves it alone, like <see cref="Art"/>. Each
        /// particle plays it once over its own life (a looping one at its own speed, starting anywhere), so set the life to
        /// about <see cref="FlipSheet.Length"/>. Under Reduced motion each shows the peak frame and fades. A particle is a
        /// square, so a wide sheet (flip-water-wave) is refused: draw that one with <see cref="Fx.Flip"/>.
        /// </summary>
        public FxBurst Flip(string name, float bright = 1.2f, float sizeMul = 1f)
        {
            var f = FxArt.Flip(name);
            if (f == null || !FxArt.Usable(name) || Mathf.Abs(FxArt.Aspect(name) - 1) > 0.01f) return this;
            Art(name, bright, sizeMul);
            art = null; flip = name; shrink = false; sizeGrow = 1f; upright = f.stands;
            return this;
        }
        public FxBurst Cols(Color c, Color g) { core = c; glow = g; end = new Color(g.r, g.g, g.b, 0); return this; }
    }

    public static partial class Fx
    {
        static FxStage S => FxStage.I;

        // ------------------------------------------------------------------ presets (spec section 2 kit)

        public static FxBurst Sparks(Color c, Color g) => new FxBurst { count = 40, lifeMin = 0.45f, lifeMax = 0.9f, speedMin = 500, speedMax = 1400, sizeMin = 10, sizeMax = 22, gravity = 900, drag = 0.08f, shape = FxShape.Spark, stretch = true, intensity = 3f }.Cols(c, g);
        public static FxBurst Embers(Color c, Color g) => new FxBurst { count = 30, lifeMin = 0.9f, lifeMax = 1.6f, speedMin = 60, speedMax = 220, sizeMin = 6, sizeMax = 14, gravity = -160, noise = 40, radius = 60, intensity = 2.5f }.Cols(c, g);
        public static FxBurst Shards(Color c, Color g) => new FxBurst { count = 16, lifeMin = 0.5f, lifeMax = 0.9f, speedMin = 400, speedMax = 1000, sizeMin = 18, sizeMax = 40, gravity = 2200, spin = 720, shape = FxShape.Shard, additive = false, intensity = 1.2f, shrink = false }.Cols(c, g);
        public static FxBurst Motes(Color c, Color g) => new FxBurst { count = 30, lifeMin = 0.5f, lifeMax = 0.7f, speedMin = 0, speedMax = 0, sizeMin = 8, sizeMax = 16, inward = 260, orbit = 220, intensity = 3f }.Cols(c, g);
        public static FxBurst Smoke(Color c) => new FxBurst { count = 9, lifeMin = 0.8f, lifeMax = 1.2f, speedMin = 40, speedMax = 140, sizeMin = 90, sizeMax = 170, gravity = -120, drag = 0.05f, spin = 60, shape = FxShape.Smoke, additive = false, intensity = 1f, shrink = false, sizeGrow = 1.8f, core = c, glow = c, end = new Color(c.r, c.g, c.b, 0) };
        public static FxBurst Glints(Color c, Color g) => new FxBurst { count = 8, lifeMin = 0.25f, lifeMax = 0.45f, speedMin = 30, speedMax = 120, sizeMin = 30, sizeMax = 60, shape = FxShape.Star, intensity = 4f }.Cols(c, g);

        // ------------------------------------------------------------------ moving and many-place emitters

        /// <summary>
        /// Moves a system's emitter to <paramref name="point"/> every frame (px of the layer it was emitted in), until it is
        /// gone. With <see cref="FxBurst.trail"/> the particles already out stay in the air behind it; without, they ride
        /// along. The trail works by moving the spawn shape inside a system that stands still, so shake and zoom carry the
        /// trail exactly as they carry every other particle. Returns the same system.
        /// </summary>
        public static ParticleSystem Follow(ParticleSystem ps, System.Func<Vector2> point)
        {
            if (S != null && ps != null && point != null) S.Follow(ps, point);
            return ps;
        }

        /// <summary>
        /// One system, many places: the recipe's count at every point (px of the layer), in one draw call instead of one
        /// system per gem or hero. <paramref name="most"/> caps the total, shared out evenly. With a rate it hops between
        /// the points for the recipe's duration instead. The pull and swirl (inward, orbit) need one centre, so they are off here.
        /// </summary>
        public static ParticleSystem EmitAt(FxLayer layer, System.Collections.Generic.IList<Vector2> points, FxBurst b, int most = 0)
        {
            if (S == null || points == null || points.Count == 0) return null;
            b = b.Clone(); b.inward = 0; b.orbit = 0;
            if (b.rate > 0)
            {
                b.trail = true;
                var places = new System.Collections.Generic.List<Vector2>(points); int next = 0;
                return Follow(Emit(layer, points[0], b), () => places[next++ % places.Count]);
            }
            int per = PerPoint(b.count, points.Count, most, S.feel.particleScale * Fewer(b));
            b.count = per * points.Count;
            var ps = Build(S.Layer(layer), Vector2.zero, b, FxStage.Order(layer) - 1 + b.sortOffset, true, true);
            for (int i = 0; i < points.Count; i++)
                ps.Emit(new ParticleSystem.EmitParams { position = points[i], applyShapeToPosition = true }, per);
            return ps;
        }

        /// <summary>Share of a recipe's particles that are sent: half of those that fly and settle with Reduced motion, else all.</summary>
        static float Fewer(FxBurst b) => b.settle > 0 && S != null && S.feel.reducedMotion ? 0.5f : 1f;

        /// <summary>Particles each point gets: the count times the quality scale, at least 1, cut so the total stays under <paramref name="most"/> (0: no cap) when there is room for one each.</summary>
        public static int PerPoint(int count, int points, int most, float scale)
        {
            int per = Mathf.Max(1, Mathf.RoundToInt(count * scale));
            if (most > 0 && points > 0) per = Mathf.Clamp(most / points, 1, per);
            return per;
        }

        /// <summary>Lowest and highest x and y speed of particles that leave within <paramref name="arc"/> degrees round <paramref name="angle"/> (a box emitter has no outward direction of its own).</summary>
        public static void BoxSpeeds(float speedMin, float speedMax, float angle, float arc, out Vector2 lo, out Vector2 hi)
        {
            lo = Vector2.one * float.MaxValue; hi = Vector2.one * float.MinValue;
            for (int i = 0; i <= 16; i++)
            {
                float a = (angle - arc / 2 + arc * i / 16f) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                lo = Vector2.Min(lo, Vector2.Min(d * speedMin, d * speedMax)); hi = Vector2.Max(hi, Vector2.Max(d * speedMin, d * speedMax));
            }
        }

        // ------------------------------------------------------------------ emit

        /// <summary>Emits a recipe at <paramref name="pos"/> (play px) in a layer. Returns the system (it destroys itself).</summary>
        public static ParticleSystem Emit(FxLayer layer, Vector2 pos, FxBurst b)
        {
            if (S == null) return null;
            return Build(S.Layer(layer), pos, b, FxStage.Order(layer) - 1 + b.sortOffset, true);
        }

        /// <summary>A looping system attached to any RectTransform (boss auras, idle motes). Not destroyed automatically.</summary>
        public static ParticleSystem Attach(RectTransform parent, Vector2 localPos, FxBurst b, int sortingOrder)
        {
            if (b.rate <= 0) b.rate = 20;
            return Build(parent, localPos, b, sortingOrder, false);
        }

        static ParticleSystem Build(RectTransform parent, Vector2 pos, FxBurst b, int order, bool oneShot, bool byHand = false)
        {
            bool box = b.box.x > 0 && b.box.y > 0;
            var go = new GameObject("ps_" + b.shape, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = Vector2.zero;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            float scale = S != null ? S.feel.particleScale * Fewer(b) : 1f;
            int count = byHand ? b.count : Mathf.Max(1, Mathf.RoundToInt(b.count * scale));   // by hand: EmitAt has scaled it

            var m = ps.main;
            m.playOnAwake = false;
            m.loop = !oneShot || (b.rate > 0 && b.duration <= 0);
            m.duration = b.rate > 0 ? Mathf.Max(0.05f, b.duration > 0 ? b.duration : 1f) : 0.1f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(b.lifeMin, b.lifeMax);
            m.startSpeed = b.inward > 0 || box ? new ParticleSystem.MinMaxCurve(0) : new ParticleSystem.MinMaxCurve(b.speedMin, b.speedMax);
            m.startSize = new ParticleSystem.MinMaxCurve(b.sizeMin, b.sizeMax);
            m.startRotation = b.upright ? new ParticleSystem.MinMaxCurve(-0.2f, 0.2f) : new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.startColor = new ParticleSystem.MinMaxGradient(b.core, b.glow);
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.maxParticles = Mathf.Max(count * 2, 64, b.start + Mathf.CeilToInt(b.rate * b.lifeMax * 1.2f));
            m.simulationSpeed = b.speed;
            m.stopAction = oneShot && !(b.rate > 0 && b.duration <= 0) ? ParticleSystemStopAction.Destroy : ParticleSystemStopAction.None;
            if (b.stretch) m.startRotation = 0;

            var em = ps.emission;
            if (b.rate > 0) { em.rateOverTime = b.rate * scale; em.SetBursts(new ParticleSystem.Burst[0]); }
            else if (byHand) { em.rateOverTime = 0; em.SetBursts(new ParticleSystem.Burst[0]); }
            else { em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) }); }

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = Mathf.Max(0.01f, b.inward > 0 ? b.inward : b.radius);
            sh.radiusThickness = b.inward > 0 ? 0 : 1;
            sh.arc = b.arc; sh.arcMode = ParticleSystemShapeMultiModeValue.Random;
            sh.rotation = new Vector3(0, 0, b.angle - b.arc / 2);
            if (box)
            {
                // a box shape throws its particles at the camera, so they get their speed from velocity over life instead
                sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(b.box.x, b.box.y, 0.01f); sh.rotation = new Vector3(0, 0, b.boxAngle);
                BoxSpeeds(b.speedMin, b.speedMax, b.angle, b.arc, out var lo, out var hi);
                var vel = ps.velocityOverLifetime; vel.space = ParticleSystemSimulationSpace.Local;
                vel.x = new ParticleSystem.MinMaxCurve(lo.x, hi.x); vel.y = new ParticleSystem.MinMaxCurve(lo.y, hi.y); vel.z = new ParticleSystem.MinMaxCurve(0, 0);
                vel.enabled = true;   // after the three curves: they must share one mode while the module is on
            }

            else if (b.inward > 0 || b.orbit != 0)
            {
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
                float life = (b.lifeMin + b.lifeMax) / 2;
                vel.radial = new ParticleSystem.MinMaxCurve(b.inward > 0 ? -b.inward / life : 0);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(b.orbit * Mathf.Deg2Rad);
                vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0);
            }
            if (b.gravity != 0)
            {
                var f = ps.forceOverLifetime; f.enabled = true; f.space = ParticleSystemSimulationSpace.Local;
                f.x = new ParticleSystem.MinMaxCurve(0); f.y = new ParticleSystem.MinMaxCurve(-b.gravity); f.z = new ParticleSystem.MinMaxCurve(0);
            }
            if (b.settle > 0)
            {
                // dampen is the share of the speed lost in 1/30 s, whatever the frame rate
                var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = new ParticleSystem.MinMaxCurve(0); lim.dampen = 1 - Mathf.Exp(-b.settle / 30);
            }
            else if (b.drag > 0)
            {
                var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.drag = new ParticleSystem.MinMaxCurve(b.drag * 10); lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = true;
                lim.limit = new ParticleSystem.MinMaxCurve(100000);
            }
            if (b.spin != 0) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-b.spin * Mathf.Deg2Rad, b.spin * Mathf.Deg2Rad); }
            if (b.noise > 0) { var n = ps.noise; n.enabled = true; n.strength = b.noise; n.frequency = 0.01f; n.scrollSpeed = 0.5f; n.damping = false; }

            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            var flip = FxArt.Tex(b.flip) != null ? FxArt.Flip(b.flip) : null;
            bool still = flip != null && S != null && S.feel.reducedMotion;
            float hold = flip != null && !flip.loop && !still ? (flip.gone > 0 ? flip.fade / (float)flip.End : 0.85f) : 0.55f;   // a one-shot flipbook ends by itself, so it keeps its strength longer
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(b.end.r, b.end.g, b.end.b) * 0.5f + Color.white * 0.5f, 1) },
                       b.fadeIn > 0 ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, Mathf.Min(b.fadeIn, 0.5f)), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) }
                                    : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, hold), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(gr);

            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = b.shrink ? new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0)) : new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, b.sizeGrow));

            var artTex = ArtSheet(b, out int cells, out float frame0, out float frame1);
            if (flip != null)
            {
                artTex = FxArt.Tex(b.flip);
                FlipOver(flip, (b.lifeMin + b.lifeMax) / 2, still, out float start0, out float start1, out float run, out int rounds);
                var ts = ps.textureSheetAnimation; ts.enabled = true;
                ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = flip.cols; ts.numTilesY = flip.rows;
                ts.animation = ParticleSystemAnimationType.WholeSheet;
                ts.frameOverTime = run > 0 ? new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, run)) : new ParticleSystem.MinMaxCurve(0f);
                ts.startFrame = new ParticleSystem.MinMaxCurve(start0, start1);
                ts.cycleCount = rounds;
            }
            else if (artTex != null)
            {
                // a painted sheet: one cell per particle (random, or the recipe's fixed one), held for its life (no playback)
                var ts = ps.textureSheetAnimation; ts.enabled = true;
                ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = cells; ts.numTilesY = 1;
                ts.animation = ParticleSystemAnimationType.WholeSheet;
                ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                // from script the start frame is a share of the sheet (0..1), not a frame index (Unity issue tracker)
                ts.startFrame = new ParticleSystem.MinMaxCurve(frame0, frame1);
                ts.cycleCount = 1;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MatFor(b, artTex, flip != null ? b.flip : b.art);
            r.renderMode = b.stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (b.stretch) { r.velocityScale = b.stretchScale; r.lengthScale = 1.5f; }
            r.sortingOrder = order;
            r.alignment = ParticleSystemRenderSpace.View;

            if (S != null) S.Track(ps, b.speed, oneShot, b.real, b.trail, new Vector2(b.carry, b.swirl));
            ps.Play(true);
            if (b.rate > 0 && b.start > 0) ps.Emit(Mathf.Max(1, Mathf.RoundToInt(b.start * scale)));
            return ps;
        }

        /// <summary>
        /// The painted sheet a recipe will draw with, or null when it has no art name or the file is missing (the drawn
        /// shape is used then). <paramref name="cells"/> is the grid width (one row); the start frame range is a share of
        /// the sheet, 0 to 1: the whole row for a random cell, or the middle of one cell when artCell picks it.
        /// </summary>
        public static Texture2D ArtSheet(FxBurst b, out int cells, out float frame0, out float frame1)
        {
            cells = 1; frame0 = frame1 = 0;
            var tex = b != null ? FxArt.Tex(b.art) : null;
            if (tex == null) return null;
            cells = Mathf.Max(1, FxArt.Cells(b.art));
            FrameRange(cells, b.artCell, out frame0, out frame1);
            return tex;
        }

        /// <summary>
        /// How a particle of <paramref name="life"/> seconds runs through a flipbook, all as shares of the sheet (Unity counts
        /// the cells from the top left, as our sheets do): the start frame range, how far it runs in one round, and the
        /// rounds. Once through for a one-shot, whole rounds near its own speed from any frame for a loop, and the peak frame
        /// with no run when <paramref name="still"/>.
        /// </summary>
        public static void FlipOver(FlipSheet f, float life, bool still, out float start0, out float start1, out float run, out int rounds)
        {
            float cells = f.cols * f.rows; rounds = 1; start0 = start1 = 0;
            if (still) { run = 0; start0 = start1 = (f.peak + 0.5f) / cells; return; }
            run = (f.End - 0.01f) / cells;   // just short of the end, where Unity would show the first cell again
            if (!f.loop) return;
            rounds = Mathf.Max(1, Mathf.RoundToInt(life / f.Length));
            if (f.frames == f.cols * f.rows) start1 = 1f - 0.5f / cells;   // with empty cells at the end a late start would run into them
        }

        /// <summary>Start frame range, as a share of a sheet of <paramref name="cells"/> cells, for a random cell (cell below 0) or one fixed cell.</summary>
        public static void FrameRange(int cells, int cell, out float frame0, out float frame1)
        {
            cells = Mathf.Max(1, cells);
            if (cell < 0) { frame0 = 0f; frame1 = 1f - 0.5f / cells; return; }
            frame0 = frame1 = ((cell % cells) + 0.5f) / cells;
        }

        // Particle renderers take the texture from the material, so cache one material per (shape, blend, intensity).
        // Keyed by shape or painted sheet, blend and intensity.
        static readonly System.Collections.Generic.Dictionary<(long, string), Material> psMats = new System.Collections.Generic.Dictionary<(long, string), Material>();
        /// <summary>Drops the particle materials that hold this picture, before it is freed. The next burst makes its own again.</summary>
        public static void DropMaterials(Texture tex)
        {
            foreach (var key in new System.Collections.Generic.List<(long, string)>(psMats.Keys))
            {
                var m = psMats[key]; if (m != null && m.mainTexture != tex) continue;
                psMats.Remove(key); if (m == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m);
            }
        }

        static Material MatFor(FxBurst b, Texture2D artTex, string name)
        {
            long bits = ((long)b.shape << 20) | ((b.additive ? 1L : 0L) << 19) | (long)Mathf.RoundToInt(b.intensity * 8);
            var key = (bits, artTex != null ? name : null);
            if (psMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(b.additive ? FxMat.Add(b.intensity) : FxMat.Alpha(b.intensity)) { name = "ps_" + (artTex != null ? name : b.shape.ToString()) };
            m.mainTexture = artTex != null ? artTex : FxTex.Tex(b.shape);
            psMats[key] = m;
            return m;
        }
    }
}
