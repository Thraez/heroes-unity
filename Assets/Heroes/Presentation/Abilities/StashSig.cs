using System.Collections.Generic;
using Heroes.Logic;
using Heroes.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace Heroes.Presentation.Abilities
{
    /// <summary>
    /// The Stash payoff pieces (part 10), drawn in code so the ability reads with or without painted art.
    /// The quill is a painted sliver of dusk (dusk-shard) off the tip of the quill he holds; it waits over the board
    /// (never up on the boss), and at the hit it dives to the chosen gem and
    /// draws a brush stroke circle round it in violet ink. When the circle closes, a copy of the gem (the board's own Dusk
    /// gem sprite) flies on an arc to an ink pocket with sparkles just above Quill's card, while the quill dips its nib in
    /// the pocket and fades. The emptied cell stays dimmed inside a dashed violet ring for a moment. The gem bobs in the
    /// pocket in a violet glow for as long as the rules hold the stash. When the stash is placed, it arcs down into the
    /// tapped cell with a three ring violet splash and the pocket closes.
    /// Everything after the hit runs on the effect clock (hit-stop and the pause freeze it) and is not owned by the shot,
    /// so it outlives the fast cutscene. The shapes (feather, spine, pocket blob) are made once in code, white with the
    /// shape in alpha like FxTex, and the bodies are alpha blended so they keep the Dusk colour. Additive is used only for
    /// small stars and soft glows at brightness 1.
    /// </summary>
    static class StashSig
    {
        static FxStage S => FxStage.I;
        static Sprite vane, spine, blob;

        /// <summary>The quill's feather: a curved vane with barb notches on a shaft, nib at the bottom of the sprite.</summary>
        public static Sprite Vane => vane != null ? vane : vane = Make("stash_quill_vane", 64, 256, VaneAlpha);
        /// <summary>The quill's shaft, a thin tapering line along the same centre line as <see cref="Vane"/>.</summary>
        public static Sprite Spine => spine != null ? spine : spine = Make("stash_quill_spine", 64, 256, SpineAlpha);
        /// <summary>The pocket's body: a soft wobbly ink blob whose edge is <see cref="PocketEdge"/>.</summary>
        public static Sprite Blob => blob != null ? blob : blob = Make("stash_pocket", 128, 128, BlobAlpha);

        static int Scaled(int n) => n <= 0 ? 0 : S != null && S.feel != null ? Mathf.Max(1, Mathf.RoundToInt(n * S.feel.particleScale)) : n;
        static float Deg(Vector2 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Seconds after the hit when the ink circle has closed and flared: the gem leaves the cell then.</summary>
        static float CloseAt(StashTuning u) => u.diveTime + u.drawTime + u.flareTime;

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
        /// After the hit the quill dives from <paramref name="from"/> (its wait point over the board) to the chosen
        /// <paramref name="cell"/> and draws a rough brush circle round the gem in violet ink, with painted blots where it pools, over a dark ink underlay, sitting in
        /// the gutter between gems. The circle flares when it closes and then fades as the dashed ring takes its place,
        /// while the quill flies to the pocket at <paramref name="pocket"/>, dips its nib in and fades there. With no cell
        /// the quill just springs up and fades where it waits.
        /// </summary>
        public static void Circle(Vector2 from, Vector2? cell, Vector2 pocket, StashTuning u)
        {
            if (S == null) return;
            float dive = u.diveTime, draw = u.drawTime, close = CloseAt(u), toPocket = u.quillToPocket, dip = u.quillDip;
            float life = cell.HasValue ? close + toPocket + dip + 0.05f : 0.3f;
            var g = S.Group(FxLayer.Impact, Vector2.zero, life);
            Anchor(g.rt);
            const int samples = 180;   // close enough together that the brush's rough edge shows
            Ribbon under = null; var hairs = new Ribbon[3]; var blots = new List<(Image im, float at)>();
            if (cell.HasValue)
            {
                under = NewRibbon(g.rt, FxMat.Alpha(1f), samples, 3); under.color = Fx.Hdr(u.inkBody, u.circleUnderAlpha);
                // the brush: three bands of hair side by side, each running dry in its own places
                for (int i = 0; i < hairs.Length; i++) hairs[i] = NewRibbon(g.rt, FxMat.Alpha(1f), samples, 2f);
                // painted ink that pools where the brush is set down, turns and lifts
                for (int i = 0; i < u.circleBlots; i++)
                {
                    var puff = FxArt.Pick("dusk-smoke", i % 4); if (puff == null) break;
                    float share = u.circleBlots < 2 ? 0 : i / (u.circleBlots - 1f);
                    var spot = OnRing(cell.Value, u.circleStart - u.circleSweep * share, u.circleRadius);
                    var im = Part(g.rt, puff, spot, Vector2.one * u.circleBlotSize * (i == 0 ? 1.3f : 0.7f + 0.25f * (i % 3)), new Color(1, 1, 1, 0), FxMat.Alpha());
                    im.rectTransform.localRotation = Quaternion.Euler(0, 0, 137 * i); blots.Add((im, share));
                }
            }
            var glow = Part(g.rt, FxTex.Get(FxShape.Glow), from, Vector2.one * u.quillGlowSize, Fx.Hdr(u.violet, 0), FxMat.Add(1f));
            // the painted sliver that flew off the gem; the drawn feather is only for a build without the painting
            var art = Tuning<BandShotTuning>.I.quillBoard; var shard = FxArt.Pick(art.art, art.cell);
            var body = Part(g.rt, shard != null ? shard : Vane, from, u.quillSize, Fx.Hdr(u.violet, 1), shard != null && FxArt.Additive(art.art) ? FxMat.Add(art.bright) : FxMat.Alpha(1f));
            var line = Part(g.rt, Spine, from, u.quillSize, Fx.Hdr(u.lilac, 1), FxMat.Alpha(1f));
            float a0 = u.circleStart, sweep = u.circleSweep, R = u.circleRadius;
            Vector2 lean = Dir(-90 - u.quillLean);   // nib direction while drawing: down, leaning so the feather sits up and right
            static Vector2 OnRing(Vector2 c, float deg, float rr) => c + Dir(deg) * rr * (1 + 0.035f * Mathf.Sin(deg * Mathf.Deg2Rad * 3 + 0.7f));
            g.tick = (it, p) =>
            {
                float t = it.age;
                Vector2 tip, dir; float qa = 1;
                if (!cell.HasValue)
                {
                    float k = Ease.OutCubic(t / 0.3f);
                    tip = from + new Vector2(60, 120) * k; dir = Dir(-60 + 200 * k); qa = 1 - k;
                }
                else
                {
                    var c = cell.Value; var start = OnRing(c, a0, R); var end = OnRing(c, a0 - sweep, R);
                    var dipFrom = pocket + u.quillDipFrom; var dipTo = pocket + u.quillDipTo;
                    if (t < dive)
                    {
                        float k = Ease.OutQuad(t / dive);
                        tip = Vector2.Lerp(from, start, k); dir = Vector2.Lerp(start - from, lean, k * k);
                    }
                    else if (t < close)
                    {
                        float k = Ease.InOutSine((t - dive) / Mathf.Max(0.01f, draw));
                        tip = OnRing(c, a0 - sweep * k, R); dir = lean + Dir(t * 900) * 0.08f;
                    }
                    else if (t < close + toPocket)
                    {
                        // over the board to just above the pocket, on a low arc, nib still leaning down
                        float k = Ease.InOutSine((t - close) / Mathf.Max(0.01f, toPocket));
                        tip = Vector2.Lerp(end, dipFrom, k) + new Vector2(0, 90 * 4 * k * (1 - k));
                        dir = lean;
                    }
                    else
                    {
                        // the dip: the nib sinks into the ink (the pocket draws over it) and the quill fades
                        float k = Mathf.Clamp01((t - close - toPocket) / Mathf.Max(0.01f, dip));
                        tip = Vector2.Lerp(dipFrom, dipTo, Ease.OutQuad(k)); dir = lean; qa = 1 - Ease.InQuad(k);
                    }
                    // the ink: drawn to the quill's angle, flares when it closes, then fades as the dashed ring comes in
                    // a zero drawTime would make this 0 / 0 = NaN at t == dive (Clamp01 passes NaN through): draw it at once instead
                    float drawn = Mathf.Clamp01((t - dive) / Mathf.Max(0.01f, draw));
                    float flare = Ease.Bump(Mathf.Clamp01((t - dive - draw) / Mathf.Max(0.01f, u.flareTime + 0.1f)), 0.35f);
                    float fade = 1 - Ease.InQuad(Mathf.Clamp01((t - close) / Mathf.Max(0.01f, u.circleFade)));
                    FillCircle(under, c, R, a0, sweep * Ease.InOutSine(drawn), sweep, (u.circleWidth + u.circleUnderExtra) * (1 + 0.15f * flare), OnRing, u.circleRough, u.circleDry * 0.25f, 3, 0);
                    for (int i = 0; i < hairs.Length; i++)
                    {
                        float wide = u.circleWidth * (1 + 0.15f * flare);
                        FillCircle(hairs[i], c, R, a0, sweep * Ease.InOutSine(drawn), sweep, wide * 0.5f, OnRing, u.circleRough, u.circleDry, 11 + 20 * i, (i - 1) * wide * 0.33f);
                        hairs[i].color = Fx.Hdr(Color.Lerp(u.circleInk, u.violet, flare * 0.7f), fade);
                    }
                    foreach (var (im, share) in blots) im.color = new Color(1, 1, 1, u.circleBlotAlpha * fade * Mathf.Clamp01((Ease.InOutSine(drawn) - share) * 12 + (share <= 0 && drawn > 0 ? 1 : 0)));
                    under.color = Fx.Hdr(u.inkBody, u.circleUnderAlpha * fade);
                }
                PlaceQuill(body, line, tip, dir, u.quillSize);
                body.color = Fx.Hdr(u.violet, qa); line.color = Fx.Hdr(u.lilac, qa);
                if (shard != null)
                {
                    var way = dir.sqrMagnitude < 1e-6f ? Vector2.down : dir.normalized;
                    body.rectTransform.sizeDelta = Vector2.one * art.width;
                    body.rectTransform.anchoredPosition = tip - way * art.width * 0.4f;
                    body.rectTransform.localRotation = Quaternion.Euler(0, 0, Deg(way) - art.facing);
                    body.color = new Color(1, 1, 1, qa); line.color = new Color(1, 1, 1, 0);
                }
                glow.rectTransform.anchoredPosition = tip - dir.normalized * u.quillSize.y * 0.35f;
                glow.color = Fx.Hdr(u.violet, u.quillGlowAlpha * qa);
            };
        }

        /// <summary>A brush stroke round <paramref name="c"/>, clockwise from <paramref name="a0"/> for <paramref name="done"/> of <paramref name="total"/> degrees, thick in the middle and thin at
        /// both ends. <paramref name="rough"/> tears its edges and <paramref name="dry"/> breaks it up where the brush runs out of ink; the noise is fixed by <paramref name="salt"/>, so the stroke holds still. <paramref name="aside"/> moves it off the middle of the brush, outward.</summary>
        static void FillCircle(Ribbon r, Vector2 c, float rr, float a0, float done, float total, float w, System.Func<Vector2, float, float, Vector2> onRing, float rough, float dry, float salt, float aside)
        {
            int n = r.pos.Length;
            if (done < 1) { r.count = 0; r.SetVerticesDirty(); return; }
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1);
                float deg = a0 - done * f;
                float s = done * f / Mathf.Max(1, total);   // share of the whole stroke
                // Sin(PI) comes out a hair below zero; clamp before the root, or the width is NaN and the mesh bounds break
                float body = Mathf.Lerp(0.3f, 1, Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Clamp01(s)))));
                // two sizes of noise by place on the stroke: slow swells of the brush and the torn fibres of its edge
                float at = s * 60, slow = Mathf.PerlinNoise(at * 0.35f, salt) - 0.5f, fine = Mathf.PerlinNoise(at * 1.1f, salt + 5) - 0.5f;
                r.pos[i] = onRing(c, deg, rr + aside * body + w * rough * (0.35f * slow + 0.5f * fine));
                r.wid[i] = w * body * Mathf.Max(0.25f, 1 + rough * (0.9f * slow + 1.3f * (Mathf.PerlinNoise(at * 1.3f, salt + 9) - 0.5f)));
                r.alpha[i] = 1 - dry * Mathf.Clamp01((s - 0.3f) * 2.5f) * Mathf.Clamp01((Mathf.PerlinNoise(at * 0.9f, salt + 20) - 0.4f) * 7);
            }
            r.count = n; r.SetVerticesDirty();
        }

        /// <summary>A closed loop through <paramref name="pt"/> (by degrees), even width and alpha.</summary>
        static void FillLoop(Ribbon r, System.Func<float, Vector2> pt, float w)
        {
            int n = r.pos.Length;
            for (int i = 0; i < n; i++)
            {
                r.pos[i] = pt(360f * i / (n - 1));
                r.wid[i] = w; r.alpha[i] = 1;
            }
            r.count = n; r.SetVerticesDirty();
        }

        /// <summary>A dashed circle of radius <paramref name="rr"/> round <paramref name="c"/>: five points per dash, with
        /// zero alpha at both ends so the joins between dashes do not draw. Needs a ribbon of at least dashes x 5 points.</summary>
        static void FillDashes(Ribbon r, Vector2 c, float rr, int dashes, float fill, float w)
        {
            dashes = Mathf.Clamp(dashes, 1, r.pos.Length / 5);
            float slot = 360f / dashes, len = slot * Mathf.Clamp(fill, 0.1f, 0.9f);
            int k = 0;
            for (int d = 0; d < dashes; d++)
            {
                float s = 90 - d * slot;
                for (int j = 0; j < 5; j++)
                {
                    float f = j == 0 ? 0 : j == 4 ? 1 : (j - 1) / 2f;
                    r.pos[k] = c + Dir(s - len * f) * rr;
                    r.wid[k] = w; r.alpha[k] = j == 0 || j == 4 ? 0 : 1;
                    k++;
                }
            }
            r.count = k; r.SetVerticesDirty();
        }

        // ------------------------------------------------------------------ the pocket

        /// <summary>The pocket on the board now, if any.</summary>
        static Pocket current;

        /// <summary>Where the pocket sits for the hero in <paramref name="slot"/>: just above the card top.</summary>
        public static Vector2 PocketAt(int slot, StashTuning u) { var p = HeroesFx.Card(slot) + u.pocketOffset; p.x = Mathf.Clamp(p.x, 140, 940); return p; }

        /// <summary>
        /// Starts the gem's journey at the hit: a copy waits in its <paramref name="cell"/> while the circle is drawn, then
        /// flies to the pocket beside the card in <paramref name="slot"/> and stays there while the rules hold the stash.
        /// A preview (no rules stash) holds for <c>previewHold</c> seconds and drops back into the same cell.
        /// </summary>
        public static void StartPocket(HeroesFx fx, int slot, int c, int cell, bool preview, Sprite plate)
        {
            if (fx == null || fx.G == null || S == null) return;
            if (current != null) current.Kill();
            current = new Pocket(fx, slot, c, cell, preview, plate);
        }

        /// <summary>
        /// The emptied cell: a cover in the board tile colour (solid while the gem copy still sits on it, so the gem the
        /// rules put there does not peek out, then thinned so that gem shows dimmed) inside a dashed violet ring. Lives
        /// on BoardFx, under the cutscene dims, and fades on its own once the gem is in the pocket.
        /// </summary>
        static void CellMark(Vector2 at, StashTuning u)
        {
            float close = CloseAt(u), end = close + u.flyTime + u.markHold, life = end + u.markFadeOut;
            var g = S.Group(FxLayer.BoardFx, Vector2.zero, life);
            Anchor(g.rt);
            var cover = Part(g.rt, FxTex.Get(FxShape.Square), at, Vector2.one * u.cellCoverSize, Fx.Hdr(u.cellCover, 1), FxMat.Alpha(1f));
            var dash = NewRibbon(g.rt, FxMat.Alpha(1f), Mathf.Max(5, u.dashCount * 5), 1.5f);
            dash.color = Fx.Hdr(u.pocketViolet, 0);
            FillDashes(dash, at, u.circleRadius, u.dashCount, u.dashFill, u.dashWidth);
            g.tick = (it, p) =>
            {
                float t = it.age;
                float inK = Ease.OutQuad((t - close) / Mathf.Max(0.01f, u.markFadeIn));
                float outK = 1 - Ease.InQuad((t - end) / Mathf.Max(0.01f, u.markFadeOut));
                cover.color = Fx.Hdr(u.cellCover, Mathf.Lerp(1, 1 - u.cellShow, inK) * outK);
                dash.color = Fx.Hdr(u.pocketViolet, u.dashAlpha * inK * outK);
            };
        }

        /// <summary>The rules' stash event: the square the player dropped the gem on. Events are cleared before the pocket
        /// ticks, and a drop on a gem of the same colour changes nothing on the board to find it by.</summary>
        public static void Placed(int cell) { if (current != null) current.Place(cell); }

        sealed class Pocket
        {
            readonly HeroesFx fx; readonly Game game; readonly int slot, c, cell; readonly bool preview; readonly Sprite plate;
            readonly FxItem item; readonly RectTransform pocket;
            readonly Image body, gem, gemGlow; readonly Image[] stars, orbit;
            readonly Ribbon rim, trail;
            readonly Vector2[] starAt; readonly float[] starPhase, starSize;
            readonly int[] seen;
            float dropAt = -1, starAcc; int dropCell = -1, placed = -1; Vector2 dropFrom; float dropRot, dropSize; bool arrived, moved;
            public bool Alive => item != null && item.Alive;

            public Pocket(HeroesFx fx, int slot, int c, int cell, bool preview, Sprite plate)
            {
                this.fx = fx; game = fx.G; this.slot = slot; this.c = c; this.cell = cell; this.preview = preview; this.plate = plate;
                var u = Tuning<StashTuning>.I;
                CellMark(HeroesFx.Cell(cell), u);
                item = S.Group(FxLayer.Impact, Vector2.zero, 1e6f, null, 0, false);
                Anchor(item.rt);
                trail = NewRibbon(item.rt, FxMat.Alpha(1f), 24, 3); trail.color = Fx.Hdr(u.violet, u.flyTrailAlpha);
                // the pocket: a group placed beside the card, scaled open and shut; children sit in px round its centre
                var pg = new GameObject("stash_pocket", typeof(RectTransform));
                pocket = (RectTransform)pg.transform; pocket.SetParent(item.rt, false);
                pocket.anchorMin = pocket.anchorMax = Vector2.zero; pocket.pivot = new Vector2(0.5f, 0.5f); pocket.sizeDelta = Vector2.zero;
                pocket.anchoredPosition = PocketAt(slot, u); pocket.localScale = Vector3.zero;
                // the blob sprite's edge averages BlobBase of its half size, so scale it up to make pocketSize across
                body = Part(pocket, Blob, Vector2.zero, Vector2.one * u.pocketSize / BlobBase, Fx.Hdr(u.pocketInk, u.pocketAlpha), FxMat.Alpha(1f));
                rim = NewRibbon(pocket, FxMat.Alpha(1f), 73, 1.2f); rim.color = Fx.Hdr(u.pocketViolet, u.rimAlpha);
                float half = u.pocketSize * 0.5f;
                FillLoop(rim, deg => Dir(deg) * half * PocketEdge(deg * Mathf.Deg2Rad) / BlobBase, u.rimWidth);
                int n = Mathf.Clamp(u.pocketStars, 0, 8);
                stars = new Image[n]; starAt = new Vector2[n]; starPhase = new float[n]; starSize = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float ang = 360f * i / Mathf.Max(1, n) + 25 + Fx.Rand(-12, 12);
                    starAt[i] = Dir(ang) * half * Fx.Rand(0.5f, 0.72f);
                    starPhase[i] = Fx.Rand(0, 6.28f); starSize[i] = Fx.Rand(u.pocketStarSize.x, u.pocketStarSize.y);
                    stars[i] = Part(pocket, FxTex.Get(FxShape.Star), starAt[i], Vector2.one * starSize[i], Fx.Hdr(u.lilac, 0), FxMat.Add(1f));
                }
                // the gem and its glow ride on the item root, in play px, drawn over the pocket
                gemGlow = Part(item.rt, FxTex.Get(FxShape.Glow), HeroesFx.Cell(cell), Vector2.one * u.gemBoardSize * u.gemGlowScale, Fx.Hdr(u.pocketViolet, 0), FxMat.Alpha(1f));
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

            public void Kill()
            {
                if (item != null && item.go != null) Object.Destroy(item.go);
                if (current == this) current = null;
            }

            public void Place(int at) { if (!preview) placed = at; }

            int FindDrop()
            {
                if (placed >= 0) return placed;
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
                float tFly = CloseAt(u), tArrive = tFly + u.flyTime;
                float heldSize = u.gemBoardSize * u.gemHeldScale;
                var cellAt = HeroesFx.Cell(cell);
                var home = PocketAt(slot, u);

                // the drop: the rules no longer hold the stash (or the preview's hold ran out)
                if (dropAt < 0 && t >= tFly)
                {
                    bool gone = preview ? t >= tArrive + u.previewHold : game.stash == null;
                    if (gone)
                    {
                        dropAt = t; dropCell = preview ? cell : FindDrop();
                        dropFrom = gem.rectTransform.anchoredPosition; dropRot = gem.rectTransform.localEulerAngles.z; dropSize = gem.rectTransform.sizeDelta.x;
                        if (dropCell < 0) dropCell = cell;
                    }
                    else if (game.gems != null && seen != null && seen.Length == game.gems.Length) System.Array.Copy(game.gems, seen, seen.Length);
                }

                // the pocket opens as the circle closes, squashes when the gem lands, and closes when the gem drops out
                float open = Ease.OutBack(Mathf.Clamp01((t - tFly) / Mathf.Max(0.01f, u.pocketOpen)));
                float squash = t >= tArrive ? 1 + u.pocketSquash * (1 - Ease.OutCubic((t - tArrive) / 0.22f)) : 1;
                float close = dropAt >= 0 ? 1 - Ease.InQuad((t - dropAt) / Mathf.Max(0.01f, u.pocketClose)) : 1;
                float scale = open * squash * close;
                pocket.anchoredPosition = home;
                pocket.localScale = new Vector3(scale, scale * (2 - squash), 1);
                pocket.localRotation = Quaternion.Euler(0, 0, 4 * Mathf.Sin(t * 0.9f));
                for (int i = 0; i < stars.Length; i++)
                {
                    float tw = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * u.starTwinkle + starPhase[i]));
                    stars[i].color = Fx.Hdr(u.lilac, u.pocketStarAlpha * tw);
                    stars[i].rectTransform.sizeDelta = Vector2.one * starSize[i] * (0.7f + 0.3f * tw);
                    stars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, t * 30 + i * 20);
                }

                // the gem
                Vector2 at; float size, rot = 0, glowSize, glowA;
                var bob = new Vector2(0, u.bob * Mathf.Sin((t - tArrive) * u.bobHz * 2 * Mathf.PI));
                if (dropAt >= 0)
                {
                    // the drop: an arc from the pocket down into the tapped cell, growing back to board size
                    float k = Mathf.Clamp01((t - dropAt) / Mathf.Max(0.01f, u.dropTime));
                    var to = HeroesFx.Cell(dropCell);
                    at = Vector2.Lerp(dropFrom, to, Ease.InQuad(k)) + new Vector2(0, u.dropRise * 4 * k * (1 - k));
                    size = Mathf.Lerp(dropSize, u.gemBoardSize, k); rot = Mathf.LerpAngle(dropRot, 0, k);
                    glowSize = size * u.gemGlowScale; glowA = u.gemGlowAlpha;
                    if (k >= 1) { Splash(to, u); Kill(); return; }
                }
                else if (t < tFly)
                {
                    // in the cell while the circle is drawn, popping a little as it closes
                    at = cellAt; size = u.gemBoardSize * (1 + u.gemPop * Ease.Bump(Mathf.Clamp01((t - u.diveTime - u.drawTime) / 0.2f), 0.4f));
                    glowSize = size * u.gemGlowScale; glowA = u.gemGlowAlpha * Mathf.Clamp01((t - u.diveTime) / 0.1f);
                }
                else if (t < tArrive)
                {
                    // the arc to the pocket, shrinking to the held size
                    float k = Ease.InOutSine((t - tFly) / Mathf.Max(0.01f, u.flyTime));
                    at = Fly(cellAt, home, k, u); size = Mathf.Lerp(u.gemBoardSize, heldSize, k); rot = -360 * k;
                    glowSize = Mathf.Lerp(size * u.gemGlowScale, u.heldGlowSize, k); glowA = Mathf.Lerp(u.gemGlowAlpha, u.heldGlowAlpha, k);
                    float span = Mathf.Min(k, 0.3f);
                    FillPath(trail, q => Fly(cellAt, home, q, u), k, span, u.flyTrailWidth);
                    starAcc += dt * u.flyStarRate;
                    while (starAcc >= 1) { starAcc -= 1; Shed(at, u); }
                }
                else
                {
                    // held: bobbing in the pocket in its violet glow
                    if (!arrived) { arrived = true; Catch(home, u); }
                    if (trail.count > 0) { trail.count = 0; trail.SetVerticesDirty(); }
                    at = home + bob; size = heldSize; rot = u.tilt * Mathf.Sin((t - tArrive) * u.bobHz * Mathf.PI);
                    glowSize = u.heldGlowSize; glowA = u.heldGlowAlpha;
                    // once the cutscene is over the pocket moves under the cutscene layers, so a later cutscene's dim covers it
                    if (!moved && t >= tArrive + 0.4f) { moved = true; item.rt.SetParent(S.Layer(FxLayer.Travel), false); }
                }
                if (dropAt >= 0 && trail.count > 0) { trail.count = 0; trail.SetVerticesDirty(); }
                gem.rectTransform.anchoredPosition = at; gem.rectTransform.sizeDelta = Vector2.one * size; gem.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
                gemGlow.rectTransform.anchoredPosition = at; gemGlow.rectTransform.sizeDelta = Vector2.one * glowSize; gemGlow.color = Fx.Hdr(u.pocketViolet, glowA);
                bool held = t >= tArrive && dropAt < 0;
                for (int i = 0; i < orbit.Length; i++)
                {
                    float ang = t * 360f / Mathf.Max(0.1f, u.orbitPeriod) + i * 180;
                    var o = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad) * u.orbitRadius.x, Mathf.Sin(ang * Mathf.Deg2Rad) * u.orbitRadius.y);
                    orbit[i].rectTransform.anchoredPosition = at + o;
                    orbit[i].rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                    orbit[i].color = Fx.Hdr(u.lilac, held ? u.orbitAlpha * Mathf.Clamp01((t - tArrive) / 0.2f) : 0);
                }
            }

            /// <summary>The flight from the cell to the pocket: a curve that rises over the board first, then drops to the pocket.</summary>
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

            /// <summary>The catch: stars pop out of the pocket, the card glows, STASHED lands over the pocket, and a painted plate shows behind if the hero has one.</summary>
            void Catch(Vector2 home, StashTuning u)
            {
                Stars(FxLayer.Impact, home, Scaled(u.catchStars), u.catchStarDist, u.catchStarSize, u.catchStarLife, u);
                if (plate != null) PlateFlash(plate, home, u);
                if (fx != null)
                {
                    fx.CardGlow(slot, u.cardGlow);
                    if (fx.Numbers != null) fx.Numbers.Pop("STASHED", home + u.wordOffset, u.gleam, u.wordSize, u.wordLife, u.wordRise, u.wordPop);
                }
            }

            /// <summary>The drop's landing: three violet ink rings spread from the cell one after another, and a few stars.</summary>
            static void Splash(Vector2 at, StashTuning u)
            {
                int n = Mathf.Clamp(u.splashRings, 1, 6);
                float life = u.splashGap * (n - 1) + u.splashLife;
                var g = S.Group(FxLayer.BoardFx, Vector2.zero, life);
                Anchor(g.rt);
                var rings = new Ribbon[n]; var phase = new float[n];
                for (int i = 0; i < n; i++) { rings[i] = NewRibbon(g.rt, FxMat.Alpha(1f), 49, 1.5f); rings[i].color = Fx.Hdr(u.pocketViolet, 0); phase[i] = Fx.Rand(0, 6.28f); }
                g.tick = (it, p) =>
                {
                    for (int i = 0; i < n; i++)
                    {
                        float k = Mathf.Clamp01((it.age - i * u.splashGap) / Mathf.Max(0.01f, u.splashLife));
                        if (k <= 0 || k >= 1) { rings[i].count = 0; rings[i].SetVerticesDirty(); continue; }
                        float rr = Mathf.Lerp(u.splashRadius.x, u.splashRadius.y, Ease.OutCubic(k));
                        float ph = phase[i];
                        FillLoop(rings[i], deg => at + Dir(deg) * rr * (1 + 0.04f * Mathf.Sin(deg * Mathf.Deg2Rad * 4 + ph)), Mathf.Lerp(u.splashWidth.x, u.splashWidth.y, k));
                        rings[i].color = Fx.Hdr(u.pocketViolet, u.splashAlpha * (1 - Ease.InQuad(k)));
                    }
                };
                Stars(FxLayer.BoardFx, at, Scaled(u.splashStars), u.splashStarDist, u.catchStarSize, u.catchStarLife, u);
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

        /// <summary>Mean of <see cref="PocketEdge"/>: the blob's edge sits this far out of the sprite's half size on average.</summary>
        const float BlobBase = 0.88f;

        /// <summary>The pocket's wobbly edge as a share of the sprite's half size, by angle in radians. Stays under 0.96 so the soft edge fits the sprite.</summary>
        static float PocketEdge(float th) => BlobBase + 0.04f * Mathf.Sin(3 * th + 0.6f) + 0.025f * Mathf.Sin(5 * th + 2.1f);

        static float BlobAlpha(float u01, float v01)
        {
            float x = u01 * 2 - 1, y = v01 * 2 - 1, r = Mathf.Sqrt(x * x + y * y), th = Mathf.Atan2(y, x);
            return Mathf.Clamp01((PocketEdge(th) - r) / 0.03f + 0.5f);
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

        static Ribbon NewRibbon(RectTransform parent, Material mat, int cap, float soft)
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
