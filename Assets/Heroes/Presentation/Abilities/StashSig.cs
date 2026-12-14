using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Stash payoff pieces (part 10), drawn in code so the ability reads with or without painted art.
    /// The quill is a violet feather with a lilac spine and an ink trail. It flies nib first to the boss, where an ink
    /// blot splats with violet stars. Then it dives to the chosen gem and draws a brush stroke circle round it in violet
    /// ink. The gem (the board's own Dusk gem sprite) lifts out of the circle and floats in an arc to a pocket of ink and
    /// stars on Quill's card portrait. It bobs there for as long as the rules hold the stash. When the stash is placed,
    /// it drops into the cell it went to with an ink splash.
    /// Everything after the hit runs on the effect clock (hit-stop and the pause freeze it) and is not owned by the shot,
    /// so it outlives the fast cutscene. The shapes (feather, spine, ink blot and its rim) are made once in code, white
    /// with the shape in alpha like FxTex, and the bodies are alpha blended so they keep the Dusk colour. Additive is
    /// used only for small stars and soft glows at brightness 1.
    /// </summary>
    static class StashSig
    {
        static FxStage S => FxStage.I;
        static Sprite vane, spine, blot, blotRim;

        /// <summary>The quill's feather: a curved vane with barb notches on a shaft, nib at the bottom of the sprite.</summary>
        public static Sprite Vane => vane != null ? vane : vane = Make("stash_quill_vane", 64, 256, VaneAlpha);
        /// <summary>The quill's shaft, a thin tapering line along the same centre line as <see cref="Vane"/>.</summary>
        public static Sprite Spine => spine != null ? spine : spine = Make("stash_quill_spine", 64, 256, SpineAlpha);
        /// <summary>An ink blot: a lobed body with a few satellite drops.</summary>
        public static Sprite Blot => blot != null ? blot : blot = Make("stash_blot", 128, 128, BlotAlpha);
        /// <summary>Only the lit rim of the main <see cref="Blot"/> body, to lay over it.</summary>
        public static Sprite BlotRim => blotRim != null ? blotRim : blotRim = Make("stash_blot_rim", 128, 128, BlotRimAlpha);

        static int Scaled(int n) => S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Puts the quill's two images with the nib tip at <paramref name="tip"/>, the feather running back along -<paramref name="dir"/>.</summary>
        static void PlaceQuill(Image body, Image line, Vector2 tip, Vector2 dir, Vector2 size)
        {
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.down;
            dir.Normalize();
            var centre = tip - dir * size.y * 0.5f;
            var rot = Quaternion.Euler(0, 0, Deg(dir) + 90);
            body.rectTransform.anchoredPosition = centre; body.rectTransform.localRotation = rot; body.rectTransform.sizeDelta = size;
            line.rectTransform.anchoredPosition = centre; line.rectTransform.localRotation = rot; line.rectTransform.sizeDelta = size;
        }

        // ------------------------------------------------------------------ release

        /// <summary>
        /// The quill thrown at the boss: nib first on a bowed path from <paramref name="from"/> to <paramref name="to"/>
        /// over <paramref name="time"/> real seconds (the same as the flick it replaces), with a violet ink trail over a
        /// darker ink underlay and a soft violet glow behind it. Returns the driver; the caller owns it and kills it at the hit.
        /// </summary>
        public static FxItem QuillFlight(Vector2 from, Vector2 to, float time, StashTuning u)
        {
            if (S == null) return null;
            var g = S.Group(FxLayer.Impact, Vector2.zero, time + 0.1f, null, 0, true);
            Anchor(g.rt);
            const int samples = 24;
            var under = NewRibbon(g.rt, FxMat.Alpha(1f), samples, false, 4); under.color = Fx.Hdr(u.inkBody, u.trailUnderAlpha);
            var trail = NewRibbon(g.rt, FxMat.Alpha(1f), samples, false, 3); trail.color = Fx.Hdr(u.violet, u.trailAlpha);
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.quillGlowSize, Fx.Hdr(u.violet, 0), FxMat.Add(1f));
            var body = Part(g.rt, Vane, from, u.quillSize, Fx.Hdr(u.violet, 0), FxMat.Alpha(1f));
            var line = Part(g.rt, Spine, from, u.quillSize, Fx.Hdr(u.lilac, 0), FxMat.Alpha(1f));
            var d = to - from; var side = new Vector2(-d.y, d.x).normalized * u.quillBow;
            Vector2 Pt(float q) => Vector2.Lerp(from, to, q) + side * 4 * q * (1 - q);
            float back = Mathf.Clamp01(u.quillTrailLength / Mathf.Max(1, d.magnitude));
            g.tick = (it, p) =>
            {
                float e = Mathf.Clamp01(it.age / Mathf.Max(0.01f, time));
                float q = Ease.InQuad(e) * 0.5f + e * 0.5f;
                var tip = Pt(q); var dir = Pt(Mathf.Min(1, q + 0.01f)) - Pt(Mathf.Max(0, q - 0.01f));
                float a = Mathf.Clamp01(it.age / 0.05f);
                PlaceQuill(body, line, tip, dir, u.quillSize);
                body.color = Fx.Hdr(u.violet, a); line.color = Fx.Hdr(u.lilac, a);
                glow.rectTransform.anchoredPosition = tip - dir.normalized * u.quillSize.y * 0.35f;
                glow.color = Fx.Hdr(u.violet, u.quillGlowAlpha * a);
                float span = Mathf.Min(q, back);
                FillPath(under, Pt, q, span, u.trailWidth + u.trailUnderExtra);
                FillPath(trail, Pt, q, span, u.trailWidth);
            };
            return g;
        }

        /// <summary>A tapered ribbon along a curve from parameter <paramref name="head"/> back by <paramref name="span"/>.</summary>
        static void FillPath(Ribbon r, System.Func<float, Vector2> pt, float head, float span, float w)
        {
            int n = r.pos.Length;
            if (span <= 0.001f) { r.count = 0; r.SetVerticesDirty(); return; }
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                r.pos[i] = pt(head - span * f);
                r.wid[i] = w * Mathf.Lerp(1, 0.15f, f) * Mathf.Clamp01(f * 6 + 0.35f);
                r.alpha[i] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1, f));
            }
            r.count = n; r.SetVerticesDirty();
        }

        // ------------------------------------------------------------------ the hit

        /// <summary>
        /// The quill's hit on the boss: an ink blot (dark body, violet rim) that pops, holds and fades, and violet stars
        /// thrown out of it. The blot sits under the Numbers layer, so the big number reads on dark ink.
        /// </summary>
        public static void BossSplat(Vector2 at, StashTuning u)
        {
            if (S == null) return;
            Splat(FxLayer.Impact, at, u.splatSize, u.splatLife, u.splatAlpha, u);
            Stars(FxLayer.Impact, at, Scaled(u.splatStars), u.splatStarDist, u.splatStarSize, u.splatStarLife, u);
        }

        /// <summary>An ink blot that pops to size, holds, and fades while it spreads a little.</summary>
        static void Splat(FxLayer layer, Vector2 at, float size, float life, float alpha, StashTuning u)
        {
            float rot = Fx.Rand(0, 360);
            Color ink = u.inkBody, rim = u.violet; float rimA = u.splatRimAlpha;
            System.Action<FxItem, float, float, Color> look = (it, p, peak, col) =>
            {
                float k = Ease.OutBack(Mathf.Clamp01(it.age / 0.08f)) * (1 + 0.12f * p);
                it.rt.sizeDelta = Vector2.one * size * k;
                it.img.color = Fx.Hdr(col, peak * (1 - Ease.InQuad(Mathf.Clamp01((p - 0.45f) / 0.55f))));
            };
            var b = S.Sprite(layer, Blot, at, Vector2.one * size * 0.5f, Fx.Hdr(ink, alpha), FxMat.Alpha(1f), life, (it, p) => look(it, p, alpha, ink));
            b.rt.localRotation = Quaternion.Euler(0, 0, rot);
            var r = S.Sprite(layer, BlotRim, at, Vector2.one * size * 0.5f, Fx.Hdr(rim, rimA), FxMat.Alpha(1f), life, (it, p) => look(it, p, rimA, rim));
            r.rt.localRotation = Quaternion.Euler(0, 0, rot);
        }

        /// <summary>Lilac four point stars thrown out from <paramref name="at"/>, spinning and shrinking.</summary>
        static void Stars(FxLayer layer, Vector2 at, int n, Vector2 dist, Vector2 size, float life, StashTuning u)
        {
            Color lilac = u.lilac, violet = u.violet;
            for (int i = 0; i < n; i++)
            {
                var dir = Dir(360f * i / n + Fx.Rand(-15, 15));
                float go = Fx.Rand(dist.x, dist.y), sz = Fx.Rand(size.x, size.y), spin = Fx.Rand(-240, 240), l = life * Fx.Rand(0.8f, 1.1f);
                S.Sprite(layer, FxTex.Get(FxShape.Star), at, Vector2.zero, Fx.Hdr(lilac, 0), FxMat.Alpha(1f), l, (it, p) =>
                {
                    it.rt.anchoredPosition = at + dir * go * Ease.OutCubic(p);
                    it.rt.localRotation = Quaternion.Euler(0, 0, spin * p);
                    it.rt.sizeDelta = Vector2.one * sz * (p < 0.15f ? p / 0.15f : 1 - 0.6f * Ease.InQuad((p - 0.15f) / 0.85f));
                    it.img.color = Fx.Hdr(Color.Lerp(lilac, violet, p), 1 - Ease.InQuad(Mathf.Clamp01((p - 0.5f) / 0.5f)));
                });
            }
        }

        // ------------------------------------------------------------------ the circle

        /// <summary>
        /// After the hit the quill dives from the boss to the chosen <paramref name="cell"/> and draws a brush circle round
        /// the gem in violet ink over a dark ink underlay, sitting in the gutter between gems. The circle flares when it
        /// closes, the quill flicks away, and when the gem lifts the circle shrinks and rises after it. With no cell the
        /// quill just springs back off the boss and fades.
        /// </summary>
        public static void Circle(Vector2 hit, Vector2? cell, StashTuning u)
        {
            if (S == null) return;
            float dive = u.diveTime, draw = u.drawTime, off = u.quillOffTime;
            float life = cell.HasValue ? u.liftAt + u.liftTime + 0.1f : 0.3f;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life);
            Anchor(g.rt);
            const int samples = 64;
            Ribbon under = null, ring = null;
            if (cell.HasValue)
            {
                under = NewRibbon(g.rt, FxMat.Alpha(1f), samples, false, 3); under.color = Fx.Hdr(u.inkBody, u.circleUnderAlpha);
                ring = NewRibbon(g.rt, FxMat.Alpha(1f), samples, false, 2.5f); ring.color = Fx.Hdr(u.violet, 1);
            }
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), hit, Vector2.one * u.quillGlowSize, Fx.Hdr(u.violet, 0), FxMat.Add(1f));
            var body = Part(g.rt, Vane, hit, u.quillSize, Fx.Hdr(u.violet, 1), FxMat.Alpha(1f));
            var line = Part(g.rt, Spine, hit, u.quillSize, Fx.Hdr(u.lilac, 1), FxMat.Alpha(1f));
            float a0 = u.circleStart, sweep = u.circleSweep, R = u.circleRadius;
            Vector2 lean = Dir(-90 - u.quillLean);   // nib direction while drawing: down, leaning so the feather sits up and right
            Vector2 OnRing(Vector2 c, float deg, float rr) => c + Dir(deg) * rr * (1 + 0.035f * Mathf.Sin(deg * Mathf.Deg2Rad * 3 + 0.7f));
            g.tick = (it, p) =>
            {
                float t = it.age;
                Vector2 tip, dir; float qa = 1;
                if (!cell.HasValue)
                {
                    // spring back off the boss and fade
                    float k = Ease.OutCubic(t / 0.3f);
                    tip = hit + new Vector2(90, 160) * k; dir = Dir(-60 + 200 * k); qa = 1 - k;
                }
                else
                {
                    var c = cell.Value; var start = OnRing(c, a0, R);
                    if (t < dive)
                    {
                        float k = Ease.OutQuad(t / dive);
                        tip = Vector2.Lerp(hit, start, k); dir = Vector2.Lerp(start - hit, lean, k * k);
                    }
                    else if (t < dive + draw + u.flareTime)
                    {
                        float k = Ease.InOutSine((t - dive) / draw);
                        tip = OnRing(c, a0 - sweep * k, R); dir = lean + Dir(t * 900) * 0.08f;
                    }
                    else
                    {
                        float k = Ease.OutCubic((t - dive - draw - u.flareTime) / Mathf.Max(0.01f, off));
                        tip = OnRing(c, a0 - sweep, R) + new Vector2(140, 120) * k; dir = Dir(-90 - u.quillLean + 120 * k); qa = 1 - k;
                    }
                    // the ink: drawn to the quill's angle, flares when it closes, then shrinks up after the lifted gem
                    float drawn = Mathf.Clamp01((t - dive) / draw);
                    float flare = Ease.Bump(Mathf.Clamp01((t - dive - draw) / Mathf.Max(0.01f, u.flareTime + 0.1f)), 0.35f);
                    float lift = Mathf.Clamp01((t - u.liftAt) / Mathf.Max(0.01f, u.liftTime + 0.1f));
                    var cc = c + new Vector2(0, u.liftRise * Ease.OutCubic(lift));
                    float rr = R * Mathf.Lerp(1, 0.55f, Ease.InQuad(lift));
                    float fade = 1 - Ease.InQuad(lift);
                    FillCircle(under, cc, rr, a0, sweep * Ease.InOutSine(drawn), sweep, (u.circleWidth + u.circleUnderExtra) * (1 + 0.3f * flare), OnRing);
                    FillCircle(ring, cc, rr, a0, sweep * Ease.InOutSine(drawn), sweep, u.circleWidth * (1 + 0.3f * flare), OnRing);
                    under.color = Fx.Hdr(u.inkBody, u.circleUnderAlpha * fade);
                    ring.color = Fx.Hdr(Color.Lerp(u.violet, u.lilac, flare * 0.6f), fade);
                }
                PlaceQuill(body, line, tip, dir, u.quillSize);
                body.color = Fx.Hdr(u.violet, qa); line.color = Fx.Hdr(u.lilac, qa);
                glow.rectTransform.anchoredPosition = tip - dir.normalized * u.quillSize.y * 0.35f;
                glow.color = Fx.Hdr(u.violet, u.quillGlowAlpha * qa);
            };
        }

        /// <summary>A brush stroke round <paramref name="c"/>, clockwise from <paramref name="a0"/> for <paramref name="done"/> of <paramref name="total"/> degrees, thick in the middle and thin at both ends.</summary>
        static void FillCircle(Ribbon r, Vector2 c, float rr, float a0, float done, float total, float w, System.Func<Vector2, float, float, Vector2> onRing)
        {
            int n = r.pos.Length;
            if (done < 1) { r.count = 0; r.SetVerticesDirty(); return; }
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float deg = a0 - done * f;
                float s = done * f / Mathf.Max(1, total);   // share of the whole stroke
                r.pos[i] = onRing(c, deg, rr);
                r.wid[i] = w * Mathf.Lerp(0.3f, 1, Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Clamp01(s))));
                r.alpha[i] = 1;
            }
            r.count = n; r.SetVerticesDirty();
        }

        // ------------------------------------------------------------------ the pocket

        /// <summary>The pocket on the board now, if any.</summary>
        static Pocket current;

        /// <summary>True while a stashed gem shows in its pocket by the card.</summary>
        public static bool PocketShowing => current != null && current.Alive;

        /// <summary>
        /// Starts the gem's journey at the hit: it waits in its <paramref name="cell"/> while the circle is drawn, lifts,
        /// floats to the pocket by the card in <paramref name="slot"/> and stays there while the rules hold the stash.
        /// A preview (no rules stash) holds for <c>previewHold</c> seconds and drops back into the same cell.
        /// </summary>
        public static void StartPocket(HeroesFx fx, int slot, int c, int cell, bool preview, Sprite plate)
        {
            if (fx == null || fx.G == null || S == null) return;
            if (current != null) current.Kill();
            current = new Pocket(fx, slot, c, cell, preview, plate);
        }

        sealed class Pocket
        {
            readonly HeroesFx fx; readonly Game game; readonly int slot, c, cell; readonly bool preview; readonly Sprite plate;
            readonly FxItem item; readonly RectTransform pocket;
            readonly Image glow, body, inner, rim, gem, gemGlow; readonly Image[] stars, orbit;
            readonly Vector2[] starAt; readonly float[] starPhase, starSize;
            readonly Ribbon trail;
            readonly int[] seen;
            float dropAt = -1, starAcc; int dropCell = -1; Vector2 dropFrom; float dropRot; bool arrived, moved;
            float dodge;
            public bool Alive => item != null && item.Alive;

            public Pocket(HeroesFx fx, int slot, int c, int cell, bool preview, Sprite plate)
            {
                this.fx = fx; game = fx.G; this.slot = slot; this.c = c; this.cell = cell; this.preview = preview; this.plate = plate;
                var u = Tuning<StashTuning>.I;
                item = S.Group(FxLayer.Impact, Vector2.zero, 1e6f, null, 0, false);
                Anchor(item.rt);
                trail = NewRibbon(item.rt, FxMat.Alpha(1f), 24, false, 3); trail.color = Fx.Hdr(u.violet, u.flyTrailAlpha);
                // the pocket: a group placed at the card, scaled open and shut
                var pg = new GameObject("stash_pocket", typeof(RectTransform));
                pocket = (RectTransform)pg.transform; pocket.SetParent(item.rt, false);
                pocket.anchorMin = pocket.anchorMax = Vector2.zero; pocket.pivot = new Vector2(0.5f, 0.5f); pocket.sizeDelta = Vector2.zero;
                pocket.anchoredPosition = Home(u); pocket.localScale = Vector3.zero;
                glow = Part(pocket, FxTex.Get(FxShape.Glow), Vector2.zero, Vector2.one * u.pocketGlowSize, Fx.Hdr(u.violet, u.pocketGlowAlpha), FxMat.Add(1f));
                body = Part(pocket, Blot, Vector2.zero, u.pocketSize, Fx.Hdr(u.inkBody, u.pocketAlpha), FxMat.Alpha(1f));
                inner = Part(pocket, Blot, new Vector2(4, -6), u.pocketSize * 0.68f, Fx.Hdr(u.plum, u.pocketInnerAlpha), FxMat.Alpha(1f));
                inner.rectTransform.localRotation = Quaternion.Euler(0, 0, 140);
                rim = Part(pocket, BlotRim, Vector2.zero, u.pocketSize, Fx.Hdr(u.violet, u.pocketRimAlpha), FxMat.Alpha(1f));
                int n = Mathf.Max(0, u.pocketStars);
                stars = new Image[n]; starAt = new Vector2[n]; starPhase = new float[n]; starSize = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float ang = 360f * i / Mathf.Max(1, n) + 25 + Fx.Rand(-12, 12);
                    starAt[i] = Vector2.Scale(Dir(ang), u.pocketSize * 0.5f) * Fx.Rand(0.45f, 0.72f);
                    starPhase[i] = Fx.Rand(0, 6.28f); starSize[i] = Fx.Rand(u.pocketStarSize.x, u.pocketStarSize.y);
                    stars[i] = Part(pocket, FxTex.Get(FxShape.Star), starAt[i], Vector2.one * starSize[i], Fx.Hdr(u.lilac, 0), FxMat.Add(1f));
                }
                // the gem and its glow ride on the item root, in play px
                gemGlow = Part(item.rt, FxTex.Get(FxShape.Glow), HeroesFx.Cell(cell), Vector2.one * u.gemBoardSize * u.gemGlowScale, Fx.Hdr(u.violet, 0), FxMat.Add(1f));
                var gs = BoardLook.Gem(c, 0);
                gem = Part(item.rt, gs != null ? gs : FxTex.Get(FxShape.Gem), HeroesFx.Cell(cell), Vector2.one * u.gemBoardSize, gs != null ? Color.white : HeroesPalette.Core(c), FxMat.Alpha(1f));
                gem.preserveAspect = true;
                // two small stars circling the held gem, so it reads as held and not just shown
                orbit = new Image[2];
                for (int i = 0; i < 2; i++) orbit[i] = Part(item.rt, FxTex.Get(FxShape.Star), Vector2.zero, Vector2.one * u.orbitStarSize, Fx.Hdr(u.lilac, 0), FxMat.Add(1f));
                seen = game.gems != null ? (int[])game.gems.Clone() : null;
                item.tick = (it, p) => Tick(it);
                item.done = _ => { if (current == this) current = null; };
            }

            Vector2 Home(StashTuning u) => HeroesFx.Card(slot) + u.pocketOffset + u.shieldDrop * dodge;

            public void Kill()
            {
                if (item != null && item.go != null) Object.Destroy(item.go);
                if (current == this) current = null;
            }

            int FindDrop()
            {
                if (game.ev != null) foreach (var e in game.ev) if (e.T == "stash" && e.Has("cell")) return e.Int("cell");
                if (seen == null || game.gems == null) return -1;
                int any = -1;
                for (int j = 0; j < game.gems.Length && j < seen.Length; j++)
                    if (seen[j] != game.gems[j]) { if (game.gems[j] == c) return j; if (any < 0) any = j; }
                return any;
            }

            void Tick(FxItem it)
            {
                var u = Tuning<StashTuning>.I;
                if (fx == null || fx.G != game || game.over) { Kill(); return; }
                float t = it.age, dt = FxClock.Dt;
                float tLift = u.liftAt, tFly = tLift + u.liftTime, tArrive = tFly + u.flyTime;
                var cellAt = HeroesFx.Cell(cell);
                var hero = slot >= 0 && slot < game.team.Length ? game.team[slot] : null;
                dodge = Mathf.MoveTowards(dodge, hero != null && hero.Shield > 0 ? 1 : 0, dt * 4);
                var home = Home(u);
                float dodgeScale = Mathf.Lerp(1, u.shieldScale, dodge);

                // the drop: the rules no longer hold the stash (or the preview's hold ran out)
                if (dropAt < 0 && t >= tLift)
                {
                    bool gone = preview ? t >= tArrive + u.previewHold : game.stash == null;
                    if (gone)
                    {
                        dropAt = t; dropCell = preview ? cell : FindDrop(); dropFrom = gem.rectTransform.anchoredPosition; dropRot = gem.rectTransform.localEulerAngles.z;
                        if (dropCell < 0) dropCell = cell;
                    }
                    else if (game.gems != null && seen != null && seen.Length == game.gems.Length) System.Array.Copy(game.gems, seen, seen.Length);
                }

                // the pocket opens as the gem leaves the board and squashes when it lands
                float open = Ease.OutBack(Mathf.Clamp01((t - tFly - 0.04f) / Mathf.Max(0.01f, u.pocketOpen)));
                float squash = t >= tArrive ? 1 + u.pocketSquash * (1 - Ease.OutCubic((t - tArrive) / 0.22f)) : 1;
                float close = dropAt >= 0 ? 1 - Ease.InQuad((t - dropAt) / 0.25f) : 1;
                float scale = open * squash * close * dodgeScale;
                pocket.anchoredPosition = home;
                pocket.localScale = new Vector3(scale, scale * (2 - squash), 1);
                pocket.localRotation = Quaternion.Euler(0, 0, 4 * Mathf.Sin(t * 0.9f));
                inner.rectTransform.localRotation = Quaternion.Euler(0, 0, 140 - t * 12);
                glow.color = Fx.Hdr(u.violet, u.pocketGlowAlpha * (0.8f + 0.2f * Mathf.Sin(t * 2.4f)));
                for (int i = 0; i < stars.Length; i++)
                {
                    float tw = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * u.starTwinkle + starPhase[i]));
                    stars[i].color = Fx.Hdr(u.lilac, u.pocketStarAlpha * tw);
                    stars[i].rectTransform.sizeDelta = Vector2.one * starSize[i] * (0.7f + 0.3f * tw);
                    stars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, t * 30 + i * 20);
                }

                // the gem
                Vector2 at; float size, rot = 0, glowA;
                var bob = new Vector2(0, u.bob * Mathf.Sin(t * u.bobHz * 2 * Mathf.PI));
                var lifted = cellAt + new Vector2(0, u.liftRise);
                if (dropAt >= 0)
                {
                    float k = Mathf.Clamp01((t - dropAt) / Mathf.Max(0.01f, u.dropTime));
                    var to = HeroesFx.Cell(dropCell);
                    at = Vector2.Lerp(dropFrom, to, Ease.InQuad(k)) + new Vector2(0, u.dropRise * 4 * k * (1 - k));
                    size = Mathf.Lerp(u.gemHeldSize, u.gemBoardSize, k); rot = Mathf.LerpAngle(dropRot, 0, k); glowA = u.gemGlowAlpha;
                    if (k >= 1) { Splash(to, u); Kill(); return; }
                }
                else if (t < tLift)
                {
                    at = cellAt; size = u.gemBoardSize * (1 + u.gemPop * Ease.Bump(Mathf.Clamp01((t - u.diveTime - u.drawTime) / 0.2f), 0.4f));
                    glowA = u.gemGlowAlpha * Mathf.Clamp01((t - u.diveTime) / 0.1f);
                }
                else if (t < tFly)
                {
                    at = Vector2.Lerp(cellAt, lifted, Ease.OutCubic((t - tLift) / Mathf.Max(0.01f, u.liftTime))); size = u.gemBoardSize; glowA = u.gemGlowAlpha;
                }
                else if (t < tArrive)
                {
                    float k = Ease.InOutSine((t - tFly) / Mathf.Max(0.01f, u.flyTime));
                    at = Fly(lifted, home, k, u); size = Mathf.Lerp(u.gemBoardSize, u.gemHeldSize, k); rot = -360 * k; glowA = u.gemGlowAlpha;
                    // the flown path as a fading violet thread, and a few stars shed along it
                    float span = Mathf.Min(k, 0.3f);
                    FillPath(trail, q => Fly(lifted, home, q, u), k, span, u.flyTrailWidth);
                    starAcc += dt * u.flyStarRate;
                    while (starAcc >= 1) { starAcc -= 1; Shed(at, u); }
                }
                else
                {
                    if (!arrived) { arrived = true; Catch(home, u); }
                    if (trail.count > 0) { trail.count = 0; trail.SetVerticesDirty(); }
                    at = home + bob; size = u.gemHeldSize * dodgeScale; rot = u.tilt * Mathf.Sin(t * u.bobHz * Mathf.PI); glowA = u.gemGlowAlpha;
                    // once the cutscene is over the pocket moves under the cutscene layers, so a later cutscene's dim covers it
                    if (!moved && t >= tArrive + 0.4f) { moved = true; item.rt.SetParent(S.Layer(FxLayer.Travel), false); }
                }
                if (dropAt >= 0 && trail.count > 0) { trail.count = 0; trail.SetVerticesDirty(); }
                gem.rectTransform.anchoredPosition = at; gem.rectTransform.sizeDelta = Vector2.one * size; gem.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
                gemGlow.rectTransform.anchoredPosition = at; gemGlow.rectTransform.sizeDelta = Vector2.one * size * u.gemGlowScale; gemGlow.color = Fx.Hdr(u.violet, glowA);
                bool held = t >= tArrive && dropAt < 0;
                for (int i = 0; i < orbit.Length; i++)
                {
                    float ang = t * 360f / Mathf.Max(0.1f, u.orbitPeriod) + i * 180;
                    var o = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * u.orbitRadius.x, Mathf.Sin(ang * Mathf.Deg2Rad) * u.orbitRadius.y) * dodgeScale;
                    orbit[i].rectTransform.anchoredPosition = at + o;
                    orbit[i].rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                    orbit[i].color = Fx.Hdr(u.lilac, held ? u.orbitAlpha * Mathf.Clamp01((t - tArrive) / 0.2f) : 0);
                }
            }

            /// <summary>The flight from above the cell to the pocket: a curve that rises over the board first, then drops to the card.</summary>
            static Vector2 Fly(Vector2 a, Vector2 b, float k, StashTuning u)
            {
                var mid = new Vector2((a.x + b.x) * 0.5f, Mathf.Max(a.y, b.y) + u.flyArc);
                return Vector2.Lerp(Vector2.Lerp(a, mid, k), Vector2.Lerp(mid, b, k), k);
            }

            static void Shed(Vector2 at, StashTuning u)
            {
                float sz = Fx.Rand(u.flyStarSize.x, u.flyStarSize.y), spin = Fx.Rand(-180, 180);
                var drift = Random.insideUnitCircle * 30;
                Color lilac = u.lilac;
                S.Sprite(FxLayer.Impact, FxTex.Get(FxShape.Star), at, Vector2.one * sz, Fx.Hdr(lilac, 0.95f), FxMat.Alpha(1f), u.flyStarLife, (it, p) =>
                {
                    it.rt.anchoredPosition = at + drift * p;
                    it.rt.sizeDelta = Vector2.one * sz * (1 - p);
                    it.rt.localRotation = Quaternion.Euler(0, 0, spin * p);
                    it.img.color = Fx.Hdr(lilac, 0.95f * (1 - p));
                });
            }

            /// <summary>The catch: stars pop out of the pocket, the card glows, STASHED lands above the card, and a painted plate shows behind if the hero has one.</summary>
            void Catch(Vector2 home, StashTuning u)
            {
                Stars(FxLayer.Impact, home, Scaled(u.catchStars), u.catchStarDist, u.catchStarSize, u.catchStarLife, u);
                if (plate != null) PlateFlash(plate, home, u);
                if (fx != null)
                {
                    fx.CardGlow(slot, u.cardGlow);
                    if (fx.Numbers != null) fx.Numbers.Pop("STASHED", HeroesFx.CardTop(slot) + u.cardOffset + u.wordOffset, u.gleam, u.wordSize, u.wordLife, u.wordRise, u.wordPop);
                }
            }

            /// <summary>The drop's landing: an ink splash in the cell, stars and ink flecks.</summary>
            static void Splash(Vector2 at, StashTuning u)
            {
                Splat(FxLayer.BoardFx, at, u.splashSize, u.splashLife, u.splashAlpha, u);
                Stars(FxLayer.BoardFx, at, Scaled(u.splashStars), u.splashStarDist, u.catchStarSize, u.catchStarLife, u);
                var flecks = new FxBurst { count = u.splashFlecks, lifeMin = u.fleckLifeMin, lifeMax = u.fleckLifeMax, speedMin = u.fleckSpeedMin * 0.6f, speedMax = u.fleckSpeedMax * 0.6f, sizeMin = u.fleckSizeMin, sizeMax = u.fleckSizeMax, gravity = u.fleckGravity, shape = FxShape.Dot, additive = false, intensity = u.fleckIntensity }.Cols(u.ink, u.fleckInk);
                Fx.Emit(FxLayer.BoardFx, at, flecks);
            }
        }

        // ------------------------------------------------------------------ painted plate (extra layer)

        /// <summary>The hero's painted -fx plate, feathered to an ellipse, flashed behind the pocket at the catch. Kept below y 430 (the hp line) by its height.</summary>
        static void PlateFlash(Sprite plate, Vector2 at, StashTuning u)
        {
            var soft = Feathered(plate, u.plateFeather, u.plateMaskRes);
            if (soft == null) return;
            float aspect = plate.rect.height > 0 ? plate.rect.width / plate.rect.height : 2f / 3f;
            var size = new Vector2(u.plateHeight * aspect, u.plateHeight);
            float peak = u.plateAlpha;
            var it0 = S.Sprite(FxLayer.BoardFx, soft, at, size * 0.8f, new Color(1, 1, 1, 0), FxMat.Alpha(1f), u.plateLife, (it, p) =>
            {
                it.rt.sizeDelta = size * (0.8f + 0.2f * Ease.OutCubic(p * 3));
                it.img.color = new Color(1, 1, 1, peak * Ease.Bump(p, 0.2f));
            });
            it0.img.preserveAspect = false;
        }

        static readonly Dictionary<Sprite, Sprite> feathered = new Dictionary<Sprite, Sprite>();

        /// <summary>A copy of <paramref name="src"/> with a radial alpha mask: full inside <paramref name="from"/> of the radius, clear at the rect edge (as NukeSig feathers its plate).</summary>
        static Sprite Feathered(Sprite src, float from, int res)
        {
            if (feathered.TryGetValue(src, out var done) && done != null) return done;
            try
            {
                var r = src.textureRect; var tex = src.texture;
                float scale = Mathf.Min(1, res / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
                int w = Mathf.Max(8, Mathf.RoundToInt(r.width * scale)), h = Mathf.Max(8, Mathf.RoundToInt(r.height * scale));
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, false) { name = src.name + "_stash_soft", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                var px = outTex.GetPixels32();
                float span = Mathf.Max(0.001f, 1 - from);
                for (int y = 0; y < h; y++)
                {
                    float dy = ((y + 0.5f) / h - 0.5f) * 2;
                    for (int x = 0; x < w; x++)
                    {
                        float dx = ((x + 0.5f) / w - 0.5f) * 2;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float m = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - from) / span));
                        int i = y * w + x;
                        px[i].a = (byte)Mathf.RoundToInt(px[i].a * m);
                    }
                }
                outTex.SetPixels32(px);
                outTex.Apply(false, true);
                var sp = Sprite.Create(outTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
                sp.name = outTex.name;
                feathered[src] = sp;
                return sp;
            }
            catch (System.Exception) { feathered[src] = null; return null; }
        }

        // ------------------------------------------------------------------ shapes

        delegate float AlphaFn(float u, float v);

        static Sprite Make(string name, int w, int h, AlphaFn fn)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(fn((x + 0.5f) / w, (y + 0.5f) / h)) * 255));
            tex.SetPixels32(px); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        // the feather's centre line across the sprite (-1..1), bending a little towards the top
        static float Centre(float v) => 0.22f * v * v - 0.08f;

        static float VaneAlpha(float u01, float v)
        {
            float x = u01 * 2 - 1, dx = x - Centre(v), ax = Mathf.Abs(dx);
            // the shaft and nib: a point at the bottom, a thin shaft above
            float shaftW = v < 0.14f ? 0.1f * Mathf.Pow(v / 0.14f, 0.6f) : 0.1f * (1 - 0.5f * v);
            float shaft = Mathf.Clamp01((shaftW - ax) / 0.04f + 0.5f) * (v < 0.97f ? 1 : 0);
            float vane = 0;
            if (v > 0.16f)
            {
                float t = (v - 0.16f) / 0.84f;
                float hw = 0.9f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 0.62f + 0.1f)), 0.8f) * Mathf.Sqrt(Mathf.Clamp01((1 - t) * 4));
                if (dx < 0) hw *= 0.68f;
                // barbs: slanted notches cut into the edge
                float saw = Mathf.Repeat(t * 8f - ax * 1.4f + (dx < 0 ? 0.5f : 0), 1);
                if (saw > 0.78f) hw *= 1 - 0.38f * (saw - 0.78f) / 0.22f;
                vane = Mathf.Clamp01((hw - ax) / 0.05f) * (0.78f + 0.22f * (1 - ax / Mathf.Max(0.05f, hw)));
            }
            return Mathf.Max(shaft, vane);
        }

        static float SpineAlpha(float u01, float v)
        {
            float x = u01 * 2 - 1, ax = Mathf.Abs(x - Centre(v));
            if (v < 0.02f || v > 0.95f) return 0;
            float hw = 0.07f * (1 - 0.6f * v);
            float edge = Mathf.Clamp01((hw - ax) / 0.035f + 0.5f);
            float ends = Mathf.SmoothStep(0, 1, Mathf.Clamp01((0.95f - v) / 0.1f));
            return edge * ends;
        }

        static float BlotEdge(float th) => 0.64f + 0.07f * Mathf.Sin(3 * th + 0.6f) + 0.05f * Mathf.Sin(5 * th + 2.1f) + 0.025f * Mathf.Sin(11 * th + 0.3f);

        static readonly Vector3[] drops = { new Vector3(0.5f, 0.86f, 0.06f), new Vector3(1.9f, 0.84f, 0.045f), new Vector3(3.0f, 0.9f, 0.05f), new Vector3(4.2f, 0.85f, 0.07f), new Vector3(5.4f, 0.88f, 0.04f) };

        static float BlotAlpha(float u01, float v01)
        {
            float x = u01 * 2 - 1, y = v01 * 2 - 1, r = Mathf.Sqrt(x * x + y * y), th = Mathf.Atan2(y, x);
            float a = Mathf.Clamp01((BlotEdge(th) - r) / 0.03f + 0.5f);
            foreach (var d in drops)
            {
                float cx = Mathf.Cos(d.x) * d.y, cy = Mathf.Sin(d.x) * d.y;
                float dd = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                a = Mathf.Max(a, Mathf.Clamp01((d.z - dd) / 0.025f + 0.5f));
            }
            return a;
        }

        static float BlotRimAlpha(float u01, float v01)
        {
            float x = u01 * 2 - 1, y = v01 * 2 - 1, r = Mathf.Sqrt(x * x + y * y), th = Mathf.Atan2(y, x);
            float d = BlotEdge(th) - r;   // inside distance
            float outer = Mathf.Clamp01(d / 0.02f + 0.5f);
            float inner = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((d - 0.03f) / 0.05f));
            return outer * inner;
        }

        // ------------------------------------------------------------------ kit helpers (private: the kit has no ribbon)

        sealed class Ribbon : MaskableGraphic
        {
            [System.NonSerialized] public Vector2[] pos; [System.NonSerialized] public float[] wid; [System.NonSerialized] public float[] alpha;
            [System.NonSerialized] public int count; [System.NonSerialized] public float soft;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                int n = count;
                if (pos == null || n < 2) return;
                var tint = color;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = pos[Mathf.Max(0, i - 1)], b = pos[Mathf.Min(n - 1, i + 1)];
                    var t = b - a;
                    if (t.sqrMagnitude < 1e-6f) t = Vector2.right;
                    t.Normalize();
                    var nrm = new Vector2(-t.y, t.x);
                    float h = wid[i] * 0.5f, s = Mathf.Min(soft, h);
                    var c = tint; c.a *= Mathf.Clamp01(alpha[i]);
                    var e = c; e.a = 0;
                    vh.AddVert(pos[i] - nrm * h, e, Vector4.zero);
                    vh.AddVert(pos[i] - nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * (h - s), c, Vector4.zero);
                    vh.AddVert(pos[i] + nrm * h, e, Vector4.zero);
                }
                for (int i = 0; i < n - 1; i++)
                {
                    int k = i * 4, m = (i + 1) * 4;
                    for (int j = 0; j < 3; j++) { vh.AddTriangle(k + j, m + j, m + j + 1); vh.AddTriangle(k + j, m + j + 1, k + j + 1); }
                }
            }
        }

        static Ribbon NewRibbon(RectTransform parent, Material mat, int cap, bool closed, float soft)
        {
            var go = new GameObject("ribbon", typeof(RectTransform), typeof(CanvasRenderer));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            Anchor(rt);
            rt.sizeDelta = new Vector2(1080, 2400);   // the play area, so nothing culls it; vertices are play px from its corner
            var rb = go.AddComponent<Ribbon>();
            rb.raycastTarget = false; rb.material = mat;
            rb.pos = new Vector2[cap]; rb.wid = new float[cap]; rb.alpha = new float[cap]; rb.count = 0; rb.soft = soft;
            return rb;
        }

        static void Anchor(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        }

        static Image Part(RectTransform parent, Sprite sp, Vector2 pos, Vector2 size, Color col, Material mat)
        {
            var go = new GameObject(sp != null ? sp.name : "part", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sp; img.color = col; img.material = mat; img.raycastTarget = false;
            return img;
        }
    }
}
